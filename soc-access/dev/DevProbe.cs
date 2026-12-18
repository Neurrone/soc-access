using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using SongsOfConquest.Common;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Battlefields;
using SongsOfConquestAccess.Loader.Dev;
using SongsOfConquestAccess.Screens;
using UnityEngine;
using Zenject;

namespace SongsOfConquestAccess.Dev
{
    /// <summary>
    /// The questions a test asks over and over, each as one compile-checked call.
    ///
    /// POST /eval can reach all of this already - that is the point of the REPL - but reaching it
    /// there means writing the traversal by hand every time: a null check, two casts and a string
    /// concatenation, in a language with no `using` directives and one statement per request. Every
    /// one of those questions has exactly one right answer, and every hand-written traversal is a
    /// chance to get it subtly wrong and believe the result. So they live here instead, in a file the
    /// compiler checks, and /eval bodies become <c>SongsOfConquestAccess.Dev.DevProbe.State()</c>.
    ///
    /// Everything returns JSON, and everything that can fail fails as <c>{"error": ...}</c> rather
    /// than by throwing: a probe called from a wait-loop must always answer.
    ///
    /// Main-thread only - all of it reads live game state.
    /// </summary>
    public static class DevProbe
    {
        /// <summary>The screen on top of the mod's stack, or null when there is none.</summary>
        public static string Screen()
        {
            return Guarded(json =>
            {
                SongsOfConquestAccess.Screens.Screen top = Top();
                json.WritePropertyName("screen");
                json.WriteValue(top == null ? null : top.GetType().Name);
            });
        }

        /// <summary>The whole stack, bottom first.</summary>
        public static string Stack()
        {
            return Guarded(json =>
            {
                json.WritePropertyName("stack");
                json.WriteStartArray();
                IReadOnlyList<SongsOfConquestAccess.Screens.Screen> stack = Stacked();
                if (stack != null)
                {
                    for (int i = 0; i < stack.Count; i++)
                    {
                        json.WriteValue(stack[i].GetType().Name);
                    }
                }

                json.WriteEndArray();
            });
        }

        /// <summary>
        /// One word for where the game is, which is what a launcher script waits on. Decided from the
        /// stack in a fixed order, because several of these are true at once: a popup over the
        /// adventure map is a dialog, and the loading screen wins over everything because nothing else
        /// on the stack can be acted on while it is up.
        /// </summary>
        public static string State()
        {
            return Guarded(json =>
            {
                IReadOnlyList<SongsOfConquestAccess.Screens.Screen> stack = Stacked();
                SongsOfConquestAccess.Screens.Screen top = stack == null || stack.Count == 0 ? null : stack[stack.Count - 1];
                json.WritePropertyName("state");
                json.WriteValue(Describe(stack, top));
                json.WritePropertyName("top");
                json.WriteValue(top == null ? null : top.GetType().Name);
            });
        }

        /// <summary>
        /// How long the current screen's adapter takes to build (<c>adapter-lifetime-plan.md</c>,
        /// Phase 0): the screen's own <c>ResolveMenu</c> once, then its <c>Adapt</c> over that menu
        /// <paramref name="runs"/> times, each adapter disposed before the next is built. The
        /// screen's live adapter is not touched. <c>firstMs</c> includes JIT; <c>meanMs</c> and
        /// <c>maxMs</c> are over the remaining runs.
        /// </summary>
        public static string TimeAdapt(int runs = 20)
        {
            return Guarded(json =>
            {
                SongsOfConquestAccess.Screens.Screen screen = SocAccessMod.Instance == null || SocAccessMod.Instance.ScreenManager == null
                    ? null
                    : SocAccessMod.Instance.ScreenManager.Current;
                const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic;
                System.Reflection.MethodInfo resolve = screen == null ? null : screen.GetType().GetMethod("ResolveMenu", Flags);
                System.Reflection.MethodInfo adapt = screen == null ? null : screen.GetType().GetMethod("Adapt", Flags);
                json.WritePropertyName("screen");
                json.WriteValue(screen == null ? null : screen.GetType().Name);
                if (resolve == null || adapt == null)
                {
                    json.WritePropertyName("error");
                    json.WriteValue("the current screen is not a LiveScreen");
                    return;
                }

                object menu = resolve.Invoke(screen, null);
                if (menu == null)
                {
                    json.WritePropertyName("error");
                    json.WriteValue("the screen's source found no menu");
                    return;
                }

                double first = 0;
                double total = 0;
                double max = 0;
                int count = Math.Max(2, runs);
                for (int i = 0; i < count; i++)
                {
                    System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
                    object adapter = adapt.Invoke(screen, new[] { menu });
                    watch.Stop();
                    (adapter as IDisposable)?.Dispose();
                    double ms = watch.Elapsed.TotalMilliseconds;
                    if (i == 0)
                    {
                        first = ms;
                        continue;
                    }

                    total += ms;
                    max = Math.Max(max, ms);
                }

                json.WritePropertyName("firstMs");
                json.WriteValue(Math.Round(first, 3));
                json.WritePropertyName("meanMs");
                json.WriteValue(Math.Round(total / (count - 1), 3));
                json.WritePropertyName("maxMs");
                json.WriteValue(Math.Round(max, 3));
            });
        }

