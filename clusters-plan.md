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
  within its zone of control, in the wording the map's tile reading uses, said before the
  member landed on.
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
- **Cluster announcement (owner, 2026-12-18, after trying Phase 2).** A landing on a cluster
  (a slot key, or the Clusters subcategory's item level) reads its own configurable group,
  "Cluster Announcements" in the Scanner tab beside "Scanner Result Announcements", not the
  scanner result line: zone of control, name, owner (off), status (off), reachability or route
  preview (off), movement cost, direction, coordinates, result position, nearby, each a toggle
  in that default order, the values from the same facts the result line uses. Stepping through
  members (Alt with the slot keys, the Clusters instance level) reads the scanner result line.
- **Sweep.** Replaces look-around: clusters inside the look-around radius read clockwise from
  north by the bearing of each cluster's nearest member to the cursor, as "Pile of wood 5 E.
  Nearby: gold mine, 2 ancient amber". Next/previous cluster walks the order frozen when the
  sweep spoke. Any key cuts it off.
- **Spatial voice: Unity panning.** The system voice renders the line to samples (Prism
  speak-to-memory on Windows; the existing renderer in `speech/mac/` on the Mac), played
  through a Unity `AudioSource` panned east/west like the sonar. North/south is carried by
  the words. Loadstar is not used: it has no Mac binary.
  (Owner, 2026-12-18:) not only clusters: ordinary scanner readouts (Page Up/Down and the
  other scanner keys) are spoken the same way. A setting turns the spatial system voice on;
  it is off by default, and everything is then spoken by the screen reader as now.
  (Owner, 2026-12-18:) one toggle for all scanner speech, at the top of the Speech tab, which
  is shown on Windows too: Speak through VoiceOver (Mac only), the spatial voice toggle, then
  Voice, Rate, Volume, Boost (Windows), shown whether or not the toggle is on, and a Preview.
  The rendered samples go through a head model in C#, as Loadstar's: level difference and a
  small per-ear delay for east/west, a treble cut growing to due south for "behind" (north
  is ahead), and a tonal tilt for a result higher or lower than the cursor's tile, scaled by
  the height difference. The rear and elevation cues each get a strength slider down to none;
  if the two blur, height moves to pitch. The Preview speaks from ahead, right, behind, left,
  higher and lower.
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
- [x] **2. Scanner "Clusters" subcategory, and the custom slot keys walking clusters.**
  - 2026-12-18, done. `scanner/ScannerClusterSynthesizer.cs` runs after the custom categories
    in the map grid's snapshot builder, so only when the scanner builds a snapshot: beside
    every All that holds points (not Terrain or Exploration, which have no All) and in every
    custom category it inserts a Clusters subcategory, items the clusters (`ScannerItem.Cluster`
    carries the guard), instances All's own result objects; members not relevant to the
    selected wielder are left out, a cluster with none is not offered, and a result that is no
    point (terrain, a zone of control) is a cluster of its own so a slot key still reaches it.
    The memory scope is the category key, so a custom slot's clusters are its own. The slot
    walk (`ScannerController.ExecuteMoveCustomCategoryEntry`) walks the custom category's
    Clusters, one entry per cluster in item order (nearest member under the result order),
    landing on its first member, which is the one nearest the cursor under that order; the
    parked-cursor step-on and the new-results restart count every member. Without a Clusters
    subcategory (no team in control) it walks All flat as before. Alt+`,` `.` `/` (Shift
    backwards; `ScannerNext/PreviousCustomMember*`, in the gesture catalog) step through the
    current cluster's members by the instance cycle; off that walk they land as the slot key
    does. `ScannerClusterSpeech` composes "line. Nearby: names" (a repeated name with its
    count), "Within X's zone of control: line" and both; a cluster of one adds only its guard; the guard is
    not said when the member landed on is the guard. The paging cycles speak the cluster when
    they land on a new Clusters item. Action labels for the slot keys now say cluster; nine
    strings translated into all 13 languages. Tests: `ScannerClusterWalkTests` (Clusters beside
    All, relevance filter and empty cluster, walk order by nearest member, Alt member walk, the
    spoken form). In game (`test` save): `,` said "Guardian Monument, ... 1 of 28. Nearby:
    Aurelian Statue", then "Undead Soldiers, ... Nearby: Burnt Building"; Alt+`,` stepped
    "Burning Rune Stone, ... 2 of 2" and back; Cecilia picked up the Pouch of Gold at 32,19
    (map right-click twice, "+500 Gold"), the centre of the Pickups cluster of Old Camp 31,16
    and Pile of Wood 34,22, which are six rows apart: the cluster stayed whole ("Pickups,
    Clusters. Stone Altar ... 1 of 5. Nearby: Road Sign, Burning Rune Stone, Pile of Wood, Old
    Camp"). The stone piles at 56,43 and 56,44 were unguarded with the Skeleton Guards out of
    sight; with Cecilia teleported to 53,42 they became one cluster, "Pile of Stone, ... 1 of
    2. Guarded by Skeleton Guards. Nearby: Pile of Stone". Home, End and Backspace acted on the
    selected member after a hot reload. Measured: a snapshot 31 ms, the clusters 5 to 6 ms on
    top, per key press; the map screen's build 0.25 to 0.48 ms, nothing of the clusters in it.
    2026-12-18, after the owner tried it: a guarded cluster now leads with the scanner's own
    zone-of-control words, "Within Skeleton Guards' zone of control: Pile of Stone, 3e. Nearby:
    Pile of Stone" (`ScannerResultLabels.WithinZoneOfControl` over `Spatial.WithinZoneOfControl`;
    the "Guarded by" strings are gone). Editing a custom category re-clusters it from what it
    matches now: the synthesizer stamps the custom category with its selectors and keywords
    (`ScannerCategory.MembershipStamp`) and `ScannerClusterMemory` forgets a scope whose stamp
    differs from the one its points were remembered under; other slots and the built-in
    categories keep theirs. Tests: `ScannerClusterWalkTests` (the guarded
    wording, a guarded cluster of one, an edited slot re-clustering). In game (`test` save,
    Cecilia teleported to 53,42, not saved): `,` said "Within Skeleton Guards' zone of control:
    Pile of Stone, ... 56, 43, 1 of 31. Nearby: Skeleton Guards, Pile of Stone, Stone Deposit";
    with the explorer slot's neutral wielders and neutral resource generators deselected the
    slot remembered 56 points instead of 65 and said "Within Skeleton Guards' zone of control:
    Pile of Stone, ... 1 of 28. Nearby: Pile of Stone"; both selectors put back, 65 again and
    the first line again.
    2026-12-18, the owner's second round: the cluster headline reads the new Cluster
    Announcements group (`ScannerAnnouncementDefinitions.Cluster`, Decisions above) from the
    result's own parts (`IScannerSpeechContext.BuildParts`, the content, tile, direction,
    coordinate and position facts of the result line); `ScannerClusterSpeech` joins the zone to
    what follows with "{0}: {1}" and starts Nearby as its own sentence ("Nearby: {0}" after
    `Common.SentenceSeparator`), so a part turned off leaves no punctuation, and any other pair
    as the composer would. The blocked tiles the memory keeps for gone things are now per scope
    and dropped with the scope's points when its membership stamp changes, so an edited slot no
    longer treats a looted thing it no longer holds as blocking. Tests: `ScannerClusterWalkTests`
    (default cluster line, zone or nearby off, Alt member step reads the result line, blocked
    tiles dropped on edit). In game (`test` save, Cecilia beside the Skeleton Guards, muted):
    `,` said "Within Skeleton Guards' zone of control: Pile of Stone, Movement cost: 2.21, 1
    north, 3 east, 56, 43, 1 of 31. Nearby: Skeleton Guards, Pile of Stone, Stone Deposit";
    Alt+`,` said "Skeleton Guards, Neutral, reachable Movement cost: 1.71, 2 north, 4 east, 57,
    44, 2 of 4" (the owner's scanner settings); with the zone element off the first line lost
    its "Within ...: " prefix and nothing else, and came back when it was turned on again.
  - 2026-12-18, owner: Nearby leaves out the guard the zone part has just named, whether or
    not the category holds it; with the zone part off, Nearby names the guard (first, when the
    category does not hold it) so the guard is never hidden. The member walk still steps to
    the guard when the category holds it. In game: `,` said "Within Skeleton Guards' zone of
    control: Pile of Stone, Movement cost: 2.21, 1 north, 3 east, 56, 43, 1 of 31. Nearby: Pile
    of Stone, Stone Deposit"; Alt+`,` then stepped Skeleton Guards (2 of 4), Pile of Stone,
    Stone Deposit.
  - 2026-12-18, owner: a guarded cluster lands on its nearest member other than the guard, so
    the line names what is guarded ("Within Undead Soldiers' zone of control: Burnt Building,
    ...") instead of landing on the army and leaving the Burnt Building under Nearby; the guard
    is the next member of the Alt walk, and clusters order by that landing member
    (`ScannerSnapshot.LeadPastGuard`). A cluster that is only its guard reads the guard.
  - 2026-12-18, owner: the direction text carries "blocked by X" itself (ScannerSpeechUtility),
    outside the reachability element, so a guarded landing said the guard twice. A cluster
    landing whose zone of control is said now drops "blocked by" when the blocker is that same
    guard (`ScannerCommandResult.ClusterDirections`); another army in the way, or the zone part
    off, keeps it. In game: "Within Undead Soldiers' zone of control: Burnt Building, 7 south,
    7 west, 46, 35, 7 of 31".
    The guard is matched by game id, not name (`ScannerDirections.BlockerId`, found by
    `FindZoneSourceId` among the visible hostile armies around the blocking tile), so a
    different army of the same name in the way is still said.
  - 2026-12-18, owner: Nearby follows the name in the default Cluster Announcements order,
    so whether there is anything else here is heard before the directions: "Guardian
    Monument. Nearby: Aurelian Statue. Movement cost: 18.44, ...". No version bump: unreleased.
  - 2026-12-18, owner: the Wielders category has no Clusters subcategory; wielders move and
    are not collected. A custom category holding wielders still clusters them.
  - 2026-12-18, owner: "blocked" and "blocked by X" are said by the reachability element,
    not the direction text, for every scanner result (`ScannerSpeechUtility.FormatBlocked`,
    `AdventureScannerSpeechContext.BuildTileParts`), so turning reachability off silences them.
    The distance and direction keys still say them, ahead of the directions.
- [x] **3. Spatial system voice and its settings.**
  - 2026-12-18, the voice. `speech/SpatialVoice.cs` renders a line through a system voice
    (`ISpatialRenderer`), places it with `audio/HeadModel.cs` and plays it through
    `audio/SpatialVoicePlayer.cs`, one stereo `AudioSource` of the mod's own (spatialBlend 0, the
    image baked in), one line at a time: a new line or a stop drops the one playing and any render
    in flight, by generation. Windows: `speech/PrismMemoryVoice.cs`, a Prism context and backend of
    its own on a worker thread (OneCore, SAPI if OneCore is missing; never a screen reader), through
    new bindings in `PrismNative` (`speak_to_memory`, voice, rate, volume, sample rate). Mac:
    `speech/mac/MacSpatialVoice.cs` over `MacSpeechStream` in a new sink mode that hands each
    trimmed line over instead of playing it; compiled, unverified. The head model is Loadstar's:
    capped level difference (12 dB) and Woodworth delay up to 0.6 ms on the far ear, far-ear
    shadow shelf (1.5 kHz, 8 dB), a rear shelf (3 kHz) from none at due east or west to 10 dB at
    due south, and a tilt about 1 kHz of 3 dB per level of height (9 at most), then the gain and
    a soft limiter. Settings in `ModSettings.Speech.cs` (`[Speech]` SpatialVoice, off by default,
    and its voice, rate, volume, boost, rear and elevation cue). `SpeechPipeline.OutputSpatial`
    sends a placed line to the spatial voice when the setting is on and the voice is up, and to the
    screen reader exactly as `Output` otherwise; the dev tap hears it either way. Tests:
    `HeadModelTests`, `SpeechPipelineTests`, `ModSettingsSpeechTests`. In game (`test` save,
    muted): OneCore came up with Microsoft David, Zira and Mark (en-US), rate 0.5 and volume 1 by
    default; a 146-character line rendered to 190800 samples, mono, 16 kHz in 33 ms on the worker
    (62 ms for the first, 29 characters), placed in 15 ms on the worker, and played as an 11.8 s
    stereo clip; `DevProbe.SpatialVoice()` lists the voices and the source. The voice's per-frame
    update costs 23 ns; the map screen's build stays 0.22 ms.
  - 2026-12-18, the routing. Every adventure-map scanner key that lands on a result goes through
    `AdventureMapGrid.HandleScannerNavigationResult`, which now hands the readout to
    `ScannerController.Output(result, placement)`: Page Up/Down and the other item, instance,
    category and subcategory keys, the custom slot keys with Shift and Alt, cluster landings, look
    around, search and the distance-and-direction keys. The placement is the result's tile from
    the scanner's origin (the map cursor): columns east, rows north, and the result tile's
    elevation minus the origin tile's (an unexplored tile reads 0). "No results", the empty-slot
    line and the category names spoken alone stay with the screen reader; so does the combat
    scanner (`HexGridScanner`) in this phase. Every key press stops the spatial voice
    (`AccessibilityInputRouter`, beside the Mac's key-press stop), so a stale line never talks over
    what the next key says, and a new line cuts the one before. In game (muted): with the setting
    off, Page Down said "Explorer, All. Pile of Stone, ... 56, 43, 1 of 2" through the screen
    reader as before (`SpeechPipeline output` in the log); with it on, the next Page Down,
    "Skeleton Guards, Neutral, reachable ... 57, 44, 1 of 1", was logged as `SpeechPipeline
    spatial output` only, was in `/speech`, and played as a 7.1 s stereo clip on the mod's source.
  - 2026-12-18, the settings. The Speech tab of the mod options is drawn on Windows too: Speak
    through VoiceOver (Mac only, unchanged), "Speak scanner results in a spatial voice" (its
    tooltip says what it does and that off leaves scanner results to the screen reader), Voice (the
    backend's voices, "Microsoft David (en-US)"), Rate, Volume, Boost (Windows, 100 to 300 percent:
    Prism's volume stops at full, so the gain is applied to the samples with a soft limiter),
    Rear cue and Elevation cue (0 to 100 percent) and Preview, which speaks "Ahead", "Right",
    "Behind", "Left", "Higher" and "Lower" from four tiles ahead, right, behind and left and three
    levels up and down, each after the one before has played; any key stops it. The voice rows show
    whether or not the toggle is on; without a voice the tab says none could be started. Sixteen
    strings, translated into all 13 languages. In game (muted): the tab drew every row (graph dump
    and a screenshot), Preview played six lines one after another on the mod's source, and a hot
    reload while an 11.8 s line played left no object of the spatial voice and nothing playing; the
    old worker joined and the new one came up with OneCore again.
- [x] **4. Sweep replacing look-around, next/previous cluster.**
  - 2026-12-18, done. `L` (`AdventureMapGrid.Sweep`, `ScannerController.ExecuteSweep`) builds the
    look-around as before (`ScannerLookAround.Build`: points only, within the radius, the origin
    left out) and clusters it with the same synthesizer the scanner uses (passed to the controller
    as its clusterer), so the look-around category gets its Clusters subcategory like any other,
    with the same per-wielder relevance filter. The look-around's memory scope is stamped with the
    origin and radius (`MembershipStamp`), so a sweep's clusters are made from what lies within
    that circle, and what was taken from it while the cursor stays: another spot or radius starts
    afresh, and nothing outside the circle or from an earlier sweep shapes them. A wider radius
    can therefore group differently (on the `test` save the spent Farmhouse at 51,36 enters at
    radius 10 and takes the chest at 53,39 into the Cozy Tavern's cluster). `OrderClusters` sorts
    each cluster's members by the result order and past the guard, as every cluster landing, then
    the clusters clockwise from north by the bearing to that landing member, ties nearest first.
    Every cluster is a landing built as the item keys build it, so each line is the Cluster
    Announcements line, the first led by "Look around, Clusters."; the scanner is left on the first
    cluster, and the item keys walk them in the frozen order (the temporary snapshot is never
    rebuilt or re-sorted; directions stay from the sweep's origin) until the next `L`. The lines go
    out through `SpeechPipeline.OutputSpatialInTurn`: with the spatial voice on, to
    `ISpatialVoice.SpeakInTurn` (the Preview's queue, generalised), each line from its own place
    once the one before has played; otherwise to the screen reader, the rest non-interrupting
    behind the first. A key press cuts it off through what was already there: the router stops the
    spatial voice on every key, which empties the queue, and silences the screen reader before a
    key the mod handles. Terrain and other non-point results never reach the sweep, since
    look-around has always kept points only. Empty: today's "no results". `ExecuteLookAround` is
    gone (the sweep without a clusterer is the same single landing; its tests now call
    `ExecuteSweep`). Combat has no look-around. No new strings. `ClusterDump.Sweep(radius)` dumps
    a sweep's clusters from the map cursor. Tests: `ScannerClusterWalkTests` (clockwise with a tie,
    item and instance keys walk the frozen order after the cursor moves, sweep lines equal the
    landing lines), `SpeechPipelineTests` (screen reader queue, spatial queue dropped by a key);
    1200 pass. In game (`test` save, cursor 53,42, muted): radius 5 said "Look around, Clusters.
    Within Skeleton Guards' zone of control: Pile of Stone. Nearby: Pile of Stone, Stone Deposit.
    Movement cost: 2.21, 1 north, 3 east, 56, 43, 1 of 4", "Treasure Chest Level 1. Nearby:
    Celestial Ore. 3 south, 53, 39, 1 of 2", "Gold Mine. Nearby: Pile of Gold. 4 north, 1 west, 52,
    46, 1 of 2" (bearings 72, 180, 346 degrees), logged as spatial output in turn, and the voice
    played them one after another (two queued while the first played, then none); Page Down
    repeated those lines in that order and wrapped, the instance keys stepped Pile of Gold and Gold
    Mine, and with the cursor moved to 55,43 Page Down went on in the same order with the same
    directions; a stop mid-sweep (what a key press calls) emptied the queue and left nothing
    playing; with the spatial voice off the three lines went to the screen reader, interrupt off;
    a hot reload mid-sweep left no spatial voice object. Radius 10 gave 8 clusters, 15 gave 13.
    A sweep costs 35 ms warm on the key press at radius 15 (31 of it the scanner snapshot); the
    map screen's build is 0.25 ms.
