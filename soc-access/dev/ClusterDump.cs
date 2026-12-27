using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Gamestate.Commander;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Loader.Dev;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.UI;
using Unity.Mathematics;
using UnityEngine;

namespace SongsOfConquestAccess.Dev
{
    /// <summary>
    /// Development only, never spoken: the clusters plan's Phase 0 dump (clusters-plan.md). Writes
    /// the loaded adventure map as one JSON file - every enabled map entity with its interaction and
    /// blocking tiles and, where the scanner lists it, its scanner category and subcategory; every
    /// living commander with its zone of control; and per tile the team's travel cost with and
    /// without the exploration cost - so the cluster rule can be run offline. Called from /eval:
    /// <c>SongsOfConquestAccess.Dev.ClusterDump.Write(@"C:\...\clusters\name.json")</c>.
    /// </summary>
    public static class ClusterDump
    {
        public static string Write(string path)
        {
            try
            {
                AdventureMapScreen screen = SocAccessMod.Instance.ScreenManager.Current as AdventureMapScreen;
                AdventureMapAdapter map = screen != null ? screen.Live : null;
                if (map == null)
                {
                    return DevJson.Error("the map is not the top screen");
                }

                System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
                string json = Json(map);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, json);
                return "wrote " + path + " (" + json.Length + " chars, " + watch.ElapsedMilliseconds + " ms)";
            }
            catch (Exception exception)
            {
                return DevJson.Error(exception.ToString());
            }
        }

        /// <summary>
        /// The clusters of one scanner category's All, as the cluster model makes them now from the
        /// player's own cluster memory: one line per cluster, the centre first, members as
        /// "name x,y", a gone member marked "(gone)", and the time the clustering took. From /eval:
        /// <c>SongsOfConquestAccess.Dev.ClusterDump.Clusters("pickups")</c>.
        /// </summary>
        public static string Clusters(string categoryKey)
        {
            return Clusters(categoryKey, -1);
        }

        /// <summary>The same for the look-around sweep of <paramref name="radius"/> from the map
        /// cursor, in the look-around's own memory scope: <c>ClusterDump.Sweep(10)</c>.</summary>
        public static string Sweep(int radius)
        {
            return Clusters(ScannerCategoryKeys.LookAround, radius);
        }

        private static string Clusters(string categoryKey, int radius)
        {
            try
            {
                AdventureMapScreen screen = SocAccessMod.Instance.ScreenManager.Current as AdventureMapScreen;
                AdventureMapAdapter map = screen != null ? screen.Live : null;
                if (map == null)
                {
                    return DevJson.Error("the map is not the top screen");
                }

                ICommanderState selected = map.SelectionHandler != null ? map.SelectionHandler.SelectedCommander : null;
                PlayerMapCursor cursor = SocAccessMod.Instance.ForPlayer<PlayerMapCursor>();
                Vector2Int origin = radius > 0 && cursor != null && cursor.Grid != null
                    ? cursor.Grid.CursorTile
                    : selected != null ? selected.Position : Vector2Int.zero;
                ScannerSnapshot snapshot = ScannerCustomCategorySynthesizer.ApplyFromSettings(map.BuildScannerSnapshot(origin), map.IsReachableThisTurn);
                if (radius > 0)
                {
                    snapshot = ScannerLookAround.Build(snapshot, origin, radius);
                    if (snapshot == null)
                    {
                        return DevJson.Error("nothing within " + radius + " of " + origin);
                    }
                }

                ScannerCategory category = snapshot.Categories.Find(c => c.Key == categoryKey);
                ScannerSubcategory all = category != null ? category.Subcategories.Find(s => s.Key == ScannerSubcategoryKeys.All) : null;
                if (all == null)
                {
                    return DevJson.Error("no All in " + categoryKey);
                }

                ScannerClusterMemory memory = SocAccessMod.Instance.ForPlayer<ScannerClusterMemory>() ?? new ScannerClusterMemory();
                System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
                IScannerClusterFacts facts = map.CreateClusterFacts();
                Dictionary<string, ScannerResult> byKey = new Dictionary<string, ScannerResult>();
                List<ScannerClusterPoint> points = new List<ScannerClusterPoint>();
                foreach (ScannerResult result in all.AllResults)
                {
                    ScannerClusterPoint point;
                    if (!byKey.ContainsKey(result.Key) && ScannerClusterPoint.TryFrom(result, facts, out point))
                    {
                        byKey.Add(result.Key, result);
                        points.Add(point);
                    }
                }

                List<ScannerClusterShape> shapes = memory.Cluster(categoryKey, category.MembershipStamp, points, facts.IsWalkable, null);
                double ms = watch.Elapsed.TotalMilliseconds;
                List<string> lines = new List<string>();
                foreach (ScannerClusterShape shape in shapes)
                {
                    List<string> members = new List<string>();
                    foreach (ScannerClusterPoint member in shape.Members)
                    {
                        ScannerResult result;
                        string name = byKey.TryGetValue(member.Key, out result) ? result.Label : member.Key + " (gone)";
                        string relevant = result != null && !facts.IsRelevant(member.Id) ? " (spent)" : string.Empty;
                        members.Add(name + relevant + " " + member.Position.x + "," + member.Position.y);
                    }

                    string guard = shape.Guard != ScannerClusterPoint.NoGuard ? "guarded by " + facts.GetGuardName(shape.Guard) + ": " : string.Empty;
                    lines.Add(guard + string.Join("; ", members.ToArray()));
                }

                lines.Sort((a, b) => string.CompareOrdinal(a, b));
                return points.Count + " points, " + shapes.Count + " clusters, " + ms.ToString("0.00", CultureInfo.InvariantCulture) + " ms\n"
                    + string.Join("\n", lines.ToArray());
            }
            catch (Exception exception)
            {
                return DevJson.Error(exception.ToString());
            }
        }

