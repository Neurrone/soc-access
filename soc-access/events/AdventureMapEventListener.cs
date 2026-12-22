using System;
using System.Collections.Generic;
using Lavapotion.Networking;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Adventure;
using SongsOfConquest.Common;
using SongsOfConquest.Common.Details;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Gamestate.Facade;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Scopes;
using UnityEngine;
using Zenject;

namespace SongsOfConquestAccess.Events
{
    public sealed class AdventureMapEventListener
    {
        private readonly IClientAdventureFacade _facade;
        private readonly ISelectionHandler _selectionHandler;
        private readonly IHumanAdventureControllerFacade _humanAdventureControllerFacade;
        private readonly ILocalizationHandler _localizationHandler;
        private readonly IFogManager _fogManager;
        // The team in control's revealed list, asked for at every write (a PlayerScope entry).
        private readonly Func<AdventureMapRevealedRegistry> _revealedRegistry;
        // The new-round popup, if the game has built it: whether it waits for a confirm says whether
        // the game names the incoming player itself.
        private readonly Func<AdventureNewRoundPopup> _newRoundPopup;
        // Why the game refused the destination it just refused, asked of the map adapter.
        private readonly Func<NoPathReport> _explainNoPath;
        // What the team in control's own wielders and structures see: with an ally the fog shows what
        // the ally sees too, and only what the player's own side sees or uncovers is announced.
        private readonly AdventureOwnVision _ownVision;
        private IPlatformNameManager _platformNames;
        // The turn the map last saw in Update, and what was said for the turn that started since,
        // held until it next runs. Update runs only while the map is the top screen, so a hand-over
        // popup over it holds the incoming player's "Selected wielder" and "Revealed" until the
        // popup is confirmed (multiplayer-plan.md A1).
        private int _turnSeen;
        // The turn the last "Selected wielder" was published in, so a turn the game starts without a
        // selection change still names the incoming player's wielder (HandleNewTurn).
        private int _selectionTurn = -1;
        private readonly List<IAccessibilityEvent> _held = new List<IAccessibilityEvent>();
        private readonly HashSet<int> _knownLocalCommanderIds = new HashSet<int>();
        private readonly HashSet<int> _seenNonLocalCommanderIds = new HashSet<int>();
        private readonly List<int> _staleNonLocalCommanderIds = new List<int>();
        private bool _attached;
        // The team the last co-op withdrawal was taken from: the game sends it right before the
        // resources reach the ally, and that second response names only the ally.
        private int _coopSenderTeam = -1;
        // A change the game made while the context did not name the team the game names - inside the
        // game's own turn dispatch, before the next frame's context is read, or on a turn that is no
        // one's (GameContextReader.TeamOf) - was left alone; the next moment the two agree looks
        // at the whole map again for whoever holds it then.
        private bool _sweepOwed;

        // The memory used where no player is readable (no mod, no game): never a player's.
        private readonly DiscoveryMemory _noPlayerMemory = new DiscoveryMemory();

        // The memory of the frame it was asked for, so a sweep over every entity asks the store once.
        private DiscoveryMemory _memory;
        private int _memoryFrame = -1;

        public AdventureMapEventListener(
            IClientAdventureFacade facade,
            ISelectionHandler selectionHandler,
            IHumanAdventureControllerFacade humanAdventureControllerFacade,
            ILocalizationHandler localizationHandler,
            IFogManager fogManager,
            Func<AdventureMapRevealedRegistry> revealedRegistry = null,
            Func<AdventureNewRoundPopup> newRoundPopup = null,
            Func<NoPathReport> explainNoPath = null)
        {
            _facade = facade;
            _selectionHandler = selectionHandler;
            _humanAdventureControllerFacade = humanAdventureControllerFacade;
            _localizationHandler = localizationHandler;
            _fogManager = fogManager;
            _ownVision = new AdventureOwnVision(facade);
            _revealedRegistry = revealedRegistry;
            _newRoundPopup = newRoundPopup;
            _explainNoPath = explainNoPath;
        }

        /// <summary>Raised for every change the map listens to, before the listener decides whether the
        /// change is worth announcing. <see cref="Screens.AdventureMapScreen"/> hangs its cached cursor
        /// tile off it, so nothing the game changes under a still cursor is read from the cache.</summary>
        public Action OnMapChanged;

        public void Attach()
        {
            if (_attached)
            {
                return;
            }

            CaptureKnownLocalCommanders();

            if (_selectionHandler != null)
            {
                _selectionHandler.OnCommanderChanged =
                    (Action<CommanderChangedPayload>)Delegate.Combine(
                        _selectionHandler.OnCommanderChanged,
                        new Action<CommanderChangedPayload>(HandleCommanderChanged));
                _selectionHandler.OnMapEntityChanged =
                    (Action<MapEntityChangedPayload>)Delegate.Combine(
                        _selectionHandler.OnMapEntityChanged,
                        new Action<MapEntityChangedPayload>(HandleMapEntityChanged));
            }

            if (_humanAdventureControllerFacade != null)
            {
                _humanAdventureControllerFacade.OnDestinationSet =
                    (Action<int>)Delegate.Combine(
                        _humanAdventureControllerFacade.OnDestinationSet,
                        new Action<int>(HandleDestinationSet));
                _humanAdventureControllerFacade.OnDeniedMove =
                    (Action<DeniedMoveReason>)Delegate.Combine(
                        _humanAdventureControllerFacade.OnDeniedMove,
                        new Action<DeniedMoveReason>(HandleDeniedMove));
            }

            if (_facade != null && _facade.Commands != null)
            {
                _facade.Commands.OnCommand =
                    (Action<ICommandResponse>)Delegate.Combine(
                        _facade.Commands.OnCommand,
                        new Action<ICommandResponse>(HandleCommand));
                _facade.Commands.OnCommanderMoved =
                    (Action<OnCommanderMovedPayload>)Delegate.Combine(
                        _facade.Commands.OnCommanderMoved,
                        new Action<OnCommanderMovedPayload>(HandleCommanderMoved));
                _facade.Commands.OnCommanderTeleported =
                    (Action<TeleportCommanderCommand.Response>)Delegate.Combine(
                        _facade.Commands.OnCommanderTeleported,
                        new Action<TeleportCommanderCommand.Response>(HandleCommanderTeleported));
                _facade.Commands.OnMapEntityCreated =
                    (Action<int>)Delegate.Combine(
                        _facade.Commands.OnMapEntityCreated,
                        new Action<int>(HandleMapEntityCreated));
                _facade.Commands.OnNewTurn =
                    (Action<OnNewTurnPayload>)Delegate.Combine(
                        _facade.Commands.OnNewTurn,
                        new Action<OnNewTurnPayload>(HandleNewTurn));
            }

            _turnSeen = CurrentTurn();

            if (_fogManager != null)
            {
                _fogManager.onFogUpdated =
                    (Action)Delegate.Combine(
                        _fogManager.onFogUpdated,
                        new Action(HandleFogUpdated));
            }

            CaptureDiscoveryBaseline();
            _attached = true;
        }

        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            if (_selectionHandler != null)
            {
                _selectionHandler.OnCommanderChanged =
                    (Action<CommanderChangedPayload>)Delegate.Remove(
                        _selectionHandler.OnCommanderChanged,
                        new Action<CommanderChangedPayload>(HandleCommanderChanged));
                _selectionHandler.OnMapEntityChanged =
                    (Action<MapEntityChangedPayload>)Delegate.Remove(
                        _selectionHandler.OnMapEntityChanged,
                        new Action<MapEntityChangedPayload>(HandleMapEntityChanged));
            }