        /// <summary>
        /// Press "any key" on the loading-complete screen the way the game's own key handling does
        /// (<see cref="Adapters.LoadingScreenAdapter.Continue"/>). <c>continued</c> is false when
        /// that screen is not up or the scene loader is not yet waiting for it.
        /// </summary>
        public static string ContinueLoading()
        {
            return Guarded(json =>
            {
                json.WritePropertyName("continued");
                json.WriteValue(PressContinue());
            });
        }

        /// <summary>The shared implementation: the loading-complete screen the mod has on its stack,
        /// continued natively. False when there is none to continue.</summary>
        public static bool PressContinue()
        {
            ScreenManager screens = SocAccessMod.Instance?.ScreenManager;
            LoadingCompleteScreen loading = screens == null ? null : screens.Get<LoadingCompleteScreen>();
            return loading != null && loading.Adapter != null && loading.Adapter.Continue();
        }

        /// <summary>
        /// The saves the game's load menu would list, newest first - name, when it was written, and
        /// whether the game reads it as corrupt.
        ///
        /// It asks the same service the menu asks (<c>IGameLoader.ListAll</c>, which is what the main
        /// menu's Continue button uses), so no menu has to be opened and nothing on screen moves. The
        /// listing is a UniTask; local file listing completes inside the call, and an answer that
        /// somehow did not is reported rather than waited for, because a probe may not block the frame
        /// the continuation would need.
        /// </summary>
        public static string Saves()
        {
            return Guarded(json =>
            {
                IGameLoader loader = ProjectContext.Instance == null
                    ? null
                    : ProjectContext.Instance.Container.TryResolve<IGameLoader>();
                if (loader == null)
                {
                    json.WritePropertyName("error");
                    json.WriteValue("the game's save loader is not up yet");
                    return;
                }

                List<LoadGameDefinition> saves = new List<LoadGameDefinition>();
                UniTask listing = loader.ListAll(AdventureGameMode.Skirmish, saves);
                if (listing.Status != UniTaskStatus.Succeeded)
                {
                    json.WritePropertyName("error");
                    json.WriteValue("the save listing did not complete within the call (" + listing.Status + ")");
                    return;
                }

                saves.Sort((left, right) => right.LastWriteTime.CompareTo(left.LastWriteTime));
                json.WritePropertyName("saves");
                json.WriteStartArray();
                for (int i = 0; i < saves.Count; i++)
                {
                    json.WriteStartObject();
                    json.WritePropertyName("name");
                    json.WriteValue(saves[i].SaveName);
                    json.WritePropertyName("written");
                    json.WriteValue(
                        saves[i]
                            .LastWriteTime.ToUniversalTime()
                            .ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)
                    );
                    json.WritePropertyName("corrupt");
                    json.WriteValue(saves[i].Corrupt);
                    json.WriteEndObject();
                }

                json.WriteEndArray();
            });
        }