        private static string Json(AdventureMapAdapter map)
        {
            IClientAdventureFacade facade = map.Facade;
            int team = facade.Teams.LocalTeamInControlId;
            int neutral = facade.Teams.GetNeutralTeamId;
            Vector2Int size = map.GetMapSize();
            ICommanderState selected = map.SelectionHandler != null ? map.SelectionHandler.SelectedCommander : null;
            Vector2Int origin = selected != null ? selected.Position : Vector2Int.zero;

            // What the scanner lists now, by entity or commander id: the player's view.
            Dictionary<int, List<string[]>> scanned = new Dictionary<int, List<string[]>>();
            ScannerSnapshot snapshot = map.BuildScannerSnapshot(origin);
            foreach (ScannerCategory category in snapshot.Categories)
            {
                if (category.Key == ScannerCategoryKeys.Terrain || category.Key == ScannerCategoryKeys.Exploration)
                {
                    continue;
                }

                foreach (ScannerSubcategory subcategory in category.Subcategories)
                {
                    foreach (ScannerResult result in subcategory.AllResults)
                    {
                        if (!(result.StableReference is int id) || result.Kind == ScannerResultKind.CommanderZoneOfControl)
                        {
                            continue;
                        }

                        List<string[]> entries;
                        if (!scanned.TryGetValue(id, out entries))
                        {
                            entries = new List<string[]>();
                            scanned.Add(id, entries);
                        }

                        entries.Add(new[] { category.Key, subcategory.Key, result.Label });
                    }
                }
            }

            return DevJson.Write(json =>
            {
                json.WriteStartObject();
                json.WritePropertyName("width");
                json.WriteValue(size.x);
                json.WritePropertyName("height");
                json.WriteValue(size.y);
                json.WritePropertyName("team");
                json.WriteValue(team);
                json.WritePropertyName("neutralTeam");
                json.WriteValue(neutral);
                json.WritePropertyName("selected");
                WritePoint(json, origin);

                json.WritePropertyName("entities");
                json.WriteStartArray();
                foreach (IMapEntity entity in facade.MapEntities.All)
                {
                    if (entity == null || !entity.IsEnabled)
                    {
                        continue;
                    }

                    json.WriteStartObject();
                    json.WritePropertyName("id");
                    json.WriteValue(entity.Id);
                    json.WritePropertyName("name");
                    json.WriteValue(SafeName(map, entity));
                    json.WritePropertyName("nameKey");
                    json.WriteValue(entity.NameKey);
                    json.WritePropertyName("category");
                    json.WriteValue(entity.Category.ToString());
                    json.WritePropertyName("blueprint");
                    json.WriteValue(entity.BlueprintId);
                    json.WritePropertyName("owner");
                    json.WriteValue(facade.MapEntities.GetOwningTeamId(entity.Id));
                    json.WritePropertyName("pos");
                    WritePoint(json, entity.Position);
                    json.WritePropertyName("explored");
                    json.WriteValue(Explored(facade, team, entity.Position));
                    json.WritePropertyName("troopSource");
                    json.WriteValue(entity.HasComponent<IRecruitmentPoolComponent>() || entity.HasComponent<ITroopDwellingComponent>());
                    json.WritePropertyName("artifactMarket");
                    json.WriteValue(entity.HasComponent<IArtifactMarketComponent>());
                    json.WritePropertyName("teleport");
                    json.WriteValue(entity.HasComponent<ITeleportComponent>() || entity.HasComponent<ITownPortalComponent>() || entity.HasComponent<ITownPortalBuildingComponent>());

                    IInteractableComponent interactable;
                    json.WritePropertyName("interaction");
                    WritePoints(json, entity.TryGetComponent<IInteractableComponent>(out interactable) ? interactable.CalculatedInteractionPoints : null);
                    ILocationComponent location;
                    json.WritePropertyName("blocking");
                    WritePoints(json, entity.TryGetComponent<ILocationComponent>(out location) ? location.CalculatedBlockingPoints : null);

                    json.WritePropertyName("scanner");
                    json.WriteStartArray();
                    List<string[]> entries;
                    if (scanned.TryGetValue(entity.Id, out entries))
                    {
                        foreach (string[] entry in entries)
                        {
                            json.WriteStartArray();
                            json.WriteValue(entry[0]);
                            json.WriteValue(entry[1]);
                            json.WriteValue(entry[2]);
                            json.WriteEndArray();
                        }
                    }

                    json.WriteEndArray();
                    json.WriteEndObject();
                }

                json.WriteEndArray();

                json.WritePropertyName("commanders");
                json.WriteStartArray();
                foreach (ICommanderState commander in facade.Commanders.All)
                {
                    if (commander == null || !commander.IsAlive)
                    {
                        continue;
                    }

                    AdventureMapTile tile = map.GetTile(commander.Position);
                    json.WriteStartObject();
                    json.WritePropertyName("id");
                    json.WriteValue(commander.Id);
                    json.WritePropertyName("name");
                    json.WriteValue(AdventureMapEntityLabel.GetCommanderName(facade, commander));
                    json.WritePropertyName("team");
                    json.WriteValue(commander.TeamId);
                    json.WritePropertyName("neutral");
                    json.WriteValue(commander.TeamId == neutral);
                    json.WritePropertyName("state");
                    json.WriteValue(commander.InternalState.ToString());
                    json.WritePropertyName("pos");
                    WritePoint(json, commander.Position);
                    json.WritePropertyName("visible");
                    json.WriteValue(tile != null && tile.IsVisible);
                    json.WritePropertyName("explored");
                    json.WriteValue(tile != null && tile.IsExplored);
                    json.WritePropertyName("scanner");
                    json.WriteValue(scanned.ContainsKey(commander.Id));
                    json.WritePropertyName("zoc");
                    json.WriteStartArray();
                    IEnumerable<int2> zone = facade.Commanders.GetZoneOfControlPoints(team, commander.Id);
                    if (zone != null)
                    {
                        foreach (int2 point in zone)
                        {
                            WritePoint(json, new Vector2Int(point.x, point.y));
                        }
                    }

                    json.WriteEndArray();
                    json.WriteEndObject();
                }

                json.WriteEndArray();

                // One string per row (y), one value per tile: the cost rounded to tenths, "x" for
                // infinite. "cost" adds the exploration cost, "costNoExplore" does not, "explored" is
                // 1 or 0.
                json.WritePropertyName("cost");
                WriteRows(json, size, p => Cost(facade.Level.GetTravelCost(team, p)));
                json.WritePropertyName("costNoExplore");
                WriteRows(json, size, p => Cost(facade.Level.GetTravelCost(team, p, false)));
                // The terrain and the map entities alone, without the dynamic cache that blocks an
                // enemy army's tile and its eight neighbours, and without exploration.
                object entityCache = EntityCache(facade.Level);
                System.Reflection.MethodInfo forTeam = entityCache != null ? entityCache.GetType().GetMethod("GetForTeam") : null;
                json.WritePropertyName("costNoArmies");
                WriteRows(json, size, p => forTeam == null
                    ? "?"
                    : Cost(facade.Level.GetStaticTravelCost(team, p) + (float)forTeam.Invoke(entityCache, new object[] { p, team })));
                json.WritePropertyName("explored");
                WriteRows(json, size, p => Explored(facade, team, p) ? "1" : "0");
                json.WriteEndObject();
            });
        }

