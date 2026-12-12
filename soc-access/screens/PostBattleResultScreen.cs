using System;
using System.Collections.Generic;
using SongsOfConquest.Client.Menu;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The page a battle ends on, made navigable as a graph. Four places to be, in the order the menu
    /// draws them: the attacker's side, the defender's side, the loot, and the two buttons.
    ///
    /// Measured 2026-09-07 (<c>PostBattleMenu</c>, opened by <c>AdventureBattleMenu</c>): the
    /// attacker's name and portrait top LEFT (the name at x 325 beside the portrait button, with the
    /// level and essence figures), the defender's name top RIGHT (x 681), the outcome header
    /// ("Defeat!") centred between them, and a "Troops Lost" column under each name - the attacker's
    /// on the left, the defender's on the right. The XP gained ("+310") is drawn under the name of
    /// whichever side is the local team (<c>_XPGainContainer</c> is moved to the attacker's or the
    /// defender's position in <c>AnimateResults</c>), which is why it is declared inside that side
    /// rather than as a page of its own. The buttons sit at the bottom, "Manual Battle" (x 483) LEFT
    /// of "Accept" (x 660), and are declared in the order of their drawn left edges, measured every
    /// build.
    ///
    /// THE OUTCOME HEADER IS THE SCREEN'S NAME, so arrival says "Defeat!" once and then goes on to
    /// read the attacker's commander, which is where focus starts: the page is read top-left first,
    /// and the header has already been said.
    ///
    /// The commander is a LINE rather than a control - the portrait's click opens nothing from here -
    /// carrying the portrait's own native tooltip, which is where the commander's stats and skills
    /// are read from. Each troop lost is a line too, named "N X lost" out of the amount the entry
    /// draws and the troop's name, with the entry's tooltip behind it; a side that lost nothing says
    /// "None", as it did before. The loot band is skipped entirely when the battle dropped none.
    ///
    /// The redo button COUNTS DOWN while turn timers are on (<c>InitiateDelayedFinalize</c> rewrites
    /// its text once a second, "Manual Battle (9)", and turns it non-interactable at zero), so its
    /// label is watched live and the count reads under the cursor.
    ///
    /// ESCAPE IS THE GAME'S AND IT CONFIRMS (<c>ConsumesBack</c> false): <c>PostBattleMenu.Show</c>
    /// registers <c>UI.ExitMenu</c> on <c>HandleConfirmClicked</c>, so the key accepts the result
    /// rather than dismissing the page.
    /// </summary>
    public sealed class PostBattleResultScreen : LiveScreen<PostBattleResultAdapter>
    {
        private const string AttackerStop = "post-battle-attacker";
        private const string DefenderStop = "post-battle-defender";
        private const string LootStop = "post-battle-loot";
        private const string ButtonsStop = "post-battle-buttons";

        // The battle menu the adventure scene binds, and the post-battle page it holds in its
        // settings: the page is a child of one menu that lives for the whole game, so it is read
        // through its owner rather than looked for (AGENTS.md, "Screen Resolution").
        private readonly ScreenSource<IAdventureBattleMenu> _battleMenu =
            LazyMenus.FromScene<IAdventureBattleMenu>(LoadedScenes.AdventureScene);

        private readonly ScreenSource<PostBattleMenu> _source;

        public PostBattleResultScreen()
        {
            _source = ScreenSource<PostBattleMenu>.FromOwner(
                _battleMenu,
                battleMenu => PostBattleResultAdapter.GetPostBattleMenu((AdventureBattleMenu)battleMenu));
        }

        protected override object ResolveMenu()
        {
            return _source.Current;
        }

        protected override PostBattleResultAdapter Adapt(object menu)
        {
            return new PostBattleResultAdapter((AdventureBattleMenu)_battleMenu.Current, (PostBattleMenu)menu);
        }

        /// <summary>One adapter per opening and per language: the adventure scene holds one result
        /// page for every battle it fights, and the troop and loot names are read in the game's
        /// language (adapter-lifetime-plan.md, Phase 3).</summary>
        protected override bool TracksPresence
        {
            get { return true; }
        }

        protected override bool TracksLanguage
        {
            get { return true; }
        }

        /// <summary>The battle the page is showing, which <c>PostBattleMenu.Show</c> assigns afresh for
        /// every battle; the pooled loot entries and the equal counts two battles can present make
        /// it the only thing that tells two results apart.</summary>
        protected override object SubjectToken(object menu)
        {
            return PostBattleResultAdapter.ResultOf((PostBattleMenu)menu);
        }

        public override string Key
        {
            get { return "post-battle-result"; }
        }

        /// <summary>Layer 28: the battle result, over what raised the battle.</summary>
        public override int Layer
        {
            get { return 28; }
        }

        /// <summary>The outcome the menu draws ("Defeat!"), which is the one thing that names this
        /// page.</summary>
        public override string ScreenName
        {
            get
            {
                string header = Live != null ? Live.HeaderText : null;
                return string.IsNullOrWhiteSpace(header) ? null : header;
            }
        }

        /// <summary>The page is pushed before the game has written its outcome header, which arrives
        /// with the result animation: the name is compared against what was actually said, so the
        /// title is announced the frame the menu draws it and no hook has to say it has.</summary>
        public override void OnUpdate()
        {
            base.OnUpdate();
            SayNameIfChanged();
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            // Each side's stop is NAMED, "Attacker" and "Defender" (owner ruling 2026-09-07): the
            // game draws no such caption, so the words are the mod's, said once on entering the stop.
            builder.BeginStop(AttackerStop);
            builder.PushContext(ModText.Get(ModStrings.Screens.Attacker));
            ControlId start = BuildSide(builder, attacker: true);
            builder.PopContext();

            builder.BeginStop(DefenderStop);
            builder.PushContext(ModText.Get(ModStrings.Screens.Defender));
            BuildSide(builder, attacker: false);
            builder.PopContext();

            builder.BeginStop(LootStop);
            BuildLoot(builder);

            builder.BeginStop(ButtonsStop);
            BuildButtons(builder);

            if (start != null)
            {
                // Top left, where the page is read from.
                builder.SetStart(start);
            }
        }

        // ---- one side of the page ----

        /// <summary>One side's column, in drawn order: the commander, the XP where it belongs to this
        /// side, the troops lost under it, and the eternal troops the battle returned. Answers the
        /// commander's node, which is where the page starts.</summary>
        private ControlId BuildSide(GraphBuilder builder, bool attacker)
        {
            string key = attacker ? "attacker" : "defender";
            ControlId commander = BuildCommander(builder, attacker);

            if (Live.XpBelongsToAttacker == attacker && Live.XpVisible)
            {
                AddLine(builder, key + "-xp", () => Live.XpText);
            }

            // The troops lost, under the caption the game draws over the column, as a region: its
            // name is said once on entering it, and each stack reads as the count and the name the
            // entry draws, with no suffix (owner ruling 2026-09-07).
            builder.PushContext(attacker ? Live.AttackerTroopsCaption : Live.DefenderTroopsCaption);
            builder.SetRegion("post-battle:" + key + "-troops");
            BuildEntries(
                builder,
                key + "-troop",
                attacker ? Live.AttackerTroopsLost : Live.DefenderTroopsLost,
                addNoneWhenEmpty: true);
            builder.SetRegion(null);
            builder.PopContext();

            bool returned = attacker ? Live.AttackerReturnedTroopsVisible : Live.DefenderReturnedTroopsVisible;
            if (returned)
            {
                AddLine(
                    builder,
                    key + "-returned",
                    () => attacker ? Live.AttackerReturnedTroopsText : Live.DefenderReturnedTroopsText);
            }

            return commander;
        }

        /// <summary>The commander's name, as the portrait the game draws it beside: a line carrying
        /// the portrait's native tooltip, which is where its stats, skills and status are read. Where
        /// the portrait cannot be resolved the name is still said, off the menu's own label.</summary>
        private ControlId BuildCommander(GraphBuilder builder, bool attacker)
        {
            CommanderHudPortraitAdapter portrait = attacker ? Live.AttackerCommanderPortrait : Live.DefenderCommanderPortrait;
            string key = attacker ? "attacker-commander" : "defender-commander";
            Func<string> drawnName = () => portrait != null
                ? portrait.Name
                : (attacker ? Live.AttackerCommanderText : Live.DefenderCommanderText);
            // Between two hot-seat players the header is the outcome of the map's player in
            // control only, so each commander carries its own side's outcome as the game words it.
            Func<string> name = () =>
            {
                string outcome = Live.BothSidesLocalHumans ? Live.OutcomeText(attacker) : null;
                return string.IsNullOrWhiteSpace(outcome)
                    ? drawnName()
                    : ModText.Get(ModStrings.Screens.CommanderOutcome, drawnName(), outcome);
            };
            Tooltip tooltip = portrait != null
                ? Portrait.BuildNativeTooltip(() => portrait.TooltipTarget, portrait.Localization, portrait.RefreshTooltip)
                : null;
            NodeVtable vtable = GraphNodes.Text(name, null, tooltip);

            Component target = portrait != null ? portrait.TooltipTarget : null;
            if (target == null)
            {
                ControlId synthetic = ControlId.For(Marker(key), "post-battle:" + key);
                builder.AddItem(new SyntheticNode(synthetic, vtable));
                return synthetic;
            }

            // The mouse resting on the portrait is what makes the game draw its tooltip, and the
            // portrait refreshes its own contents on the way.
            vtable.OnFocusVisual = portrait.Focus;
            ControlId id = ControlId.For(target, "post-battle:" + key);
            builder.AddItem(new DrawnNode(id, vtable, target));
            return id;
        }

        // ---- the troops lost and the loot ----

        /// <summary>The loot band, named by the caption the game draws over it ("Battle Loot"): the
        /// artifacts and resources the winner picks up, which are the only equipment this page draws.
        /// </summary>
        private void BuildLoot(GraphBuilder builder)
        {
            builder.PushContext(GameText.Get("Adventure/AdventurePostBattleMenu/BattleLoot", null));
            BuildEntries(builder, "loot", Live.Loot, addNoneWhenEmpty: false);
            builder.PopContext();
        }

        /// <summary>A band of read-only lines, one per entry the menu is drawing, each carrying the
        /// entry's own tooltip. A band the menu drew nothing in says "None" where the page always
        /// draws the band (the troops-lost columns) and is skipped where it does not (the loot).
        /// </summary>
        private void BuildEntries(
            GraphBuilder builder,
            string key,
            IReadOnlyList<PostBattleResultAdapter.ResultEntry> entries,
            bool addNoneWhenEmpty)
        {
            int declared = 0;
            for (int i = 0; entries != null && i < entries.Count; i++)
            {
                PostBattleResultAdapter.ResultEntry entry = entries[i];
                if (entry == null || !entry.IsVisible)
                {
                    continue;
                }

                string label = EntryLabel(entry);
                if (string.IsNullOrWhiteSpace(label))
                {
                    continue;
                }

                NodeVtable vtable = GraphNodes.Text(() => label, null, entry.Tooltip);
                Component subject = entry.Subject;
                if (subject != null)
                {
                    // The structural key carries the index: a ControlId is equal on its structural
                    // key alone, so two entries under one key would be one duplicate id.
                    builder.AddItem(new DrawnNode(
                        ControlId.For(subject, "post-battle:" + key + "/" + i),
                        vtable,
                        subject));
                }
                else
                {
                    builder.AddItem(new SyntheticNode(
                        ControlId.Structural("post-battle:" + key + "/" + i),
                        vtable));
                }

                declared++;
            }

            if (declared == 0 && addNoneWhenEmpty)
            {
                AddLine(builder, key + "-none", () => ModText.Get(ModStrings.Screens.None));
            }
        }

        /// <summary>What a line says: a lost troop is the amount the entry drew and the troop's name,
        /// under the "Troops Lost" region that says the loss; anything else is the name alone.</summary>
        private static string EntryLabel(PostBattleResultAdapter.ResultEntry entry)
        {
            if (!entry.IsLostTroop)
            {
                return entry.Name;
            }

            string label;
            if (string.IsNullOrWhiteSpace(entry.Amount))
            {
                label = entry.Name;
            }
            else if (string.IsNullOrWhiteSpace(entry.Name))
            {
                label = entry.Amount;
            }
            else
            {
                label = ModText.Get(ModStrings.Common.ResourceAmount, entry.Amount, entry.Name);
            }

            return string.IsNullOrWhiteSpace(label) ? string.Empty : label;
        }

        // ---- the buttons ----

        /// <summary>The two buttons in the order their left edges are drawn in, measured every build:
        /// Manual Battle then Accept.</summary>
        private void BuildButtons(GraphBuilder builder)
        {
            List<KeyValuePair<float, NodeDeclaration>> drawn = new List<KeyValuePair<float, NodeDeclaration>>(2);
            Component accept = Live.IsAcceptButtonVisible() ? Live.AcceptButton : null;
            if (accept != null)
            {
                drawn.Add(new KeyValuePair<float, NodeDeclaration>(DrawnOrder.LeftOf(accept), AcceptNode(accept)));
            }

            Component redo = Live.IsRedoManualBattleButtonVisible() ? Live.RedoManualBattleButton : null;
            if (redo != null)
            {
                drawn.Add(new KeyValuePair<float, NodeDeclaration>(DrawnOrder.LeftOf(redo), RedoNode(redo)));
            }

            DrawnOrder.SortByKey(drawn);

            for (int i = 0; i < drawn.Count; i++)
            {
                builder.AddItem(drawn[i].Value);
            }
        }

        private NodeDeclaration AcceptNode(Component button)
        {
            NodeVtable vtable = GraphNodes.Button(
                () => Live.AcceptButtonLabel,
                () => Live.Accept(),
                Live.IsAcceptButtonEnabled,
                Live.AcceptButtonTooltip);
            vtable.OnFocusVisual = () => NativeSelectionUtility.Select(button);
            return new DrawnNode(ControlId.For(button, "post-battle:accept"), vtable, button);
        }

        private NodeDeclaration RedoNode(Component button)
        {
            NodeVtable vtable = GraphNodes.Button(
                () => Live.RedoManualBattleButtonLabel,
                () => Live.RedoManualBattle(),
                Live.IsRedoManualBattleButtonEnabled,
                Live.RedoManualBattleButtonTooltip);
            // The game rewrites this button's text once a second while the turn timer runs it down, so
            // the count is read under the cursor rather than only on arrival.
            vtable.Announcements[0] = new NodeAnnouncement(
                () => Live.RedoManualBattleButtonLabel,
                live: true,
                kind: AnnouncementKinds.Label);
            vtable.OnFocusVisual = () => NativeSelectionUtility.Select(button);
            return new DrawnNode(ControlId.For(button, "post-battle:redo"), vtable, button);
        }

        // ---- the lines the menu gives nothing to key on ----

        private void AddLine(GraphBuilder builder, string key, Func<string> text)
        {
            GraphNodes.TextLine(builder, Marker(key), "post-battle:" + key, text);
        }
    }
}
