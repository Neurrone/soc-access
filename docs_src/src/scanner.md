# Scanner

The scanner helps you find important things without manually checking every tile.

## Availability

The scanner is available in the following screens:

- Adventure map
- Troop placement
- Combat

## Visibility

On the adventure map, scanner results will only show you what you have explored.

Currently visible things are read normally. Explored tiles that are not currently visible are read as `Unseen` (i.e, in fog of war).

Buildings and troop dwellings that were pillaged are read as `Pillaged`. Those that are not yours or an ally's are only under All, not under Enemy or Neutral, until they are repaired. Out of sight they are read as you last saw them, as the game draws them.

Your own structures and wielders are read as `Friendly` and an ally's as `Allied`. Both are listed under Friendly, and those of the same name are instances of one item. The tile under the map cursor uses the same two words.

## Controls

Results are grouped in four levels: category, subcategory, item and instance. An item is one named thing and an instance is one copy of it. This prevents multiple copies of something from clogging up the list.

- `Ctrl+Page Down`: next category
- `Ctrl+Page Up`: previous category
- `Shift+Page Down`: next subcategory
- `Shift+Page Up`: previous subcategory
- `Page Down`: next item
- `Page Up`: previous item
- `Alt+Page Down`: next instance of the current item
- `Alt+Page Up`: previous instance of the current item
- `Home` or `J`: move the accessibility cursor to the current scanner result's tile
- `Backspace`: return the cursor to the tile it was on before the last jump
- `End`: directions from the cursor to the result's position

## Clusters

On the adventure map, every category that lists things on the map, except Wielders, has a `Clusters` subcategory right after `All`. It groups what is in the category the way a sighted player sees things lying together: every thing in a cluster is at most 3 steps from the cluster's centre, counted along ground a wielder can walk. Something with nothing near it is a cluster of its own.

In `Clusters`, the item keys move from cluster to cluster, nearest first by each cluster's nearest member, and the instance keys move through the members of the cluster. Landing on a cluster reads its nearest member, then the others, then the way there, for example `Pile of Wood. Nearby: Gold Mine, 2 Ancient Amber. Movement cost: 1.5, 5e, 34, 22, 1 of 12`. Moving through the members reads each one as any other scanner result.

When an army or an enemy wielder stands next to things, the game's tooltip says they are guarded. Everything one army guards is one cluster, read starting with the army's zone of control, for example `Within Skeleton Guards' zone of control: Pile of Stone. Nearby: Pile of Stone, Stone Deposit. Movement cost: 2.21, 1n, 3e, 56, 43, 1 of 31`. Only an army you can see right now guards anything; an army out of sight is never mentioned.

What a cluster reads is set under Cluster announcements in the mod settings' Scanner tab, separately from Scanner result announcements: the zone of control, name, owner, status, reachability or route preview, movement cost, direction, coordinates, result position and the nearby members can each be turned off or moved. Owner, status and reachability or route preview are off by default, since the zone of control already says what blocks the way. Moving through a cluster's members always reads them as scanner results.

Clusters stay the same while you play: taking a pile or visiting a site does not split the cluster it was in. Editing a custom category groups it again from what it now matches. A cluster only shows what is still worth a visit for the selected wielder, leaving out pickups this wielder has visited, pillaged structures that are not yours and resource generators you own; a cluster with nothing left is skipped.

## Directions and Sorting

Directions read to each result are line of sight distances relative to the current cursor position. They are abbreviated such as `3ne` by default, this can be configured in mod settings.

By default, results are sorted by straight line distance to the cursor, which ignores the actual path a wielder would have to traverse. In mod settings, this can be changed to sort by walkable path cost instead.

## Custom Categories

You can define up to 3 custom categories in the adventure map or in combat. These custom categories can show you things you care about.

- `,` or `Shift+,`: cycles through the clusters of custom category 1
- `.` or `Shift+.`: cycles through the clusters of custom category 2
- `/` or `Shift+/`: cycles through the clusters of custom category 3
- `Alt+,` or `Alt+Shift+,`: cycles through the members of the current cluster of custom category 1, and `Alt` with `.` or `/` does the same for categories 2 and 3

On the adventure map, custom category 1 starts as "Explorer": unvisited pickups, every special site, and the resource generators, wielders, settlements and build sites, troop sources and buildings that are neutral or an enemy's. You can change or clear it like any other. "Reset to defaults" at the end of the custom categories list in the mod settings puts Explorer back and empties the other two. Results in custom categories are still available in the `Page up` / `Page down` sequence. If this was the first custom category, use `,` and `Shift+,` to cycle through its clusters and either `Home` or `J` to move the cursor to the selected member; cycling through custom categories this way is more convenient than using the normal 4-level hierarchy.

Each press reads one cluster, as described under Clusters above, and selects its member nearest the cursor; `Home`, `J`, `End` and `Backspace` act on that member. Use `Alt` with the same key to hear the other members one at a time. Each press goes on from the last cluster, and starts again from the nearest one when you have moved the cursor or the category has new results. Things that are not on a single tile, such as terrain, are a cluster of their own.

These 3 hotkeys are only available in the adventure map because they conflict with commands on the combat screen.

## Adventure Map Features

On the adventure map grid, the following additional features are supported.

### Search

Use `Ctrl+f` to perform a search across all categories of the scanner. This is useful for finding specific things quickly. Results are placed in a temporary scanner category.

### Look Around

Use `L` to look around from the currently focused tile. Results are placed in a temporary category, similar to the search command. Results start north of the cursor and continue clockwise.

Use `K` to increase the look radius and `Shift+K` to decrease it. The default radius is 15 tiles. Changing the radius does not refresh existing results; press `L` again to scan with the new radius.