        private static string Describe(IReadOnlyList<SongsOfConquestAccess.Screens.Screen> stack, SongsOfConquestAccess.Screens.Screen top)
        {
            if (top == null)
            {
                return "none";
            }

            if (Present(stack, "LoadingCompleteScreen"))
            {
                return "loading";
            }

            string topName = top.GetType().Name;
            if (topName == "MessageDialogScreen"
                || topName.EndsWith("PopupScreen", StringComparison.Ordinal))
            {
                return "dialog";
            }

            if (Present(stack, "CombatScreen"))
            {
                return "combat";
            }

            if (Present(stack, "AdventureMapScreen"))
            {
                // Only the map itself is "ingame": a menu stacked over it (the load menu, the
                // wielder sheet, options) is something a launcher's wait must not mistake for a
                // playable map, and it is dismissed the way a dialog is.
                return topName == "AdventureMapScreen" ? "ingame" : "dialog";
            }

            for (int i = 0; i < stack.Count; i++)
            {
                string name = stack[i].GetType().Name;
                if (name.StartsWith("AdventureLobby", StringComparison.Ordinal)
                    && name.EndsWith("Screen", StringComparison.Ordinal))
                {
                    return "lobby";
                }
            }

            return "menu";
        }

        private static bool Present(IReadOnlyList<SongsOfConquestAccess.Screens.Screen> stack, string typeName)
        {
            for (int i = 0; i < stack.Count; i++)
            {
                if (stack[i].GetType().Name == typeName)
                {
                    return true;
                }
            }

            return false;
        }

        private static SongsOfConquestAccess.Screens.Screen Top()
        {
            ScreenManager screens = SocAccessMod.Instance?.ScreenManager;
            return screens == null ? null : screens.Current;
        }

        private static IReadOnlyList<SongsOfConquestAccess.Screens.Screen> Stacked()
        {
            ScreenManager screens = SocAccessMod.Instance?.ScreenManager;
            return screens == null ? null : screens.Stack;
        }