            if (_humanAdventureControllerFacade != null)
            {
                _humanAdventureControllerFacade.OnDestinationSet =
                    (Action<int>)Delegate.Remove(
                        _humanAdventureControllerFacade.OnDestinationSet,
                        new Action<int>(HandleDestinationSet));
                _humanAdventureControllerFacade.OnDeniedMove =
                    (Action<DeniedMoveReason>)Delegate.Remove(
                        _humanAdventureControllerFacade.OnDeniedMove,
                        new Action<DeniedMoveReason>(HandleDeniedMove));
            }

            if (_facade != null && _facade.Commands != null)
            {
                _facade.Commands.OnCommand =
                    (Action<ICommandResponse>)Delegate.Remove(
                        _facade.Commands.OnCommand,
                        new Action<ICommandResponse>(HandleCommand));
                _facade.Commands.OnCommanderMoved =
                    (Action<OnCommanderMovedPayload>)Delegate.Remove(
                        _facade.Commands.OnCommanderMoved,
                        new Action<OnCommanderMovedPayload>(HandleCommanderMoved));
                _facade.Commands.OnCommanderTeleported =
                    (Action<TeleportCommanderCommand.Response>)Delegate.Remove(
                        _facade.Commands.OnCommanderTeleported,
                        new Action<TeleportCommanderCommand.Response>(HandleCommanderTeleported));
                _facade.Commands.OnMapEntityCreated =
                    (Action<int>)Delegate.Remove(
                        _facade.Commands.OnMapEntityCreated,
                        new Action<int>(HandleMapEntityCreated));
                _facade.Commands.OnNewTurn =
                    (Action<OnNewTurnPayload>)Delegate.Remove(
                        _facade.Commands.OnNewTurn,
                        new Action<OnNewTurnPayload>(HandleNewTurn));
            }

            _held.Clear();

            if (_fogManager != null)
            {
                _fogManager.onFogUpdated =
                    (Action)Delegate.Remove(
                        _fogManager.onFogUpdated,
                        new Action(HandleFogUpdated));
            }

            // The player's memory is theirs, not this listener's: the next Attach takes it afresh.
            _knownLocalCommanderIds.Clear();
            OnMapChanged = null;
            _attached = false;
        }

        public void Update()
        {
            _turnSeen = CurrentTurn();
            if (_held.Count > 0)
            {
                IAccessibilityEvent[] held = _held.ToArray();
                _held.Clear();
                for (int i = 0; i < held.Length; i++)
                {
                    AccessibilityEventBus.Publish(held[i]);
                }
            }

            if (!ContextNamesTheGamesTeam())
            {
                return;
            }

            if (_sweepOwed)
            {
                SweepForDiscoveries();
                return;
            }

            EnsureDiscoveryBaseline();
            FlushPendingDiscoveriesIfReady();
        }

        /// <summary>
        /// Whether the memory the store hands out now is the one the game's own state names: the
        /// frame's context has the team the game has in control now. Not so inside the game's turn
        /// dispatch, which runs before the next frame's context is read, so the outgoing player's
        /// memory would take the incoming player's view; and not so on a turn that is no one's (an
        /// AI's turn in hot-seat), whose view is the last player's fog and belongs to no one at the
        /// keyboard. Where no game is readable the listener keeps its own memory, as before.
        /// </summary>
        private bool ContextNamesTheGamesTeam()
        {
            SocAccessMod mod = SocAccessMod.Instance;
            if (mod == null || GameContextReader.NamesThePlayerNow(mod.Context))
            {
                return true;
            }

            _sweepOwed = true;
            return false;
        }

        /// <summary>The whole map looked at again for whoever holds it, against their own memory,
        /// after changes that were left alone while the context was not theirs.</summary>
        private void SweepForDiscoveries()
        {
            _sweepOwed = false;
            EnsureDiscoveryBaseline();
            Memory.LastExplorationLength = GetLocalExplorationLength();
            bool added = AddKnownMapEntityDiscoveries();
            added = RefreshNonLocalCommanderVisibility(announceTransitions: true) || added;
            if (added)
            {
                FlushPendingDiscoveriesIfReady();
            }
        }

        /// <summary>The team in control's memory of what has been found (<see cref="DiscoveryMemory"/>),
        /// asked of the store once a frame.</summary>
        private DiscoveryMemory Memory
        {
            get
            {
                int frame = Time.frameCount;
                if (_memory == null || frame != _memoryFrame)
                {
                    _memory = SocAccessMod.Instance?.ForPlayer<DiscoveryMemory>() ?? _noPlayerMemory;
                    _memoryFrame = frame;
                }

                return _memory;
            }
        }

        private void CaptureKnownLocalCommanders()
        {
            _knownLocalCommanderIds.Clear();

            if (_facade == null || _facade.Commanders == null)
            {
                return;
            }

            IEnumerable<ICommanderState> commanders = _facade.Commanders.All;
            if (commanders == null)
            {
                return;
            }

            foreach (ICommanderState commander in commanders)
            {
                if (IsLocalCommander(commander))
                {
                    _knownLocalCommanderIds.Add(commander.Id);
                }
            }
        }

        private void RaiseMapChanged()
        {
            Action changed = OnMapChanged;
            if (changed != null)
            {
                changed();
            }
        }

        private void HandleCommand(ICommandResponse response)
        {
            RaiseMapChanged();
            _ownVision.Invalidate();
            SayResourcesFromAlly(response);
            KillCommanderCommand.Response killed = response as KillCommanderCommand.Response;
            if (killed != null && ContextNamesTheGamesTeam())
            {
                ForgetNonLocalCommanderVisibility(killed.CommanderId);
                return;
            }

            RemoveCommanderCommand.Response removed = response as RemoveCommanderCommand.Response;
            if (removed != null && ContextNamesTheGamesTeam())
            {
                ForgetNonLocalCommanderVisibility(removed.CommanderId);
                return;
            }

            SpawnCommanderCommand.Response spawned = response as SpawnCommanderCommand.Response;
            ICommanderState commander = spawned != null ? spawned.commander : null;
            if (!IsOwnCommander(commander) || !_knownLocalCommanderIds.Add(commander.Id))
            {
                return;
            }

            AccessibilityEventBus.Publish(new WielderRecruitedEvent(commander.Id, GetCommanderName(commander)));
        }

        private void SayResourcesFromAlly(ICommandResponse response)
        {
            WithdrawResourceCommand.Response withdrawn = response as WithdrawResourceCommand.Response;
            if (withdrawn != null)
            {
                _coopSenderTeam = withdrawn.Expense == WithdrawResourceCommand.ExpenseType.Coop ? withdrawn.TeamId : -1;
                return;
            }

            AddResourceCommand.Response added = response as AddResourceCommand.Response;
            if (added == null || added.ResourceOrigin != ResourceOrigin.Coop)
            {
                return;
            }

            int senderTeam = _coopSenderTeam;
            _coopSenderTeam = -1;
            if (_facade.Teams == null || added.TeamId != _facade.Teams.LocalTeamInControlId)
            {
                return;
            }

            ITeamState sender = senderTeam >= 0 ? _facade.Teams.Get(senderTeam) : null;

            // Resources asked of an AI ally come from its popup, which reads the amount itself.
            if (sender != null
                && sender.IsAiPlayer()
                && SocAccessMod.Instance?.ScreenManager?.Get<Screens.SendResourcePopupScreen>() != null)
            {
                return;
            }

            AccessibilityEventBus.Publish(new ResourcesReceivedEvent(
                sender != null ? SongsOfConquestAccess.UI.SpokenLines.Clean(PlatformName(sender)) : null,
                added.Amount,
                SongsOfConquestAccess.UI.ResourceCosts.Name(_localizationHandler, added.ResourceType, added.Amount)));
        }

