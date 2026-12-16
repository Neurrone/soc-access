using System;
using System.Collections.Generic;
using SongsOfConquest.Client.Menu.Main;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The game's main menu, made navigable as a graph. Four stops: the column of menu buttons, in the
    /// order the game draws them, the DLC buttons beside the logo, the Options button in the corner, and the footer (the Discord link,
    /// the changelog and the game's version).
    ///
    /// Two of the entries (Extras, Multiplayer) are foldouts the game opens on hover, so there is no
    /// keyboard route to what they hold. Here each is an expandable group whose children are the
    /// foldout's buttons: Right opens the game's own foldout and lands on its first entry, Left
    /// closes it again. The group's expanded state is read off the foldout itself every build, so a
    /// foldout the game hides on its own (Join With Code hides the multiplayer container directly)
    /// collapses the group with no hook needed.
    ///
    /// Entries the game hides (Hotseat, the map editor) are not declared; entries it disables stay
    /// in the list and say so.
    /// </summary>
    public sealed class MainMenuScreen : LiveScreen<MainMenuAdapter>
    {
        private const string MenuStop = "main-menu";
        private const string DlcStop = "dlc";
        private const string OptionsStop = "options";
        private const string FooterStop = "footer";

        // The structural key the Community Maps entry is drawn under ("mainmenu:" + its item id).
        private const string CommunityMapsKey = "mainmenu:community-maps";

        private static readonly string[] TopLevelItemIds =
        {
            "continue",
            "campaign",
            "skirmish",
            "load-game",
            // Map editor is not accessible yet, so do not expose it in the main menu.
            // "map-editor",
            "community-maps",
            "extras",
            "hotseat",
            "multiplayer",
            "quit"
        };

        protected override object ResolveMenu()
        {
            return MainMenuSources.Main.Current;
        }

        protected override MainMenuAdapter Adapt(object menu)
        {
            return new MainMenuAdapter(
                (MainMenu)menu,
                new MainMenuFooter(
                    MainMenuSources.Discord.Current,
                    MainMenuSources.Changelog.Current,
                    MainMenuSources.BetaBranch.Current,
                    MainMenuSources.BuildInfo.Current),
                MainMenuSources.Dlc.Current);
        }

        /// <summary>One adapter per opening and per language (adapter-lifetime-plan.md, Phase 5). No
        /// subject token: the menu is the same for every visit, and what it shows (Continue, the
        /// foldouts) is read from the game every frame.</summary>
        protected override bool TracksPresence
        {
            get { return true; }
        }

        protected override bool TracksLanguage
        {
            get { return true; }
        }

        /// <summary>The community-maps browser is a scene of its own: the game unloads the main menu
        /// for it and loads a new one when it closes (<c>MainMenuSceneLoader.LoadLegacyScene</c>, then
        /// <c>ModMenu</c> changing to its <c>ReturnScene</c>), so the menu the player comes back to is a
        /// new object and a new subject, and the cursor would start at the top again. Leaving through
        /// Community Maps keeps the cursor on that button, across the pop and the new menu, so the
        /// browser closes back onto it; every other way out (a lobby, a campaign page, a game) still
        /// starts the next menu at the top. The record is the navigator's own kept cursor, nothing
        /// the screen stores.</summary>
        public override bool KeepStateOnPop
        {
            get { return LeftThroughCommunityMaps(); }
        }

        protected override bool ForgetsStateOnNewSubject
        {
            get { return !LeftThroughCommunityMaps(); }
        }

        private bool LeftThroughCommunityMaps()
        {
            GraphNavigator navigator = Navigator;
            ControlId kept = navigator != null ? navigator.KeptFocus(this) : null;
            return kept != null && Equals(kept.StructuralKey, CommunityMapsKey);
        }

        public override string Key
        {
            get { return "main-menu"; }
        }

        /// <summary>Layer 0: the root of the main menu.</summary>
        public override int Layer
        {
            get { return 0; }
        }

        public override string ScreenName
        {
            get { return ModText.Get(ModStrings.Screens.MainMenu); }
        }

        /// <summary>The menu fades out after a click (Conquest fades the whole canvas group before it
        /// starts the lobby), and every button reads disabled on the way; that is the page leaving,
        /// not the button changing.</summary>
        public override bool IsWorkable
        {
            get { return Live != null && !Live.IsFading(); }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(MenuStop);
            IReadOnlyList<IMenuButtonAdapter> items = Live.TopLevelItems;
            foreach (int index in InDrawnOrder(items))
            {
                IMenuButtonAdapter item = items[index];
                string key = "mainmenu:" + GetTopLevelItemId(index);
                MainMenuAdapter.NativeFoldoutAdapter foldout = FoldoutFor(item);
                if (foldout == null)
                {
                    builder.AddItem(new DrawnNode(ControlId.For(item.Button, key), Button(item), item.Button));
                    continue;
                }

                // A group and nothing else: the game wires no click to a foldout header (it opens on
                // hover), so Enter does nothing here and Right is the way in. Opening and closing go
                // through the foldout itself, which is what keeps a foldout the game closed on its
                // own in step with the group.
                MainMenuAdapter.NativeFoldoutAdapter it = foldout;
                NodeVtable group = GraphNodes.Group(item.GetLabel, null, item.IsEnabled);
                group.OnExpand = () => it.Open();
                group.OnCollapse = () => it.Close();
                builder.BeginGroup(new DrawnNode(ControlId.For(item.Button, key), group, item.Button), expanded: foldout.IsOpen());
                IReadOnlyList<IMenuButtonAdapter> children = foldout.Items;
                foreach (int childIndex in InDrawnOrder(children))
                {
                    IMenuButtonAdapter child = children[childIndex];
                    builder.AddItem(new DrawnNode(
                        ControlId.For(child.Button, key + "/" + childIndex),
                        Button(child),
                        child.Button));
                }

                builder.EndGroup();
            }

            BuildDlc(builder, Live.Dlc);

            IMenuButtonAdapter options = Live.OptionsButton;
            IMenuButtonAdapter modOptions = ModOptionsEntries.MainMenuEntry;
            bool hasOptions = options != null && options.IsVisible();
            bool hasModOptions = modOptions != null && modOptions.IsVisible();
            if (hasOptions || hasModOptions)
            {
                builder.BeginStop(OptionsStop);
                if (hasOptions)
                {
                    builder.AddItem(new DrawnNode(ControlId.For(options.Button, "mainmenu:options"), Button(options), options.Button));
                }

                // The mod's own entry, drawn beside the game's by ModOptionsEntries and read here
                // exactly as the game's is: after Options, because that is what it is next to.
                if (hasModOptions)
                {
                    builder.AddItem(new DrawnNode(
                        ControlId.For(modOptions.Button, "mainmenu:mod-options"),
                        Button(modOptions),
                        modOptions.Button));
                }
            }

            BuildFooter(builder, Live.Footer);
        }

        /// <summary>The DLC icons, under the game's own word for them. An icon is drawn grey while the
        /// DLC is not owned; the game hides one that cannot be bought here.</summary>
        private static void BuildDlc(GraphBuilder builder, DlcMenus dlc)
        {
            if (dlc == null)
            {
                return;
            }

            builder.BeginStop(DlcStop);
            builder.PushContext(SpokenLines.Clean(GameText.Get("MainMenu/DLCLabel", "DLC")));
            for (int i = 0; i < dlc.Pages.Count; i++)
            {
                DlcPage page = dlc.Pages[i];
                if (MenuButtonAdapterBase.IsButtonVisible(page.Button))
                {
                    builder.AddItem(new DrawnNode(
                        ControlId.For(page.Button, "mainmenu:dlc/" + i),
                        DlcButton(() => page.Title, page.IsOwned, () => NativeSelectionUtility.Click(page.Button)),
                        page.Button));
                }
            }

            builder.PopContext();
        }

        public static NodeVtable DlcButton(Func<string> title, Func<bool> isOwned, Action activate)
        {
            NodeVtable vtable = GraphNodes.Button(title, activate);
            vtable.Announcements.Add(new NodeAnnouncement(
                () => isOwned() ? null : ModText.Get(ModStrings.UI.StatusNotOwned),
                live: true,
                kind: AnnouncementKinds.Enabled));
            return vtable;
        }

        private static void BuildFooter(GraphBuilder builder, MainMenuFooter footer)
        {
            builder.BeginStop(FooterStop);
            FooterButton(builder, "mainmenu:discord", footer.DiscordButton, () => footer.DiscordLabel);
            FooterButton(builder, "mainmenu:changelog", footer.ChangelogButton, () => footer.ChangelogLabel);
            if (GameObjects.IsLive(footer.VersionSubject))
            {
                builder.AddItem(new DrawnNode(
                    ControlId.For(footer.VersionSubject, "mainmenu:version"),
                    GraphNodes.Text(() => (footer.BranchText + " " + footer.BuildNumber).Trim()),
                    footer.VersionSubject));
            }

            FooterButton(builder, "mainmenu:switch-version", footer.SwitchVersionButton, () => footer.SwitchVersionLabel);
        }

        private static void FooterButton(GraphBuilder builder, string key, UIButton button, Func<string> label)
        {
            if (MenuButtonAdapterBase.IsButtonVisible(button))
            {
                builder.AddItem(new DrawnNode(
                    ControlId.For(button, key),
                    GraphNodes.Button(label, () => NativeSelectionUtility.Click(button), () => button.Interactable),
                    button));
            }
        }

        private static NodeVtable Button(IMenuButtonAdapter item)
        {
            return GraphNodes.Button(item.GetLabel, () => item.Activate(), item.IsEnabled);
        }

        private MainMenuAdapter.NativeFoldoutAdapter FoldoutFor(IMenuButtonAdapter item)
        {
            if (Live.ExtrasFoldout != null && ReferenceEquals(item, Live.ExtrasFoldout.TriggerButton))
            {
                return Live.ExtrasFoldout;
            }

            if (Live.MultiplayerFoldout != null && ReferenceEquals(item, Live.MultiplayerFoldout.TriggerButton))
            {
                return Live.MultiplayerFoldout;
            }

            return null;
        }

        /// <summary>
        /// The indexes of the visible items, top to bottom as the game draws them. The adapter lists
        /// the buttons in the order the game's class declares them, which is not the order on screen
        /// (Conquest is drawn above Campaigns, Multiplayer above Load Game), and the reading order is
        /// the drawn one. Measured off each button's own rectangle every build, so a layout the game
        /// changes is followed; a stable index tiebreak keeps two buttons at one height in list order.
        /// </summary>
        private static List<int> InDrawnOrder(IReadOnlyList<IMenuButtonAdapter> items)
        {
            List<int> order = new List<int>();
            List<float> tops = new List<float>();
            for (int i = 0; items != null && i < items.Count; i++)
            {
                IMenuButtonAdapter item = items[i];
                if (item == null || item.Button == null || !item.IsVisible())
                {
                    continue;
                }

                order.Add(i);
                tops.Add(Top(item));
            }

            DrawnOrder.SortDescending(order, tops);
            return order;
        }

        private static float Top(IMenuButtonAdapter item)
        {
            Component component = item.Button;
            return component != null ? component.transform.position.y : 0f;
        }

        private static string GetTopLevelItemId(int index)
        {
            return index >= 0 && index < TopLevelItemIds.Length
                ? TopLevelItemIds[index]
                : "main-menu-item-" + index;
        }
    }
}