        /// <summary>
        /// The tiles within <paramref name="radius"/> steps of the selected wielder (a square,
        /// so <c>2</c> is 5x5), read straight from the game state with no fog applied. Each tile
        /// says <c>free</c> when the game's own placement validator would accept a map entity
        /// there (<see cref="DevFixtures.Obstacle"/>: static walkability, no entity, no
        /// commander), and otherwise names the <c>obstacle</c>. Ask this before
        /// <see cref="DevFixtures.SpawnAt"/> and pick a free tile; a blueprint wider than one
        /// tile needs its whole footprint free, which <c>SpawnAt</c> checks itself.
        /// </summary>
        public static string TilesAround(int radius = 2)
        {
            return Guarded(json =>
            {
                IClientAdventureFacade facade = DevFixtures.ResolveFromScenes<IClientAdventureFacade>();
                ISelectionHandler selection = DevFixtures.ResolveFromScenes<ISelectionHandler>();
                if (facade == null || facade.Level == null || selection == null)
                {
                    json.WritePropertyName("error");
                    json.WriteValue("no adventure scene is up");
                    return;
                }

                ICommanderState wielder = selection.SelectedCommander;
                if (wielder == null)
                {
                    json.WritePropertyName("error");
                    json.WriteValue("no wielder is selected");
                    return;
                }

                Vector2Int center = wielder.Position;
                json.WritePropertyName("wielder");
                json.WriteValue(facade.Commanders.GetName(wielder.Id));
                json.WritePropertyName("center");
                json.WriteValue(center.x + "," + center.y);
                json.WritePropertyName("tiles");
                json.WriteStartArray();
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        Vector2Int point = new Vector2Int(center.x + dx, center.y + dy);
                        if (point.x < 0 || point.y < 0 || point.x >= facade.Level.Width || point.y >= facade.Level.Height)
                        {
                            continue;
                        }

                        json.WriteStartObject();
                        json.WritePropertyName("x");
                        json.WriteValue(point.x);
                        json.WritePropertyName("y");
                        json.WriteValue(point.y);
                        string obstacle = DevFixtures.Obstacle(facade, point);
                        if (obstacle != null)
                        {
                            json.WritePropertyName("obstacle");
                            json.WriteValue(obstacle);
                        }

                        json.WritePropertyName("free");
                        json.WriteValue(obstacle == null);
                        json.WriteEndObject();
                    }
                }

                json.WriteEndArray();
            });
        }

        /// <summary>The placement page's ground against the dumped layout's: for every cell of the
        /// open page, whether the page calls it impassable where
        /// <c>battlefields/&lt;LevelType&gt;/&lt;PathName&gt;.json</c> does. The two read the same
        /// bytes through the same cost rule, so any mismatch is a bug in one of them. Also answers
        /// the page's groups of ground and its choke points, which is what a description points at.
        /// </summary>
        public static string PlacementTerrainVersusDump(string dumpPath)
        {
            return Guarded(json =>
            {
                ScreenManager screens = SocAccessMod.Instance?.ScreenManager;
                PreBattleMenuScreen screen = screens == null ? null : screens.Registered<PreBattleMenuScreen>();
                PreBattleMenuAdapter adapter = screen == null ? null : screen.Live;
                BattlefieldTerrain terrain = adapter == null ? null : adapter.GetTerrain();
                if (terrain == null)
                {
                    json.WritePropertyName("error");
                    json.WriteValue("no placement page with a battlefield is open");
                    return;
                }

                if (!System.IO.File.Exists(dumpPath))
                {
                    json.WritePropertyName("error");
                    json.WriteValue("no dump at " + dumpPath);
                    return;
                }

                DumpedLayout dump = JsonConvert.DeserializeObject<DumpedLayout>(System.IO.File.ReadAllText(dumpPath));
                List<DumpedCell> cells = dump != null && dump.Cells != null ? dump.Cells : new List<DumpedCell>();
                json.WritePropertyName("battlefield");
                json.WriteValue(adapter.BattlefieldKey);
                json.WritePropertyName("size");
                json.WriteValue(terrain.Size.x + "x" + terrain.Size.y);
                json.WritePropertyName("dumpedCells");
                json.WriteValue(cells.Count);
                json.WritePropertyName("mismatches");
                json.WriteStartArray();
                int mismatches = 0;
                for (int i = 0; i < cells.Count; i++)
                {
                    Vector2Int point = new Vector2Int(cells[i].X, cells[i].Y);
                    BattlefieldCellKind kind = terrain.GetKind(point);
                    bool page = kind != BattlefieldCellKind.Flat
                        && kind != BattlefieldCellKind.Elevated
                        && kind != BattlefieldCellKind.Cliff
                        && kind != BattlefieldCellKind.Unreachable;
                    if (page == cells[i].Impassable)
                    {
                        continue;
                    }

                    mismatches++;
                    json.WriteStartObject();
                    json.WritePropertyName("cell");
                    json.WriteValue(point.x + "," + point.y);
                    json.WritePropertyName("page");
                    json.WriteValue(kind.ToString());
                    json.WritePropertyName("dump");
                    json.WriteValue(cells[i].Impassable ? "impassable" : "walkable");
                    json.WriteEndObject();
                }

                json.WriteEndArray();
                json.WritePropertyName("mismatchCount");
                json.WriteValue(mismatches);
                json.WritePropertyName("regions");
                json.WriteValue(terrain.Regions.Count);
                json.WritePropertyName("chokePoints");
                json.WriteStartArray();
                for (int i = 0; i < terrain.Regions.Count; i++)
                {
                    BattlefieldRegion region = terrain.Regions[i];
                    if (region.Kind != BattlefieldRegionKind.ChokePoint)
                    {
                        continue;
                    }

                    json.WriteStartArray();
                    for (int c = 0; c < region.Cells.Count; c++)
                    {
                        json.WriteValue(region.Cells[c].x + "," + region.Cells[c].y);
                    }

                    json.WriteEndArray();
                }

                json.WriteEndArray();
            });
        }

        private sealed class DumpedLayout
        {
            [JsonProperty("cells")]
            public List<DumpedCell> Cells { get; set; }
        }

        private sealed class DumpedCell
        {
            [JsonProperty("x")]
            public int X { get; set; }

            [JsonProperty("y")]
            public int Y { get; set; }

            [JsonProperty("impassable")]
            public bool Impassable { get; set; }
        }

        /// <summary>The three turn timers (multiplayer-plan.md A4): each one's seconds left for the
        /// player (-1 for none running, null where its page is not up), and the time-left key's answer.
        /// </summary>
        public static string TurnTimers()
        {
            return Guarded(json =>
            {
                ScreenManager screens = SocAccessMod.Instance != null ? SocAccessMod.Instance.ScreenManager : null;
                PreBattleMenuScreen preBattle = screens != null ? screens.Get<PreBattleMenuScreen>() : null;
                CombatScreen combat = screens != null ? screens.Get<CombatScreen>() : null;
                AdventureMapScreen map = screens != null ? screens.Get<AdventureMapScreen>() : null;
                WriteTimer(json, "preBattle", preBattle != null ? preBattle.Live : null);
                WriteTimer(json, "combat", combat != null && combat.Live != null ? combat.Live.TurnTimer : null);
                WriteTimer(json, "map", map != null && map.Live != null && map.Live.Hud != null ? map.Live.Hud.TurnTimer : null);
                json.WritePropertyName("key");
                json.WriteValue(TurnTimerAnnouncer.SecondsLeft(screens));
            });
        }

        /// <summary>The spatial voice: whether it is up, its voices, and every object named after it
        /// with its source's clip, so a reload can be checked for a stray or a source still playing.</summary>
        public static string SpatialVoice()
        {
            return Guarded(json =>
            {
                Speech.SpatialVoice voice = Speech.SpeechPipeline.Spatial as Speech.SpatialVoice;
                json.WritePropertyName("ready");
                json.WriteValue(voice != null && voice.Ready);
                json.WritePropertyName("voices");
                json.WriteStartArray();
                if (voice != null)
                {
                    foreach (Speech.SpatialVoiceEntry entry in voice.Voices)
                    {
                        json.WriteValue(entry.Name + " | " + entry.Language);
                    }
                }

                json.WriteEndArray();
                json.WritePropertyName("objects");
                json.WriteStartArray();
                foreach (UnityEngine.AudioSource source in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.AudioSource>())
                {
                    if (source == null || !source.gameObject.name.StartsWith("SongsOfConquestAccess_SpatialVoice", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    json.WriteValue(
                        source.gameObject.name + " playing=" + source.isPlaying
                        + (source.clip != null ? " clip=" + source.clip.length.ToString("0.00") + "s " + source.clip.frequency + "Hz " + source.clip.channels + "ch" : " clip=none"));
                }

                json.WriteEndArray();
            });
        }

        /// <summary>The running battle's two sides as the game and the mod see them: each side's team,
        /// whether it is local and on AI, the team in control, the current troop's team and the side
        /// the mod words the battle for (<c>BattleFacadeState.LocalTeamId</c>).</summary>
        public static string Battle()
        {
            return Guarded(json =>
            {
                ScreenManager screens = SocAccessMod.Instance != null ? SocAccessMod.Instance.ScreenManager : null;
                CombatScreen combat = screens != null ? screens.Get<CombatScreen>() : null;
                SongsOfConquest.Client.Battle.IClientBattleFacade facade = combat != null && combat.Live != null
                    ? PrivateField(combat.Live, "_facade") as SongsOfConquest.Client.Battle.IClientBattleFacade
                    : null;
                if (facade == null || facade.Teams == null)
                {
                    json.WritePropertyName("battle");
                    json.WriteNull();
                    return;
                }

                foreach (KeyValuePair<string, ITeamState> side in new[]
                {
                    new KeyValuePair<string, ITeamState>("attacker", facade.Teams.AttackingTeam),
                    new KeyValuePair<string, ITeamState>("defender", facade.Teams.DefendingTeam),
                })
                {
                    json.WritePropertyName(side.Key);
                    json.WriteValue(side.Value == null ? null : side.Value.Id + " local=" + facade.Teams.GetIsLocal(side.Value.Id) + " ai=" + side.Value.AiMode);
                }

                json.WritePropertyName("inControl");
                json.WriteValue(facade.Teams.LocalTeamIdInControl);
                json.WritePropertyName("current");
                json.WriteValue(facade.Teams.Current != null ? facade.Teams.Current.Id : -1);
                json.WritePropertyName("wordedFor");
                json.WriteValue(BattleFacadeState.LocalTeamId(facade));
            });
        }

        /// <summary>The running adventure as the game state holds it: round, current turn and turn
        /// style, each team's alive state, AI mode and gold, and every living wielder's team,
        /// tile and moves left. What a save and its resume are compared by.</summary>
        public static string Game()
        {
            return Guarded(json =>
            {
                SocAccessMod mod = SocAccessMod.Instance;
                IClientAdventureFacade facade = mod == null ? null : mod.Context.Game as IClientAdventureFacade;
                if (facade == null || facade.Teams == null)
                {
                    json.WritePropertyName("game");
                    json.WriteNull();
                    return;
                }

                json.WritePropertyName("round");
                json.WriteValue(facade.Teams.CurrentRound);
                json.WritePropertyName("turn");
                json.WriteValue(facade.Teams.CurrentTurn);
                json.WritePropertyName("style");
                json.WriteValue(facade.Teams.CurrentTurnStyle.ToString());
                json.WritePropertyName("inControl");
                json.WriteValue(facade.Teams.LocalTeamInControlId);
                json.WritePropertyName("teams");
                json.WriteStartArray();
                foreach (ITeamState team in facade.Teams.All)
                {
                    SongsOfConquest.Common.Economy.Resource gold = team.Resources != null
                        ? team.Resources.GetResource(SongsOfConquest.Common.Economy.ResourceType.Gold)
                        : null;
                    json.WriteValue(team.Id + " " + team.StoredName + " alive=" + team.IsAlive + " ai=" + team.AiMode
                        + " gold=" + (gold != null ? gold.Amount : -1));
                }

                json.WriteEndArray();
                json.WritePropertyName("wielders");
                json.WriteStartArray();
                foreach (ICommanderState commander in facade.Commanders.All)
                {
                    if (commander.IsAlive)
                    {
                        json.WriteValue(commander.Id + " team=" + commander.TeamId + " at " + commander.Position.x + "," + commander.Position.y
                            + " moves=" + commander.MovesLeft.ToString("0.##", CultureInfo.InvariantCulture));
                    }
                }

                json.WriteEndArray();
            });
        }

        private static void WriteTimer(JsonTextWriter json, string name, ITurnTimer timer)
        {
            json.WritePropertyName(name);
            if (timer == null)
            {
                json.WriteNull();
                return;
            }

            json.WriteValue(timer.SecondsLeft());
        }

        /// <summary>Every binding of the game's own input asset on a key (the path's last part, such
        /// as <c>t</c>), with the composite it belongs to and that composite's other parts: what a
        /// mod chord on that key is checked against.</summary>
        public static string GameBindings(string key)
        {
            return Guarded(json =>
            {
                object manager = SongsOfConquest.Client.InputManagement.InputManagerStaticAccessUnsafe.Current;
                UnityEngine.InputSystem.InputActionAsset asset = manager == null ? null
                    : HarmonyLib.AccessTools.Field(manager.GetType(), "_actions")?.GetValue(manager) as UnityEngine.InputSystem.InputActionAsset;
                json.WritePropertyName("bindings");
                json.WriteStartArray();
                if (asset != null)
                {
                    string suffix = "/" + key.ToLowerInvariant();
                    foreach (UnityEngine.InputSystem.InputActionMap map in asset.actionMaps)
                    {
                        foreach (UnityEngine.InputSystem.InputAction action in map.actions)
                        {
                            var bindings = action.bindings;
                            for (int i = 0; i < bindings.Count; i++)
                            {
                                string path = bindings[i].effectivePath ?? string.Empty;
                                if (!path.StartsWith("<Keyboard>", StringComparison.Ordinal)
                                    || !path.ToLowerInvariant().EndsWith(suffix, StringComparison.Ordinal))
                                {
                                    continue;
                                }

                                List<string> parts = new List<string>();
                                if (bindings[i].isPartOfComposite)
                                {
                                    int start = i;
                                    while (start > 0 && !bindings[start].isComposite)
                                    {
                                        start--;
                                    }

                                    for (int j = start; j < bindings.Count && (j == start || bindings[j].isPartOfComposite); j++)
                                    {
                                        parts.Add(bindings[j].name + "=" + bindings[j].effectivePath);
                                    }
                                }

                                json.WriteValue(map.name + "/" + action.name + ": " + path
                                    + (parts.Count > 0 ? " in " + string.Join(", ", parts.ToArray()) : string.Empty));
                            }
                        }
                    }
                }

                json.WriteEndArray();
            });
        }

        /// <summary>Every player's per-player state (multiplayer-plan.md A3): the context, the team the
        /// game names, and per team in each store the revealed keys, armed beacon slots, cursor tile and
        /// scanner category index, the map's kept focus, the last lines of the notifications and
        /// last-spoken buffers, and the discovery memory's sizes.</summary>
        public static string Players()
        {
            return Guarded(json =>
            {
                SocAccessMod mod = SocAccessMod.Instance;
                json.WritePropertyName("context");
                json.WriteValue(mod == null ? null : mod.Context.ToString());
                IClientAdventureFacade facade = mod == null ? null : mod.Context.Game as IClientAdventureFacade;
                json.WritePropertyName("gameTeam");
                json.WriteValue(mod != null && mod.ContextReader != null ? mod.ContextReader.TeamOf(facade) : GameContextReader.TeamOf(facade, null));
                json.WritePropertyName("isCurrentLocal");
                json.WriteValue(facade != null && facade.Teams != null && facade.Teams.IsCurrentLocal);
                if (mod == null || mod.Scopes == null)
                {
                    return;
                }

                WriteTeams(json, "revealed", mod.Scopes.Player<SongsOfConquestAccess.Scanner.AdventureMapRevealedRegistry>(), r =>
                    string.Join(", ", System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(r.Entries(), e => e.Key))));
                WriteTeams(json, "beacons", mod.Scopes.Player<SongsOfConquestAccess.Bookmarks.AdventureBeaconArming>(), a =>
                    string.Join(", ", System.Linq.Enumerable.ToArray((HashSet<string>)PrivateField(a, "_armed"))));
                WriteTeams(json, "cursor", mod.Scopes.Player<SongsOfConquestAccess.UI.PlayerMapCursor>(), c =>
                    c.Grid == null ? "no grid" : c.Grid.CursorTile + " category " + PrivateField(PrivateField(c.Grid, "_scanner"), "_categoryIndex")
                    + " beacons audible " + PrivateField(PrivateField(c.Grid, "_beacons"), "_isAudible"));
                WriteTeams(json, "focus", mod.Scopes.Player<SongsOfConquestAccess.UI.PlayerGraphStates>(), g =>
                    string.Join(", ", System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(g.States, kv => kv.Key.Key + "=" + kv.Value.CurKey))));
                WriteTeams(json, "notifications", mod.Scopes.Player<SongsOfConquestAccess.Buffers.PlayerNotifications>(), n => Tail(n.Buffer));
                WriteTeams(json, "lastSpoken", mod.Scopes.Player<SongsOfConquestAccess.Buffers.PlayerLastSpoken>(), l => Tail(l.Buffer));
                WriteTeams(json, "discovery", mod.Scopes.Player<SongsOfConquestAccess.Events.AdventureMapEventListener.DiscoveryMemory>(), d =>
                    "entities " + d.DiscoveredMapEntityIds.Count + ", visible wielders "
                    + string.Join(" ", System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(
                        System.Linq.Enumerable.Where(d.LastVisibleNonLocalCommanders, kv => kv.Value), kv => kv.Key.ToString()))));
            });
        }

        private static void WriteTeams<T>(JsonTextWriter json, string name, SongsOfConquestAccess.Scopes.PlayerScope<T> scope, Func<T, string> describe) where T : class
        {
            json.WritePropertyName(name);
            json.WriteStartObject();
            Dictionary<int, T> byTeam = (Dictionary<int, T>)PrivateField(scope, "_byTeam");
            foreach (KeyValuePair<int, T> entry in byTeam)
            {
                json.WritePropertyName(entry.Key.ToString(CultureInfo.InvariantCulture));
                string text;
                try
                {
                    text = describe(entry.Value);
                }
                catch (Exception e)
                {
                    text = "error: " + e.Message;
                }

                json.WriteValue(text);
            }

            json.WriteEndObject();
        }

        private static string Tail(SongsOfConquestAccess.Buffers.ReviewBuffer buffer)
        {
            List<string> lines = (List<string>)PrivateField(buffer, "_lines");
            int from = Math.Max(0, lines.Count - 4);
            return lines.Count + ": " + string.Join(" | ", lines.GetRange(from, lines.Count - from).ToArray());
        }

        private static object PrivateField(object target, string name)
        {
            System.Reflection.FieldInfo field = target.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            return field == null ? null : field.GetValue(target);
        }

        /// <summary>Every wielder and every owned, pillageable or recruitable structure, one line each:
        /// id, team, name key, position, sight radius, whether the game says it is pillaged, whether the
        /// team's shared fog shows its tile (seen, explored, unexplored), and whether the team's own side
        /// sees it (<see cref="AdventureOwnVision"/>). <paramref name="grep"/> keeps lines holding it.</summary>
        public static string MapThings(string grep = "")
        {
            AdventureMapAdapter map = Map();
            if (map == null)
            {
                return Err("the map is not the top screen");
            }

            IClientAdventureFacade facade = map.Facade;
            int team = facade.Teams.LocalTeamInControlId;
            AdventureOwnVision own = new AdventureOwnVision(facade);
            own.Refresh(team);
            List<string> lines = new List<string> { "team in control " + team + ", shares fog " + own.IsShared };
            foreach (ICommanderState commander in facade.Commanders.All)
            {
                lines.Add("wielder " + commander.Id + " t" + commander.TeamId + " " + facade.Commanders.GetName(commander.Id)
                    + " " + Where(map, own, commander.Position) + " r" + (int)commander.Stats.ViewRadius.GetValue()
                    + " " + commander.InternalState);
            }

            foreach (IMapEntity entity in facade.MapEntities.All)
            {
                int owner = facade.MapEntities.GetOwningTeamId(entity.Id);
                IIsBuildingComponent building;
                ITroopDwellingComponent dwelling;
                bool isBuilding = entity.TryGetComponent<IIsBuildingComponent>(out building);
                bool isDwelling = entity.TryGetComponent<ITroopDwellingComponent>(out dwelling);
                if (!entity.IsEnabled || (owner < 0 && !isBuilding && !isDwelling))
                {
                    continue;
                }

                IClaimableComponent claimable;
                IIsChildComponent child;
                int radius = entity.TryGetComponent<IIsChildComponent>(out child)
                    ? child.ViewRadius
                    : entity.TryGetComponent<IClaimableComponent>(out claimable) ? claimable.ViewRadius : 0;
                lines.Add("entity " + entity.Id + " t" + owner + " bp" + entity.BlueprintId + " " + entity.Category + " "
                    + entity.NameKey + " " + Where(map, own, entity.Position) + " r" + radius
                    + (isBuilding ? " building" : string.Empty) + (isDwelling ? " dwelling" : string.Empty)
                    + (entity.GetIsPillaged() ? " PILLAGED" : string.Empty));
            }

            return string.Join("\n", lines.FindAll(line => line.IndexOf(grep, StringComparison.OrdinalIgnoreCase) >= 0).ToArray());
        }

        /// <summary>What <see cref="AdventureOwnVision"/> costs on this map, in ms: a refresh that reads
        /// the structures again, as after a command, and one that does not, as on a fog update.</summary>
        public static string TimeOwnVision(int runs = 200)
        {
            AdventureMapAdapter map = Map();
            if (map == null)
            {
                return Err("the map is not the top screen");
            }

            int team = map.Facade.Teams.LocalTeamInControlId;
            AdventureOwnVision own = new AdventureOwnVision(map.Facade);
            own.Refresh(team);
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < runs; i++)
            {
                own.Invalidate();
                own.Refresh(team);
            }

            double structures = watch.Elapsed.TotalMilliseconds / runs;
            watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < runs; i++)
            {
                own.Refresh(team);
            }

            return "shared " + own.IsShared + ", after a command " + structures.ToString("0.0000", CultureInfo.InvariantCulture)
                + " ms, otherwise " + (watch.Elapsed.TotalMilliseconds / runs).ToString("0.0000", CultureInfo.InvariantCulture) + " ms";
        }

        private static AdventureMapAdapter Map()
        {
            AdventureMapScreen screen = SocAccessMod.Instance.ScreenManager.Current as AdventureMapScreen;
            return screen != null ? screen.Live : null;
        }

        private static string Where(AdventureMapAdapter map, AdventureOwnVision own, Vector2Int position)
        {
            AdventureMapTile tile = map.GetTile(position);
            return position.x + "," + position.y + " "
                + (tile == null || !tile.IsExplored ? "unexplored" : tile.IsVisible ? "seen" : "explored")
                + (own.Sees(position) ? " own-sight" : string.Empty);
        }

        private static string Guarded(Action<JsonTextWriter> body)
        {
            try
            {
                return DevJson.Write(json =>
                {
                    json.WriteStartObject();
                    body(json);
                    json.WriteEndObject();
                });
            }
            catch (Exception e)
            {
                return Err(e.Message);
            }
        }

        private static string Err(string message)
        {
            return DevJson.Error(message);
        }
    }
}