        private void HandleCommanderChanged(CommanderChangedPayload payload)
        {
            RaiseMapChanged();
            if (payload == null)
            {
                return;
            }

            if (payload.SelectedCommander != null)
            {
                // The selection the game makes as a new turn starts comes before the hand-over popup
                // is shown (PublishForTurn).
                PublishSelected(payload.SelectedCommander);
            }
        }

        private void PublishSelected(ICommanderState commander)
        {
            _selectionTurn = CurrentTurn();
            PublishForTurn(new MapWielderSelectedEvent(
                commander.Id,
                GetCommanderName(commander),
                commander.Position));
        }

        /// <summary>
        /// A local human's turn in a game with more than one has started with the incoming player's
        /// wielder ALREADY selected, so the game raised no selection change (<c>SelectionHandler.Select</c>
        /// invokes it only when the selection moves): a manual battle the AI fought in its turn reloads
        /// the adventure scene, and the new scene selects the first local team's wielder as it loads
        /// (<c>DynamicAdventureSelector</c>). The hand-over names the incoming player's wielder anyway,
        /// as every other hand-over does. Runs after the game's own handlers, so its selection is made.
        /// </summary>
        private void SayUnchangedSelectionAtTurnStart()
        {
            if (_selectionTurn == CurrentTurn() || _selectionHandler == null)
            {
                return;
            }

            ICommanderState selected = _selectionHandler.SelectedCommander;
            if (selected != null && _facade.Teams != null && selected.TeamId == _facade.Teams.LocalTeamInControlId)
            {
                PublishSelected(selected);
            }
        }

        /// <summary>A local human's turn has started in a game with more than one: name the incoming
        /// player where the game does not (owner decision 3). The confirm-required popup names them
        /// itself and is read by its screen; it is shown earlier in this same dispatch, so it is
        /// already up when this runs. The timed popup and an allies' hand-over name no one.</summary>
        private void HandleNewTurn(OnNewTurnPayload payload)
        {
            IClientTeamFacade teams = _facade != null ? _facade.Teams : null;
            if (!NamesTheTurn(_facade))
            {
                SayRemoteHumanTurn(teams);
                return;
            }

            SayUnchangedSelectionAtTurnStart();
            AdventureNewRoundPopup popup = _newRoundPopup != null ? _newRoundPopup() : null;
            if (popup != null && HandOverPopup.IsAwaitingConfirm(popup))
            {
                return;
            }

            if (_platformNames == null && ProjectContext.HasInstance && ProjectContext.Instance.Container != null)
            {
                _platformNames = ProjectContext.Instance.Container.TryResolve<IPlatformNameManager>();
            }

            ITeamState team = teams.LocalTeamInControl;
            string name = _platformNames != null && team != null ? _platformNames.GetName(team) : null;
            if (!string.IsNullOrWhiteSpace(name))
            {
                AccessibilityEventBus.Publish(new PlayerTurnEvent(name));
            }
        }

        /// <summary>A turn has started that holds no local team and holds another copy's human (an
        /// online game; in hot-seat every human is local): name each such player to the waiting one,
        /// who otherwise sees only the turn order's icons move (owner decision, 2026-12-14). Nothing
        /// of the game's names this turn on the waiting copy, and a local turn is named by its own
        /// popup.</summary>
        private void SayRemoteHumanTurn(IClientTeamFacade teams)
        {
            ITeamState[] current = teams != null ? teams.CurrentTeams : null;
            if (current == null)
            {
                return;
            }

            for (int i = 0; i < current.Length; i++)
            {
                if (current[i] != null && teams.GetIsLocal(current[i].Id))
                {
                    return;
                }
            }

            for (int i = 0; i < current.Length; i++)
            {
                ITeamState team = current[i];
                if (team == null || !team.IsAlive || team.AiMode != SongsOfConquest.Common.Ai.AiMode.Off)
                {
                    continue;
                }

                string name = SongsOfConquestAccess.UI.SpokenLines.Clean(PlatformName(team));
                if (!string.IsNullOrWhiteSpace(name))
                {
                    AccessibilityEventBus.Publish(new PlayerTurnEvent(name));
                }
            }
        }

        private string PlatformName(ITeamState team)
        {
            if (_platformNames == null && ProjectContext.HasInstance && ProjectContext.Instance.Container != null)
            {
                _platformNames = ProjectContext.Instance.Container.TryResolve<IPlatformNameManager>();
            }

            return _platformNames != null ? _platformNames.GetName(team) : null;
        }

        /// <summary>Say what the map says for the player in control, unless a turn has started in a
        /// game with more than one local human and the map has not run since: then it waits for the
        /// map's next Update, which a hand-over popup on top of the map holds back until it is
        /// confirmed. Single-player and online with one human are never held.</summary>
        private void PublishForTurn(IAccessibilityEvent accessibilityEvent)
        {
            if (CurrentTurn() != _turnSeen && LocalHumanTeamCount() > 1)
            {
                _held.Add(accessibilityEvent);
                return;
            }

            AccessibilityEventBus.Publish(accessibilityEvent);
        }

        /// <summary>Whether a turn has started since the map last ran its Update: the hand-over the
        /// map's next Update says the held lines of.</summary>
        public bool HasUnseenTurn
        {
            get { return _attached && CurrentTurn() != _turnSeen; }
        }

        private int CurrentTurn()
        {
            return _facade != null && _facade.Teams != null ? _facade.Teams.CurrentTurn : -1;
        }

        /// <summary>Whether a turn starting now is a local human's in a game with more than one, the
        /// turn the listener names the incoming player for (unless the confirm-required popup is up,
        /// which names them itself). Read from the game, so the new-round popup's patch can ask it
        /// too: there the game's timed "Your turn" is left unsaid, because the name follows it.</summary>
        public static bool NamesTheTurn(IClientAdventureFacade facade)
        {
            IClientTeamFacade teams = facade != null ? facade.Teams : null;
            return teams != null && teams.IsCurrentLocal && GameContextReader.LocalHumanTeamCount(facade) > 1;
        }

        private int LocalHumanTeamCount()
        {
            return GameContextReader.LocalHumanTeamCount(_facade);
        }

        private void HandleMapEntityChanged(MapEntityChangedPayload payload)
        {
            RaiseMapChanged();
            if (payload == null)
            {
                return;
            }

            IMapEntity selected = payload.SelectedMapEntity;
            if (selected == null || selected.Category != MapEntityCategory.BuildSite)
            {
                return;
            }

            IIsBuildSiteComponent buildSite;
            if (selected.TryGetComponent<IIsBuildSiteComponent>(out buildSite))
            {
                AccessibilityEventBus.Publish(new BuildSiteSelectedEvent(
                    selected.Id,
                    buildSite.Size,
                    selected.Position));
            }
        }

