using System.Collections;
using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// The way to a result: the runs of the straight line to it, and what the game says stands in
    /// the way of walking there. The report travels with the steps rather than beside them because
    /// both places that speak a result's directions - the result readout and the bearing key - are
    /// handed the list alone.
    /// </summary>
    public sealed class ScannerDirections : IReadOnlyList<ScannerDirectionStep>
    {
        private readonly IReadOnlyList<ScannerDirectionStep> _steps;

        public ScannerDirections(IReadOnlyList<ScannerDirectionStep> steps, NoPathReport noPath = null)
        {
            _steps = steps ?? new List<ScannerDirectionStep>();
            NoPath = noPath;
        }

        /// <summary>Why no route reaches the result, empty where nothing can be named for it. Null
        /// where a route reaches it, and where the cause could not be found.</summary>
        public NoPathReport NoPath { get; private set; }

        public int Count
        {
            get { return _steps.Count; }
        }

        public ScannerDirectionStep this[int index]
        {
            get { return _steps[index]; }
        }

        public IEnumerator<ScannerDirectionStep> GetEnumerator()
        {
            return _steps.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
