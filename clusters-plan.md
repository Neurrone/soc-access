# Clusters plan: points of interest grouped the way a sighted player sees them

Written 2026-12-18 from a design conversation with the owner.

## Goal

The scanner and look-around list things by distance, so "wood 5 E, gold 6 W, gold mine 7 E"
hides that two of the three sit together to the east. Collecting resources and getting one's
bearings is the most tedious part of the game. Clusters group nearby points of interest so the
player hears groups, each placed by direction in a voice panned east or west.

## Decisions (owner, 2026-12-18)

- **Cluster rule: centred, radius 3 (revised after Phase 0).** Each cluster has a centre
  member and every other member is at most 3 path steps from it, so every member is near the
  spot the player travels to. Points first chain into groups (links of at most 3 steps between
  points with the same guard); each group is then split greedily: the unassigned point that
  reaches the most unassigned points within 3 steps (ties by position) becomes a centre and
  takes them all, until every point is in exactly one cluster. A pure chain was rejected: on
  Blade's Edge it made one cluster of 24 things 15 tiles across; centred at 3 steps the widest
  cluster on five maps is 6 to 8 tiles (10 only for a town's own buildings). Radius 2 was
  compared and left about a third more things alone for barely smaller clusters.
- **Distance is path steps, not straight-line or movement cost.** Steps are counted by flood
  fill, 8 directions, refusing a diagonal between two blocked tiles (as the game's pathfinder
  does). Interaction tiles (`IInteractableComponent.CalculatedInteractionPoints`) are the
  object's own blocked tiles, so the fill starts on them and steps off. A gold mine 3 east of
  a pile of wood across impassable ground is a separate cluster.
- **No information a sighted player lacks.** Walkable means finite terrain-plus-object cost
  (`GetStaticTravelCost` plus the map-entity cache, reached through the level facade's
  `_cacheManager`) on an explored tile. `GetTravelCost` is not used: its dynamic cache blocks
  every non-allied army's 3 by 3 square, seen or not. Only objects the player has seen are
  clustered.
- **Guards follow the game's tooltip.** An object is guarded when the game's own rule for its
  tooltip's "Guarded" line holds (`AdventureTooltipManager`: a living non-allied commander on
  a neighbouring tile, `AreNeighboursWithValidElevationDifference`), and only while the object
  is in sight, since out of sight the game shows no tooltip; an army or wielder the player
  cannot see now is never used or mentioned. Both neutral armies and enemy wielders guard.
  Links never cross guarding: things link only if guarded by the same commander or both
  unguarded, and everything one commander guards is one cluster, centred on it. The commander
  is a member when the selected category includes it, and the cluster is announced as
  guarded by it.
- **Stability within a game load.** The mod remembers the objects it has seen, so a looted
  pile still holds its cluster: looting and visiting never split a cluster. Guards are not
  remembered: when a neutral army dies or goes out of sight, or an enemy wielder moves away,
  its things become unguarded, the cluster stops saying so and may merge with nearby
  unguarded clusters; when an enemy wielder moves next to things they split off into its
  cluster, the one split allowed, because the map changed. Clusters are recomputed when the
  sweep speaks or a slot key is pressed. A reload recomputes from what is visible.
- **Per-wielder presentation.** A cluster shows only the members still relevant to the
  selected wielder, by the rule `a` (`GetReachableAdventureEntities`) excludes with: pickups
  this wielder visited, pillaged structures not ours, resource generators we own. A cluster
  with nothing left is not presented; switching to a wielder who has not visited the signpost
  brings it back.
- **Scanner integration.** The selected category or custom category decides what is
  clustered. A "Clusters" subcategory sits next to "All": its items are the clusters, and the
  instance level steps through each cluster's members, so the existing jump, directions and
  pathfinding keys work on them.
- **Custom slot keys walk clusters.** `,` `.` `/` (Shift for backwards) step through the
  clusters of custom slots 1-3 instead of single results, replacing the flat walk with no
  setting to bring it back: a thing with no neighbours is a cluster of one. Clusters are
  ordered by the distance to their nearest member under the result-order setting. Each press
  speaks the cluster in the panned voice and selects its member nearest the cursor, always,
  with no position remembered per cluster. `Alt` with the same keys (`Alt+,`, `Alt+Shift+,`,
  and so on) steps through the members of the current cluster, each spoken and panned at its
  own position. `Home`/`J`, `End` and `Backspace` act on the selected member as now. The
  slot's contents decide the clusters; an army is a member only if the slot includes it.
- **Sweep.** Replaces look-around: clusters inside the look-around radius read clockwise from
  north by the bearing of each cluster's nearest member to the cursor, as "Pile of wood 5 E.
  Nearby: gold mine, 2 ancient amber". Next/previous cluster walks the order frozen when the
  sweep spoke. Any key cuts it off.