        private void HandleDestinationSet(int commanderId)
        {
            RaiseMapChanged();
            ICommanderState commander = _facade != null && _facade.Commanders != null
                ? _facade.Commanders.Get(commanderId)
                : null;
            if (commander == null)
            {
                return;
            }

            string name = GetCommanderName(commander);
            if (commander.Destination != null && commander.Destination.HasDestination)
            {
                WielderRoute route;
                WielderRoute.TryBuild(
                    _facade,
                    _selectionHandler,
                    _localizationHandler,
                    _fogManager,
                    commander,
                    out route);
                AccessibilityEventBus.Publish(new MapDestinationSetEvent(
                    commander.Id,
                    name,
                    commander.Destination.Destination,
                    route));
            }
            else
            {
                AccessibilityEventBus.Publish(new MapDestinationClearedEvent(commander.Id, name));
            }
        }

        /// <summary>The game said "No available path" (AdventureMenuSystem.HandleDeniedMove, which
        /// subscribed first, so its line is already queued): say what is in the way. The game's other
        /// refusals already say their reason.</summary>
        private void HandleDeniedMove(DeniedMoveReason reason)
        {
            if (reason != DeniedMoveReason.NoPath || _explainNoPath == null)
            {
                return;
            }

            NoPathReport report = _explainNoPath();
            if (report != null && !report.IsEmpty)
            {
                AccessibilityEventBus.Publish(new MapPathBlockedEvent(report));
            }
        }

        private void HandleCommanderMoved(OnCommanderMovedPayload payload)
        {
            RaiseMapChanged();
            ICommanderState commander = payload != null ? payload.commander : null;
            if (commander == null)
            {
                return;
            }

            // TeleportCommanderCommand also raises OnCommanderMoved, but marks
            // that payload cameraIgnore so camera-follow systems do not treat it
            // as ordinary path movement. Teleports are published separately.
            if (payload.cameraIgnore || !ContextNamesTheGamesTeam())
            {
                return;
            }

            _ownVision.Refresh(GetLocalTeamId());
            bool revealedNonLocalCommander = !IsOwnCommander(commander)
                && TrackNonLocalCommanderVisibility(commander, announceTransitions: true);
            if (IsOwnCommander(commander))
            {
                InvalidateDiscoverySweep();
                RememberTrail(commander, payload.path);
            }

            if (!ShouldPublishCommanderPositionEvent(commander, commander.Position))
            {
                return;
            }

            if (revealedNonLocalCommander)
            {
                FlushPendingDiscoveriesIfReady();
                return;
            }

            AccessibilityEventBus.Publish(new MapWielderMovedEvent(
                commander.Id,
                GetCommanderName(commander),
                commander.Position,
                IsOwnCommander(commander)));
        }

        private void HandleCommanderTeleported(TeleportCommanderCommand.Response response)
        {
            RaiseMapChanged();
            ICommanderState commander = response != null && _facade != null && _facade.Commanders != null
                ? _facade.Commanders.Get(response.CommanderId)
                : null;
            if (commander == null || !ContextNamesTheGamesTeam())
            {
                return;
            }

            _ownVision.Refresh(GetLocalTeamId());
            bool revealedNonLocalCommander = !IsOwnCommander(commander)
                && TrackNonLocalCommanderVisibility(commander, announceTransitions: true);
            if (IsOwnCommander(commander))
            {
                InvalidateDiscoverySweep();
            }

            if (!ShouldPublishCommanderPositionEvent(commander, response.ToLocation))
            {
                return;
            }

            if (revealedNonLocalCommander)
            {
                FlushPendingDiscoveriesIfReady();
                return;
            }

            AccessibilityEventBus.Publish(new MapWielderTeleportedEvent(
                commander.Id,
                GetCommanderName(commander),
                response.ToLocation,
                response.Source));
        }

        private void HandleMapEntityCreated(int entityId)
        {
            RaiseMapChanged();
            if (!ContextNamesTheGamesTeam())
            {
                return;
            }

            // The game says a structure is built before it says the command is done.
            _ownVision.Invalidate();
            _ownVision.Refresh(GetLocalTeamId());
            EnsureDiscoveryBaseline();
            IMapEntity entity = _facade != null && _facade.MapEntities != null
                ? _facade.MapEntities.Get(entityId)
                : null;
            if (AddKnownMapEntityDiscovery(entity))
            {
                FlushPendingDiscoveriesIfReady();
            }
        }

        private void HandleFogUpdated()
        {
            RaiseMapChanged();
            if (!ContextNamesTheGamesTeam())
            {
                return;
            }

            _sweepOwed = false;
            EnsureDiscoveryBaseline();
            int explorationLength = GetLocalExplorationLength();
            if (explorationLength <= 0 || Memory.LastExplorationLength != explorationLength)
            {
                Memory.LastExplorationLength = explorationLength;
                RefreshMapEntityDiscoveryBaseline();
                RefreshNonLocalCommanderVisibilityBaseline();
                return;
            }

            bool added = AddKnownMapEntityDiscoveries();
            Memory.OwnTrail.Clear();
            added = RefreshNonLocalCommanderVisibility(announceTransitions: true) || added;
            if (added)
            {
                FlushPendingDiscoveriesIfReady();
            }
        }

        /// <summary>"What is known now is not news": the team in control's memory emptied and taken
        /// again from their own fog. <see cref="Attach"/> takes it for whoever holds the map, so
        /// whatever the game revealed while the map was off the stack (a story, a battle) is
        /// silent.</summary>
        private void CaptureDiscoveryBaseline()
        {
            DiscoveryMemory memory = Memory;
            memory.Clear();
            memory.LastExplorationLength = GetLocalExplorationLength();
            RefreshMapEntityDiscoveryBaseline();
            RefreshNonLocalCommanderVisibilityBaseline();
            memory.Baselined = true;
        }

        /// <summary>
        /// THE MEMORY OF WHAT HAS BEEN FOUND BELONGS TO THE TEAM IN CONTROL, not to the listener: it
        /// is the player's <see cref="DiscoveryMemory"/>, kept per game and team. In hot seat the map
        /// is handed from one player to the next without the listener being rebuilt, and everything
        /// a discovery is decided from - the exploration array, the fog, the scouting detail an
        /// entity's name comes from - is read for whichever team is in control. A player whose memory
        /// has never been taken gets it taken now from their own fog, so what the incoming player
        /// already sees is silent and what they find afterwards is announced; handing the map back
        /// finds the first player's memory where they left it.
        /// </summary>
        private void EnsureDiscoveryBaseline()
        {
            if (_attached && !Memory.Baselined)
            {
                CaptureDiscoveryBaseline();
            }
        }

        private void RefreshMapEntityDiscoveryBaseline()
        {
            if (_facade == null || _facade.MapEntities == null)
            {
                return;
            }

            IEnumerable<IMapEntity> entities = _facade.MapEntities.All;
            if (entities == null)
            {
                return;
            }

            _ownVision.Refresh(GetLocalTeamId());
            foreach (IMapEntity entity in entities)
            {
                if (!ShouldConsiderMapEntityDiscovery(entity))
                {
                    continue;
                }

                if (IsMapEntityKnown(entity))
                {
                    Memory.DiscoveredMapEntityIds.Add(entity.Id);
                    Memory.DiscoveredMapEntityNameSignaturesById[entity.Id] = GetMapEntityNameSignature(entity);
                }
            }
        }

