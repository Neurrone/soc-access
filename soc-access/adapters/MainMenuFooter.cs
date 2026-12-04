using HarmonyLib;
using SongsOfConquest.Client.Menu.Main;
using SongsOfConquest.Client.UI;
using SongsOfConquest.ClientView.Menu.Main;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>What the main menu draws along its bottom edge: the Discord link, the changelog
    /// button, the version the game is running and the button that switches it. Four unrelated
    /// components own these, none of them the menu, so each may be missing.</summary>
    public sealed class MainMenuFooter
    {
        private static readonly AccessTools.FieldRef<OpenURL, UIButton> LinkButtonRef =
            AccessTools.FieldRefAccess<OpenURL, UIButton>("_button");
        private static readonly AccessTools.FieldRef<ReadURL, UIButton> ChangelogButtonRef =
            AccessTools.FieldRefAccess<ReadURL, UIButton>("_changeLogLinkbutton");
        private static readonly AccessTools.FieldRef<BetaBranchButton, UIButton> BranchButtonRef =
            AccessTools.FieldRefAccess<BetaBranchButton, UIButton>("_switchBranchButton");
        private static readonly AccessTools.FieldRef<BetaBranchButton, UITextMesh> BranchTextRef =
            AccessTools.FieldRefAccess<BetaBranchButton, UITextMesh>("_switchBranchButtonText");
        private static readonly AccessTools.FieldRef<MainMenuBuildInfo, UITextMesh> BuildTextRef =
            AccessTools.FieldRefAccess<MainMenuBuildInfo, UITextMesh>("_text");

        private readonly UITextMesh _discordLabel;
        private readonly UITextMesh _branchText;
        private readonly UITextMesh _buildText;

        public MainMenuFooter(OpenURL discord, ReadURL changelog, BetaBranchButton branch, MainMenuBuildInfo build)
        {
            DiscordButton = discord != null ? LinkButtonRef(discord) : null;
            ChangelogButton = changelog != null ? ChangelogButtonRef(changelog) : null;
            SwitchVersionButton = branch != null ? BranchButtonRef(branch) : null;
            _branchText = branch != null ? BranchTextRef(branch) : null;
            _buildText = build != null ? BuildTextRef(build) : null;

            // The link is an icon; its words are drawn beside it.
            Transform discordBox = discord != null ? discord.transform.parent : null;
            _discordLabel = discordBox != null ? discordBox.GetComponentInChildren<UITextMesh>(true) : null;
        }

        public UIButton DiscordButton { get; private set; }

        public UIButton ChangelogButton { get; private set; }

        public UIButton SwitchVersionButton { get; private set; }

        /// <summary>The text mesh the build number is drawn in.</summary>
        public Component VersionSubject
        {
            get { return _buildText; }
        }

        public string DiscordLabel
        {
            get { return UITextMeshTextUtility.Spoken(_discordLabel); }
        }

        public string ChangelogLabel
        {
            get { return MenuButtonTextUtility.GetStandardButtonLabel(ChangelogButton); }
        }

        /// <summary>The game's own name for what the button opens. The button itself draws only the
        /// lead-in to the build number beside it.</summary>
        public string SwitchVersionLabel
        {
            get { return SpokenLines.Clean(GameText.Get("Common/SwitchBetaBranchPopup/Title", "Switch Version")); }
        }

        /// <summary>What the version button draws ("Version:", with the branch if it is not the
        /// default), or empty while it is hidden.</summary>
        public string BranchText
        {
            get { return GameObjects.IsLive(_branchText) ? UITextMeshTextUtility.Spoken(_branchText) : string.Empty; }
        }

        public string BuildNumber
        {
            get { return UITextMeshTextUtility.Spoken(_buildText); }
        }
    }
}
