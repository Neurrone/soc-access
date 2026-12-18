# Clusters plan: points of interest grouped the way a sighted player sees them

Written 2026-12-18 from a design conversation with the owner.

## Goal

The scanner and look-around list things by distance, so "wood 5 E, gold 6 W, gold mine 7 E"
hides that two of the three sit together to the east. Collecting resources and getting one's
bearings is the most tedious part of the game. Clusters group nearby points of interest so the
player hears groups, each placed by direction in a voice panned east or west.

## Decisions (owner, 2026-12-18)

- **Cluster rule: chained.** Two points of interest link when one is at most 3 steps from the
  other. A cluster is everything linked through such steps, so each point is in exactly one
  cluster.
- **Distance is path steps, not straight-line or movement cost.** Steps are counted by flood
  fill over walkable, explored tiles, from the tiles where each object is interacted with
  (`IInteractableComponent.CalculatedInteractionPoints`), not the object's own tiles. A gold
  mine 3 east of a pile of wood across impassable ground is a separate cluster.
- **No information a sighted player lacks.** Walkability comes from the team's own travel
  cost (`GetTravelCost(teamId, point)`): for a human team the game makes every unexplored tile
  infinite (`AdventurePathfinderCache.GetExplorationCost`), so the fill never crosses fog.
  Only objects the player has seen are clustered.
- **Guards.** A point of interest inside a neutral army's zone of control (the table
  `GetZoneOfControlNames` already builds, which only counts armies standing on visible tiles)
  is guarded by that army. Links never cross guarding: things link only if they are guarded by
  the same army or both unguarded, and everything one army guards is one cluster. An object
  cannot be in two zones at once (owner). Enemy wielders are not guards; they are ordinary
  items. The army is an item of its cluster when the selected category includes it, and the
  cluster is announced as guarded by it.
- **Stability within a game load.** The mod remembers the objects it has seen and the guard
  links, so a looted pile keeps its cluster together: clusters shrink or merge, never split.
  When the army dies its things are no longer guarded, the cluster stops saying so, and it may
  merge with nearby unguarded clusters. A reload recomputes from what is visible.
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

- [ ] **0. Real-map check.** Dump objects, interaction points, travel costs and zones of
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
- [ ] 1. Cluster model and memory (offline-tested), adapter facts it needs.
- [ ] 2. Scanner "Clusters" subcategory, and the custom slot keys walking clusters.
- [ ] 3. Spatial system voice and its settings.
- [ ] 4. Sweep replacing look-around, next/previous cluster.