        /// <summary>
        /// Walks every map entity looking for newly identifiable ones. The fog manager raises
        /// onFogUpdated every frame while a fog actor is moving, so the walk is gated on a key read
        /// from the game each call: how much of the map is explored, where every commander stands,
        /// and which commander is selected. Those are the sweep's inputs - a tile becomes known when
        /// it is explored, and an entity's label comes from the scouting detail level, which the
        /// game computes from the local partnership's commander positions. They change once per tile
        /// step where the fog event fires once per frame.
        /// </summary>
        /// <summary>
        /// Called when a local commander has moved or teleported, INSTEAD of sweeping there. The
        /// game's move response puts the commander at the end of the path and explores every path
        /// point at once, but the fog the sweep reads (<c>FogRenderer</c>'s bytes) is copied from
        /// that exploration only in the fog manager's next <c>RefreshFog</c>, which is also what
        /// raises <c>onFogUpdated</c>. A sweep run from the move handler therefore sees the fog as
        /// it was before the move, finds nothing, and records the post-move key; every fog update
        /// that follows computes the same key and is skipped, so what the walk uncovered is never
        /// announced. Dropping the key here makes the first fog update after the move sweep once,
        /// over fresh fog, and the per-frame updates of the walk animation after it still skip.
        /// </summary>
        private void InvalidateDiscoverySweep()
        {
            Memory.HasDiscoverySweepKey = false;
        }

        /// <summary>Keeps what an own wielder's walk uncovered until the fog update that shows it
        /// (<see cref="HandleFogUpdated"/>). Only a team with an ally needs it: without one, whatever
        /// the fog uncovers is its own.</summary>
        private void RememberTrail(ICommanderState commander, Lavapotion.Pathfinding.PathNode[] path)
        {
            if (_ownVision.IsShared)
            {
                AdventureOwnVision.AddTrail(Memory.OwnTrail, commander, path);
            }
        }

        private bool AddKnownMapEntityDiscoveries()
        {
            if (_facade == null || _facade.MapEntities == null)
            {
                return false;
            }

            long sweepKey = GetDiscoverySweepKey();
            if (Memory.HasDiscoverySweepKey && sweepKey == Memory.LastDiscoverySweepKey)
            {
                return false;
            }

            Memory.LastDiscoverySweepKey = sweepKey;
            Memory.HasDiscoverySweepKey = true;

            IEnumerable<IMapEntity> entities = _facade.MapEntities.All;
            if (entities == null)
            {
                return false;
            }

            _ownVision.Refresh(GetLocalTeamId());
            bool added = false;
            foreach (IMapEntity entity in entities)
            {
                added = AddKnownMapEntityDiscovery(entity) || added;
            }

            return added;
        }

        private bool AddKnownMapEntityDiscovery(IMapEntity entity)
        {
            Vector2Int revealTile;
            if (!ShouldConsiderMapEntityDiscovery(entity)
                || !AdventureMapVisibility.TryGetKnownMapEntityIdentityTile(
                    _facade,
                    _fogManager,
                    entity,
                    out revealTile))
            {
                return false;
            }

            // What the entity is NAMED FROM, asked before the name itself: an entity already found
            // and still named from the same things is not news, whatever language the words are in,
            // and reading the name is the expensive half.
            string signature = GetMapEntityNameSignature(entity);
            bool alreadyDiscovered = Memory.DiscoveredMapEntityIds.Contains(entity.Id);
            string previousSignature;
            if (alreadyDiscovered
                && Memory.DiscoveredMapEntityNameSignaturesById.TryGetValue(entity.Id, out previousSignature))
            {
                if (string.Equals(previousSignature, signature, StringComparison.Ordinal))
                {
                    return false;
                }

                // Named from something else now, which for nearly every entity is only the scouting
                // level moving as a wielder walks past - and "Revealed Essencecaps" for a mushroom
                // patch found long ago was the result. It is news only if it is CALLED something
                // else: the name is read twice here, and only when the signature moved.
                if (AdventureMapEntityLabel.NamesTheSame(
                    _facade, _selectionHandler, _localizationHandler, entity, previousSignature, signature))
                {
                    Memory.DiscoveredMapEntityNameSignaturesById[entity.Id] = signature;
                    return false;
                }
            }

            // An ally's sight uncovered it, or named it better, and the player's own side did not: it is
            // found, and not news now or when the player's own wielder gets there.
            if (_ownVision.IsShared && !UncoveredByOwnSide(entity))
            {
                Memory.DiscoveredMapEntityIds.Add(entity.Id);
                Memory.DiscoveredMapEntityNameSignaturesById[entity.Id] = signature;
                return false;
            }

            string label = GetMapEntityName(entity);
            if (string.IsNullOrWhiteSpace(label))
            {
                return false;
            }

            Memory.DiscoveredMapEntityIds.Add(entity.Id);
            Memory.DiscoveredMapEntityNameSignaturesById[entity.Id] = signature;
            string discoveryKey = EntityDiscoveryKey(entity.Id);
            if (alreadyDiscovered)
            {
                RemovePendingDiscovery(discoveryKey);
            }

            return AddPendingDiscovery(
                discoveryKey,
                label,
                revealTile,
                entity.Id,
                AdventureMapRevealedKind.MapEntity);
        }

        private bool UncoveredByOwnSide(IMapEntity entity)
        {
            List<VisionCircle> trail = Memory.OwnTrail;
            return AdventureMapVisibility.IsAnyMapEntityTile(entity, tile => _ownVision.Uncovers(tile, trail));
        }

        private long GetDiscoverySweepKey()
        {
            long key = 17;
            key = Mix(key, GetLocalTeamId());

            byte[] exploration = GetLocalExploration();
            key = Mix(key, exploration == null ? -1 : exploration.Length);
            int exploredCount = 0;
            if (exploration != null)
            {
                for (int i = 0; i < exploration.Length; i++)
                {
                    if (exploration[i] != 0)
                    {
                        exploredCount++;
                    }
                }
            }

            key = Mix(key, exploredCount);

            ICommanderState selected = _selectionHandler != null ? _selectionHandler.SelectedCommander : null;
            key = Mix(key, selected != null ? selected.Id : -1);

            IEnumerable<ICommanderState> commanders = _facade != null && _facade.Commanders != null
                ? _facade.Commanders.All
                : null;
            if (commanders != null)
            {
                foreach (ICommanderState commander in commanders)
                {
                    if (commander == null)
                    {
                        continue;
                    }

                    key = Mix(key, commander.Id);
                    key = Mix(key, commander.Position.x);
                    key = Mix(key, commander.Position.y);
                    key = Mix(key, commander.IsAlive ? 1 : 0);
                }
            }

            return key;
        }

        private static long Mix(long key, int value)
        {
            unchecked
            {
                return (key * 1099511628211L) ^ value;
            }
        }

        private bool ShouldConsiderMapEntityDiscovery(IMapEntity entity)
        {
            return entity != null
                && entity.IsEnabled
                && entity.IsVisibleInGame
                && entity.Category != MapEntityCategory.Artistic;
        }

        private bool IsMapEntityKnown(IMapEntity entity)
        {
            Vector2Int ignored;
            return AdventureMapVisibility.TryGetKnownMapEntityIdentityTile(_facade, _fogManager, entity, out ignored);
        }

        private void RefreshNonLocalCommanderVisibilityBaseline()
        {
            RefreshNonLocalCommanderVisibility(announceTransitions: false);
        }

        private bool RefreshNonLocalCommanderVisibility(bool announceTransitions)
        {
            if (_facade == null || _facade.Commanders == null)
            {
                return false;
            }

            IEnumerable<ICommanderState> commanders = _facade.Commanders.All;
            if (commanders == null)
            {
                return false;
            }

            _ownVision.Refresh(GetLocalTeamId());
            HashSet<int> seen = _seenNonLocalCommanderIds;
            seen.Clear();
            bool added = false;
            foreach (ICommanderState commander in commanders)
            {
                if (commander == null || IsOwnCommander(commander))
                {
                    continue;
                }

                seen.Add(commander.Id);
                added = TrackNonLocalCommanderVisibility(commander, announceTransitions) || added;
            }

            RemoveStaleCommanderVisibility(seen);
            return added;
        }

