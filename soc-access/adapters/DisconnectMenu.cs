using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest.Client.Lobby;
using SongsOfConquest.Client.Menu;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Details;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The online client status menu ("Common/ClientDisconnectMenu/...", <c>OnlineClientMenu</c>) the
    /// adventure map opens when a client disconnects, a client falls out of sync or the host migrates
    /// (<c>ReactiveAdventureMenuSystem</c>): a title, a description of what is wrong, one row per
    /// non-neutral team and, while a living human is disconnected, Quit and (for the host) Save and
    /// quit. A disconnected human's row carries the host's Kill and Set as AI buttons.
    ///
    /// The menu rebuilds its rows on every refresh (a decision made, a new turn, a sync change) by
    /// destroying them and instantiating new ones, so the rows are read from its live list each time
    /// they are asked for, never kept.
    /// </summary>
    public sealed class DisconnectMenu : IPresent
    {
        private static readonly AccessTools.FieldRef<OnlineClientMenu, OnlineClientMenu.Settings> SettingsRef =
            AccessTools.FieldRefAccess<OnlineClientMenu, OnlineClientMenu.Settings>("_settings");

        private static readonly AccessTools.FieldRef<OnlineClientMenu, bool> IsOpenRef =
            AccessTools.FieldRefAccess<OnlineClientMenu, bool>("_isOpen");

        private static readonly AccessTools.FieldRef<OnlineClientMenu, List<OnlineClientMenuEntry>> EntriesRef =
            AccessTools.FieldRefAccess<OnlineClientMenu, List<OnlineClientMenuEntry>>("_activeEntries");

        private readonly OnlineClientMenu _menu;
        private readonly OnlineClientMenu.Settings _settings;
        private readonly List<Row> _rows = new List<Row>();

        public DisconnectMenu(OnlineClientMenu menu)
        {
            _menu = menu;
            _settings = SettingsRef(menu);
        }

        /// <summary>"Online Client Status".</summary>
        public string Title
        {
            get { return _settings != null ? UITextMeshTextUtility.Spoken(_settings.HeaderText) : null; }
        }

        /// <summary>What the menu says is wrong: disconnected clients (worded for the host or a
        /// client) or clients still synchronising. Empty when nothing is.</summary>
        public string Description
        {
            get
            {
                return _settings != null && GameObjects.IsLive(_settings.DescriptionText)
                    ? UITextMeshTextUtility.Spoken(_settings.DescriptionText)
                    : null;
            }
        }

        /// <summary>Quit to the main menu, asked first; shown to everyone.</summary>
        public UIButton QuitButton
        {
            get { return _settings != null ? _settings.QuitButton : null; }
        }

        /// <summary>Save the game and quit to the main menu, asked first; shown to the host only.</summary>
        public UIButton SaveAndQuitButton
        {
            get { return _settings != null ? _settings.SaveAndQuitButton : null; }
        }

        /// <summary>The rows the menu is drawing now, in its own team order.</summary>
        public IReadOnlyList<Row> Rows
        {
            get
            {
                List<OnlineClientMenuEntry> entries = EntriesRef(_menu);
                if (entries == null)
                {
                    _rows.Clear();
                    return _rows;
                }

                if (SameEntries(entries))
                {
                    return _rows;
                }

                _rows.Clear();
                for (int i = 0; i < entries.Count; i++)
                {
                    if (GameObjects.IsLive(entries[i]))
                    {
                        _rows.Add(new Row(entries[i]));
                    }
                }

                return _rows;
            }
        }

        // The rows made last time still stand for the menu's list: the same live entries, in the same
        // order. A refresh replaces every entry object, so identity is the key.
        private bool SameEntries(List<OnlineClientMenuEntry> entries)
        {
            if (entries.Count != _rows.Count)
            {
                return false;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (!ReferenceEquals(entries[i], _rows[i].Entry) || !GameObjects.IsLive(entries[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsPresent()
        {
            return IsOpenRef(_menu) && _settings != null && GameObjects.IsLive(_settings.ContainerCanvasGroup);
        }

        /// <summary>One team's row: what it draws, and the host's two buttons for a disconnected
        /// human.</summary>
        public sealed class Row
        {
            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, ITeamState> TeamRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, ITeamState>("_team");

            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, UITextMesh> NameRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, UITextMesh>("_nameText");

            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, UITextMesh> StatusRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, UITextMesh>("_statusText");

            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, UITextMesh> PartnershipRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, UITextMesh>("_partnershipText");

            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, UIImage> BannerRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, UIImage>("_bannerTransform");

            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, ILocalizationHandler> LocalizationRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, ILocalizationHandler>("_localization");

            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, UIButton> KillRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, UIButton>("_killTeamButton");

            private static readonly AccessTools.FieldRef<OnlineClientMenuEntry, UIButton> SetAiRef =
                AccessTools.FieldRefAccess<OnlineClientMenuEntry, UIButton>("_setAiButton");

            public Row(OnlineClientMenuEntry entry)
            {
                Entry = entry;
                ITeamState team = TeamRef(entry);
                TeamId = team != null ? team.Id : -1;
                KillButton = KillRef(entry);
                SetAiButton = SetAiRef(entry);
            }

            public OnlineClientMenuEntry Entry { get; private set; }

            /// <summary>The team the row is about, or -1.</summary>
            public int TeamId { get; private set; }

            /// <summary>The name as the game draws it, already marked "(AI Player)" or defeated.</summary>
            public string Name
            {
                get { return UITextMeshTextUtility.Spoken(NameRef(Entry)); }
            }

            /// <summary>"Connected", "Disconnected", or the sync state the game names.</summary>
            public string Status
            {
                get { return UITextMeshTextUtility.Spoken(StatusRef(Entry)); }
            }

            /// <summary>The team's faction as the game names it: the title of the row's banner tooltip
            /// (<c>FactionLobbyDetails.TitleKey</c>, the faction's own name key), localized through the
            /// row's handler. The game draws the faction only as that banner.</summary>
            public string Faction
            {
                get
                {
                    IDetails details;
                    FactionLobbyDetails faction = NativeTooltipUtility.TryGetUiDetails(BannerRef(Entry), out details)
                        ? details as FactionLobbyDetails
                        : null;
                    return faction != null
                        ? SpokenLines.Clean(GameText.Get(LocalizationRef(Entry), faction.TitleKey, string.Empty))
                        : null;
                }
            }

            /// <summary>The number on the row's partnership badge: the team (coop group) it plays in.</summary>
            public string Partnership
            {
                get
                {
                    UITextMesh text = PartnershipRef(Entry);
                    return GameObjects.IsLive(text) ? UITextMeshTextUtility.Spoken(text) : null;
                }
            }

            /// <summary>Removes the team from the game; the host's, for a disconnected human.</summary>
            public UIButton KillButton { get; private set; }

            /// <summary>Hands the team to the AI; the host's, for a disconnected human.</summary>
            public UIButton SetAiButton { get; private set; }
        }
    }
}
