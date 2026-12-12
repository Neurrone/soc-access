using System.Collections.Generic;
using SongsOfConquest.Client.Adventure;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The popup that trades resources with an ally, made navigable as a graph. Three places to be, in
    /// the order the popup draws them: what you can send, what you can ask for, and the close.
    ///
    /// Measured 2026-09-07: the send header over a row of six buttons, one per resource, with the fixed
    /// amount one press moves DRAWN on the button (500 gold, 1 of everything else - the game reads them
    /// out of its config in <c>SendResourcePopup.GetRequestAmount</c>, so nothing here is adjustable);
    /// then - against an AI ally only - the request header over the same six; and a close cross at the
    /// top right, which the game draws outside gamepad mode.
    ///
    /// Each button is a BUTTON labelled with the resource's own name, with the drawn amount after it.
    /// Where the game refuses the transfer it replaces the resource's name in the tooltip with the
    /// reason ("Not enough of this resource"), which reads after "unavailable" as a part of the button.
    /// A request button the game is taking clicks for carries what the ALLY holds of that resource as a
    /// second tooltip line, which reads as a part too. The whole tooltip is still in the review buffer.
    ///
    /// ESCAPE IS THE MOD'S here and presses the drawn cross: <c>SendResourcePopup.Show</c> registers
    /// only <c>UI.Cancel</c>, the gamepad binding, so the keyboard's Escape would otherwise do nothing.
    /// </summary>
    public sealed class SendResourcePopupScreen : LiveScreen<SendResourcePopupAdapter>
    {
        private const string SendStop = "send-resource-send";
        private const string RequestStop = "send-resource-request";
        private const string CloseStop = "send-resource-close";

        /// <summary>The player menu holds this popup in a field of its own
        /// (<see cref="HudSources"/>).</summary>
        private readonly ScreenSource<SendResourcePopup> _source =
            ScreenSource<SendResourcePopup>.FromOwner(HudSources.PlayerMenu, HudSources.SendResource);

        /// <summary>The player's own things: a hand-over is a new subject (LiveScreen.TracksPlayer).</summary>
        protected override bool TracksPlayer
        {
            get { return true; }
        }

        protected override object ResolveMenu()
        {
            return _source.Current;
        }

        protected override SendResourcePopupAdapter Adapt(object menu)
        {
            return new SendResourcePopupAdapter((SendResourcePopup)menu);
        }
        /// <summary>One adapter per opening, per ally and per language (adapter-lifetime-plan.md,
        /// Phase 3): the player menu holds one popup for every ally's row.</summary>
        protected override bool TracksPresence
        {
            get { return true; }
        }

        protected override bool TracksLanguage
        {
            get { return true; }
        }

        /// <summary>The ally the popup is showing: a row's button shows it for its own team without
        /// hiding it first, which presence cannot see.</summary>
        protected override object SubjectToken(object menu)
        {
            return SendResourcePopupAdapter.TargetTeamOf((SendResourcePopup)menu);
        }

        public override string Key
        {
            get { return "send-resource-popup"; }
        }

        /// <summary>Layer 21: a popup over the player menu that opens it.</summary>
        public override int Layer
        {
            get { return 21; }
        }

        /// <summary>None: each band's stop is named by its drawn header, and the first is what
        /// arrival lands in.</summary>
        public override string ScreenName
        {
            get { return null; }
        }

        public override bool ConsumesBack
        {
            get { return Live != null && Live.IsCloseVisible(); }
        }

        public override bool Back()
        {
            return Live != null && Live.ActivateClose();
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            // Each band is named by the header the game draws over it, said once on entering the
            // stop (owner ruling 2026-09-07); the popup has no name of its own beyond them.
            builder.BeginStop(SendStop);
            builder.PushContext(Live.SendHeader);
            BuildResources(builder, Live.GetSendResources());
            builder.PopContext();

            if (Live.IsRequestMenuVisible())
            {
                builder.BeginStop(RequestStop);
                builder.PushContext(Live.RequestHeader);
                BuildResources(builder, Live.GetRequestResources());
                builder.PopContext();
            }

            builder.BeginStop(CloseStop);
            BuildClose(builder);
        }

        // ---- a band of resource buttons ----

        private static void BuildResources(
            GraphBuilder builder,
            IReadOnlyList<SendResourcePopupAdapter.ResourceItem> resources)
        {
            for (int i = 0; i < resources.Count; i++)
            {
                SendResourcePopupAdapter.ResourceItem resource = resources[i];
                if (resource == null || !resource.IsVisible || resource.Component == null)
                {
                    continue;
                }

                SendResourcePopupAdapter.ResourceItem it = resource;
                // No tooltip section: the native tooltip is where the reason and the ally's stock
                // come from, and the parts already say all of it (a section would say it twice).
                // The press says the amount the popup draws for the transfer, as the game shows it
                // with its sound; the receiving ally is told nothing, as the game tells them nothing.
                NodeVtable vtable = GraphNodes.Button(
                    () => it.Name,
                    () => Speak(it.ActivateAndReadChange()),
                    () => it.IsEnabled,
                    (Tooltip)null);
                vtable.Announcements.Add(GraphNodes.ValuePart(() => it.Amount));
                vtable.Announcements.Add(GraphNodes.ValuePart(() => it.Reason));
                vtable.Announcements.Add(GraphNodes.ValuePart(() => it.OtherTeamAmount));
                vtable.OnFocusVisual = it.Focus;
                builder.AddItem(new DrawnNode(ControlId.For(it.Component, Id(it)), vtable, it.Component));
            }
        }

        private static void Speak(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                SpeechPipeline.Output(new SpeechRequest(text, interrupt: false));
            }
        }

        /// <summary>What one resource button is called in a node id: which row it is in and which
        /// resource it moves.</summary>
        private static string Id(SendResourcePopupAdapter.ResourceItem resource)
        {
            string row = resource.Action == SendResourceAction.Request ? "request" : "send";
            return "resource-popup-" + row + "-" + resource.Type.ToString().ToLowerInvariant();
        }

        // ---- the close ----

        private void BuildClose(GraphBuilder builder)
        {
            GraphNodes.DrawnClose(
                builder,
                "send-resource:close",
                Live.CloseButton,
                Live.IsCloseVisible,
                () => Live.ActivateClose(),
                tooltip: Live.CloseTooltip,
                onFocusVisual: Live.FocusClose);
        }
    }
}
