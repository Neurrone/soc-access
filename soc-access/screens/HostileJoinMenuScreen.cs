using System;
using System.Collections.Generic;
using SongsOfConquest.Client.Adventure;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The offer a hostile army makes when a wielder walks into it. TWO SHAPES over the same window,
    /// keyed on the game's own stage, both of them three places to be and both named by the title the
    /// menu draws. There is no close cross anywhere on this menu.
    ///
    /// THE WIELDER'S BAND IS TWO STOPS in both shapes - the portrait, and then their army - because
    /// the army being offered is the other half of a troop exchange: Right from a row of the wielder's
    /// army crosses to the offered rows, Left comes back, each to the row the cursor last had there.
    ///
    /// THE CHOICE STAGE is the attacking wielder's band and then the offer: what the menu says about
    /// it, the army being offered as troop rows, and the two answers. The offered rows read exactly as
    /// any army's rows do and say "unavailable" as well, because the game draws its lock over them
    /// until the offer is taken; nothing may be carried out of them while it does.
    ///
    /// THE JOIN STAGE is the same band, now a set of drop targets, and then the troops to be moved:
    /// what the menu says about moving them, the offered rows as carry sources, the Move all button,
    /// and Done - which the game itself rewrites from Discard to Close as the last troop leaves, so
    /// the label is watched under a cursor waiting on it.
    ///
    /// Escape is the game's (<c>ConsumesBack</c> false): <c>HostileJoinMenu.ReregisterInput</c>
    /// registers <c>UI.ExitMenu</c> in BOTH stages outside its gamepad branch - No in the choice
    /// stage, Done in the join stage (measured 2026-09-07 in the decompiled source). The navigator
    /// claims the key only while something is being carried.
    ///
    /// A STAGE CHANGE SWAPS THE WHOLE PAGE, so the cursor is given up and seated afresh rather than
    /// recovered onto whatever survived.
    /// </summary>
    public sealed class HostileJoinMenuScreen : LiveScreen<HostileJoinMenuAdapter>
    {
        private const string WielderStop = "hostile-join-wielder";
        private const string WielderArmyStop = "hostile-join-wielder-army";
        private const string OfferStop = "hostile-join-offer";
        private const string JoinStop = "hostile-join-joining";
        private const string WielderKey = "hostile-join:wielder";
        private const string JoiningKey = "hostile-join:joining";

        // A subject of its own per synthesized node, kept across rebuilds so the reconciler seats the
        // cursor on the same one: the menu's two bodies of text are not drawn as controls.
        private readonly object _offerTextMarker = new object();
        private readonly object _joinTextMarker = new object();

        /// <summary>The one hostile join window the adventure scene holds for the whole game.</summary>
        private readonly ScreenSource<IHostileJoinMenu> _source =
            LazyMenus.FromScene<IHostileJoinMenu>(LoadedScenes.AdventureScene);

        /// <summary>The player's own things: a hand-over is a new subject (LiveScreen.TracksPlayer).</summary>
        protected override bool TracksPlayer
        {
            get { return true; }
        }

        protected override object ResolveMenu()
        {
            return _source.Current;
        }

        protected override HostileJoinMenuAdapter Adapt(object menu)
        {
            return new HostileJoinMenuAdapter((HostileJoinMenu)menu);
        }

        /// <summary>One adapter per encounter and per language (adapter-lifetime-plan.md, Phase 3).
        /// Presence is enough to tell two encounters apart: <c>ShowMenu</c> puts the one menu back up
        /// only for a new encounter, which the player starts from the map after the window of the
        /// last one has gone down, so no subject token is needed.</summary>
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
            get { return "hostile-join"; }
        }

        /// <summary>Layer 30: a story follow-up over the map.</summary>
        public override int Layer
        {
            get { return 30; }
        }

        /// <summary>The title the menu draws, which it writes once and keeps through both stages.
        /// </summary>
        public override string ScreenName
        {
            get
            {
                return Live == null
                    ? null
                    : TroopHudRows.NameWithPlace(Live.Title, Live.Wielder);
            }
        }

        /// <summary>The offer, not the band: the band is who is asking, and the offer is the business.
        /// </summary>
        public override object InitialFocusStop
        {
            get { return Live != null && Live.Stage == HostileJoinMenuStage.Join ? JoinStop : OfferStop; }
        }

        /// <summary>The stage is read off the game every frame rather than waited for: the menu swaps
        /// one whole page for the other in place, and the cursor is given up when it does. The graph
        /// is declared afresh on every operation, so there is nothing else to do. The stage last seen
        /// lives on the adapter, which the slot builds afresh for every encounter.</summary>
        public override void OnUpdate()
        {
            base.OnUpdate();

            if (Live == null || !Live.TakeStageChange())
            {
                return;
            }

            GraphNavigator navigator = Navigator;
            if (navigator != null && ReferenceEquals(navigator.Screen, this))
            {
                navigator.Blur();
            }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            BuildWielder(builder);

            if (Live.Stage == HostileJoinMenuStage.Join)
            {
                builder.BeginStop(JoinStop);
                BuildBody(builder, _joinTextMarker, "hostile-join:join-text", Live.JoinText);
                BuildJoiningTroops(builder, null);
                BuildMassMove(builder);
                BuildDone(builder);
                ConnectArmies(builder);
                return;
            }

            builder.BeginStop(OfferStop);
            BuildBody(builder, _offerTextMarker, "hostile-join:offer-text", Live.OfferText);
            BuildJoiningTroops(builder, () => !Live.IsOfferLocked);
            BuildReject(builder);
            BuildAccept(builder);
            ConnectArmies(builder);
        }

        /// <summary>The wielder who was offered the deal: their portrait, and then their army as a stop
        /// of its own, because the offered army is the other half of a troop exchange and the two are
        /// one Left or Right apart.</summary>
        private void BuildWielder(GraphBuilder builder)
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

        /// <summary>Left and Right between the wielder's army and the army offering to join.</summary>
        private void ConnectArmies(GraphBuilder builder)
        {
            TroopHudRows.ConnectArmies(builder, Navigator, WielderTroops, WielderKey, JoiningTroops, JoiningKey);
        }

        /// <summary>The game's Ctrl+digit quick splits, on whichever band's rows the cursor is on.
        /// </summary>
        public override bool ClaimsAction(string actionKey)
        {
            return TroopHudRows.ClaimsAction(actionKey, Navigator, WielderTroops, WielderKey)
                || TroopHudRows.ClaimsAction(actionKey, Navigator, JoiningTroops, JoiningKey);
        }

        public override bool OnAction(string actionKey)
        {
            return TroopHudRows.OnAction(actionKey, Navigator, WielderTroops, WielderKey)
                || TroopHudRows.OnAction(actionKey, Navigator, JoiningTroops, JoiningKey);
        }

        private TroopHudAdapter WielderTroops
        {
            get
            {
                WielderInteract wielder = Live == null ? null : Live.Wielder;
                return wielder == null ? null : wielder.Troops;
            }
        }

        private TroopHudAdapter JoiningTroops
        {
            get { return Live == null ? null : Live.JoiningTroops; }
        }

        /// <summary>What the menu says about the offer or about moving the troops, as one node of its
        /// paragraphs.</summary>
        private void BuildBody(GraphBuilder builder, object marker, string key, string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return;
            }

            // Broken into paragraphs ONCE: the node counts them at build and would break the same
            // string again on every readout.
            IList<string> lines = SpokenLines.Of(new[] { body });
            builder.AddItem(new SyntheticNode(
                ControlId.For(marker, key),
                GraphNodes.Paragraphs(() => lines)));
        }

        /// <summary>The army being offered, named as the right-hand half of the exchange.</summary>
        private void BuildJoiningTroops(GraphBuilder builder, Func<bool> available)
        {
            TroopHudRows.Army(
                builder,
                JoiningTroops,
                JoiningKey,
                ModText.Get(ModStrings.Screens.JoiningArmyRight),
                available);
        }

        // ---- the choice stage's two answers ----

        private void BuildReject(GraphBuilder builder)
        {
            Component button = Live.RejectButton;
            if (button == null)
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => Live.RejectText,
                () => Live.ActivateReject(),
                Live.IsRejectEnabled);
            vtable.OnFocusVisual = () => Live.FocusReject();
            builder.AddItem(new DrawnNode(ControlId.For(button, "hostile-join:reject"), vtable, button));
        }

        /// <summary>The answer that takes the offer, with the price the game draws on it as its value.
        /// The game turns it off when the local team cannot afford that price, and says nothing else
        /// about why, so neither does the mod.</summary>
        private void BuildAccept(GraphBuilder builder)
        {
            Component button = Live.AcceptButton;
            if (button == null)
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => Live.AcceptText,
                () => Live.ActivateAccept(),
                Live.IsAcceptEnabled);
            vtable.Announcements.Add(GraphNodes.ValuePart(AcceptPrice));
            vtable.OnFocusVisual = () => Live.FocusAccept();
            builder.AddItem(new DrawnNode(ControlId.For(button, "hostile-join:accept"), vtable, button));
        }

        private string AcceptPrice()
        {
            string amount = Live.AcceptGoldAmount;
            return string.IsNullOrWhiteSpace(amount)
                ? string.Empty
                : ModText.Get(ModStrings.Common.ResourceAmount, amount, Live.GoldName);
        }

        // ---- the join stage's two buttons ----

        private void BuildMassMove(GraphBuilder builder)
        {
            Component button = Live.MassMoveButton;
            if (button == null)
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => Live.MassMoveText,
                () => Live.ActivateMassMove(),
                Live.IsMassMoveEnabled);
            vtable.OnFocusVisual = () => Live.FocusMassMove();
            builder.AddItem(new DrawnNode(ControlId.For(button, "hostile-join:mass-move"), vtable, button));
        }

        /// <summary>The way out. The game rewrites it from Discard to Close as the last troop leaves,
        /// so its label is watched under a cursor waiting on it.</summary>
        private void BuildDone(GraphBuilder builder)
        {
            Component button = Live.DoneButton;
            if (button == null)
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => Live.DoneText,
                () => Live.ActivateDone(),
                Live.IsDoneEnabled);
            vtable.Announcements[0].Live = true;
            vtable.OnFocusVisual = () => Live.FocusDone();
            builder.AddItem(new DrawnNode(ControlId.For(button, "hostile-join:done"), vtable, button));
        }

    }
}
