using System.Collections.Generic;
using SongsOfConquest.Client.Menu;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The online client status menu the adventure map (and, in a fight, the battle menu) opens when a
    /// client disconnects, falls out of sync or the host migrates (multiplayer-plan.md B1). It blocks the map until the host decides
    /// what happens to every disconnected human, or someone quits.
    ///
    /// One stop, read top to bottom as the menu draws it: the description (the title is the screen's
    /// name), one row per team, then Quit and, for the host, Save and quit. A row is the name the game
    /// draws (already marked as AI or defeated), its status ("Connected", "Disconnected", a sync state)
    /// and its team. A disconnected human's row on the host carries Kill and Set as AI, so it is a
    /// group, as in the kingdom's player list: Right opens it, Left closes it. Every button is clicked
    /// through the game's own <c>UIButton</c>; the two bottom buttons ask "Are you sure?" through the game's question dialog, which is
    /// <see cref="MessageDialogScreen"/>'s. The bottom buttons stay unavailable for the first five
    /// seconds, as the game keeps them.
    ///
    /// Nothing is the mod's to close: the menu registers no cancel and the mouse cannot dismiss it, so
    /// Escape does nothing here either.
    /// </summary>
    public sealed class DisconnectMenuScreen : LiveScreen<DisconnectMenu>
    {
        private const string Stop = "disconnect-menu";

        /// <summary>The adventure scene's lazy menu, built the first time it opens.</summary>
        private readonly ScreenSource<IOnlineClientMenu> _source =
            LazyMenus.FromScene<IOnlineClientMenu>(LoadedScenes.AdventureScene);

        /// <summary>The battle's own copy: <c>BattleSceneInstaller</c> binds it from a context prefab of
        /// its own, built when the battle menu is injected at scene load, and the battle menu opens it
        /// on a disconnect, a desync or a host migration during a fight.</summary>
        private readonly ScreenSource<OnlineClientMenu> _battleSource =
            ScreenSource<OnlineClientMenu>.FromSubContainer(LoadedScenes.BattleScene);

        // The description has nothing of its own to key on but the menu's settings; a marker kept for
        // the screen's life is its subject.
        private readonly object _descriptionKey = new object();

        protected override object ResolveMenu()
        {
            return (_source.Current as OnlineClientMenu) ?? _battleSource.Current;
        }

        protected override DisconnectMenu Adapt(object menu)
        {
            return new DisconnectMenu((OnlineClientMenu)menu);
        }

        /// <summary>One adapter per opening: the same menu object comes back for every disconnect.</summary>
        protected override bool TracksPresence
        {
            get { return true; }
        }

        protected override bool TracksLanguage
        {
            get { return true; }
        }

        public override string Key
        {
            get { return "disconnect-menu"; }
        }

        /// <summary>Layer 39: over the map, the battlefield, their panels and the chat; under the pause
        /// menu and a dialog (the menu's own questions).</summary>
        public override int Layer
        {
            get { return 39; }
        }

        /// <summary>The menu's drawn title, "Online Client Status".</summary>
        public override string ScreenName
        {
            get
            {
                string title = Live != null ? Live.Title : null;
                return string.IsNullOrWhiteSpace(title) ? null : title;
            }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(Stop);
            DisconnectMenu menu = Live;
            if (!string.IsNullOrWhiteSpace(menu.Description))
            {
                builder.AddItem(new SyntheticNode(
                    ControlId.For(_descriptionKey, "disconnect-menu:description"),
                    GraphNodes.Text(() => menu.Description)));
            }

            IReadOnlyList<DisconnectMenu.Row> rows = menu.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                BuildRow(builder, rows[i]);
            }

            AddButton(builder, menu.QuitButton, "disconnect-menu:quit");
            AddButton(builder, menu.SaveAndQuitButton, "disconnect-menu:save-and-quit");
        }

        /// <summary>A team's row: a line, or a group over the host's Kill and Set as AI where the game
        /// draws them.</summary>
        private static void BuildRow(GraphBuilder builder, DisconnectMenu.Row row)
        {
            DisconnectMenu.Row it = row;
            ControlId id = ControlId.For(row.Entry, "disconnect-menu:player/" + row.TeamId);
            bool kill = MenuButtonAdapterBase.IsButtonDrawn(row.KillButton);
            bool setAi = MenuButtonAdapterBase.IsButtonDrawn(row.SetAiButton);
            NodeVtable vtable = kill || setAi ? GraphNodes.Group(() => it.Name) : GraphNodes.Text(() => it.Name);
            vtable.Announcements.Add(GraphNodes.ValuePart(() => FactionText(it)));
            vtable.Announcements.Add(GraphNodes.ValuePart(() => it.Status));
            vtable.Announcements.Add(GraphNodes.ValuePart(() => TeamText(it)));
            if (!kill && !setAi)
            {
                builder.AddItem(new DrawnNode(id, vtable, row.Entry));
                return;
            }

            builder.BeginGroup(new DrawnNode(id, vtable, row.Entry));
            if (kill)
            {
                AddButton(builder, row.KillButton, "disconnect-menu:kill/" + row.TeamId);
            }

            if (setAi)
            {
                AddButton(builder, row.SetAiButton, "disconnect-menu:set-ai/" + row.TeamId);
            }

            builder.EndGroup();
        }

        /// <summary>The row's banner, "Barya faction", in the game's own faction name.</summary>
        private static string FactionText(DisconnectMenu.Row row)
        {
            string faction = row.Faction;
            return string.IsNullOrWhiteSpace(faction) ? null : ModText.Get(ModStrings.Screens.FactionValue, faction);
        }

        /// <summary>The row's partnership badge, "Team 2", in the words the kingdom's player list uses.</summary>
        private static string TeamText(DisconnectMenu.Row row)
        {
            string number = row.Partnership;
            return string.IsNullOrWhiteSpace(number) ? null : ModText.Get(ModStrings.Screens.TeamValue, number);
        }

        /// <summary>One of the menu's drawn buttons, clicked through the game's own handler.</summary>
        private static void AddButton(GraphBuilder builder, UIButton button, string key)
        {
            if (!MenuButtonAdapterBase.IsButtonDrawn(button))
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => MenuButtonTextUtility.GetDirectButtonText(button),
                () => NativeSelectionUtility.Click(button),
                () => button.Interactable);
            vtable.OnFocusVisual = () => NativeSelectionUtility.Select(button);
            builder.AddItem(new DrawnNode(ControlId.For(button, key), vtable, button));
        }
    }
}
