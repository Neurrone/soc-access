namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// The custom categories a scanner context starts with, and goes back to on "Reset to
    /// defaults". The adventure map's first slot is Explorer: what a wielder out exploring goes to
    /// - unvisited pickups, every special site, and the resource generators, settlements, troop
    /// sources, buildings and wielders that are neutral or an enemy's. Battle starts empty.
    /// </summary>
    public static class ScannerCustomDefaults
    {
        private static readonly string[][] ExplorerSelectors =
        {
            new[] { ScannerCategoryKeys.Pickups, ScannerSubcategoryKeys.Unvisited },
            new[] { ScannerCategoryKeys.ResourceGenerators, ScannerSubcategoryKeys.Neutral },
            new[] { ScannerCategoryKeys.ResourceGenerators, ScannerSubcategoryKeys.Enemy },
            new[] { ScannerCategoryKeys.SpecialSites, ScannerSubcategoryKeys.All },
            new[] { ScannerCategoryKeys.Wielders, ScannerSubcategoryKeys.Neutral },
            new[] { ScannerCategoryKeys.Wielders, ScannerSubcategoryKeys.Enemy },
            new[] { ScannerCategoryKeys.SettlementsAndBuildSites, ScannerSubcategoryKeys.Neutral },
            new[] { ScannerCategoryKeys.SettlementsAndBuildSites, ScannerSubcategoryKeys.Enemy },
            new[] { ScannerCategoryKeys.TroopSources, ScannerSubcategoryKeys.Neutral },
            new[] { ScannerCategoryKeys.TroopSources, ScannerSubcategoryKeys.Enemy },
            new[] { ScannerCategoryKeys.Buildings, ScannerSubcategoryKeys.Neutral },
            new[] { ScannerCategoryKeys.Buildings, ScannerSubcategoryKeys.Enemy },
        };

        /// <summary>A new set of the context's default slots. <paramref name="explorerName"/> is the
        /// Explorer category's name, localized by the caller.</summary>
        public static ScannerCustomSlots For(string taxonomyKey, string explorerName)
        {
            ScannerCustomSlots slots = new ScannerCustomSlots();
            if (taxonomyKey != ScannerTaxonomyKeys.Adventure)
            {
                return slots;
            }

            ScannerCustomCategory explorer = new ScannerCustomCategory(explorerName);
            for (int i = 0; i < ExplorerSelectors.Length; i++)
            {
                explorer.SetSelector(ExplorerSelectors[i][0], ExplorerSelectors[i][1], true);
            }

            slots.Set(0, explorer);
            return slots;
        }
    }
}
