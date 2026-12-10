using SongsOfConquest.Client.Adventure;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The landing page of a town or settlement a wielder has walked into. Five places to be, in the
    /// order the menu draws them: the tutorial button in the corner, the visiting wielder's portrait
    /// and then their army across the top, the page itself, and the close cross.
    ///
    /// THE PAGE is the drawn left column and then the defence panel on the right: the Draft and
    /// Upgrade buttons with the line the menu always writes under each of them read as their value
    /// (and, on Upgrade, the count the menu stamps on it while something can be upgraded); the
    /// defending wielder's band under the header the game draws over it; and the settlement's own
    /// troops, its garrison and its ballistae.
    ///
    /// THE TWO ARMIES ARE ONE CARRY: the visiting wielder's rows and the settlement's rows are the
    /// same troop rows (<c>ui/TroopHudRows.cs</c>), so Space picks a troop out of one and Enter drops
    /// it in the other through the game's own drag, which decides what a drop means - the split popup
    /// onto an empty slot, a swap onto a different troop. Right from a row of the visiting wielder's
    /// army crosses to the settlement's, Left comes back, each to the row the cursor last had there,
    /// and the captions over the two armies say which side is which. The wielder stored here keeps its
    /// own band and is reached by Tab, as it always was. The two Move all buttons under the
    /// settlement's rows are the game's own mass moves; the game gives both the same tooltip ("Move as
    /// many as possible"), so the mod names them by the direction they move in and leaves the tooltip
    /// in the buffer.
    ///
    /// THE GARRISON AND THE BALLISTAE are read-only lines, not slots to be worked: the game wires no
    /// gesture at all to those entries.
    ///
    /// Escape is the game's (<c>ConsumesBack</c> false): the menu IS an
    /// <c>AdventureMenuBackground</c> with <c>_canClose</c> true, and <c>AnimateEntry</c> registers
    /// <c>UI.ExitMenu</c> on its own close outside any gamepad branch (measured 2026-09-07 in the
    /// decompiled source). The navigator claims the key only while something is being carried.
    ///
    /// The menu writes no title over the page other than the building's name and, on a banner over
    /// the wielder's portrait, whatever the place is called, so the screen is named after both.
    /// </summary>
    public sealed class SettlementScreen : LiveScreen<TownInteractionMenuAdapter>
    {
        private const string TutorialStop = "settlement-tutorial";
        private const string WielderStop = "settlement-wielder";
        private const string WielderArmyStop = "settlement-wielder-army";
        private const string StoredWielderStop = "settlement-stored-wielder";
        private const string StoredWielderKey = "settlement/stored";
        private const string PageStop = "settlement-page";
        private const string CloseStop = "settlement-close";
        private const string KeyPrefix = "settlement";
        private const string WielderKey = "settlement:wielder";
        private const string SettlementArmyKey = "settlement:army";
        private const string TroopCardsKey = "settlement:troop-cards";

        /// <summary>The one settlement window the adventure scene holds for the whole game.</summary>
        private readonly ScreenSource<TownInteractionMenu> _source =
            LazyMenus.FromScene<TownInteractionMenu>(LoadedScenes.AdventureScene);

        protected override object ResolveMenu()
        {
            return _source.Current;
        }

        protected override TownInteractionMenuAdapter Adapt(object menu)
        {
            return new TownInteractionMenuAdapter((TownInteractionMenu)menu);
        }

        /// <summary>One adapter per town and per language (adapter-lifetime-plan.md, Phase 3).
        /// Presence is NOT tracked: the landing page this adapter reads goes away under every troop
        /// sub-page (the game deactivates its container), and a sub-page covering the town is not a
        /// new subject. The town is the subject token instead, which is also what tells two towns
        /// apart; the adapter keeps nothing about one opening of a town.</summary>
        protected override bool TracksLanguage
        {
            get { return true; }
        }

        /// <summary>The town the one settlement menu is showing.</summary>
        protected override object SubjectToken(object menu)
        {
            return TownInteractionMenuAdapter.EntityOf((TownInteractionMenu)menu);
        }

        public override string Key
        {
            get { return "settlement"; }
        }

        /// <summary>Layer 20: the settlement landing page, under its own sub-pages.</summary>
        public override int Layer
        {
            get { return 20; }
        }

        /// <summary>The building the menu names at the top, and the name this particular place has
        /// where it has one of its own.</summary>
        public override string ScreenName
        {
            get { return PlaceName; }
        }

        /// <summary>What this place is called - the page's own name, and what the settlement's army is
        /// named after.</summary>
        private string PlaceName
        {
            get
            {
                if (Live == null)
                {
                    return null;
                }

                string building = Live.Title;
                string custom = Live.IsCustomNameVisible ? Live.CustomName : null;
                return TroopHudRows.NameWithPlace(building, custom);
            }
        }

        /// <summary>A sub-page covers the settlement rather than closing it, and the cursor comes back
        /// to the control that opened it - but only then. Read from the game at the pop, which is the
        /// same tick the landing page went away: the two places that deactivate it
        /// (<c>TownInteractionMenu.HandlePurchaseClicked</c>, <c>HandleUpgradeClicked</c>) show the
        /// sub-page in the same call, so the menu still standing with one of its own pages drawn is
        /// what tells a cover apart from a close. The menu closing takes the cursor with it, so the
        /// next town starts at the top rather than on the slot the last one was left on.</summary>
        public override bool KeepStateOnPop
        {
            get { return Live != null && (Live.IsDraftPresent() || Live.IsUpgradePresent()); }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            BuildTutorial(builder);
            BuildVisitingWielder(builder);
            BuildStoredWielder(builder);

            builder.BeginStop(PageStop);
            // A region with no caption: each card's header is its button's own name, and without a
            // region the region keys are not claimed here and cannot land here from the bands below.
            builder.SetRegion(TroopCardsKey);
            BuildDraft(builder);
            BuildUpgrade(builder);
            builder.SetRegion(null);
            SettlementNodes.WielderBand(builder, KeyPrefix, Live.DefendingWielder);
            BuildSettlementTroops(builder);
            SettlementNodes.SlotBands(
                builder,
                KeyPrefix,
                Live.TroopsPanel,
                Live.GetGarrisonSlots(),
                Live.GetBallistaSlots());

            builder.BeginStop(CloseStop);
            BuildClose(builder);

            // Left and Right between the visiting wielder's army and the settlement's own.
            TroopHudRows.ConnectArmies(
                builder,
                Navigator,
                VisitingTroops,
                WielderKey,
                SettlementTroops,
                SettlementArmyKey);
        }

        /// <summary>The wielder who walked in: their portrait, and then their army as a stop of its
        /// own, because the settlement's rows are the other half of a troop exchange and the two are
        /// one Left or Right apart.</summary>
        private void BuildVisitingWielder(GraphBuilder builder)
        {
            WielderInteract wielder = Live.Wielder;
            if (wielder == null || !wielder.IsPresent)
            {
                return;
            }

            TroopHudRows.PortraitStop(builder, WielderStop, WielderKey, wielder);
            TroopHudRows.ArmyStop(
                builder,
                WielderArmyStop,
                WielderKey,
                wielder.Troops,
                TroopHudRows.ArmySide(ModStrings.Screens.ArmyLeft, wielder.WielderName));
        }

        /// <summary>The game's Ctrl+digit quick splits, on whichever army's rows the cursor is on.
        /// </summary>
        public override bool ClaimsAction(string actionKey)
        {
            return TroopHudRows.ClaimsAction(actionKey, Navigator, VisitingTroops, WielderKey)
                || TroopHudRows.ClaimsAction(actionKey, Navigator, StoredWielderTroops, StoredWielderKey)
                || TroopHudRows.ClaimsAction(actionKey, Navigator, SettlementTroops, SettlementArmyKey);
        }

        public override bool OnAction(string actionKey)
        {
            return TroopHudRows.OnAction(actionKey, Navigator, VisitingTroops, WielderKey)
                || TroopHudRows.OnAction(actionKey, Navigator, StoredWielderTroops, StoredWielderKey)
                || TroopHudRows.OnAction(actionKey, Navigator, SettlementTroops, SettlementArmyKey);
        }

        private TroopHudAdapter VisitingTroops
        {
            get
            {
                WielderInteract wielder = Live == null ? null : Live.Wielder;
                return wielder == null ? null : wielder.Troops;
            }
        }

        private TroopHudAdapter SettlementTroops
        {
            get { return Live == null ? null : Live.SettlementTroops; }
        }

        // ---- the wielder stored here ----

        /// <summary>The wielder stored in the settlement, when one is: the panel draws their portrait
        /// and their army, and the game's drag reaches that army, so it is a Wielder stop of its own
        /// as it is on the defence menu.</summary>
        private void BuildStoredWielder(GraphBuilder builder)
        {
            DefencePanelWielderAdapter panel = Live.DefendingWielder;
            if (panel == null || !panel.IsStoredWielderVisible)
            {
                return;
            }

            TroopHudRows.WielderStop(
                builder,
                StoredWielderStop,
                StoredWielderKey,
                panel.Portrait,
                () => panel.StoredWielderName,
                panel.PortraitTooltip,
                panel.FocusPortrait,
                panel.Troops);
        }

        private TroopHudAdapter StoredWielderTroops
        {
            get
            {
                DefencePanelWielderAdapter panel = Live == null ? null : Live.DefendingWielder;
                return panel == null || !panel.IsStoredWielderVisible ? null : panel.Troops;
            }
        }

        // ---- the tutorial ----

        /// <summary>The button the game draws in the corner until the player has seen the town
        /// tutorial, and never again.</summary>
        private void BuildTutorial(GraphBuilder builder)
        {
            if (!Live.IsTutorialButtonVisible())
            {
                return;
            }

            builder.BeginStop(TutorialStop);
            SettlementNodes.Button(
                builder,
                Live.TutorialButton,
                "settlement:tutorial",
                () => Live.GetTutorialButtonLabel(),
                () => Live.ActivateTutorial(),
                null,
                null,
                null);
        }

        // ---- the two ways to get troops ----

        /// <summary>The Draft button, with the line the menu always writes under it as its value: what
        /// drafting here would do, or the game's own reason there is nothing to draft.</summary>
        private void BuildDraft(GraphBuilder builder)
        {
            Component button = Live.DraftButton;
            if (button == null)
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => Live.DraftLabel,
                () => Live.ActivateDraft(),
                Live.IsDraftEnabled,
                Live.DraftTooltip);
            vtable.Announcements.Add(GraphNodes.ValuePart(() => Live.DraftDescription));
            vtable.OnFocusVisual = () => Live.FocusDraft();
            builder.AddItem(new DrawnNode(ControlId.For(button, "settlement:draft"), vtable, button));
        }

        /// <summary>The Upgrade button, with its own line and the count the menu stamps on it while
        /// something can be upgraded. The game turns the button off when nothing can be.</summary>
        private void BuildUpgrade(GraphBuilder builder)
        {
            Component button = Live.UpgradeButton;
            if (button == null)
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => Live.UpgradeLabel,
                () => Live.ActivateUpgrade(),
                Live.IsUpgradeEnabled,
                Live.UpgradeTooltip);
            vtable.Announcements.Add(GraphNodes.ValuePart(() => Live.UpgradeDescription));
            vtable.Announcements.Add(GraphNodes.ValuePart(() => Live.UpgradesAvailableNumber));
            vtable.OnFocusVisual = () => Live.FocusUpgrade();
            builder.AddItem(new DrawnNode(ControlId.For(button, "settlement:upgrade"), vtable, button));
        }

        // ---- the settlement's own army ----

        /// <summary>The troops left behind in the settlement, and the two buttons that move a whole
        /// army in or out of it. The rows only where the menu draws them (a settlement without troop
        /// storage has none), named by the header the game writes over them; the two buttons whenever
        /// the game draws them, which it decides on its own. The same shape as the defence menu.</summary>
        private void BuildSettlementTroops(GraphBuilder builder)
        {
            bool rowsDrawn = Live.IsSettlementTroopsVisible();
            string caption = rowsDrawn
                ? ModText.Get(ModStrings.Screens.SettlementArmyRight, PlaceName)
                : null;
            bool named = !string.IsNullOrWhiteSpace(caption);
            if (named)
            {
                builder.PushContext(caption);
                builder.SetRegion(SettlementArmyKey);
            }

            if (rowsDrawn)
            {
                TroopHudRows.Rows(builder, SettlementTroops, TroopHudRows.RowPrefix(SettlementArmyKey));
            }

            SettlementNodes.Button(
                builder,
                Live.MoveToDefenceButton,
                "settlement:move-to-defence",
                () => ModText.Get(ModStrings.Screens.MoveAllToDefence),
                () => Live.ActivateMoveToDefence(),
                Live.IsMoveToDefenceEnabled,
                Live.MoveToDefenceTooltip,
                Live.FocusMoveToDefence);
            SettlementNodes.Button(
                builder,
                Live.MoveToWielderButton,
                "settlement:move-to-wielder",
                () => ModText.Get(ModStrings.Screens.MoveAllToWielder),
                () => Live.ActivateMoveToWielder(),
                Live.IsMoveToWielderEnabled,
                Live.MoveToWielderTooltip,
                Live.FocusMoveToWielder);

            if (named)
            {
                builder.PopContext();
            }

            builder.SetRegion(null);
        }

        // ---- the close cross ----

        /// <summary>The cross on the wielder band, which is the one the menu itself listens to
        /// (<c>WielderInteractHeader.OnCloseButtonClicked</c>).</summary>
        private void BuildClose(GraphBuilder builder)
        {
            WielderInteract wielder = Live.Wielder;
            GraphNodes.DrawnClose(
                builder,
                "settlement:close",
                wielder == null ? null : wielder.CloseButton,
                () => wielder.IsCloseVisible,
                () => wielder.ActivateClose());
        }
    }
}
