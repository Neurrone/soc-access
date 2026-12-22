using BepInEx;
using System;
using System.Collections;
using BepInEx.Logging;
using SongsOfConquestAccess.Loader;
using HarmonyLib;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Buffers;
using SongsOfConquestAccess.Dev;
using SongsOfConquestAccess.Events;
using SongsOfConquestAccess.Input;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess
{
    public sealed class SocAccessMod
    {
        public const string PluginGuid = "songs.of.conquest.access";
        public const string PluginName = "Songs of Conquest Access";

        [ModOwned("the mod itself")]
        public static SocAccessMod Instance { get; private set; }

        private readonly ModHost _host;
        [ModOwned("the mod's log")]
        private ManualLogSource Logger;

        public SocAccessMod(ModHost host)
        {
            _host = host;
        }

        /// <summary>Whether the loader is running the dev server, for the dev-only patches.</summary>
        public bool DevServerUp
        {
            get { return _host != null && _host.DevServerUp; }
        }

        public Coroutine StartCoroutine(IEnumerator routine)
        {
            return _host.StartCoroutine(routine);
        }

        [ModOwned("the mod's patches")]
        private Harmony _harmony;
        [ModOwned("the screen reader backend")]
        private SpeechService _speechService;
        [ModOwned("the spatial system voice")]
        private SpatialVoice _spatialVoice;
        [ModOwned("the mod's event wiring")]
        private SpeechEventAnnouncer _speechEventAnnouncer;
        [ModOwned("the mod's event wiring")]
        private BufferEventRecorder _bufferEventRecorder;
        [ModOwned("the review buffers; what they hold is judged at ReviewBufferManager")]
        private ReviewBufferManager _reviewBufferManager;
        [ModOwned("the review buffer keys")]
        private ReviewBufferController _reviewBufferController;
        [ModOwned("the mod's screen stack")]
        private ScreenManager _screenManager;
        [ModOwned("the one navigator; what it keeps is judged at GraphNavigator")]
        private GraphNavigator _navigator;
        [ModOwned("the keys the person is pressing")]
        private AccessibilityInputRouter _inputRouter;
        [ModOwned("the game's localization handler, re-read every frame")]
        private ILocalizationHandler _localizationHandler;
        [ModOwned("the dev server's routes")]
        private ModRoutes _modRoutes;
        [ModOwned("whether the screen reader came up")]
        private bool _speechAvailable;
        [ModOwned("the ready line, said once per load")]
        private bool _announcedReady;
        [ModOwned("a warning logged once")]
        private bool _reportedLocalizationUnavailable;
        // Whose game the mod is describing, read from the game at the top of every frame
        // (adapter-lifetime-plan.md, Phase 7), and the stores keyed on it.
        [ModOwned("the reader of the context")]
        private Adapters.GameContextReader _contextReader;
        [ModOwned("the context itself, read from the game every frame")]
        private GameContext _context = GameContext.None;
        [ModOwned("the stores; what each holds is keyed on the context")]
        private ContextScopes _scopes;
        [ModOwned("the person's switch for the whole mod")]
        private bool _enabled;
        [ModOwned("the person's switch for the whole mod")]
        private bool _toggleRequested;

        /// <summary>Whether the mod is on. Off, only the speech, the translations, the dev server's
        /// routes and the key that turns it back on are left (<see cref="RequestToggle"/>).</summary>
        public bool Enabled
        {
            get { return _enabled; }
        }

        public void Start()
        {
            Instance = this;
            Logger = BepInEx.Logging.Logger.CreateLogSource("SongsOfConquestAccess");
            Logger.LogInfo("Accessibility mod starting");
            ModSettings.Bind(_host.Config);
            _speechService = new SpeechService(Logger);
            _speechAvailable = _speechService.Initialize();
            Logger.LogInfo("Speech initialization result: " + _speechAvailable);
            Dev.GameMute.Initialize(_host.MuteSpeech);
            SpeechPipeline.Initialize(_speechService);
            // The spatial voice comes up whether or not its setting is on, so the Speech tab can list
            // its voices and preview it; its own backend renders on a worker of its own.
            _spatialVoice = new SpatialVoice(Logger);
            _spatialVoice.Start();
            SpeechPipeline.UseSpatialVoice(_spatialVoice);
            _inputRouter = new AccessibilityInputRouter();
            // Before the ready line, so /speech carries it: the routes install the speech tap.
            // Only when the server is actually listening: a player's install would otherwise pay
            // for two speech rings that nothing can read, as DynamicAssemblyTypesPatches does.
            if (DevServerUp)
            {
                _modRoutes = new ModRoutes(_host, _inputRouter, this);
                _modRoutes.Register();
            }
            Enable();
            AttachLocalizationHandler();
            TryAnnounceReady();
            _host.SetUpdateHandler(Update);
        }

        /// <summary>Everything the mod does to the game and reads from it. Undone whole by
        /// <see cref="Disable"/>, so the two can follow each other within one load.</summary>
        private void Enable()
        {
            _enabled = true;
            _reviewBufferManager = new ReviewBufferManager(
                () => ForBattle<BattleCombatEvents>()?.Buffer,
                () => ForPlayerNow<PlayerNotifications>()?.Buffer,
                () => ForPlayerNow<PlayerLastSpoken>()?.Buffer);
            _reviewBufferController = new ReviewBufferController(_reviewBufferManager);
            _contextReader = new Adapters.GameContextReader();
            _scopes = new ContextScopes();
            _speechEventAnnouncer = new SpeechEventAnnouncer();
            _speechEventAnnouncer.Attach();
            _bufferEventRecorder = new BufferEventRecorder(_reviewBufferManager);
            _bufferEventRecorder.Attach();
            GraphNavigator.InstallWiring();
            _navigator = new GraphNavigator();
            // The blocker is bound in the project container, which outlives every scene; the source
            // finds it once the container exists and the adapter is built once for it.
            AdaptedSource<SongsOfConquest.Client.Menu.IProjectUIBlocker, Adapters.ProjectUiBlocker> uiBlocker =
                new AdaptedSource<SongsOfConquest.Client.Menu.IProjectUIBlocker, Adapters.ProjectUiBlocker>(
                    ScreenSource<SongsOfConquest.Client.Menu.IProjectUIBlocker>.FromProject(),
                    blocker => new Adapters.ProjectUiBlocker(blocker));
            _screenManager = new ScreenManager(
                _navigator,
                _reviewBufferManager,
                _reviewBufferController,
                () =>
                {
                    Adapters.ProjectUiBlocker current = uiBlocker.Current;
                    return current != null && current.IsShowing;
                });
            RegisterScreens(_screenManager);
            // One door for every drawn entry; the manager itself gains nothing.
            Adapters.ModOptionsEntries.Open = OpenModOptions;
            _inputRouter.RouteTo(_screenManager);
            _navigator.TypedCharacters = _inputRouter.TakeTypedCharacters;
            // Warn, both ways, when a mod gesture and a game hotkey land on the same chord. Reads the
            // game's own input manager; a Stop step drops the subscription.
            ModKeybindConflicts.Start();
            _harmony = new Harmony(PluginGuid + "." + Guid.NewGuid());
            try
            {
                Logger.LogInfo("Applying Harmony patches");
                _harmony.PatchAll(typeof(ChatPatches).Assembly);
                Logger.LogInfo("Harmony patches applied");
            }
            catch (System.Exception exception)
            {
                Logger.LogError("Harmony patching failed: " + exception);
                throw;
            }
            // The mod's drawn entries are put back before the first tick: a hot reload has just
            // destroyed the old load's, and a screen that lists them builds on the next frame.
            Adapters.ModOptionsEntries.Tick();
        }

        public void Stop()
        {
            // First, so a mod being torn down stops answering for state that is going away.
            Step("dev routes", () => _modRoutes?.Unregister());
            _modRoutes = null;
            Step("update handler", () => _host.SetUpdateHandler(null));
            // The route table is not dropped here: the loader drops it itself the moment Stop
            // returns, on every path that reaches Stop at all, and a mod that threw halfway must
            // not leave routes standing either.
            Disable();
            Step("input", () => _inputRouter?.Dispose());
            _inputRouter = null;
            Step("localization events", () =>
            {
                if (_localizationHandler != null)
                    _localizationHandler.OnLanguageChanged -= HandleLanguageChanged;
            });
            _localizationHandler = null;
            Step("translations", ModTranslationLoader.Reset);
            Step("spatial voice", () => _spatialVoice?.Dispose());
            _spatialVoice = null;
            Step("spatial voice audio", SpatialVoicePlayer.DisposeAll);
            Step("speech pipeline", SpeechPipeline.Shutdown);
            Step("speech service", () => _speechService?.Dispose());
            _speechService = null;
            // Delegates over this assembly's logger, on a static the Mac speech code reads.
            Step("speech log seam", Speech.Mac.Log.Reset);
            Step("settings", ModSettings.Reset);
            if (Instance == this)
            {
                Instance = null;
            }
            Step("log source", () =>
            {
                if (Logger == null) return;
                BepInEx.Logging.Logger.Sources.Remove(Logger);
                Logger.Dispose();
            });
            Logger = null;
        }

        /// <summary>Take the mod off the game: the patches, the screens and what they drew or attached,
        /// the sounds, the event wiring. A no-op while the mod is already off. What is left is what
        /// <see cref="Start"/> brought up before <see cref="Enable"/>.</summary>
        private void Disable()
        {
            if (!_enabled)
            {
                return;
            }

            _enabled = false;
            _inputRouter?.RouteTo(null);
            Step("coroutines", _host.StopAllCoroutines);
            Step("mod options entries", Adapters.ModOptionsEntries.Remove);
            Step("mod dialogs", UI.ModDialog.CloseAll);
            Step("screens", () => _screenManager?.Shutdown());
            Step("drop list", Screens.DropListScreen.Reset);
            Step("button text", Adapters.MenuButtonTextUtility.Reset);
            Step("text editor", UI.GameTextEditor.Reset);
            Step("graph navigator", () =>
            {
                _navigator?.Attach(null);
                GraphNavigator.ResetWiring();
            });
            _navigator = null;
            Step("pointer hover", UI.PointerHover.Release);
            Step("beacon audio", AdventureBeaconAudio.DisposeAll);
            Step("synth audio", SynthCuePlayer.DisposeAll);
            Step("sweep audio", SweepPlayer.DisposeAll);
            Step("Harmony", () => _harmony?.UnpatchSelf());
            _harmony = null;
            Step("keybind conflicts", ModKeybindConflicts.Stop);
            Step("battlefield descriptions", Battlefields.BattlefieldDescriptions.Reset);
            _screenManager = null;
            Step("story camera", StoryCameraFocusPatches.Reset);
            Step("combat adapter", Adapters.CombatAdapter.Reset);
            Step("chat", Screens.ChatSource.Reset);
            Step("tooltips", TooltipPatches.Reset);
            Step("community maps keys", CommunityMapsFiveDigitInputDuplicateKeyPatches.Reset);
            Step("buffer recorder", () => _bufferEventRecorder?.Detach());
            _bufferEventRecorder = null;
            Step("speech announcer", () => _speechEventAnnouncer?.Detach());
            _speechEventAnnouncer = null;
            Step("event bus", AccessibilityEventBus.Reset);
            _reviewBufferController = null;
            _reviewBufferManager = null;
            Step("context scopes", () => _scopes?.Reset());
            _scopes = null;
            _contextReader = null;
            _context = GameContext.None;
            Step("bookmarks", Bookmarks.AdventureBookmarkStore.Reset);
        }

        /// <summary>Turn the mod off, or back on, at the end of this frame: the key that asks is handled
        /// inside the input system's own dispatch, where the mod's parts cannot be taken down.</summary>
        public void RequestToggle()
        {
            _toggleRequested = true;
        }

        private void Toggle()
        {
            _toggleRequested = false;
            if (_enabled)
            {
                Disable();
                // The control the mod had selected would still answer the game's Enter.
                Step("selection", Adapters.NativeSelectionUtility.Clear);
                SpeechPipeline.StopSpatialVoice();
            }
            else
            {
                try
                {
                    Enable();
                }
                catch (Exception exception)
                {
                    Logger.LogError("Turning the mod on failed: " + exception);
                    Disable();
                }
            }

            string message = ModText.Get(_enabled ? ModStrings.UI.ModEnabled : ModStrings.UI.ModDisabled);
            SpeechPipeline.Output(new SpeechRequest(message, interrupt: true));
            Logger.LogInfo(message);
        }

        private void Step(string name, Action action)
        {
            // Logged before it runs: a quit that stops responding leaves the step it stalled in as
            // the last line of the log (2026-09-07, a hang on quit with no stack to take).
            _host.LogInfo("Mod stop: " + name);
            try { action(); }
            catch (Exception exception)
            {
                _host.LogError("Mod stop: " + name + " failed: " + exception);
            }
        }

        /// <summary>
        /// EVERY SCREEN THE MOD KNOWS ABOUT, registered once and polled from here on
        /// (<see cref="ScreenManager"/>). Order matters only within a layer: a screen registered
        /// later covers one registered earlier on the same number, which is how combat sits above the
        /// adventure map. The layers themselves are in <c>screens/README.md</c>.
        /// </summary>
        private static void RegisterScreens(ScreenManager screens)
        {
            screens.Register(new MainMenuScreen());
            screens.Register(new ChangelogScreen());
            screens.Register(new CreditsScreen());
            screens.Register(new DlcMenuScreen());
            screens.Register(new CampaignMenuScreen());
            screens.Register(new TaleSelectScreen());
            screens.Register(new CustomCampaignSelectScreen());
            screens.Register(new CampaignMapSelectScreen());
            screens.Register(new OnlineGameListScreen());
            screens.Register(new OnlineHostGameScreen());
            screens.Register(new CommunityMapsHomeScreen());
            screens.Register(new CommunityMapsCollectionScreen());
            screens.Register(new CommunityMapsDetailsScreen());
            screens.Register(new CommunityMapsSearchResultsScreen());
            screens.Register(new CommunityMapsSearchFilterScreen());
            screens.Register(new CommunityMapsModalScreen());
            screens.Register(new AdventureLobbyMapTypeScreen());
            screens.Register(new AdventureLobbyMapSelectScreen());
            screens.Register(new AdventureLobbyChallengeMapSelectScreen());
            screens.Register(new AdventureLobbyRandomLayoutScreen());
            screens.Register(new AdventureLobbyPlayersScreen());
            screens.Register(new AdventureLobbyGameSettingsScreen());
            screens.Register(new AdventureLobbyPlayerSettingsScreen());
            screens.Register(new AdventureLobbyInviteProvidersScreen());
            screens.Register(new AdventureLobbyIconDropdownScreen());
            screens.Register(new PlatformUserMenuScreen());

            screens.Register(new AdventureMapScreen());
            // After the map, so the battlefield covers it on the layer they share.
            screens.Register(new CombatScreen());
            screens.Register(new PreBattleMenuScreen());

            screens.Register(new MapEntityMiniMenuScreen());
            screens.Register(new AdventurePlayerMenuScreen());
            screens.Register(new OwnedEntitiesScreen());
            screens.Register(new TroopOverviewScreen());
            screens.Register(new MarketplaceScreen());
            screens.Register(new ArtifactMarketScreen());
            screens.Register(new TradingScreen());
            screens.Register(new SettlementScreen());
            screens.Register(new DefenceMenuScreen());
            screens.Register(new GiftTownPopupScreen());
            screens.Register(new SendResourcePopupScreen());
            screens.Register(new DraftTroopsScreen());
            screens.Register(new UpgradeTroopsScreen());
            screens.Register(new RallyPointScreen());
            screens.Register(new BuildMenuScreen());
            screens.Register(new ResearchScreen());
            screens.Register(new PurchaseWielderScreen());
            screens.Register(new CommanderSheetScreen());
            screens.Register(new SpellbookScreen());
            screens.Register(new PostBattleResultScreen());
            screens.Register(new BattleResultBannerScreen());
            screens.Register(new ClaimMenuScreen());
            screens.Register(new HandOverPopupScreen());
            screens.Register(new DisconnectMenuScreen());
            screens.Register(new MultiplayerSettingsScreen());
            screens.Register(new WorldChoiceMenuScreen());
            screens.Register(new WorldConfirmMenuScreen());
            screens.Register(new HostileJoinMenuScreen());
            screens.Register(new LevelUpScreen());
            screens.Register(new PlayerStatsScreen());
            screens.Register(new PostAdventureResultScreen());
            screens.Register(new PostAdventureStatsScreen());
            screens.Register(new MoveTroopPopupScreen());
            screens.Register(new TutorialSlideshowScreen());
            screens.Register(new TutorialSimpleScreen());
            screens.Register(new ChatScreen());

            screens.Register(new PauseMenuScreen());
            screens.Register(new OptionsScreen());
            screens.Register(new SaveLoadGameScreen());
            screens.Register(new CodexScreen());
            screens.Register(new ReportPlayerScreen());
            screens.Register(new BlockingMessageScreen());

            screens.Register(new MessageDialogScreen());
            screens.Register(new BugReportScreen());
            screens.Register(new QuitToDesktopPopupScreen());
            screens.Register(new SwitchVersionPopupScreen());
            screens.Register(new StoryTextScreen());
            screens.Register(new LoadingCompleteScreen());

            // Children: pushed by the page that opens them rather than polled, and registered so the
            // dev server can name them and so their state survives the mod's load.
            screens.Register(new ModOptionsScreen());
            screens.Register(new DropListScreen());
            screens.Register(new CommandListScreen());
        }

        /// <summary>Open the mod's own options. The drawn entries of
        /// <see cref="Adapters.ModOptionsEntries"/> come here, so one place decides what "mod
        /// options" means.</summary>
        public bool OpenModOptions()
        {
            return ModOptionsScreen.Open();
        }

        private void Update()
        {
            Dev.GameMute.Tick();
            AttachLocalizationHandler();
            if (_enabled)
            {
                UpdateScreens();
            }

            _inputRouter?.Update();
            if (_toggleRequested)
            {
                Toggle();
            }

            // Last, after everything this frame had to say: a backend that paces its own speech
            // (the macOS system voice) plays what the frame queued and starts the next render.
            SpeechPipeline.Update();
        }

        private void UpdateScreens()
        {
            // The game's input manager is built by its first scene, long after the mod is loaded, so
            // the keybind warning asks for it here until it has one.
            ModKeybindConflicts.Tick();
            Adapters.ModOptionsEntries.Tick();
            // Whose game it is, before any screen reads it: every slot that keys on the player, and
            // every store, is compared against this frame's context.
            ReadContext();
            // Who the player is on, then the keys: every screen resolves its own menu from the game
            // inside the tick, so a page the game has just put up is focused before any key reaches
            // it.
            _screenManager?.Tick();
            // The turn timers speak from here, not from a screen, so their warnings go on under any
            // page open over the map (multiplayer-plan.md A4).
            TurnTimerAnnouncer.Tick(_screenManager);
            // So do the other players in the lobby (who comes and goes, what they choose, their ready
            // marks), under the chat or a settings page.
            LobbyPlayerAnnouncer.Tick(_screenManager);
            LobbyReadyAnnouncer.Tick(_screenManager);
            // And the other players' turn ends on the map.
            TurnEndAnnouncer.Tick(_screenManager);
        }

        /// <summary>Whose game the mod is describing this frame: read from the game once, at the top of
        /// the frame, and compared by value (<see cref="GameContext"/>). <see cref="GameContext.None"/>
        /// before the first frame and after <see cref="Stop"/>.</summary>
        public GameContext Context
        {
            get { return _context; }
        }

        /// <summary>The reader of the context, for a handler inside the game's own dispatch that asks
        /// whether the frame's context still says what the game says now.</summary>
        public Adapters.GameContextReader ContextReader
        {
            get { return _contextReader; }
        }

        /// <summary>The stores keyed on the context: one entry per game and team, one per battle.</summary>
        public ContextScopes Scopes
        {
            get { return _scopes; }
        }

        /// <summary>The current player's entry of type <typeparamref name="T"/>, or null when no game is
        /// readable (<see cref="PlayerScope{T}"/>).</summary>
        public T ForPlayer<T>() where T : class, new()
        {
            return _scopes != null ? _scopes.Player<T>().For(_context) : null;
        }

        /// <summary>
        /// The entry of type <typeparamref name="T"/> of the player the game names NOW, which is the
        /// frame's context except inside the game's own turn dispatch, before the next frame's context
        /// is read: what the dispatch says for the incoming player (a notification raised as their turn
        /// starts) is kept in their buffer, not the outgoing player's (seen 2026-12-12: the survivor's
        /// "Updated Objective" landed in the store of the player defeated during the AI's turn). For
        /// the review buffers, which record a line as it is said.
        /// </summary>
        public T ForPlayerNow<T>() where T : class, new()
        {
            if (_scopes == null)
            {
                return null;
            }

            GameContext context = _context;
            SongsOfConquest.Client.Gamestate.IClientAdventureFacade game = context.Game as SongsOfConquest.Client.Gamestate.IClientAdventureFacade;
            if (game != null && _contextReader != null)
            {
                int team = _contextReader.TeamOf(game);
                if (team != context.Team)
                {
                    context = context.With(game, team, context.Turn, context.Battle, context.BattleSide);
                }
            }

            return _scopes.Player<T>().For(context);
        }

        /// <summary>The current battle's entry of type <typeparamref name="T"/>, or null outside a
        /// battle (<see cref="BattleScope{T}"/>).</summary>
        public T ForBattle<T>() where T : class, new()
        {
            return _scopes != null ? _scopes.Battle<T>().For(_context) : null;
        }

        private void ReadContext()
        {
            if (_contextReader == null)
            {
                return;
            }

            GameContext next = _contextReader.Read(_context);
            if (ReferenceEquals(next, _context))
            {
                return;
            }

            _context = next;
            _scopes?.Observe(next);
        }

        /// <summary>Whether the speech backend came up. Reported by GET /status, where a silent
        /// run is otherwise indistinguishable from a mod that has nothing to say.</summary>
        public bool SpeechAvailable
        {
            get { return _speechAvailable; }
        }

        public AccessibilityInputRouter InputRouter
        {
            get { return _inputRouter; }
        }

        public ScreenManager ScreenManager
        {
            get { return _screenManager; }
        }

        /// <summary>The one navigator every graph screen is driven by (screens/GraphScreen.cs).</summary>
        public GraphNavigator Navigator
        {
            get { return _navigator; }
        }

        public ReviewBufferManager ReviewBuffers
        {
            get { return _reviewBufferManager; }
        }

        public void LogInfo(string message)
        {
            Logger.LogInfo(message);
        }

        public void LogWarning(string message)
        {
            Logger.LogWarning(message);
        }

        private void AttachLocalizationHandler()
        {
            ILocalizationHandler localizationHandler = GlobalLocalizationVariables.LocalizationHandler;
            if (ReferenceEquals(_localizationHandler, localizationHandler))
            {
                return;
            }

            if (_localizationHandler != null)
            {
                _localizationHandler.OnLanguageChanged -= HandleLanguageChanged;
                _localizationHandler = null;
            }

            if (localizationHandler == null)
            {
                if (!_reportedLocalizationUnavailable)
                {
                    Logger.LogWarning("Game localization handler is not available; using mod string fallbacks");
                    _reportedLocalizationUnavailable = true;
                }

                ModTranslationLoader.Reset();
                return;
            }

            _reportedLocalizationUnavailable = false;
            _localizationHandler = localizationHandler;
            ModTranslationLoader.LoadCurrentLanguage(_localizationHandler);
            _localizationHandler.OnLanguageChanged -= HandleLanguageChanged;
            _localizationHandler.OnLanguageChanged += HandleLanguageChanged;
        }

        private void HandleLanguageChanged()
        {
            ModTranslationLoader.LoadCurrentLanguage(_localizationHandler);
        }

        private void TryAnnounceReady()
        {
            if (_announcedReady || _speechService == null)
            {
                return;
            }

            string message = ModText.Get(ModStrings.UI.ModReady, ModEntry.ModVersion);
            SpeechPipeline.Output(new SpeechRequest(message, interrupt: true));
            _announcedReady = true;
            Logger.LogInfo(message);
        }

    }
}
