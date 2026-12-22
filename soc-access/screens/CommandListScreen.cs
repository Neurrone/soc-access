using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Input;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The mod's commands that work where the player is, as a list to read: one row per command, what
    /// it does and then its key, under the Keybinds tab's captions (<see cref="AvailableCommands"/>).
    /// The mod's own surface, with nothing drawn in the game: a child of the page it was asked for
    /// on, whose cursor stays where it was. Escape closes it.
    /// </summary>
    public sealed class CommandListScreen : GraphScreen
    {
        private const string Stop = "command-list";

        /// <summary>What was available when the list was opened. Taken before it opens: once it is the
        /// current screen, the keys of the page underneath answer nothing.</summary>
        [ModOwned("the mod's own command list")]
        private IReadOnlyList<AvailableCommands.Group> _groups;

        /// <summary>Open the list over the current screen.</summary>
        public static bool Open(ScreenManager screens)
        {
            Screen owner = screens.Current;
            CommandListScreen list = screens.Registered<CommandListScreen>();
            if (owner == null || list == null)
            {
                return false;
            }

            // Already open: nothing to do, but the key is still the mod's. The game's own H would
            // otherwise hide its interface.
            if (ReferenceEquals(owner, list))
            {
                return true;
            }

            // Over a text field, the edit waits where it is until the list closes.
            if (GameTextEditor.AnyEditing && !GameTextEditor.PauseEdit())
            {
                return false;
            }

            list._groups = AvailableCommands.Collect(screens.CurrentScreenClaimsAction, screens.CanHandleGlobalAction);
            owner.PushChild(list);
            return true;
        }

        public override string Key
        {
            get { return "command-list"; }
        }

        public override string ScreenName
        {
            get { return ModText.Get(ModStrings.Screens.AvailableCommands); }
        }

        /// <summary>Read only by the dev server: a child screen is not polled.</summary>
        public override int Layer
        {
            get { return 60; }
        }

        public override bool IsActive()
        {
            return ParentScreen != null;
        }

        public override bool ConsumesBack
        {
            get { return true; }
        }

        public override bool Back()
        {
            CloseSelf();
            return true;
        }

        public override void OnPop()
        {
            base.OnPop();
            _groups = null;
        }

        public override void Build(GraphBuilder builder)
        {
            if (_groups == null)
            {
                return;
            }

            builder.BeginStop(Stop);
            for (int g = 0; g < _groups.Count; g++)
            {
                AvailableCommands.Group group = _groups[g];
                builder.SetRegion(group.Caption.Key);
                builder.PushContext(ModText.Get(group.Caption));
                for (int i = 0; i < group.Commands.Count; i++)
                {
                    AvailableCommands.Command command = group.Commands[i];
                    builder.AddItem(new SyntheticNode(
                        ControlId.Structural("command:" + command.Action.Key),
                        GraphNodes.Text(() => Row(command), tooltip: Description(command.Action))));
                }

                builder.PopContext();
            }

            builder.SetRegion(null);
        }

        private static string Row(AvailableCommands.Command command)
        {
            return ModText.Get(
                ModStrings.Screens.AvailableCommandRow, command.Action.Label, ChordNames.Of(command.Binding));
        }

        private static Tooltip Description(InputAction action)
        {
            return action.GetDescription == null
                ? null
                : new Tooltip(() => new[] { action.GetDescription() }, null);
        }
    }
}
