using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Input
{
    /// <summary>
    /// The mod's commands that would answer a key press now, arranged for the command list: what only
    /// this screen has first, then the cursor's and the tables' keys, then what works everywhere.
    /// The bookmarks' forty rows come last, as on the Keybinds tab.
    /// </summary>
    public static class AvailableCommands
    {
        public sealed class Command
        {
            public Command(InputAction action, InputBinding binding)
            {
                Action = action;
                Binding = binding;
            }

            public InputAction Action { get; private set; }

            /// <summary>The first of the action's chords that reaches it.</summary>
            public InputBinding Binding { get; private set; }
        }

        public sealed class Group
        {
            public Group(ModString caption, IReadOnlyList<Command> commands)
            {
                Caption = caption;
                Commands = commands;
            }

            public ModString Caption { get; private set; }

            public IReadOnlyList<Command> Commands { get; private set; }
        }

        /// <param name="claimed">Whether the current screen takes the action.</param>
        /// <param name="global">Whether the action, a global one, would run now.</param>
        public static IReadOnlyList<Group> Collect(Func<InputAction, bool> claimed, Func<InputAction, bool> global)
        {
            // Walked in the router's own order, so an action whose every chord an earlier one takes
            // (the cursor's arrows under the map's) is left out, as it never runs.
            Dictionary<InputAction, Command> live = new Dictionary<InputAction, Command>();
            HashSet<string> taken = new HashSet<string>();
            Take(AccessibilityActions.NON_GLOBAL_ACTIONS, claimed, taken, live);
            Take(AccessibilityActions.GLOBAL_ACTIONS, global, taken, live);

            List<Group> specific = new List<Group>();
            List<Group> shared = new List<Group>();
            List<Group> general = new List<Group>();
            List<Group> last = new List<Group>();
            Add(specific, ModStrings.Scanner.Troops, AccessibilityActions.TroopSplits, live);
            IReadOnlyList<ModGestureCatalog.Group> groups = ModGestureCatalog.Groups;
            for (int i = 0; i < groups.Count; i++)
            {
                ModGestureCatalog.Group group = groups[i];
                Add(
                    group.Caption.Key == ModStrings.Screens.Bookmarks.Key ? last
                        : group.Caption.Key == ModStrings.Screens.General.Key ? general
                        : IsSpecific(group, live) ? specific : shared,
                    group.Caption,
                    group.Actions,
                    live);
            }

            specific.AddRange(shared);
            specific.AddRange(general);
            specific.AddRange(last);
            return specific;
        }

        private static void Take(
            InputAction[] actions,
            Func<InputAction, bool> works,
            HashSet<string> taken,
            Dictionary<InputAction, Command> live)
        {
            for (int i = 0; i < actions.Length; i++)
            {
                InputAction action = actions[i];
                if (!works(action))
                {
                    continue;
                }

                InputBinding first = null;
                for (int b = 0; b < action.Bindings.Count; b++)
                {
                    if (taken.Add(action.Bindings[b].Id) && first == null)
                    {
                        first = action.Bindings[b];
                    }
                }

                if (first != null)
                {
                    live[action] = new Command(action, first);
                }
            }
        }

        // A group the current screen itself answers for: not the cursor's or the tables', which every
        // screen shares, and not one listed only for a global command of the page underneath.
        private static bool IsSpecific(ModGestureCatalog.Group group, Dictionary<InputAction, Command> live)
        {
            if (group.Caption.Key == ModStrings.Screens.Cursor.Key || group.Caption.Key == ModStrings.Screens.Tables.Key)
            {
                return false;
            }

            for (int i = 0; i < group.Actions.Count; i++)
            {
                if (live.ContainsKey(group.Actions[i]) && !AccessibilityActions.IsGlobalAction(group.Actions[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Add(
            List<Group> into,
            ModString caption,
            IReadOnlyList<InputAction> actions,
            Dictionary<InputAction, Command> live)
        {
            List<Command> commands = new List<Command>();
            for (int i = 0; i < actions.Count; i++)
            {
                Command command;
                if (live.TryGetValue(actions[i], out command))
                {
                    commands.Add(command);
                }
            }

            if (commands.Count > 0)
            {
                into.Add(new Group(caption, commands));
            }
        }
    }
}
