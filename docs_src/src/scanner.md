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

Things whose tooltip says an army guards them are read as `Guarded`, for example `Unvisited, Guarded`. As in the tooltip, this is for the selected wielder and only for what is in sight.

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

On the adventure map, most categories have a `Clusters` subcategory right after `All`. It groups what is in the category the way a sighted player sees things lying together: every thing in a cluster is at most 3 steps from the cluster's centre, counted along ground a wielder can walk. Something with nothing near it is a cluster of size 1.

In `Clusters`, the item keys move from cluster to cluster, nearest first by each cluster's nearest member, and the instance keys move through the members of the cluster. Landing on a cluster reads its nearest member, then the others, then the way there, for example `Pile of Wood. Nearby: Gold Mine, 2 Ancient Amber. Movement cost: 1.5, 5e, 34, 22, 1 of 12`. Moving through the members reads each one as any other scanner result.

When an army or an enemy wielder stands next to things, the game's tooltip says they are guarded. Everything one army guards is one cluster, read starting with the army's zone of control, for example `Within Skeleton Guards' zone of control: Pile of Stone. Nearby: Pile of Stone, Stone Deposit. Movement cost: 2.21, 1n, 3e, 56, 43, 1 of 31`. Only an army you can see right now guards anything; an army out of sight is never mentioned.

What a cluster reads is set under Cluster announcements in the mod settings' Scanner tab, separately from Scanner result announcements: the zone of control, name, owner, status, reachability or route preview, movement cost, direction, coordinates, result position and the nearby members can each be turned off or moved. Owner, status and reachability or route preview are off by default, since the zone of control already says what blocks the way. Moving through a cluster's members always reads them as scanner results.

Clusters stay the same while you play: taking a pile or visiting a site does not split the cluster it was in. A cluster only shows what is still worth a visit for the selected wielder, leaving out pickups this wielder has visited, pillaged structures that are not yours and resource generators you own; a cluster with nothing left is skipped.

## Directions and Sorting

Directions read to each result are line of sight distances relative to the current cursor position. They are abbreviated such as `3ne` by default, this can be configured in mod settings.

By default, results are sorted by walkable path cost from the cursor, the distance a wielder would actually have to travel. In mod settings, this can be changed to sort by straight line distance instead, which ignores the path.

## Custom Categories

You can define up to 3 custom categories in the adventure map or in combat. These custom categories can show you things you care about.

- `,` or `Shift+,`: cycles through the clusters of custom category 1
- `.` or `Shift+.`: cycles through the clusters of custom category 2
- `/` or `Shift+/`: cycles through the clusters of custom category 3
- `Alt+,` or `Alt+Shift+,`: cycles through the members of the current cluster of custom category 1, and `Alt` with `.` or `/` does the same for categories 2 and 3

By default, tie first custom category is configured as "Explorer": unvisited pickups, every special site, and the resource generators, wielders, settlements and build sites, troop sources and buildings that are neutral or an enemy's. You can change or clear it like any other. "Reset to defaults" at the end of the custom categories list in the mod settings puts Explorer back and empties the other two slots. Results in custom categories are still available in the `Page up` / `Page down` sequence. If this was the first custom category, use `,` and `Shift+,` to cycle through its clusters and either `Home` or `J` to move the cursor to the selected member; cycling through custom categories this way is more convenient than using the normal 4-level hierarchy.

Each press reads one cluster, as described under Clusters above, and selects its member nearest the cursor; `Home`, `J`, `End` and `Backspace` act on that member. Use `Alt` with the same key to hear the other members one at a time. Each press goes on from the last cluster, and starts again from the nearest one when you have moved the cursor or the category has new results.

On the adventure map, each custom category has a checkbox, "Only show what the selected wielder can reach this turn". With it on, the category leaves out everything the selected wielder does not have the movement left to get to, and is empty when no wielder is selected.

These 3 hotkeys are only available in the adventure map because they conflict with commands on the combat screen.

## Adventure Map Features

On the adventure map grid, the following additional features are supported.

### Search

Use `Ctrl+f` to perform a search across all categories of the scanner. This is useful for finding specific things quickly. The search box is ready to type in as it opens, which is read as "editing"; press `Enter` to search. Results are placed in a temporary scanner category.

### Look Around

Use `L` to sweep around the currently focused tile: every cluster within the look radius is read, one after another, starting north of the cursor and continuing clockwise by the direction of the member each cluster lands on, the nearer first when two lie the same way. Each cluster is read as landing on it in `Clusters` reads it (see Clusters above, and Cluster announcements in the mod settings), for example `Look around, Clusters. Within Skeleton Guards' zone of control: Pile of Stone. Nearby: Pile of Stone, Stone Deposit. Movement cost: 2.21, 1 north, 3 east, 56, 43, 1 of 4`, then `Treasure Chest Level 1. Nearby: Celestial Ore. 3 south, 53, 39, 1 of 2`, and so on. With `Speak scanner results in a spatial voice` on, each cluster is spoken from where it lies, one after the other; otherwise your screen reader reads them in turn. Any key stops the rest.

The clusters are made from what lies within the radius, so a wider radius can group things differently.

After a sweep the scanner is on the temporary `Look around` category's `Clusters`, on the first cluster. `Page Up` and `Page Down` move through the clusters in the order the sweep read them, and the instance keys move through the members of a cluster, each read as any other scanner result. The order stays the same, with directions from where you swept, until you press `L` again, even if you move the cursor. `All` and the subcategories after it still hold every result within the radius, clockwise from north.

Use `K` to increase the look radius and `Shift+K` to decrease it, from 5 to 30 tiles in steps of 5. The default radius is 5 tiles. Changing the radius does not refresh existing results; press `L` again to sweep with the new radius.
