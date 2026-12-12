using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest.Client.Adventure.UI;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Localization;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The host's in-game multiplayer settings (<c>MultiplayerSettingsMenu</c>), opened by the button
    /// beside End Turn. Its rows are serialized fields of the menu rather than a factory's, so they
    /// are read one by one with <see cref="MenuRows"/>' per-row readers, in the order the menu draws
    /// them: the forced quick battle dropdown, the two online-only toggles (hidden in hot-seat, where
    /// <c>Show</c> sets them inactive), the turn-timer toggle and the seven time fields under it,
    /// whose container the game shows only while timers are on.
    ///
    /// The menu edits a copy of the map settings and sends it at the next round
    /// (<c>HandleNewRound</c>), and says so itself under its rows ("Settings will be applied next
    /// round"), which this reads as drawn.
    /// </summary>
    public sealed class MultiplayerSettings : IPresent
    {
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, CanvasGroup> TopCanvasGroupRef =
            AccessTools.FieldRefAccess<MultiplayerSettingsMenu, CanvasGroup>("_topCanvasGroup");
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, UIButton> CloseButtonRef =
            AccessTools.FieldRefAccess<MultiplayerSettingsMenu, UIButton>("_closeButton");
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, UITextMeshDropdown> QuickBattleRef =
            AccessTools.FieldRefAccess<MultiplayerSettingsMenu, UITextMeshDropdown>("_quickbattleDropdown");
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, UIToggle> HumanHostileRef =
            AccessTools.FieldRefAccess<MultiplayerSettingsMenu, UIToggle>("_humanHostileToggle");
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, UIToggle> SimTurnRef =
            AccessTools.FieldRefAccess<MultiplayerSettingsMenu, UIToggle>("_simTurnToggle");
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, UIToggle> TurnTimesRef =
            AccessTools.FieldRefAccess<MultiplayerSettingsMenu, UIToggle>("_turnTimesToggle");
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, ILocalizationHandler> LocalizationRef =
            AccessTools.FieldRefAccess<MultiplayerSettingsMenu, ILocalizationHandler>("_localizationHandler");

        // The seven time fields, in the order the timer container draws them.
        private static readonly AccessTools.FieldRef<MultiplayerSettingsMenu, UITimeInputField>[] TimeFields =
        {
            TimeField("_advTurnTimeBase"),
            TimeField("_advTurnTimePerCommander"),
            TimeField("_advTurnTimePerTown"),
            TimeField("_advTurnTimeMax"),
            TimeField("_advTurnTimeIfPreviouslyTimedOut"),
            TimeField("_battleTurnTimeTimeStandard"),
            TimeField("_battleTurnTimeIfPreviouslyTimedOut"),
        };

        private static AccessTools.FieldRef<MultiplayerSettingsMenu, UITimeInputField> TimeField(string name)
        {
            return AccessTools.FieldRefAccess<MultiplayerSettingsMenu, UITimeInputField>(name);
        }

        private readonly MultiplayerSettingsMenu _menu;
        private readonly CanvasGroup _topCanvasGroup;
        private readonly ILocalizationHandler _localization;
        private readonly List<MenuRow> _rows = new List<MenuRow>();

        // The window's title and the "applied next round" note, children of the menu's container
        // that no field of the menu holds. Found by name once: the prefab's layout does not change.
        private readonly UITextMesh _title;
        private readonly UITextMesh _appliedNote;

        public MultiplayerSettings(MultiplayerSettingsMenu menu)
        {
            _menu = menu;
            _topCanvasGroup = TopCanvasGroupRef(menu);
            _localization = LocalizationRef(menu);
            Close = MenuRows.Button("mp-settings-close", CloseButtonRef(menu), _localization);
            _title = FindText(menu, "Container/Title");
            _appliedNote = FindText(menu, "Container/ChangesAppliedText");

            MenuRowSettings settings = new MenuRowSettings { KeyPrefix = "mp-settings", Localization = _localization };
            UITextMeshDropdown quickBattle = QuickBattleRef(menu);
            if (quickBattle != null)
            {
                _rows.Add(MenuRows.Dropdown("mp-settings-quick-battle", quickBattle, settings));
            }

            AddToggle("mp-settings-human-hostiles", HumanHostileRef(menu), settings);
            AddToggle("mp-settings-simultaneous", SimTurnRef(menu), settings);
            AddToggle("mp-settings-turn-times", TurnTimesRef(menu), settings);
            for (int i = 0; i < TimeFields.Length; i++)
            {
                UITimeInputField field = TimeFields[i](menu);
                if (field != null)
                {
                    _rows.Add(MenuRows.TimeInput("mp-settings-time-" + i, field, settings));
                }
            }
        }

        private void AddToggle(string key, UIToggle toggle, MenuRowSettings settings)
        {
            if (toggle != null)
            {
                _rows.Add(MenuRows.Toggle(key, toggle, settings));
            }
        }

        private static UITextMesh FindText(MultiplayerSettingsMenu menu, string path)
        {
            Transform child = menu != null ? menu.transform.Find(path) : null;
            return child != null ? child.GetComponent<UITextMesh>() : null;
        }

        public object SourceKey
        {
            get { return _menu; }
        }

        /// <summary>Shown and faded in: <c>Show</c> activates the menu and fades its top canvas group
        /// from 0 to 1, and <c>Hide</c> deactivates it.</summary>
        public bool IsPresent()
        {
            return GameObjects.IsLive(_menu)
                && (_topCanvasGroup == null || _topCanvasGroup.alpha >= 0.99f);
        }

        /// <summary>The drawn title, "Multiplayer settings".</summary>
        public string Title
        {
            get { return _title != null ? UITextMeshTextUtility.Spoken(_title) : null; }
        }

        /// <summary>The drawn note under the rows, "Settings will be applied next round".</summary>
        public string AppliedNote
        {
            get { return GameObjects.IsLive(_appliedNote) ? UITextMeshTextUtility.Spoken(_appliedNote) : null; }
        }

        /// <summary>The same list every frame, so the form's nodes are built once.</summary>
        public IReadOnlyList<MenuRow> Rows
        {
            get { return _rows; }
        }

        /// <summary>The Close button; its click is the menu's own <c>Hide</c>.</summary>
        public MenuRowButton Close { get; private set; }
    }
}