        private bool TrackNonLocalCommanderVisibility(ICommanderState commander, bool announceTransitions)
        {
            if (commander == null || IsOwnCommander(commander))
            {
                return false;
            }

            if (!commander.IsAlive)
            {
                ForgetNonLocalCommanderVisibility(commander.Id);
                return false;
            }

            bool visible = IsPointVisible(commander.Position) && _ownVision.Sees(commander.Position);
            bool wasVisible;
            Memory.LastVisibleNonLocalCommanders.TryGetValue(commander.Id, out wasVisible);
            Memory.LastVisibleNonLocalCommanders[commander.Id] = visible;
            bool announcedVisible;
            if (!Memory.AnnouncedVisibleNonLocalCommanders.TryGetValue(commander.Id, out announcedVisible))
            {
                announcedVisible = wasVisible;
                Memory.AnnouncedVisibleNonLocalCommanders[commander.Id] = visible;
            }

            string discoveryKey = CommanderDiscoveryKey(commander.Id);
            if (!announceTransitions)
            {
                Memory.AnnouncedVisibleNonLocalCommanders[commander.Id] = visible;
                return false;
            }

            if (visible)
            {
                RemovePendingHiddenWielder(discoveryKey);
                if (announcedVisible)
                {
                    return false;
                }
            }
            else
            {
                RemovePendingDiscovery(discoveryKey);
                RevealedRegistry?.Remove(discoveryKey);
                if (announcedVisible)
                {
                    return AddPendingHiddenWielder(discoveryKey, GetCommanderName(commander));
                }

                return false;
            }

            if (wasVisible)
            {
                return false;
            }

            string label = GetCommanderName(commander);
            return AddPendingDiscovery(
                discoveryKey,
                label,
                commander.Position,
                commander.Id,
                AdventureMapRevealedKind.Wielder);
        }

        private void RemoveStaleCommanderVisibility(HashSet<int> seen)
        {
            List<int> stale = _staleNonLocalCommanderIds;
            stale.Clear();
            foreach (int commanderId in Memory.LastVisibleNonLocalCommanders.Keys)
            {
                if (seen == null || !seen.Contains(commanderId))
                {
                    stale.Add(commanderId);
                }
            }

            for (int i = 0; i < stale.Count; i++)
            {
                ForgetNonLocalCommanderVisibility(stale[i]);
            }
        }

        private void ForgetNonLocalCommanderVisibility(int commanderId)
        {
            string discoveryKey = CommanderDiscoveryKey(commanderId);
            Memory.LastVisibleNonLocalCommanders.Remove(commanderId);
            Memory.AnnouncedVisibleNonLocalCommanders.Remove(commanderId);
            RemovePendingDiscovery(discoveryKey);
            RemovePendingHiddenWielder(discoveryKey);
            RevealedRegistry?.Remove(discoveryKey);
        }

        private AdventureMapRevealedRegistry RevealedRegistry
        {
            get { return _revealedRegistry != null ? _revealedRegistry() : null; }
        }

        private bool AddPendingDiscovery(
            string objectKey,
            string label,
            Vector2Int position,
            int stableReference,
            AdventureMapRevealedKind kind)
        {
            if (!Memory.PendingDiscoveries.Add(objectKey, label))
            {
                return false;
            }

            Memory.PendingDiscoveries.SetEntry(
                objectKey,
                new PendingRevealedEntry(objectKey, label, position, stableReference, kind));
            return true;
        }

        private bool RemovePendingDiscovery(string objectKey)
        {
            return Memory.PendingDiscoveries.Remove(objectKey);
        }

        private bool AddPendingHiddenWielder(string objectKey, string label)
        {
            return Memory.PendingHiddenWielders.Add(objectKey, label);
        }

        private bool RemovePendingHiddenWielder(string objectKey)
        {
            return Memory.PendingHiddenWielders.Remove(objectKey);
        }

        private void FlushPendingDiscoveriesIfReady()
        {
            if ((Memory.PendingDiscoveries.IsEmpty && Memory.PendingHiddenWielders.IsEmpty)
                || IsMovementInProgress())
            {
                return;
            }

            RevalidatePendingMapEntityDiscoveries();
            if (Memory.PendingDiscoveries.IsEmpty && Memory.PendingHiddenWielders.IsEmpty)
            {
                return;
            }

            List<string> discoveredItems = Memory.PendingDiscoveries.BuildItems();
            List<string> hiddenWielders = Memory.PendingHiddenWielders.BuildItems();
            AddPendingDiscoveriesToRevealedRegistry();
            ApplyFlushedCommanderVisibilityStates();
            ClearPendingDiscoveries();
            if (discoveredItems.Count != 0)
            {
                PublishForTurn(new MapDiscoveryRevealedEvent(discoveredItems));
            }

            if (hiddenWielders.Count != 0)
            {
                PublishForTurn(new MapWieldersNoLongerVisibleEvent(hiddenWielders));
            }
        }

        private void RevalidatePendingMapEntityDiscoveries()
        {
            IReadOnlyList<string> keys = Memory.PendingDiscoveries.KeyOrder;
            for (int i = keys.Count - 1; i >= 0; i--)
            {
                string key = keys[i];
                PendingRevealedEntry entry;
                if (!Memory.PendingDiscoveries.TryGetEntry(key, out entry)
                    || entry.Kind != AdventureMapRevealedKind.MapEntity)
                {
                    continue;
                }

                IMapEntity entity = TryGetMapEntity(entry.StableReference);
                Vector2Int revealTile;
                if (entity == null
                    || !AdventureMapVisibility.TryGetKnownMapEntityIdentityTile(
                        _facade,
                        _fogManager,
                        entity,
                        out revealTile))
                {
                    RemovePendingDiscovery(key);
                    Memory.DiscoveredMapEntityIds.Remove(entry.StableReference);
                    Memory.DiscoveredMapEntityNameSignaturesById.Remove(entry.StableReference);
                    continue;
                }

                string label = GetMapEntityName(entity);
                bool labelChanged = !string.IsNullOrWhiteSpace(label) && !LabelsMatch(entry.Label, label);
                if (revealTile != entry.Position || labelChanged)
                {
                    Memory.PendingDiscoveries.SetEntry(key, new PendingRevealedEntry(
                        entry.Key,
                        labelChanged ? label : entry.Label,
                        revealTile,
                        entry.StableReference,
                        entry.Kind));
                }

                if (labelChanged)
                {
                    Memory.PendingDiscoveries.ReplaceLabel(key, label);
                    // The queued find is spoken with the name as it reads now, so what it is named
                    // from now is what the next sweep must compare against.
                    Memory.DiscoveredMapEntityNameSignaturesById[entry.StableReference] =
                        GetMapEntityNameSignature(entity);
                }
            }
        }

        private void ClearPendingDiscoveries()
        {
            Memory.PendingDiscoveries.Clear();
            Memory.PendingHiddenWielders.Clear();
        }

        private void AddPendingDiscoveriesToRevealedRegistry()
        {
            // The finds belong to the team that made them, which in hot seat is whoever holds the
            // map now and not whoever the listener was built under: the store answers that team's list.
            AdventureMapRevealedRegistry registry = RevealedRegistry;
            if (registry == null)
            {
                return;
            }

            IReadOnlyList<string> keys = Memory.PendingDiscoveries.KeyOrder;
            for (int i = 0; i < keys.Count; i++)
            {
                PendingRevealedEntry entry;
                if (!Memory.PendingDiscoveries.TryGetEntry(keys[i], out entry))
                {
                    continue;
                }

                registry.AddOrUpdate(
                    entry.Key,
                    entry.Position,
                    entry.StableReference,
                    entry.Kind);
            }
        }

