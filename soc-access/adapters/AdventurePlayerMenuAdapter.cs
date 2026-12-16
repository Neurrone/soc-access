using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SongsOfConquest.Client;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.Adventure.UI;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Ai;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquest.Common.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace SongsOfConquestAccess.Adapters
{
    public sealed class AdventurePlayerMenuAdapter : IPresent
    {
        private static readonly FieldInfo AdventureFacadeField =
            AccessTools.Field(typeof(AdventurePlayerMenu), "_adventureFacade");
        private static readonly FieldInfo AsyncField = AccessTools.Field(typeof(AdventurePlayerMenu), "_async");
        private static readonly FieldInfo AllyHeaderField =
            AccessTools.Field(typeof(AdventurePlayerMenu), "_allyHeader");
        private static readonly FieldInfo EnemyHeaderField =
            AccessTools.Field(typeof(AdventurePlayerMenu), "_enemyHeader");

        private readonly AdventurePlayerMenu _menu;
        private readonly IClientAdventureFacade _facade;
        private readonly ILocalizationHandler _localization;

        // Which mesh draws the title, and which mesh each caption hangs on: fixed for the menu's
        // life, and finding either walked the whole page. The TEXT is still read live off the mesh.
        private UITextMesh _titleText;
        // The rows the menu draws, walked at most once a frame: the build asks for the players and
        // each row's readout asks the adapter again. Keyed on the frame rather than held, because
        // the rows are instantiated per player and a menu reopened for a new game draws new ones.
        private readonly FrameSweep<AdventurePlayerMenuEntry> _entries =
            new FrameSweep<AdventurePlayerMenuEntry>("adventure player menu rows", inactiveToo: false);

        private readonly Dictionary<FieldInfo, UITextMesh> _captionTexts = new Dictionary<FieldInfo, UITextMesh>();
        private readonly Dictionary<FieldInfo, Transform> _captionRoots = new Dictionary<FieldInfo, Transform>();

        public AdventurePlayerMenuAdapter(AdventurePlayerMenu menu)
        {
            _menu = menu;
            _facade = Reflect.Get<IClientAdventureFacade>(menu, AdventureFacadeField);
            _localization = GlobalLocalizationVariables.LocalizationHandler;
        }

        public AdventurePlayerMenu Source
        {
            get { return _menu; }
        }

        /// <summary>The menu's own per-opening token, the subject the screen's slot is keyed on
        /// (adapter-lifetime-plan.md): <c>Show</c> assigns a fresh <c>Async</c> and <c>Hide</c>
        /// clears it, so it moves with every opening, a Hide and a Show inside one frame included.
        /// Show refuses to redraw while that object is still uncompleted. One field read.</summary>
        public static object OpeningOf(AdventurePlayerMenu menu)
        {
            return Reflect.Get<object>(menu, AsyncField);
        }

        public bool IsPresent()
        {
            return _menu != null
                && GameObjects.IsLiveSceneObject(((Component)_menu).gameObject)
                && ((Component)_menu).gameObject.activeInHierarchy;
        }

        public string Title
        {
            get { return GetTitle(); }
        }

        /// <summary>The caption the menu draws over the rows of the local player's own partnership,
        /// drawn only while there is one ("Allies").</summary>
        public CaptionItem AllyCaption
        {
            get { return GetCaption(AllyHeaderField); }
        }

        /// <summary>The caption the menu draws over the rest of the rows ("Enemies"), drawn under the
        /// same condition as the ally caption.</summary>
        public CaptionItem EnemyCaption
        {
            get { return GetCaption(EnemyHeaderField); }
        }

        public IReadOnlyList<PlayerItem> GetPlayers()
        {
            List<PlayerItem> players = new List<PlayerItem>();
            if (!IsPresent())
            {
                return players;
            }

            AdventurePlayerMenuEntry[] entries = _entries.Under((Component)_menu);
            for (int i = 0; i < entries.Length; i++)
            {
                AdventurePlayerMenuEntry entry = entries[i];
                if (entry == null || !GameObjects.IsLiveSceneObject(((Component)entry).gameObject) || !((Component)entry).gameObject.activeInHierarchy)
                {
                    continue;
                }

                players.Add(new PlayerItem(this, entry, i));
            }

            return players;
        }

        public bool Close()
        {
            if (_menu == null)
            {
                return false;
            }

            _menu.Hide();
            return true;
        }

        public void HideNativeTooltip()
        {
            NativeTooltipUtility.HideTooltip();
        }

        private CaptionItem GetCaption(FieldInfo field)
        {
            UITextMesh text;
            Transform root;
            if (!_captionTexts.TryGetValue(field, out text))
            {
                GameObject header = Reflect.Get<GameObject>(_menu, field);
                if (header == null)
                {
                    return null;
                }

                // Once per caption field, kept in _captionTexts with the root it was found under,
                // and kept even where the header has no mesh at all: _allyHeader and _enemyHeader
                // are serialized GameObjects whose children are fixed, and the menu only toggles
                // them and reorders them among their siblings (decompiled
                // .../Adventure/AdventurePlayerMenu.cs:37-41,102-117), so the search cannot answer
                // differently later. The TEXT is still read live off the mesh below, which is what
                // a caption that has gone blank changes.
                text = header.GetComponentInChildren<UITextMesh>(includeInactive: true);
                root = header.transform;
                _captionTexts[field] = text;
                _captionRoots[field] = root;
            }
            else if (!_captionRoots.TryGetValue(field, out root))
            {
                root = null;
            }

            return root == null ? null : new CaptionItem(UITextMeshTextUtility.Spoken(text), root);
        }

        private string GetTitle()
        {
            string nativePlayers = SpokenText.Get(_localization, "Common/Players", string.Empty);

            // The mesh the title was found on last time, read live. Only a mesh that has stopped
            // saying anything sends the search over the whole page again.
            if (_titleText != null)
            {
                string kept = UITextMeshTextUtility.Spoken(_titleText);
                if (!string.IsNullOrWhiteSpace(kept))
                {
                    return kept;
                }
            }

            if (_menu != null)
            {
                UITextMesh[] texts = ((Component)_menu).GetComponentsInChildren<UITextMesh>(includeInactive: false);
                for (int i = 0; i < texts.Length; i++)
                {
                    UITextMesh text = texts[i];
                    if (text == null || text.GetComponentInParent<AdventurePlayerMenuEntry>() != null)
                    {
                        continue;
                    }

                    string candidate = UITextMeshTextUtility.Spoken(text);
                    if (!string.IsNullOrWhiteSpace(candidate)
                        && !string.IsNullOrWhiteSpace(nativePlayers)
                        && string.Equals(candidate.Trim(), nativePlayers.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        _titleText = text;
                        return candidate;
                    }
                }

                for (int i = 0; i < texts.Length; i++)
                {
                    UITextMesh text = texts[i];
                    if (text == null || text.GetComponentInParent<AdventurePlayerMenuEntry>() != null)
                    {
                        continue;
                    }

                    string candidate = UITextMeshTextUtility.Spoken(text);
                    if (!string.IsNullOrWhiteSpace(candidate))
                    {
                        _titleText = text;
                        return candidate;
                    }
                }
            }

            return nativePlayers;
        }

        /// <summary>One of the two captions the menu draws over its rows. The game places them by
        /// SIBLING INDEX as it sorts the rows (<c>AdventurePlayerMenu.Show</c>), so the caption hands
        /// out the object it is drawn as and the caller reads its drawn top rather than assuming the
        /// ally caption comes first.</summary>
        public sealed class CaptionItem
        {
            public CaptionItem(string text, Component component)
            {
                Text = text ?? string.Empty;
                Component = component;
            }

            public string Text { get; private set; }

            public Component Component { get; private set; }

            public bool IsVisible
            {
                get
                {
                    return Component != null
                        && Component.gameObject != null
                        && Component.gameObject.activeInHierarchy;
                }
            }
        }

        public sealed class PlayerItem
        {
            private static readonly FieldInfo TeamField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_teamState");
            private static readonly FieldInfo NameTextField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_nameText");
            private static readonly FieldInfo NameButtonField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_nameButton");
            private static readonly FieldInfo ResourceButtonField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_resourceButton");
            private static readonly FieldInfo GoldAmountField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_goldAmount");
            private static readonly FieldInfo GoldIncomeField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_goldIncome");
            private static readonly FieldInfo StoneAmountField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_stoneAmount");
            private static readonly FieldInfo StoneIncomeField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_stoneIncome");
            private static readonly FieldInfo WoodAmountField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_woodAmount");
            private static readonly FieldInfo WoodIncomeField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_woodIncome");
            private static readonly FieldInfo WeaveAmountField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_weaveAmount");
            private static readonly FieldInfo WeaveIncomeField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_weaveIncome");
            private static readonly FieldInfo AmberAmountField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_amberAmount");
            private static readonly FieldInfo AmberIncomeField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_amberIncome");
            private static readonly FieldInfo OreAmountField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_oreAmount");
            private static readonly FieldInfo OreIncomeField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_oreIncome");
            private static readonly FieldInfo TownsButtonField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_townsButton");
            private static readonly FieldInfo NonAggressionPactButtonField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_nonAggressionPactButton");
            private static readonly FieldInfo SpectateBattleButtonField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_spectateBattleButton");
            private static readonly FieldInfo PartnershipIdField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_partnershipId");
            private static readonly FieldInfo AiContainerField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_aiContainer");
            private static readonly FieldInfo ScoreContainerField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_scoreContainer");
            private static readonly FieldInfo ScoreTextField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_scoreText");
            private static readonly FieldInfo NonAggressionPactInnerButtonField =
                AccessTools.Field(typeof(NonAggressionPactButton), "_button");
            private static readonly FieldInfo DeadContainerField =
                AccessTools.Field(typeof(AdventurePlayerMenuEntry), "_deadContainer");

            private readonly AdventurePlayerMenuAdapter _adapter;
            private readonly AdventurePlayerMenuEntry _entry;
            private readonly int _index;

            public PlayerItem(AdventurePlayerMenuAdapter adapter, AdventurePlayerMenuEntry entry, int index)
            {
                _adapter = adapter;
                _entry = entry;
                _index = index;
            }

            public int TeamId
            {
                get
                {
                    ITeamState team = Team;
                    return team != null ? team.Id : _index;
                }
            }

            /// <summary>The row the menu draws this player as.</summary>
            public Component Entry
            {
                get { return _entry as Component; }
            }

            /// <summary>The button the row draws over the name, which opens the platform user menu.
            /// The game leaves it non-interactable for the local player and for an AI.</summary>
            public Component NameButton
            {
                get { return Reflect.Get<UIButton>(_entry, NameButtonField) as Component; }
            }

            /// <summary>Whether the row draws the game's own dead marker.</summary>
            public bool IsDead
            {
                get
                {
                    GameObject container = Reflect.Get<GameObject>(_entry, DeadContainerField);
                    return container != null && container.activeInHierarchy;
                }
            }

            /// <summary>Every action button the row can draw, always in the same order so that a
            /// caller keying a control by its place in this list keeps that key on a row which draws
            /// fewer of them. An entry is null where the prefab has no such button, and one the game
            /// is not drawing answers false to <see cref="ActionItem.IsVisible"/>.</summary>
            public IReadOnlyList<ActionItem> Actions
            {
                get { return new[] { PlatformActions, NonAggressionPact, Resources, Towns, SpectateBattle }; }
            }

            public string Name
            {
                get { return UITextMeshTextUtility.Spoken(Reflect.Get<UITextMesh>(_entry, NameTextField)); }
            }

            public string TeamLabel
            {
                get
                {
                    string teamNumber = UITextMeshTextUtility.Spoken(Reflect.Get<UITextMesh>(_entry, PartnershipIdField));
                    return !string.IsNullOrWhiteSpace(teamNumber)
                        ? ModText.Get(ModStrings.Screens.TeamValue, teamNumber)
                        : string.Empty;
                }
            }

            public string ColorLabel
            {
                get
                {
                    ITeamState team = Team;
                    if (team == null)
                    {
                        return string.Empty;
                    }

                    TeamColor teamColor = TeamColorExtensions.GetTeamColorFromIndex(team.Color);
                    return TeamColorText.Get(teamColor);
                }
            }

            public string RelationLabel
            {
                get
                {
                    ITeamState team = Team;
                    IClientAdventureFacade facade = _adapter != null ? _adapter._facade : null;
                    if (team == null || facade == null || facade.Teams == null || team.Id == facade.Teams.LocalTeamInControlId)
                    {
                        return string.Empty;
                    }

                    return facade.Teams.IsInPartnership(facade.Teams.LocalTeamInControlId, team.Id)
                        ? ModText.Get(ModStrings.Spatial.Friendly)
                        : ModText.Get(ModStrings.Spatial.Enemy);
                }
            }

            public string AiLabel
            {
                get
                {
                    ITeamState team = Team;
                    GameObject container = Reflect.Get<GameObject>(_entry, AiContainerField);
                    if (team == null || team.AiMode == AiMode.Off || container == null || !container.activeInHierarchy)
                    {
                        return string.Empty;
                    }

                    string difficulty = SpokenLines.Clean(GameText.Get(_adapter != null ? _adapter._localization : null, "Common/AiMode/" + team.AiDifficulty, string.Empty));
                    return string.IsNullOrWhiteSpace(difficulty)
                        ? string.Empty
                        : ModText.Get(ModStrings.Screens.AiDifficulty, difficulty);
                }
            }

            public string ScoreText
            {
                get
                {
                    GameObject container = Reflect.Get<GameObject>(_entry, ScoreContainerField);
                    if (container == null || !container.activeInHierarchy)
                    {
                        return string.Empty;
                    }

                    return UITextMeshTextUtility.Spoken(Reflect.Get<UITextMesh>(_entry, ScoreTextField));
                }
            }

            public bool HasResourceSummary
            {
                get
                {
                    ITeamState team = Team;
                    IClientAdventureFacade facade = _adapter != null ? _adapter._facade : null;
                    return team != null
                        && facade != null
                        && facade.Teams != null
                        && team.IsAlive
                        && team.Id != facade.Teams.LocalTeamInControlId
                        && facade.Teams.IsInPartnership(facade.Teams.LocalTeamInControlId, team.Id);
                }
            }

            public string GetResourceName(ResourceType resourceType)
            {
                return ResourceCosts.Name(_adapter != null ? _adapter._localization : null, resourceType);
            }

            /// <summary>The amount the band draws beside a resource, empty where it draws none.</summary>
            public string GetResourceAmountSpoken(ResourceType resourceType)
            {
                return UITextMeshTextUtility.Spoken(GetResourceAmountText(resourceType));
            }

            /// <summary>The income the band draws under a resource, empty where it draws none.</summary>
            public string GetResourceIncomeSpoken(ResourceType resourceType)
            {
                UITextMesh income = GetResourceIncomeText(resourceType);
                return GameObjects.IsLive(income) ? UITextMeshTextUtility.Spoken(income) : string.Empty;
            }

            public void FocusResource(ResourceType resourceType)
            {
                Component component = GetResourceTooltipComponent(resourceType);
                if (component != null)
                {
                    NativeSelectionUtility.Select(component);
                }
            }

            public Tooltip GetResourceTooltip(ResourceType resourceType)
            {
                return Tooltip.ForComponent(GetResourceTooltipComponent(resourceType), _adapter != null ? _adapter._localization : null);
            }

            public Tooltip Tooltip
            {
                get { return Tooltip.ForComponent(GetPrimaryTooltipComponent(), _adapter != null ? _adapter._localization : null); }
            }

            public ActionItem PlatformActions
            {
                get
                {
                    UIButton button = Reflect.Get<UIButton>(_entry, NameButtonField);
                    return BuildAction(
                        ActionKind.PlatformActions,
                        button,
                        () => SpokenLines.Clean(GameText.Get(_adapter != null ? _adapter._localization : null, "Lobby/LobbyPlayerMenu/ShowPlayerActions", string.Empty)));
                }
            }

            public ActionItem Resources
            {
                get { return BuildAction(ActionKind.Resources, Reflect.Get<UIButton>(_entry, ResourceButtonField), null); }
            }

            public ActionItem Towns
            {
                get { return BuildAction(ActionKind.Towns, Reflect.Get<UIButton>(_entry, TownsButtonField), null); }
            }

            public ActionItem NonAggressionPact
            {
                get
                {
                    NonAggressionPactButton pactButton = Reflect.Get<NonAggressionPactButton>(_entry, NonAggressionPactButtonField);
                    UIButton button = pactButton != null
                        ? Reflect.Get<UIButton>(pactButton, NonAggressionPactInnerButtonField)
                        : null;
                    return BuildAction(
                        ActionKind.NonAggressionPact,
                        button,
                        () => SpokenLines.Clean(GameText.Get(_adapter != null ? _adapter._localization : null, "Adventure/NonAggressionPact/TooltipTitle", string.Empty)));
                }
            }

            public ActionItem SpectateBattle
            {
                get { return BuildAction(ActionKind.SpectateBattle, Reflect.Get<UIButton>(_entry, SpectateBattleButtonField), null); }
            }

            public void FocusNative()
            {
                if (_entry != null && _entry.Selectable != null)
                {
                    NativeSelectionUtility.Select(_entry.Selectable);
                    return;
                }

                Component component = GetPrimaryTooltipComponent();
                if (component != null)
                {
                    NativeSelectionUtility.Select(component);
                }
            }

            private ITeamState Team
            {
                get { return Reflect.Get<ITeamState>(_entry, TeamField); }
            }

            private UITextMesh GetResourceAmountText(ResourceType resourceType)
            {
                return Reflect.Get<UITextMesh>(_entry, GetResourceAmountField(resourceType));
            }

            private UITextMesh GetResourceIncomeText(ResourceType resourceType)
            {
                return Reflect.Get<UITextMesh>(_entry, GetResourceIncomeField(resourceType));
            }

            private Component GetResourceTooltipComponent(ResourceType resourceType)
            {
                UITextMesh amountText = GetResourceAmountText(resourceType);
                if (GameObjects.IsLive(amountText))
                {
                    return amountText as Component;
                }

                UITextMesh incomeText = GetResourceIncomeText(resourceType);
                return GameObjects.IsLive(incomeText) ? incomeText as Component : null;
            }

            private static FieldInfo GetResourceAmountField(ResourceType resourceType)
            {
                switch (resourceType)
                {
                    case ResourceType.Gold:
                        return GoldAmountField;
                    case ResourceType.Stone:
                        return StoneAmountField;
                    case ResourceType.Wood:
                        return WoodAmountField;
                    case ResourceType.Glimmerweave:
                        return WeaveAmountField;
                    case ResourceType.AncientAmber:
                        return AmberAmountField;
                    case ResourceType.CelestialOre:
                        return OreAmountField;
                    default:
                        return null;
                }
            }

            private static FieldInfo GetResourceIncomeField(ResourceType resourceType)
            {
                switch (resourceType)
                {
                    case ResourceType.Gold:
                        return GoldIncomeField;
                    case ResourceType.Stone:
                        return StoneIncomeField;
                    case ResourceType.Wood:
                        return WoodIncomeField;
                    case ResourceType.Glimmerweave:
                        return WeaveIncomeField;
                    case ResourceType.AncientAmber:
                        return AmberIncomeField;
                    case ResourceType.CelestialOre:
                        return OreIncomeField;
                    default:
                        return null;
                }
            }

            private ActionItem BuildAction(ActionKind kind, UIButton button, Func<string> fallbackLabel)
            {
                return button != null
                    ? new ActionItem(_adapter, kind, button, fallbackLabel)
                    : null;
            }

            private Component GetPrimaryTooltipComponent()
            {
                Component[] components =
                {
                    Reflect.Get<UIButton>(_entry, NameButtonField) as Component,
                    Reflect.Get<UIButton>(_entry, ResourceButtonField) as Component,
                    Reflect.Get<UIButton>(_entry, TownsButtonField) as Component,
                    Reflect.Get<UIButton>(_entry, SpectateBattleButtonField) as Component
                };

                for (int i = 0; i < components.Length; i++)
                {
                    UIButton button = components[i] as UIButton;
                    if (MenuButtonAdapterBase.IsButtonVisible(button))
                    {
                        return components[i];
                    }
                }

                return _entry as Component;
            }
        }

        /// <summary>The buttons a player's row can draw, one value per button the menu has.</summary>
        public enum ActionKind
        {
            PlatformActions,
            Resources,
            Towns,
            NonAggressionPact,
            SpectateBattle
        }

        public sealed class ActionItem
        {
            private readonly AdventurePlayerMenuAdapter _adapter;
            private readonly UIButton _button;
            private readonly Func<string> _fallbackLabel;

            public ActionItem(AdventurePlayerMenuAdapter adapter, ActionKind kind, UIButton button, Func<string> fallbackLabel)
            {
                _adapter = adapter;
                Kind = kind;
                _button = button;
                _fallbackLabel = fallbackLabel;
            }

            /// <summary>Which of the row's buttons this is.</summary>
            public ActionKind Kind { get; private set; }

            /// <summary>The button the game draws this action as.</summary>
            public Component Component
            {
                get { return _button as Component; }
            }

            public string Label
            {
                get
                {
                    // The name button draws the player's name, which does not say what it opens.
                    if (Kind == ActionKind.PlatformActions)
                    {
                        return _fallbackLabel != null ? _fallbackLabel() ?? string.Empty : string.Empty;
                    }

                    Tooltip tooltip = Tooltip;
                    if (tooltip != null && tooltip.TextLines.Count > 0)
                    {
                        return SpokenLines.Clean(tooltip.TextLines[0]);
                    }

                    string buttonText = MenuButtonTextUtility.GetStandardButtonLabel(_button);
                    if (!string.IsNullOrWhiteSpace(buttonText))
                    {
                        return buttonText;
                    }

                    return _fallbackLabel != null ? _fallbackLabel() ?? string.Empty : string.Empty;
                }
            }

            public bool IsVisible
            {
                get { return MenuButtonAdapterBase.IsButtonVisible(_button); }
            }

            public bool IsEnabled
            {
                get { return _button != null && _button.Interactable; }
            }

            public Tooltip Tooltip
            {
                get { return Tooltip.ForComponent(_button as Component, _adapter != null ? _adapter._localization : null); }
            }

            public void Focus()
            {
                NativeSelectionUtility.Select(_button);
            }

            public bool Activate()
            {
                return NativeSelectionUtility.Click(_button);
            }
        }
    }
}
