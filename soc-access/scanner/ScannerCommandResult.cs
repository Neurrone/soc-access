using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Speech;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    public enum ScannerCommandStatus
    {
        Result,
        NoResults
    }

    public sealed class ScannerCommandResult
    {
        public ScannerCommandResult(ScannerCommandStatus status)
        {
            Status = status;
        }

        public ScannerCommandStatus Status { get; private set; }

        public ScannerResult Result { get; set; }

        public string CategoryLabel { get; set; }

        public string SubcategoryLabel { get; set; }

        public int ResultIndex { get; set; }

        public int ResultCount { get; set; }

        /// <summary>
        /// Whether this announcement leads with the name of the thing being
        /// walked through. Set for a landing that moves to a different item and
        /// cleared for a step between copies of the same one.
        /// </summary>
        public bool IncludeItemName { get; set; }

        public IReadOnlyList<ScannerDirectionStep> Directions { get; set; }

        public bool HasOrigin { get; set; }

        public Vector2Int Origin { get; set; }

        public bool IncludePath { get; set; }

        /// <summary>
        /// Narrows the announcement to how far away the current result is and
        /// which way it lies. Used by the dedicated readout key, which exists so
        /// the player can re-check a bearing without sitting through the whole
        /// result again.
        /// </summary>
        public bool DistanceAndDirectionOnly { get; set; }

        public bool Wrapped { get; set; }

        /// <summary>The cluster this announcement lands on, said after the member, and every member
        /// of it, the result among them; null where the announcement is one result alone.</summary>
        public ScannerCluster Cluster { get; set; }

        public IReadOnlyList<ScannerResult> ClusterMembers { get; set; }

        public string NoResultsText { get; set; }

        public SpeechRequest ToSpeechRequest(
            Func<ScannerResult, IReadOnlyList<ScannerDirectionStep>, int, int, bool, IScannerSpeechContext> speechContextProvider)
        {
            if (Status == ScannerCommandStatus.NoResults)
            {
                return BuildNoResults();
            }

            if (Result == null)
            {
                return BuildNoResults();
            }

            if (DistanceAndDirectionOnly)
            {
                return BuildDistanceAndDirection();
            }

            if (speechContextProvider == null)
            {
                return BuildNoResults();
            }

            IScannerSpeechContext context = speechContextProvider(Result, ClusterDirections(), ResultIndex, ResultCount, IncludeItemName);
            // A landing on a cluster reads the cluster announcement, from the same facts.
            SpeechRequest request = context == null
                ? BuildNoResults()
                : Cluster != null
                    ? new SpeechRequest(ScannerClusterSpeech.Describe(context.BuildParts(), Cluster, Result, ClusterMembers), interrupt: false)
                    : context.ToSpeechRequest();

            if (IncludePath && !string.IsNullOrWhiteSpace(CategoryLabel) && !string.IsNullOrWhiteSpace(SubcategoryLabel))
            {
                return new SpeechRequest(
                    ModText.Get(ModStrings.UI.ScannerPath, CategoryLabel, SubcategoryLabel, request.Text),
                    request.Interrupt);
            }

            return request;
        }

        private SpeechRequest BuildDistanceAndDirection()
        {
            return new SpeechRequest(
                FormatDistanceAndDirection(ModSettings.ScannerUsesLongDirections),
                interrupt: false);
        }

        /// <summary>
        /// The direction runs carry their own counts, so their sum is the
        /// distance and speaking a total first would only repeat it.
        /// </summary>
        /// <summary>The way to the result as a cluster landing reads it: the zone of control the
        /// line opens with already says its guard is in the way, so a route blocked by that same
        /// army alone, by its game id, drops its "blocked by" and keeps the steps. A route another army
        /// blocks, even one of the same name, or a line that does not name the zone, keeps it.</summary>
        private IReadOnlyList<ScannerDirectionStep> ClusterDirections()
        {
            ScannerDirections blocked = Directions as ScannerDirections;
            if (Cluster == null
                || blocked == null
                || blocked.NoPath == null
                || blocked.NoPath.Blockers.Count != 1
                || blocked.NoPath.Blockers[0].Kind != PathBlockerKind.Wielder
                || blocked.NoPath.Blockers[0].Id != Cluster.GuardId
                || !ScannerClusterSpeech.SaysZone(Cluster, Result))
            {
                return Directions;
            }

            return new ScannerDirections(blocked);
        }

        /// <summary>The distance and direction keys' readout: the directions, led by why
        /// no route reaches the result where none does. These keys have no announcement
        /// settings, so the blockage is always said here.</summary>
        public string FormatDistanceAndDirection(bool useLongDirections)
        {
            string directions = ScannerSpeechUtility.FormatDirections(Directions, useLongDirections);
            string blocked = ScannerSpeechUtility.FormatBlocked(Directions);
            return string.IsNullOrWhiteSpace(blocked)
                ? directions
                : ModText.JoinListWithCommas(new[] { blocked, directions });
        }

        private SpeechRequest BuildNoResults()
        {
            return new SpeechRequest(
                string.IsNullOrWhiteSpace(NoResultsText)
                    ? ModText.Get(ModStrings.UI.NoScannerResults)
                    : NoResultsText,
                interrupt: false);
        }
    }
}