        private void ApplyFlushedCommanderVisibilityStates()
        {
            IReadOnlyList<string> keys = Memory.PendingDiscoveries.KeyOrder;
            for (int i = 0; i < keys.Count; i++)
            {
                PendingRevealedEntry entry;
                if (Memory.PendingDiscoveries.TryGetEntry(keys[i], out entry)
                    && entry.Kind == AdventureMapRevealedKind.Wielder
                    && TryParseCommanderDiscoveryKey(entry.Key, out int commanderId))
                {
                    Memory.AnnouncedVisibleNonLocalCommanders[commanderId] = true;
                }
            }

            foreach (string key in Memory.PendingHiddenWielders.KeyOrder)
            {
                if (TryParseCommanderDiscoveryKey(key, out int commanderId))
                {
                    Memory.AnnouncedVisibleNonLocalCommanders[commanderId] = false;
                }
            }
        }

        private static string EntityDiscoveryKey(int entityId)
        {
            return "entity:" + entityId;
        }

        private static bool LabelsMatch(string left, string right)
        {
            return string.Equals(
                (left ?? string.Empty).Trim(),
                (right ?? string.Empty).Trim(),
                StringComparison.Ordinal);
        }

        // The game's Get is a dictionary TryGetValue (AbstractMapEntityManager.Get), so an id it
        // does not know answers null rather than throwing.
        private IMapEntity TryGetMapEntity(int id)
        {
            return _facade != null && _facade.MapEntities != null ? _facade.MapEntities.Get(id) : null;
        }

        private static string CommanderDiscoveryKey(int commanderId)
        {
            return "commander:" + commanderId;
        }

        private static bool TryParseCommanderDiscoveryKey(string key, out int commanderId)
        {
            commanderId = 0;
            const string Prefix = "commander:";
            return !string.IsNullOrWhiteSpace(key)
                && key.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(key.Substring(Prefix.Length), out commanderId);
        }

        private bool IsMovementInProgress()
        {
            if (_humanAdventureControllerFacade == null || _humanAdventureControllerFacade.StateMachine == null)
            {
                return false;
            }

            // CurrentStateType is a plain field read on the game's StateMachine, and the two
            // objects that lead to it are null-checked above, so there is nothing here to throw.
            HumanAdventureController.State state = _humanAdventureControllerFacade.StateMachine.CurrentStateType;
            return state == HumanAdventureController.State.CommanderMoveToPoint
                || state == HumanAdventureController.State.WaitForCommanderToFinish;
        }

        /// <summary>
        /// The length of the local team's exploration array, or -1 when the game has none. Only the
        /// length was ever compared against the previous update, so the array is read, never copied.
        /// </summary>
        private int GetLocalExplorationLength()
        {
            byte[] exploration = GetLocalExploration();
            return exploration == null ? -1 : exploration.Length;
        }

        private byte[] GetLocalExploration()
        {
            int localTeamId = GetLocalTeamId();
            if (localTeamId < 0 || _facade == null || _facade.Level == null)
            {
                return null;
            }

            return _facade.Level.GetExplorationForTeam(localTeamId);
        }

        /// <summary>The team whose map this is: the frame's context team where it names this game
        /// (the view the game shows, <c>GameContextReader.TeamOf</c>), else the game's own team in
        /// control. Every use runs where the context names the team the game names
        /// (<see cref="ContextNamesTheGamesTeam"/>) or takes a baseline.</summary>
        private int GetLocalTeamId()
        {
            if (_facade == null || _facade.Teams == null)
            {
                return -1;
            }

            GameContext context = SocAccessMod.Instance != null ? SocAccessMod.Instance.Context : null;
            if (context != null && ReferenceEquals(context.Game, _facade))
            {
                return context.Team;
            }

            return _facade.Teams.LocalTeamInControlId;
        }

        private bool IsPointVisible(Vector2Int point)
        {
            if (_fogManager == null)
            {
                return false;
            }

            // FogRenderer.GetFog answers 0 for a point outside the fog area and for a renderer
            // that is not valid yet, so an off-map point is false rather than a throw. The same
            // call is already made unguarded in ShouldPublishCommanderPositionEvent.
            return _fogManager.IsVisible(point);
        }

        private bool ShouldPublishCommanderPositionEvent(ICommanderState commander, UnityEngine.Vector2Int tile)
        {
            if (commander == null || _facade == null || _facade.Teams == null)
            {
                return false;
            }

            if (IsOwnCommander(commander))
            {
                return true;
            }

            // An ally's every step is the ally's business, even beside the player's own wielder: its
            // coming into sight and leaving it are announced (TrackNonLocalCommanderVisibility).
            if (_facade.Teams.IsInPartnership(GetLocalTeamId(), commander.TeamId))
            {
                return false;
            }

            return _fogManager != null && _fogManager.IsVisible(tile) && _ownVision.Sees(tile);
        }

        /// <summary>
        /// Whether the wielder is the team in control's. An ally's is not, whether the ally is an AI, on
        /// another machine or the other player of a hot-seat game: each player hears of their own
        /// wielders, and of any other as it comes into or leaves their own side's sight.
        /// </summary>
        private bool IsOwnCommander(ICommanderState commander)
        {
            if (commander == null || _facade == null || _facade.Teams == null)
            {
                return false;
            }

            int team = GetLocalTeamId();
            return team >= 0 && commander.TeamId == team && _facade.Teams.GetIsLocal(team);
        }

        /// <summary>Whether the wielder is the team in control's or a hot-seat ally's, whose existing
        /// wielders are not recruits when the ally's own turn revives one.</summary>
        private bool IsLocalCommander(ICommanderState commander)
        {
            if (commander == null || _facade == null || _facade.Teams == null)
            {
                return false;
            }

            int team = GetLocalTeamId();
            return team >= 0
                && _facade.Teams.GetIsLocal(commander.TeamId)
                && (commander.TeamId == team || _facade.Teams.IsInPartnership(team, commander.TeamId));
        }

        private string GetCommanderName(ICommanderState commander)
        {
            if (commander == null || _facade == null || _facade.Commanders == null)
            {
                return ModText.Get(ModStrings.Events.Wielder);
            }

            string name = _facade.Commanders.GetName(commander.Id);
            return string.IsNullOrWhiteSpace(name) ? ModText.Get(ModStrings.Events.Wielder) : name;
        }

        private string GetMapEntityName(IMapEntity entity)
        {
            return AdventureMapEntityLabel.GetMapEntityName(_facade, _selectionHandler, _localizationHandler, entity);
        }

        private string GetMapEntityNameSignature(IMapEntity entity)
        {
            // With an ally, what the player's own side has made out: an ally walking up to an artifact
            // and off again would otherwise rename it twice.
            return AdventureMapEntityLabel.GetMapEntityNameSignature(
                _facade,
                entity,
                _ownVision.IsShared ? _ownVision.ScoutingLevel : (Func<Vector2Int, ScoutingDetailLevel>)null);
        }

