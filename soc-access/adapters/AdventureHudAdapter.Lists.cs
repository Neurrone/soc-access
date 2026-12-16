using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.Adventure.Map;
using SongsOfConquest.Client.Adventure.UI;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Client.Menu.Options;
using SongsOfConquest.Client.Menu.Tooltip;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Details;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Economy;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Gamestate.Commander;
using SongsOfConquest.Common.Levels;
using SongsOfConquest.Common.Localization;
using SongsOfConquest.Common.Objectives;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>The claim icon a town list row draws (<c>TownListHUDEntry.Refresh</c>): the Being
    /// values are the local team's own town claimed by another team, the others a town the local
    /// team is claiming.</summary>
    public enum TownListClaimIcon
    {
        None,
        BeingRazed,
        Razing,
        BeingOccupied,
        Occupying,
        BeingConverted,
        Converting,
    }

    /// <summary>
    /// THE FOUR LISTS the HUD draws down its sides: the notifications, the town list, the wielder
    /// list with its "wielders n of m" count, and the turn order.
    ///
    /// Split out of AdventureHudAdapter.cs as a pure move; nothing here changed with the split.
    /// </summary>
    public sealed partial class AdventureHudAdapter
    {
        public bool IsNotificationsMenuVisible()
        {
            return HudGroupVisible(HudStateSettings != null ? HudStateSettings.NotificationHUDContainer : null)
                && GetNotificationEntryCount() > 0;
        }

        public bool IsNotificationVisible(int index)
        {
            return GetNotificationEntry(index) != null;
        }

        /// <summary>The registry's information object behind the drawn notification - what the game
        /// registered when the notification happened, and what it keeps until it is dismissed
        /// (<c>NotificationHUDRegistry</c>). The drawn ENTRY is pooled and says nothing about which
        /// notification it is showing; this is not, so it is the notification's own identity. Null
        /// where nothing is drawn at that place.</summary>
        public object GetNotificationInformation(int index)
        {
            NotificationHUDEntry entry = GetNotificationEntry(index);
            return entry != null ? entry.Information : null;
        }

        public string GetNotificationLabel(int index)
        {
            NotificationHUDEntry entry = GetNotificationEntry(index);
            if (entry == null || entry.Information == null)
            {
                return string.Empty;
            }

            return SpokenLines.Clean(entry.Information.Text);
        }

        public void FocusNotification(int index)
        {
            UIButton button = GetNotificationButton(index);
            NativeSelectionUtility.Select(button);
            if (button != null)
            {
                NativeSelectionUtility.PointerEnter(button);
            }
        }

        public bool ClickNotification(int index)
        {
            return NativeSelectionUtility.Click(GetNotificationButton(index));
        }

        public Tooltip GetNotificationTooltip(int index)
        {
            UIButton button = GetNotificationButton(index);
            Tooltip tooltip = Tooltip.ForComponent(button, LocalizationHandler);
            if (tooltip == null)
            {
                return new Tooltip(
                    () => new[] { GetNotificationLabel(index) },
                    null);
            }

            return new Tooltip(
                () => tooltip.TextLines,
                tooltip.VisualMetadata,
                isLong: () => tooltip.IsLong);
        }

        public bool DismissNotification(int index)
        {
            UIButton button = GetNotificationButton(index);
            return button != null && NativeSelectionUtility.PointerRightClick(button);
        }

        public bool IsTownListMenuVisible()
        {
            return HudGroupVisible(HudStateSettings != null ? HudStateSettings.TownListContainer : null)
                && GetTownListEntryCount() > 0;
        }

        public bool IsTownListEntryVisible(int index)
        {
            return GetTownListEntry(index) != null;
        }

        /// <summary>The map entity the drawn town row is about, by the id the game gives it
        /// (<c>IMapEntity.Id</c>), or -1 where nothing is drawn at that place. The list respawns
        /// every row whenever a town changes hands (<c>TownListUI.CreateNewTownList</c>), so the
        /// place a row sits in is not what it is about.</summary>
        public int GetTownListEntryId(int index)
        {
            ITownListHUDEntry entry = GetTownListEntry(index);
            return entry != null && entry.Town != null ? entry.Town.Id : -1;
        }

        public string GetTownListEntryLabel(int index)
        {
            ITownListHUDEntry entry = GetTownListEntry(index);
            return entry != null && entry.Town != null ? GetMapEntityName(entry.Town) : string.Empty;
        }

        /// <summary>The level number the row writes beside the town's portrait, as drawn, or empty
        /// where the row draws none (<c>TownListHUDEntry.Refresh</c> writes it for a town with a
        /// level).</summary>
        public string GetTownListEntryLevel(int index)
        {
            TownListHUDEntry.Settings settings = GetTownListEntrySettings(index);
            if (settings == null || settings.Level == null || !settings.Level.gameObject.activeInHierarchy)
            {
                return string.Empty;
            }

            return UITextMeshTextUtility.Spoken(settings.Level);
        }

        /// <summary>The claim icon the row draws (<c>TownListHUDEntry.Refresh</c>): which claim, named
        /// by the sprite the game set on the status image, and whose town, by the highlight ring the
        /// game draws behind it only for the local team's own town claimed by another team. The
        /// prefab gives both of a claim's sprites (<c>RazeSprite</c>, <c>RazingSprite</c>) the same
        /// picture, so the sprite alone does not say whose town it is. A gift draws the convert
        /// sprite. None where the status image is not drawn.</summary>
        public TownListClaimIcon GetTownListEntryClaimIcon(int index)
        {
            TownListHUDEntry.Settings settings = GetTownListEntrySettings(index);
            Image image = settings != null ? settings.StatusImage : null;
            if (image == null || !image.gameObject.activeInHierarchy || image.sprite == null)
            {
                return TownListClaimIcon.None;
            }

            bool ownTown = settings.StatusHighlight != null && settings.StatusHighlight.gameObject.activeInHierarchy;
            Sprite sprite = image.sprite;
            if (sprite == settings.RazeSprite || sprite == settings.RazingSprite)
            {
                return ownTown ? TownListClaimIcon.BeingRazed : TownListClaimIcon.Razing;
            }

            if (sprite == settings.OccupiedSprite || sprite == settings.OccupyingSprite)
            {
                return ownTown ? TownListClaimIcon.BeingOccupied : TownListClaimIcon.Occupying;
            }

            if (sprite == settings.ConvertSprite || sprite == settings.ConvertingSprite)
            {
                return ownTown ? TownListClaimIcon.BeingConverted : TownListClaimIcon.Converting;
            }

            return TownListClaimIcon.None;
        }

        /// <summary>Whether the row draws its hammer: the town is building as many things at once
        /// as its team may (<c>IsConstructingAtMaxCapacity</c>).</summary>
        public bool IsTownListEntryConstructingDrawn(int index)
        {
            TownListHUDEntry.Settings settings = GetTownListEntrySettings(index);
            return settings != null && settings.IsConstructing != null
                && settings.IsConstructing.gameObject.activeInHierarchy;
        }

        /// <summary>Whether the row draws its available-upgrade icon.</summary>
        public bool IsTownListEntryUpgradeDrawn(int index)
        {
            TownListHUDEntry.Settings settings = GetTownListEntrySettings(index);
            return settings != null && settings.AvailableUpgrade != null
                && settings.AvailableUpgrade.activeInHierarchy;
        }

        /// <summary>Whether the row draws its available-build-site icon.</summary>
        public bool IsTownListEntryBuildSiteDrawn(int index)
        {
            TownListHUDEntry.Settings settings = GetTownListEntrySettings(index);
            return settings != null && settings.AvailableBuildSite != null
                && settings.AvailableBuildSite.activeInHierarchy;
        }

        public void FocusTownListEntry(int index)
        {
            ITownListHUDEntry entry = GetTownListEntry(index);
            if (entry != null)
            {
                NativeSelectionUtility.Select(entry.GetSelectable());
            }
        }

        /// <summary>The entry's single click, which the game answers by centring the camera on the
        /// town (<c>TownListUI.OnEntryUIEvent</c>, <c>Clicked</c>). The entry hands out the Unity
        /// <c>Button</c>, which is a click handler of its own with nothing listening to it; the
        /// game's handlers hang off the <c>UIButton</c> beside it, so that is what is clicked.</summary>
        public bool ClickTownListEntry(int index)
        {
            Selectable selectable = GetTownListEntry(index)?.GetSelectable();
            UIButton button = selectable != null ? selectable.GetComponent<UIButton>() : null;
            return button != null && NativeSelectionUtility.Click(button);
        }

        /// <summary>The town's details (buildings, troops, a siege and its rounds left), which the
        /// game puts on the row's button only when the pointer or the gamepad arrives
        /// (<c>TownListHUDEntry.RefreshTooltip</c>, from <c>HandleHoverEnter</c> and
        /// <c>OnButtonSelected</c>). The same refresh runs here when the text is read.</summary>
        public Tooltip GetTownListEntryTooltip(int index)
        {
            TownListHUDEntry entry = GetTownListEntry(index) as TownListHUDEntry;
            Selectable selectable = entry?.GetSelectable();
            if (selectable == null)
            {
                return null;
            }

            return new Tooltip(
                () =>
                {
                    RefreshTownListEntryTooltip(entry);
                    return NativeTooltipUtility.GetTooltipLinesForComponent(selectable, LocalizationHandler);
                },
                VisualTooltipMetadata.ForComponent(selectable),
                isLong: () => NativeTooltipUtility.IsLongForComponent(selectable, () => RefreshTownListEntryTooltip(entry)));
        }

        /// <summary>Whether the list draws anything: a row, or its count alone (the list holds no row
        /// for the selected wielder, so a player with one wielder sees only the count).</summary>
        public bool IsWielderListMenuVisible()
        {
            return HudGroupVisible(HudStateSettings != null ? HudStateSettings.WielderlistContainer : null)
                && (GetWielderListEntryCount() > 0 || IsWielderAmountContainerDrawn());
        }

        /// <summary>
        /// Whether the list draws its "Wielders n of m" count. The game only turns the container on
        /// where the team has a wielder cap and more than one wielder it could buy
        /// (<c>WielderListHUD.UpdateOwnedWieldersText</c>), so this is the container's own answer.
        /// </summary>
        public bool IsWielderAmountVisible()
        {
            return HudGroupVisible(HudStateSettings != null ? HudStateSettings.WielderlistContainer : null)
                && IsWielderAmountContainerDrawn();
        }

        private bool IsWielderAmountContainerDrawn()
        {
            return HudGroupVisible(Reflect.Get<GameObject>(WielderList, WielderAmountContainerField));
        }

        /// <summary>The count the list writes over itself, in the game's own words
        /// ("Adventure/CommanderListHUD/WielderAmount").</summary>
        public string WielderAmountLabel
        {
            get { return UITextMeshTextUtility.Spoken(Reflect.Get<UITextMesh>(WielderList, WielderAmountTextField)); }
        }

        /// <summary>The wielder-limit explanation the game hangs on the count's hover area.</summary>
        public Tooltip WielderAmountTooltip
        {
            get
            {
                return Tooltip.ForComponent(
                    Reflect.Get<UITransform>(WielderList, WielderLimitTooltipAreaField),
                    LocalizationHandler);
            }
        }

        public bool IsWielderListEntryVisible(int index)
        {
            return GetWielderListEntry(index) != null;
        }

        /// <summary>The commander the drawn wielder row is about, by the id the game gives them
        /// (<c>ICommanderState.Id</c>), or -1 where nothing is drawn at that place. The list drops
        /// the row of the commander it has just selected, spawns one for the deselected commander and
        /// re-sorts the rest by that same id (<c>WielderListHUD.HandleCommanderChanged</c>), so the
        /// place a row sits in is not what it is about.</summary>
        public int GetWielderListEntryCommanderId(int index)
        {
            WielderListHUDEntry entry = GetWielderListEntry(index);
            return entry != null && entry.Commander != null ? entry.Commander.Id : -1;
        }

        public string GetWielderListEntryLabel(int index)
        {
            WielderListHUDEntry entry = GetWielderListEntry(index);
            return entry != null && entry.Commander != null ? AdventureMapEntityLabel.GetCommanderName(Facade, entry.Commander) : string.Empty;
        }

        public void FocusWielderListEntry(int index)
        {
            WielderListHUDEntry entry = GetWielderListEntry(index);
            if (entry != null)
            {
                RefreshWielderListEntryTooltip(entry);
                NativeSelectionUtility.Select(GetWielderListSelectable(entry));
            }
        }

        public bool ClickWielderListEntry(int index)
        {
            WielderListHUDEntry entry = GetWielderListEntry(index);
            UIButton button = GetWielderListButton(entry);
            return button != null && NativeSelectionUtility.Click(button);
        }

        public Tooltip GetWielderListEntryTooltip(int index)
        {
            WielderListHUDEntry entry = GetWielderListEntry(index);
            Selectable selectable = GetWielderListSelectable(entry);
            if (selectable == null)
            {
                return null;
            }

            return new Tooltip(
                () =>
                {
                    RefreshWielderListEntryTooltip(entry);
                    return NativeTooltipUtility.GetTooltipLinesForComponent(selectable, LocalizationHandler);
                },
                VisualTooltipMetadata.ForComponent(selectable),
                isLong: () => NativeTooltipUtility.IsLongForComponent(selectable, () => RefreshWielderListEntryTooltip(entry)));
        }

        public bool IsTeamQueueMenuVisible()
        {
            return HudGroupVisible(HudStateSettings != null ? HudStateSettings.TeamQueueContainer : null)
                && GetTeamQueueEntryCount() > 0;
        }

        public bool IsTeamQueueEntryVisible(int index)
        {
            return GetTeamQueueEntry(index) != null;
        }

        public string GetTeamQueueEntryLabel(int index)
        {
            TeamQueueEntryBehaviour entry = GetTeamQueueEntry(index);
            UITextMesh text = Reflect.Get<UITextMesh>(entry, TeamQueueEntryNameTextField);
            return SpokenLines.Clean(UITextMeshTextUtility.Spoken(text));
        }

        /// <summary>The player's name alone, as <c>TeamQueueEntryBehaviour.SetStatus</c> asks for it
        /// before it adds an AI's difficulty, a defeat or the alliance to the drawn label.</summary>
        public string GetTeamQueueEntryPlayerName(int index)
        {
            TeamQueueEntryBehaviour entry = GetTeamQueueEntry(index);
            IPlatformNameManager names = Reflect.Get<IPlatformNameManager>(entry, TeamQueueEntryPlatformNamesField);
            return names != null && entry.TeamState != null ? SpokenLines.Clean(names.GetName(entry.TeamState)) : null;
        }

        public void FocusTeamQueueEntry(int index)
        {
            UIButton button = Reflect.Get<UIButton>(GetTeamQueueEntry(index), TeamQueueEntryTooltipButtonField);
            NativeSelectionUtility.Select(button);
        }

        public Tooltip GetTeamQueueEntryTooltip(int index)
        {
            UIButton button = Reflect.Get<UIButton>(GetTeamQueueEntry(index), TeamQueueEntryTooltipButtonField);
            return Tooltip.ForComponent(button, LocalizationHandler);
        }

        /// <summary>The state icon the game draws under a turn-order entry, one of five objects
        /// <c>TeamQueueEntryBehaviour.SetStatus</c> switches on (none in a campaign's queue, which
        /// is not built). The game draws it as an icon only.</summary>
        public TeamQueueEntryState GetTeamQueueEntryState(int index)
        {
            TeamQueueEntryBehaviour entry = GetTeamQueueEntry(index);
            if (entry == null)
            {
                return TeamQueueEntryState.None;
            }

            if (IsStateDrawn(entry, TeamQueueEntryDeadStateField))
            {
                return TeamQueueEntryState.Dead;
            }

            if (IsStateDrawn(entry, TeamQueueEntryBattleStateField))
            {
                return TeamQueueEntryState.Battle;
            }

            if (IsStateDrawn(entry, TeamQueueEntryReadyStateField))
            {
                return TeamQueueEntryState.Ready;
            }

            if (IsStateDrawn(entry, TeamQueueEntryActiveStateField))
            {
                return TeamQueueEntryState.Active;
            }

            return IsStateDrawn(entry, TeamQueueEntryWaitStateField) ? TeamQueueEntryState.Waiting : TeamQueueEntryState.None;
        }

        private static bool IsStateDrawn(TeamQueueEntryBehaviour entry, FieldInfo field)
        {
            GameObject state = Reflect.Get<GameObject>(entry, field);
            return state != null && state.activeInHierarchy;
        }

        /// <summary>The claimed-beacons count the game draws on an entry when the map is won by
        /// beacons: the number, and the caption its badge's tooltip gives ("Claimed Beacons of
        /// Power"). Null when the badge is not drawn.</summary>
        public string GetTeamQueueEntryBeaconsCount(int index)
        {
            TeamQueueEntryBehaviour entry = GetTeamQueueEntry(index);
            GameObject container = Reflect.Get<GameObject>(entry, TeamQueueEntryBeaconsContainerField);
            if (container == null || !container.activeInHierarchy)
            {
                return null;
            }

            UITextMesh text = Reflect.Get<UITextMesh>(entry, TeamQueueEntryBeaconsTextField);
            string count = text != null ? SpokenLines.Clean(UITextMeshTextUtility.Spoken(text)) : null;
            return string.IsNullOrWhiteSpace(count) ? null : count;
        }

        /// <summary>The caption of the beacons badge, read from the tooltip on the badge's own
        /// children (two objects: its background and its number).</summary>
        public string GetTeamQueueEntryBeaconsCaption(int index)
        {
            GameObject container = Reflect.Get<GameObject>(GetTeamQueueEntry(index), TeamQueueEntryBeaconsContainerField);
            if (container == null)
            {
                return null;
            }

            Transform transform = container.transform;
            for (int i = 0; i < transform.childCount; i++)
            {
                string caption = TooltipLines.First(Tooltip.ForComponent(transform.GetChild(i), LocalizationHandler));
                if (!string.IsNullOrWhiteSpace(caption))
                {
                    return caption;
                }
            }

            return null;
        }

        /// <summary>The spectate button on a turn-order entry: the game draws it on an ally's entry
        /// while that ally fights a manual battle the local player may watch
        /// (<c>TeamQueueEntryBehaviour.SetStatus</c>, <c>CanSpectateBattle</c>), outside gamepad mode.</summary>
        public bool IsTeamQueueSpectateButtonVisible(int index)
        {
            return MenuButtonAdapterBase.IsButtonDrawn(GetTeamQueueSpectateButton(index));
        }

        public bool IsTeamQueueSpectateButtonEnabled(int index)
        {
            return MenuButtonAdapterBase.IsButtonEnabledAndDrawn(GetTeamQueueSpectateButton(index));
        }

        /// <summary>The button draws an eye; its tooltip names it ("Spectate battle").</summary>
        public string GetTeamQueueSpectateButtonLabel(int index)
        {
            return TooltipLines.First(Tooltip.ForComponent(GetTeamQueueSpectateButton(index), LocalizationHandler)) ?? string.Empty;
        }

        /// <summary>The game's own click, <c>TeamQueueEntryBehaviour.HandleSpectateBattleButtonClicked</c>.</summary>
        public bool ClickTeamQueueSpectateButton(int index)
        {
            return NativeSelectionUtility.Click(GetTeamQueueSpectateButton(index));
        }

        public void FocusTeamQueueSpectateButton(int index)
        {
            NativeSelectionUtility.Select(GetTeamQueueSpectateButton(index));
        }

        private UIButton GetTeamQueueSpectateButton(int index)
        {
            return Reflect.Get<UIButton>(GetTeamQueueEntry(index), TeamQueueEntrySpectateButtonField);
        }

        private int GetNotificationEntryCount()
        {
            List<INotificationHUDEntry> entries = Reflect.Get<List<INotificationHUDEntry>>(NotificationHud, NotificationHudActiveEntriesField);
            return entries != null ? entries.Count : 0;
        }

        private NotificationHUDEntry GetNotificationEntry(int index)
        {
            List<INotificationHUDEntry> entries = Reflect.Get<List<INotificationHUDEntry>>(NotificationHud, NotificationHudActiveEntriesField);
            return entries != null && index >= 0 && index < entries.Count ? entries[index] as NotificationHUDEntry : null;
        }

        private UIButton GetNotificationButton(int index)
        {
            NotificationHUDEntry.Settings settings = Reflect.Get<NotificationHUDEntry.Settings>(GetNotificationEntry(index), NotificationHudEntrySettingsField);
            return settings == null
                ? null
                : FirstActiveButton(
                    settings.InformationButton,
                    settings.PositiveButton,
                    settings.NegativeButton,
                    settings.ImportantButton,
                    settings.BeaconButton,
                    settings.BeaconOpponentButton);
        }

        private int GetTownListEntryCount()
        {
            List<ITownListHUDEntry> entries = Reflect.Get<List<ITownListHUDEntry>>(TownList, TownListEntriesField);
            return entries != null ? entries.Count : 0;
        }

        private ITownListHUDEntry GetTownListEntry(int index)
        {
            List<ITownListHUDEntry> entries = Reflect.Get<List<ITownListHUDEntry>>(TownList, TownListEntriesField);
            return entries != null && index >= 0 && index < entries.Count ? entries[index] : null;
        }

        private TownListHUDEntry.Settings GetTownListEntrySettings(int index)
        {
            return Reflect.Get<TownListHUDEntry.Settings>(GetTownListEntry(index) as TownListHUDEntry, TownListEntrySettingsField);
        }

        private int GetWielderListEntryCount()
        {
            List<WielderListHUDEntry> entries = GetWielderListEntries();
            return entries != null ? entries.Count : 0;
        }

        private WielderListHUDEntry GetWielderListEntry(int index)
        {
            List<WielderListHUDEntry> entries = GetWielderListEntries();
            return entries != null && index >= 0 && index < entries.Count ? entries[index] : null;
        }

        /// <summary>The wielder list's drawn entries, read at most once a frame: the map's build asks
        /// each of thirty-two slots whether it is drawn and then for its tooltip, and the pool's
        /// ActiveEntries property was looked up by name on every one of those calls.</summary>
        private List<WielderListHUDEntry> GetWielderListEntries()
        {
            int frame = Time.frameCount;
            if (_wielderListEntriesFrame == frame)
            {
                return _wielderListEntries;
            }

            _wielderListEntriesFrame = frame;
            _wielderListEntries = ReadWielderListEntries();
            return _wielderListEntries;
        }

        private List<WielderListHUDEntry> ReadWielderListEntries()
        {
            object pool = HudStateSettings != null && HudStateSettings.WielderList != null
                ? WielderListEntryPoolField.GetValue(HudStateSettings.WielderList)
                : null;
            if (pool == null)
            {
                return null;
            }

            if (!_wielderListActiveEntriesProbed)
            {
                _wielderListActiveEntriesProbed = true;
                _wielderListActiveEntriesProperty = AccessTools.Property(pool.GetType(), "ActiveEntries");
            }

            return _wielderListActiveEntriesProperty != null
                ? _wielderListActiveEntriesProperty.GetValue(pool, null) as List<WielderListHUDEntry>
                : null;
        }

        private Selectable GetWielderListSelectable(WielderListHUDEntry entry)
        {
            if (entry == null)
            {
                return null;
            }

            try
            {
                return entry.Commander != null && entry.Commander.IsAlive
                    ? entry.GetAliveSelectable()
                    : entry.GetDeadSelectable();
            }
            catch (Exception exception)
            {
                LogFailureOnce("reading a wielder row's selectable", exception);
                return null;
            }
        }

        private static UIButton GetWielderListButton(WielderListHUDEntry entry)
        {
            return entry != null && WielderListEntryButtonField != null
                ? WielderListEntryButtonField.GetValue(entry) as UIButton
                : null;
        }

        private void RefreshWielderListEntryTooltip(WielderListHUDEntry entry)
        {
            if (entry == null || entry.Commander == null || WielderListEntryRefreshTooltipMethod == null)
            {
                return;
            }

            try
            {
                WielderListEntryRefreshTooltipMethod.Invoke(entry, null);
            }
            catch (Exception exception)
            {
                LogFailureOnce("refreshing a wielder row's tooltip", exception);
            }
        }

        private void RefreshTownListEntryTooltip(TownListHUDEntry entry)
        {
            if (entry == null || entry.Town == null || TownListEntryRefreshTooltipMethod == null)
            {
                return;
            }

            try
            {
                TownListEntryRefreshTooltipMethod.Invoke(entry, null);
            }
            catch (Exception exception)
            {
                LogFailureOnce("refreshing a town row's tooltip", exception);
            }
        }

        private int GetTeamQueueEntryCount()
        {
            List<TeamQueueEntryBehaviour> entries = Reflect.Get<List<TeamQueueEntryBehaviour>>(TeamQueueHud, TeamQueueEntriesField);
            return entries != null ? entries.Count : 0;
        }

        private TeamQueueEntryBehaviour GetTeamQueueEntry(int index)
        {
            List<TeamQueueEntryBehaviour> entries = Reflect.Get<List<TeamQueueEntryBehaviour>>(TeamQueueHud, TeamQueueEntriesField);
            return entries != null && index >= 0 && index < entries.Count ? entries[index] : null;
        }
    }

    /// <summary>The five states a turn-order entry draws as icons
    /// (<c>TeamQueueEntryBehaviour.TeamQueueState</c>); None when the game draws none.</summary>
    public enum TeamQueueEntryState
    {
        None,
        Active,
        Ready,
        Waiting,
        Battle,
        Dead,
    }
}
