using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// A DLC's page, opened from the main menu: Vanir, Roots or Yulan. One stop of its tales and maps,
    /// then the store button, which the game draws only while the DLC is not owned, and the close. The
    /// page draws its name as a logo and no text besides.
    ///
    /// ESCAPE IS THE MOD'S here and presses the drawn cross: the pages register only
    /// <c>UI.Cancel</c>, the gamepad binding.
    /// </summary>
    public sealed class DlcMenuScreen : LiveScreen<DlcMenuAdapter>
    {
        private const string LinksStop = "dlc-links";
        private const string ButtonsStop = "dlc-buttons";

        /// <summary>The page that is open, and null while none is: so each opening, which is when the
        /// game writes the page's text, has an adapter of its own without tracking presence or
        /// language.</summary>
        protected override object ResolveMenu()
        {
            DlcMenus menus = MainMenuSources.Dlc.Current;
            return menus != null ? menus.Open : null;
        }

        protected override DlcMenuAdapter Adapt(object menu)
        {
            return new DlcMenuAdapter((DlcPage)menu);
        }

        public override string Key
        {
            get { return "dlc-menu"; }
        }

        /// <summary>Layer 1: over the main menu that opens it.</summary>
        public override int Layer
        {
            get { return 1; }
        }

        public override string ScreenName
        {
            get { return Live != null ? Live.Title : null; }
        }

        public override bool ConsumesBack
        {
            get { return Live != null; }
        }

        public override bool Back()
        {
            return Live != null && Live.Close();
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(LinksStop);
            for (int i = 0; i < Live.Links.Count; i++)
            {
                DlcMapLink link = Live.Links[i];
                if (link.IsVisible)
                {
                    NodeVtable vtable = Link(link);
                    vtable.OnFocusVisual = () => NativeSelectionUtility.Select(link.Button);
                    builder.AddItem(new DrawnNode(ControlId.For(link.Button, "dlc:link/" + i), vtable, link.Button));
                }
            }

            builder.BeginStop(ButtonsStop);
            if (GameObjects.IsLive(Live.StoreButton))
            {
                builder.AddItem(new DrawnNode(
                    ControlId.For(Live.StoreButton, "dlc:store"),
                    GraphNodes.Button(() => Live.StoreLabel, () => NativeSelectionUtility.Click(Live.StoreButton)),
                    Live.StoreButton));
            }

            GraphNodes.DrawnClose(
                builder,
                "dlc:close",
                Live.CloseButton,
                () => GameObjects.IsLive(Live.CloseButton),
                () => Live.Close());
        }

        public static NodeVtable Link(IDlcMapLink link)
        {
            NodeVtable vtable = GraphNodes.Button(() => link.Name, () => link.Activate(), null, link.Tooltip);
            vtable.Announcements.Add(GraphNodes.ValuePart(() => link.Kind));
            vtable.Announcements.Add(new NodeAnnouncement(() => State(link), live: true, kind: AnnouncementKinds.Enabled));
            return vtable;
        }

        private static string State(IDlcMapLink link)
        {
            List<string> states = new List<string>();
            if (link.IsLocked)
            {
                states.Add(ModText.Get(ModStrings.UI.StatusLocked));
            }

            string played = link.PlayedText;
            if (!string.IsNullOrEmpty(played))
            {
                states.Add(played);
            }

            return ModText.JoinListWithCommas(states);
        }
    }
}