- **Spatial voice: Unity panning.** The system voice renders the line to samples (Prism
  speak-to-memory on Windows; the existing renderer in `speech/mac/` on the Mac), played
  through a Unity `AudioSource` panned east/west like the sonar. North/south is carried by
  the words. Loadstar is not used: it has no Mac binary.
- **Voice settings.** Windows gets a OneCore voice picker plus rate, volume and boost through
  new Prism bindings; the Mac's system voice gets the same settings; the Speech tab is shown
  on Windows too, holding only these.

## Phases

- [x] **0. Real-map check.** Dump objects, interaction points, travel costs and zones of
  control from several adventure maps and run the cluster rule offline; the owner judges the
  clusters before anything is built.
  - 2026-12-18, run, awaiting the owner's judgement. Maps: Vassals and Villains (`test`, round
    20), The Enemy Revealed (`AutoSave_7`, round 92), its Mission 3 from a new start, and new
    Conquest games on Blade's Edge and The Plateau. Dump: `SongsOfConquestAccess.Dev.ClusterDump.Write(path)`
    (`soc-access/dev/ClusterDump.cs`); the report, the dumps and the script are in the agent's
    scratchpad, `...\scratchpad\clusters\report.md` (not committed). Findings: interaction tiles
    are the object's own blocked tiles, so the fill steps off them; `GetTravelCost` blocks every
    non-allied army's 3 by 3 square, seen or not, so the rule must read terrain plus entity cost
    (`GetStaticTravelCost` + the map-entity cache) masked by exploration, or nothing guarded is
    reachable and hidden armies leak; a zone of control is only the army's 3 by 3 square, so an
    army one tile from a chest does not guard it (whole of The Plateau: 54 of 78 armies guard nothing,
    135 things have an army beside the tile you stand on); the pathfinder is 8-directional and
    refuses a diagonal between two blocked tiles; start areas chain (Blade's Edge's first view is
    one cluster of 27 of 42 points, 15 tiles across), and 2 steps instead of 3 removes most long
    chains while leaving more things alone.
  - 2026-12-18, owner's judgement: the chain rule was replaced by centred clusters at radius 3
    (Decisions above), compared offline against radius 2 on the same five dumps
    (`centre.py`, not committed); guards follow the game's tooltip rule, visible only, and
    enemy wielders guard too. Phase 0 is done.
- [x] **1. Cluster model and memory (offline-tested), adapter facts it needs.**
  - 2026-12-18, done. `scanner/ScannerClusterRule.cs` is the rule (fill, guard partition, greedy
    centres; ties by row, column, key over points sorted first, so input order does not matter),
    `ScannerClusterPoint` a point made from a scanner result, `ScannerClusterMemory` the per game
    and team memory (a `PlayerScope` entry): every point each scope has held, recalled unguarded
    once gone, and every tile a remembered point blocked when seen, which the fill keeps treating
    as blocked, so a taken pile neither leaves its cluster nor opens the ground between members.
    The adapter facts are `IScannerClusterFacts`, implemented in
    `adapters/AdventureMapAdapter.Clusters.cs`: interaction tiles; the guard by
    AdventureTooltipManager's rule (living, not in partnership with the selected wielder's team,
    `AreNeighboursWithValidElevationDifference` to the entity's position, first in facade order,
    none without a selected wielder), only while the object's tooltip could show and only by a
    commander seen now; walkable as explored and finite `GetStaticTravelCost` plus the map-entity
    cache's `GetForTeam` (bound once as a delegate, its interface derives from one in an
    unreferenced assembly); relevance by `ShouldExcludeReachableMapEntity`. A commander is a point
    on the tile its result gives, so one out of sight stays where it was last seen. Tests:
    `ScannerClusterRuleTests` (centre and radius, obstacle, diagonal, guard partition, one cluster
    per point and order-free, looting the centre). In game (`test` save, round 20), from `/eval`
    `ClusterDump.Clusters("pickups")`: 63 points in 37 clusters, the clusters away from other
    categories' things the same as `centre.py`'s (Ancient Amber 88,28 with its three; Dead
    Commander 45,40 with its three; Cairn 81,31), Burnt Building 46,35 guarded by the visible
    Undead Soldiers, the stone piles at 56,43 and 56,44 unguarded as the Skeleton Guards beside
    them are out of sight; wielders: each visible neutral army its own guard. Clustering 63 points
    takes 1.7 ms warm (8.9 ms the first time, JIT); the map screen's build stays 0.23 ms.
- [ ] 2. Scanner "Clusters" subcategory, and the custom slot keys walking clusters.
- [ ] 3. Spatial system voice and its settings.
- [ ] 4. Sweep replacing look-around, next/previous cluster.
