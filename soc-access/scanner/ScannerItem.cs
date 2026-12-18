using System.Collections.Generic;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// One named thing inside a subcategory, holding every instance of it.
    /// Twelve chests are a single stop in the item cycle rather than twelve, and
    /// the instance cycle walks the chests themselves.
    /// </summary>
    public sealed class ScannerItem
    {
        private readonly List<ScannerResult> _instances = new List<ScannerResult>();

        public ScannerItem(string key)
        {
            Key = key ?? string.Empty;
        }

        public string Key { get; private set; }

        public List<ScannerResult> Instances
        {
            get { return _instances; }
        }

        /// <summary>The cluster this item is, in a Clusters subcategory, whose instances are its
        /// members; null for every other item.</summary>
        public ScannerCluster Cluster { get; set; }

        /// <summary>
        /// Read from the current membership rather than stored, so a live
        /// re-query that renames the thing renames the item with it.
        /// </summary>
        public string Label
        {
            get { return _instances.Count > 0 ? _instances[0].ItemLabel : Key; }
        }
    }

    /// <summary>What a cluster says besides its members (clusters-plan.md): the commander guarding
    /// it, by its game id and the name it is spoken under, or <see cref="ScannerClusterPoint.NoGuard"/>
    /// and null.</summary>
    public sealed class ScannerCluster
    {
        public ScannerCluster(int guardId, string guardName)
        {
            GuardId = guardId;
            GuardName = guardName;
        }

        public int GuardId { get; private set; }

        public string GuardName { get; private set; }
    }
}