        /// <summary>
        /// What ONE PLAYER has found, held in their <see cref="PlayerScope{T}"/>
        /// (adapter-lifetime-plan.md, Phase 7): the entities they know and what each one's name is made
        /// of, which other wielders they can see and which of those were announced, the finds and
        /// departures not yet spoken, and the sweep's key. A hot-seat hand-over moves to the incoming
        /// player's memory, another game drops them all.
        /// </summary>
        [Scoped(ContextPart.Player)]
        public sealed class DiscoveryMemory
        {
            public readonly Dictionary<int, bool> LastVisibleNonLocalCommanders = new Dictionary<int, bool>();
            public readonly Dictionary<int, bool> AnnouncedVisibleNonLocalCommanders = new Dictionary<int, bool>();
            public readonly PendingAnnouncementLedger PendingDiscoveries = new PendingAnnouncementLedger();
            public readonly PendingAnnouncementLedger PendingHiddenWielders = new PendingAnnouncementLedger();
            public readonly HashSet<int> DiscoveredMapEntityIds = new HashSet<int>();

            // What each found entity's NAME IS MADE OF, never the name itself: the game changes
            // language without a restart, and remembering the words meant every already-found object
            // read differently after a switch, counted as changed, and was announced again as a new
            // find. See AdventureMapEntityLabel.GetMapEntityNameSignature.
            public readonly Dictionary<int, string> DiscoveredMapEntityNameSignaturesById = new Dictionary<int, string>();

            // The circles the player's own wielders have walked through since the last fog update, kept
            // only with an ally (AdventureOwnVision.Uncovers).
            public readonly List<VisionCircle> OwnTrail = new List<VisionCircle>();

            public int LastExplorationLength = -1;
            public long LastDiscoverySweepKey;
            public bool HasDiscoverySweepKey;

            // Whether the baseline has been taken for this player: until it is, everything they see
            // would be news.
            public bool Baselined;

            public void Clear()
            {
                LastVisibleNonLocalCommanders.Clear();
                AnnouncedVisibleNonLocalCommanders.Clear();
                PendingDiscoveries.Clear();
                PendingHiddenWielders.Clear();
                DiscoveredMapEntityIds.Clear();
                DiscoveredMapEntityNameSignaturesById.Clear();
                OwnTrail.Clear();
                LastExplorationLength = -1;
                HasDiscoverySweepKey = false;
                Baselined = false;
            }
        }

        /// <summary>
        /// One queue of announcements waiting for movement to finish: a line per distinct label
        /// with how many objects carry it, in the order the labels first appeared, and the object
        /// keys that contributed so one can be withdrawn again before the queue is spoken. The
        /// listener keeps two, one for what was revealed and one for the wielders that went out of
        /// sight, and a key never belongs to both at once.
        /// </summary>
        public sealed class PendingAnnouncementLedger
        {
            private readonly Dictionary<string, DiscoveryCount> _countsByLabel =
                new Dictionary<string, DiscoveryCount>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, string> _labelsByKey = new Dictionary<string, string>();
            private readonly Dictionary<string, PendingRevealedEntry> _entriesByKey =
                new Dictionary<string, PendingRevealedEntry>();
            private readonly List<string> _labelOrder = new List<string>();
            private readonly List<string> _keyOrder = new List<string>();

            public bool IsEmpty
            {
                get { return _labelOrder.Count == 0; }
            }

            /// <summary>The object keys in the order they were added.</summary>
            public IReadOnlyList<string> KeyOrder
            {
                get { return _keyOrder; }
            }

            public bool Add(string objectKey, string label)
            {
                if (string.IsNullOrWhiteSpace(label))
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(objectKey))
                {
                    if (_labelsByKey.ContainsKey(objectKey))
                    {
                        return false;
                    }

                    _labelsByKey[objectKey] = label;
                    _keyOrder.Add(objectKey);
                }

                Increment(label);
                return true;
            }

            /// <summary>Attaches what the revealed registry needs; ignored for a key that is not queued.</summary>
            public void SetEntry(string objectKey, PendingRevealedEntry entry)
            {
                if (string.IsNullOrWhiteSpace(objectKey) || !_labelsByKey.ContainsKey(objectKey))
                {
                    return;
                }

                _entriesByKey[objectKey] = entry;
            }

            public bool TryGetEntry(string objectKey, out PendingRevealedEntry entry)
            {
                entry = default(PendingRevealedEntry);
                return !string.IsNullOrWhiteSpace(objectKey) && _entriesByKey.TryGetValue(objectKey, out entry);
            }

            public bool Remove(string objectKey)
            {
                if (string.IsNullOrWhiteSpace(objectKey))
                {
                    return false;
                }

                string label;
                if (!_labelsByKey.TryGetValue(objectKey, out label))
                {
                    return false;
                }

                _labelsByKey.Remove(objectKey);
                _entriesByKey.Remove(objectKey);
                _keyOrder.Remove(objectKey);
                Decrement(label);
                return true;
            }

            /// <summary>Moves one queued object to a different label, keeping the counts right.</summary>
            public bool ReplaceLabel(string objectKey, string newLabel)
            {
                if (string.IsNullOrWhiteSpace(objectKey) || string.IsNullOrWhiteSpace(newLabel))
                {
                    return false;
                }

                string oldLabel;
                if (!_labelsByKey.TryGetValue(objectKey, out oldLabel) || LabelsMatch(oldLabel, newLabel))
                {
                    return false;
                }

                Decrement(oldLabel);
                _labelsByKey[objectKey] = newLabel;
                Increment(newLabel);
                return true;
            }

            public List<string> BuildItems()
            {
                List<string> items = new List<string>();
                for (int i = 0; i < _labelOrder.Count; i++)
                {
                    DiscoveryCount count;
                    if (!_countsByLabel.TryGetValue(_labelOrder[i], out count))
                    {
                        continue;
                    }

                    items.Add(count.Count <= 1
                        ? count.Label
                        : ModText.Get(ModStrings.Common.ResourceAmount, count.Count, count.Label));
                }

                return items;
            }

            public void Clear()
            {
                _countsByLabel.Clear();
                _labelsByKey.Clear();
                _entriesByKey.Clear();
                _labelOrder.Clear();
                _keyOrder.Clear();
            }

            private void Increment(string label)
            {
                DiscoveryCount count;
                if (_countsByLabel.TryGetValue(label, out count))
                {
                    _countsByLabel[label] = new DiscoveryCount(label, count.Count + 1);
                    return;
                }

                _countsByLabel[label] = new DiscoveryCount(label, 1);
                _labelOrder.Add(label);
            }

            private void Decrement(string label)
            {
                DiscoveryCount count;
                if (string.IsNullOrWhiteSpace(label) || !_countsByLabel.TryGetValue(label, out count))
                {
                    return;
                }

                if (count.Count <= 1)
                {
                    _countsByLabel.Remove(label);
                    _labelOrder.Remove(label);
                    return;
                }

                _countsByLabel[label] = new DiscoveryCount(label, count.Count - 1);
            }
        }

        private struct DiscoveryCount
        {
            public DiscoveryCount(string label, int count)
            {
                Label = label ?? string.Empty;
                Count = count;
            }

            public string Label;
            public int Count;
        }

        public struct PendingRevealedEntry
        {
            public PendingRevealedEntry(
                string key,
                string label,
                Vector2Int position,
                int stableReference,
                AdventureMapRevealedKind kind)
            {
                Key = key ?? string.Empty;
                Label = label ?? string.Empty;
                Position = position;
                StableReference = stableReference;
                Kind = kind;
            }

            public string Key;
            public string Label;
            public Vector2Int Position;
            public int StableReference;
            public AdventureMapRevealedKind Kind;
        }
    }
}