        private static object EntityCache(object level)
        {
            for (Type type = level != null ? level.GetType() : null; type != null; type = type.BaseType)
            {
                System.Reflection.FieldInfo field = type.GetField("_cacheManager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                object manager = field != null ? field.GetValue(level) : null;
                if (manager != null)
                {
                    return manager.GetType().GetMethod("GetMapEntityCache").Invoke(manager, null);
                }
            }

            return null;
        }

        private static bool Explored(IClientAdventureFacade facade, int team, Vector2Int point)
        {
            return facade.Level.GetIsPointExplored(team, point);
        }

        private static string SafeName(AdventureMapAdapter map, IMapEntity entity)
        {
            try
            {
                return AdventureMapEntityLabel.GetMapEntityName(map.Facade, map.SelectionHandler, map.LocalizationHandler, entity);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string Cost(float value)
        {
            return float.IsInfinity(value) || float.IsNaN(value) ? "x" : value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static void WriteRows(JsonTextWriter json, Vector2Int size, Func<Vector2Int, string> cell)
        {
            json.WriteStartArray();
            string[] cells = new string[size.x];
            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    cells[x] = cell(new Vector2Int(x, y));
                }

                json.WriteValue(string.Join(" ", cells));
            }

            json.WriteEndArray();
        }

        private static void WritePoints(JsonTextWriter json, Vector2Int[] points)
        {
            json.WriteStartArray();
            if (points != null)
            {
                foreach (Vector2Int point in points)
                {
                    WritePoint(json, point);
                }
            }

            json.WriteEndArray();
        }

        private static void WritePoint(JsonTextWriter json, Vector2Int point)
        {
            json.WriteStartArray();
            json.WriteValue(point.x);
            json.WriteValue(point.y);
            json.WriteEndArray();
        }
    }
}
