using System.Collections.Generic;
using UnityEngine;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Speech.Spatial;

namespace SongsOfConquestAccess.Events
{
    public sealed class MapWielderSelectedEvent : IAccessibilityEvent
    {
        public MapWielderSelectedEvent(int wielderId, string wielderName, Vector2Int tile)
        {
            WielderId = wielderId;
            WielderName = string.IsNullOrWhiteSpace(wielderName) ? ModText.Get(ModStrings.Events.Wielder) : wielderName;
            Tile = tile;
        }

        public string Kind { get { return AccessibilityEvents.Map.WielderSelected; } }
        public int WielderId { get; private set; }

        public string WielderName { get; private set; }

        public Vector2Int Tile { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.SelectedWielder, WielderName);
        }
    }

    public sealed class WielderRecruitedEvent : IAccessibilityEvent
    {
        public WielderRecruitedEvent(int wielderId, string wielderName)
        {
            WielderId = wielderId;
            WielderName = string.IsNullOrWhiteSpace(wielderName) ? ModText.Get(ModStrings.Events.Wielder) : wielderName;
        }

        public string Kind { get { return AccessibilityEvents.Notification.WielderRecruited; } }

        public int WielderId { get; private set; }

        public string WielderName { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.RecruitedWielder, WielderName);
        }
    }

    public sealed class MapWielderMovedEvent : IAccessibilityEvent
    {
        public MapWielderMovedEvent(int wielderId, string wielderName, Vector2Int tile, bool isLocalWielder)
        {
            WielderId = wielderId;
            WielderName = string.IsNullOrWhiteSpace(wielderName) ? ModText.Get(ModStrings.Events.Wielder) : wielderName;
            Tile = tile;
            IsLocalWielder = isLocalWielder;
        }

        public string Kind { get { return AccessibilityEvents.Map.WielderMoved; } }
        public int WielderId { get; private set; }

        public string WielderName { get; private set; }

        public Vector2Int Tile { get; private set; }

        public bool IsLocalWielder { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.WielderMoved, WielderName, SquareCoordinateFormatter.Format(Tile));
        }
    }

    public sealed class MapWielderTeleportedEvent : IAccessibilityEvent
    {
        public MapWielderTeleportedEvent(int wielderId, string wielderName, Vector2Int tile, TeleportSource source)
        {
            WielderId = wielderId;
            WielderName = string.IsNullOrWhiteSpace(wielderName) ? ModText.Get(ModStrings.Events.Wielder) : wielderName;
            Tile = tile;
            Source = source;
        }

        public string Kind { get { return AccessibilityEvents.Map.WielderTeleported; } }
        public int WielderId { get; private set; }

        public string WielderName { get; private set; }

        public Vector2Int Tile { get; private set; }

        public TeleportSource Source { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.WielderTeleported, WielderName, SquareCoordinateFormatter.Format(Tile));
        }
    }

    public sealed class BuildSiteSelectedEvent : IAccessibilityEvent
    {
        public BuildSiteSelectedEvent(int entityId, BuildSiteSize size, Vector2Int tile)
        {
            EntityId = entityId;
            Size = size;
            Tile = tile;
        }

        public string Kind { get { return AccessibilityEvents.Map.BuildSiteSelected; } }
        public int EntityId { get; private set; }

        public BuildSiteSize Size { get; private set; }

        public Vector2Int Tile { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.SelectedBuildSite, FormatSize(Size), SquareCoordinateFormatter.Format(Tile));
        }

        private static string FormatSize(BuildSiteSize size)
        {
            switch (size)
            {
                case BuildSiteSize.Large:
                    return ModText.Get(ModStrings.Events.BuildSiteLarge);
                case BuildSiteSize.LargeSettlement:
                    return ModText.Get(ModStrings.Events.BuildSiteLargeSettlement);
                case BuildSiteSize.Medium:
                    return ModText.Get(ModStrings.Events.BuildSiteMedium);
                case BuildSiteSize.SmallSettlement:
                    return ModText.Get(ModStrings.Events.BuildSiteSmallSettlement);
                case BuildSiteSize.Town:
                    return ModText.Get(ModStrings.Events.BuildSiteTown);
                default:
                    return ModText.Get(ModStrings.Events.BuildSiteSmall);
            }
        }
    }

    public sealed class MapDiscoveryRevealedEvent : IAccessibilityEvent
    {
        private readonly List<string> _items;

        public MapDiscoveryRevealedEvent(IReadOnlyList<string> items)
        {
            _items = new List<string>();
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(items[i]))
                {
                    _items.Add(items[i]);
                }
            }
        }

        public string Kind { get { return AccessibilityEvents.Map.DiscoveryRevealed; } }

        public string GetSpeechText()
        {
            if (_items.Count == 0)
            {
                return string.Empty;
            }

            return ModText.Get(ModStrings.Events.Revealed, ModText.JoinList(_items));
        }
    }

    public sealed class MapWieldersNoLongerVisibleEvent : IAccessibilityEvent
    {
        private readonly List<string> _wielderNames;

        public MapWieldersNoLongerVisibleEvent(IReadOnlyList<string> wielderNames)
        {
            _wielderNames = new List<string>();
            if (wielderNames == null)
            {
                return;
            }

            for (int i = 0; i < wielderNames.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(wielderNames[i]))
                {
                    _wielderNames.Add(wielderNames[i]);
                }
            }
        }

        public string Kind { get { return AccessibilityEvents.Map.WieldersNoLongerVisible; } }

        public string GetSpeechText()
        {
            if (_wielderNames.Count == 0)
            {
                return string.Empty;
            }

            return ModText.Get(ModStrings.Events.WieldersNoLongerVisible, ModText.JoinList(_wielderNames));
        }
    }

    public sealed class MapDestinationSetEvent : IAccessibilityEvent
    {
        public MapDestinationSetEvent(int wielderId, string wielderName, Vector2Int destination, WielderRoute route)
        {
            WielderId = wielderId;
            WielderName = string.IsNullOrWhiteSpace(wielderName) ? ModText.Get(ModStrings.Events.Wielder) : wielderName;
            Destination = destination;
            Route = route;
        }

        public string Kind { get { return AccessibilityEvents.Map.DestinationSet; } }
        public int WielderId { get; private set; }

        public string WielderName { get; private set; }

        public Vector2Int Destination { get; private set; }

        public WielderRoute Route { get; private set; }

        public string GetSpeechText()
        {
            return GetSpeechText(ModSettings.ScannerUsesLongDirections);
        }

        public string GetSpeechText(bool useLongDirections)
        {
            if (Route == null)
            {
                return DescribeDestinationTile();
            }

            if (Route.Steps.Count != 0 && Route.Turns.Count != 0)
            {
                return DescribeRoute(useLongDirections);
            }

            // Standing next to what it is sent to leaves the wielder nothing to
            // walk, so the action it will take stands in for the route.
            if (Route.Steps.Count == 0 && Route.Interaction != null && Route.Interaction.HasAction)
            {
                return DescribeInteraction(Route.Interaction, Route.Turns);
            }

            return DescribeDestinationTile();
        }

        private string DescribeDestinationTile()
        {
            return ModText.Get(ModStrings.Events.DestinationSet, WielderName, SquareCoordinateFormatter.Format(Destination));
        }

        // A route that ends in an interaction names it after the last step, so the
        // walk and what it is for are heard in the order they happen.
        private string DescribeRoute(bool useLongDirections)
        {
            string cost = DescribeCost(Route.Turns);
            string steps = DescribeSteps(Route.Steps, useLongDirections);
            if (Route.Interaction == null || !Route.Interaction.HasAction)
            {
                return ModText.Get(ModStrings.Events.DestinationSetRoute, cost, WielderName, steps);
            }

            return ModText.Get(
                ModStrings.Events.DestinationSetRouteInteraction,
                cost,
                WielderName,
                steps,
                Route.Interaction.ActionText,
                Route.Interaction.TargetName);
        }

        private string DescribeInteraction(WielderRouteInteraction interaction, IReadOnlyList<WielderRouteTurn> turns)
        {
            if (turns.Count == 0)
            {
                return ModText.Get(
                    ModStrings.Events.DestinationSetInteractionFree,
                    WielderName,
                    interaction.ActionText,
                    interaction.TargetName);
            }

            return ModText.Get(
                ModStrings.Events.DestinationSetInteraction,
                DescribeCost(turns),
                WielderName,
                interaction.ActionText,
                interaction.TargetName);
        }

        private static string DescribeCost(IReadOnlyList<WielderRouteTurn> turns)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < turns.Count; i++)
            {
                parts.Add(DescribeTurnCost(turns[i]));
            }

            return ModText.JoinListWithCommas(parts);
        }

        // Travel turns are ordinals counting the current turn as 1, so speech
        // drops one to say how long the wait is, matching the route preview.
        private static string DescribeTurnCost(WielderRouteTurn turn)
        {
            string cost = FormatCost(turn.Cost);
            if (turn.TravelTurns <= 1)
            {
                return ModText.Get(ModStrings.Events.RouteCostThisTurn, cost);
            }

            return turn.TravelTurns == 2
                ? ModText.Get(ModStrings.Events.RouteCostNextTurn, cost)
                : ModText.Get(ModStrings.Events.RouteCostInTurns, cost, turn.TravelTurns - 1);
        }

        private static string FormatCost(float cost)
        {
            return AdventureMapTileSpeechFormatter.FormatMovementNumber(cost);
        }

        // Steps follow the scanner's Long directions setting, so a route reads as
        // "2n, ne" by default and "2 north, northeast" when it is on. A run of one
        // is named on its own, since a count in front of every single step would
        // be more to listen to than it is worth.
        private static string DescribeSteps(IReadOnlyList<ScannerDirectionStep> steps, bool useLongForm)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < steps.Count; i++)
            {
                parts.Add(steps[i].Count == 1
                    ? ScannerDirectionUtility.FormatDirection(steps[i].Direction, useLongForm)
                    : ScannerDirectionUtility.FormatStep(steps[i], useLongForm));
            }

            return ModText.JoinListWithCommas(parts);
        }
    }

    public sealed class MapDestinationClearedEvent : IAccessibilityEvent
    {
        public MapDestinationClearedEvent(int wielderId, string wielderName)
        {
            WielderId = wielderId;
            WielderName = string.IsNullOrWhiteSpace(wielderName) ? ModText.Get(ModStrings.Events.Wielder) : wielderName;
        }

        public string Kind { get { return AccessibilityEvents.Map.DestinationCleared; } }
        public int WielderId { get; private set; }

        public string WielderName { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.DestinationCleared, WielderName);
        }
    }

    /// <summary>Why the game just refused a destination with its own "No available path", said
    /// after that line: the wielders in sight and the objects in the way, or the destination cut off
    /// by cliffs or impassable ground, or, where the cause is out of sight or unexplored, the nearest
    /// reachable tile (AdventureMapAdapter.PathBlockers).</summary>
    public sealed class MapPathBlockedEvent : IAccessibilityEvent
    {
        public MapPathBlockedEvent(NoPathReport report)
        {
            Report = report;
        }

        public string Kind { get { return AccessibilityEvents.Notification.PathBlocked; } }

        public NoPathReport Report { get; private set; }

        public string GetSpeechText()
        {
            if (Report == null || Report.IsEmpty)
            {
                return string.Empty;
            }

            List<string> sentences = new List<string>();
            if (Report.Blockers.Count > 0)
            {
                List<string> names = new List<string>();
                for (int i = 0; i < Report.Blockers.Count; i++)
                {
                    PathBlocker blocker = Report.Blockers[i];
                    string where = SquareCoordinateFormatter.Format(blocker.Tile);
                    names.Add(string.IsNullOrWhiteSpace(blocker.Name)
                        ? ModText.Get(ModStrings.Events.PathBlockerObjectAt, where)
                        : ModText.Get(ModStrings.Events.PathBlockerAt, blocker.Name, where));
                }

                sentences.Add(ModText.Get(ModStrings.Events.PathBlockedBy, ModText.JoinList(names)));
            }

            if (Report.NearestReachable.HasValue)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathNearestReachable, SquareCoordinateFormatter.Format(Report.NearestReachable.Value)));
            }

            if (Report.CutOffByCliffs && Report.CutOffByGround)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathCutOffByCliffsAndGround));
            }
            else if (Report.CutOffByCliffs)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathCutOffByCliffs));
            }
            else if (Report.CutOffByGround)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathCutOffByGround));
            }

            return ModText.JoinList(ModStrings.Common.SentenceSeparator, sentences);
        }
    }

    public sealed class MapActionFailedEvent : IAccessibilityEvent
    {
        // This is an accessibility mod failure, not a native game denial.
        // Native movement/action denials are surfaced from AdventureMenuSystem
        // notification hooks and should keep using those game-authored messages.
        public MapActionFailedEvent(Vector2Int tile, string message)
        {
            Tile = tile;
            Message = message ?? string.Empty;
        }

        public string Kind { get { return AccessibilityEvents.Map.ActionFailed; } }
        public Vector2Int Tile { get; private set; }

        public string Message { get; private set; }

        public string GetSpeechText()
        {
            return ModText.Get(ModStrings.Events.ModError, Message);
        }
    }

    public sealed class MapHudVisibilityChangedEvent : IAccessibilityEvent
    {
        public MapHudVisibilityChangedEvent(bool isVisible)
        {
            IsVisible = isVisible;
        }

        public string Kind { get { return AccessibilityEvents.Map.HudVisibilityChanged; } }

        public bool IsVisible { get; private set; }

        public string GetSpeechText()
        {
            return IsVisible ? ModText.Get(ModStrings.Events.HudOpen) : ModText.Get(ModStrings.Events.HudClosed);
        }
    }

    public sealed class MapCameraFocusEvent : IAccessibilityEvent
    {
        public MapCameraFocusEvent(Vector2Int tile)
            : this(tile, announce: false)
        {
        }

        public MapCameraFocusEvent(Vector2Int tile, bool announce)
        {
            Tile = tile;
            Announce = announce;
        }

        public string Kind { get { return AccessibilityEvents.Map.CameraFocus; } }

        public Vector2Int Tile { get; private set; }

        public bool Announce { get; private set; }

        public string GetSpeechText()
        {
            return Announce
                ? ModText.Get(ModStrings.Events.MapCameraFocus, SquareCoordinateFormatter.Format(Tile))
                : string.Empty;
        }
    }

    /// <summary>A minimap ping the game drew for the player in control (multiplayer-plan.md B3): an
    /// ally's, named, or the player's own coming back from the game, which sends every ping to the
    /// sender's client too. The place is the tile as the cursor reads it.</summary>
    public sealed class MapPingEvent : IAccessibilityEvent
    {
        private readonly AdventureMapTile _tile;

        public MapPingEvent(string senderName, bool isOwn, AdventureMapTile tile)
        {
            SenderName = senderName;
            IsOwn = isOwn;
            _tile = tile;
        }

        public string Kind
        {
            get { return IsOwn ? AccessibilityEvents.Map.PingSent : AccessibilityEvents.Notification.PingReceived; }
        }

        public string SenderName { get; private set; }

        public bool IsOwn { get; private set; }

        public string GetSpeechText()
        {
            return Compose(SenderName, IsOwn, new AdventureMapTileSpeechFormatter().DescribeTile(_tile));
        }

        public static string Compose(string senderName, bool isOwn, string place)
        {
            return isOwn || string.IsNullOrWhiteSpace(senderName)
                ? ModText.Get(ModStrings.Events.PingSent, place)
                : ModText.Get(ModStrings.Events.PlayerPinged, senderName, place);
        }
    }

    public sealed class MapRoundChangedEvent : IAccessibilityEvent
    {
        public MapRoundChangedEvent(string roundLabel)
        {
            RoundLabel = roundLabel;
        }

        public string Kind { get { return AccessibilityEvents.Map.RoundChanged; } }

        public string RoundLabel { get; private set; }

        public string GetSpeechText()
        {
            return RoundLabel ?? string.Empty;
        }
    }
}
