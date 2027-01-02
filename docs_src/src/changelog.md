# Changelog

## V1.1.5

- Fixed `T` in combat doing nothing when the troop currently acting is the last one in the round. It now moves to the first troop of the next round in the turn order

## V1.1.4

- `Ctrl+F` on the adventure map now starts editing the search box right away, so you don't need to press `Enter` first
- The scanner now reads `Guarded` for things whose tooltip says an army guards them
- Custom scanner categories on the adventure map have a new checkbox, "Only show what the selected wielder can reach this turn"
- Name visible blockers if movement failed where you have sight of them. Note that if there are wielders or unexplored locations that prevent movement, the nearest reachable location is read instead
- Fixed clicks on the adventure map going to a neighbouring tile instead if it contains an object or wielder blocking the view from the camera
- In multiplayer, the coloured tint applied to empty slots is now read. When rejoining a loaded multiplayer game, you can land in any slot, and an empty slot only read "Empty", so there was no way to tell which slot had been yours

## V1.1.3

- Added a command to report a bug in the game to its developers, `Ctrl+Alt+Shift+B` by default. It takes a screenshot and opens the game's bug report form. The game's own shortcut, pressing `B` three times, conflicts with typeahead
- Fixed most codex articles missing text since the December 2026 game update
- Fixed nothing being read after dismissing a notification when the next one has the same text, such as repeated gifts from an ally in multiplayer. This made it seem like the notification could not be dismissed
- Reviewing a buffer with `Ctrl+Up` or `Ctrl+Down` now plays the game's invalid action sound when you are already on the first or last line
- `Ctrl+H` now shows a list of the commands available on the current screen. Those specific to the screen come first
- Added a command to turn the mod off and on, `Ctrl+Alt+Shift+A` by default. While it is off, the keyboard and mouse work as if the mod were not installed
- Resources sent to you by an ally are now announced, for example "Neurrone sent you 500 Gold"

## V1.1.2

Changes from Rashad Naqeeb.

### Combat

- Fixed some spell and ability effects being misread using developer only placeholders instead of their actual names: "10 enemy Faey Spirits at 3.5, 1 takes 30 Dev Only ExplosiveSeeds damage, killing 3"
- Fixed reading of battle portrait wielder names

### UI

- A tooltip read on focus no longer repeats what the control's own readout just said. Its lines are now separated by commas.

  Before: 18 Hunters, spawn point, 2, 6, Hunters Troop Size: 18 Max Troop Size: 50 Damage: 2–3 ...

  After: 18 Hunters, spawn point, 2, 6, Max Troop Size: 50, Damage: 2–3, ...

  The review buffer still holds the whole tooltip; only the focus readout changes.

- Renamed general tab to interface in mod settings. Added two settings to configure whether control types and positions are read, enabled by default
- Wielder experience now read better: the game renders it as "1 830" as space was the group separator, this now reads as "1,830" instead

### Sounds

- The adventure map and battlefield tile sounds are now natural recordings instead of synthesised tones, and the scanner goes back to a single directional beep. Every terrain and effect brush type has its own sound
- A tile out of sight plays the fog sound over its own, and an unexplored tile is silent
- Elevation is now one short tone gliding up or down, a bigger step the bigger the climb, from the tile the cursor came from
- A landing on the tile the cursor already stood on no longer replays its sounds. Examples are picking up or placing a troop, an action, or the board rebuilt under the cursor. A real move, a landing on the map from elsewhere, and the battlefield's centre key still play.

## V1.1.1

The main focus this release is to reduce the tedium of navigating the overworld map by clustering nearby points of interest together, which replicates how a sighted player perceives the map. Default options for new installations were updated to make using the mod easier.

### Clustering

Things on the overworld map that are near each other are now grouped into clusters, so you can decide which direction would provide the best loot; see the [scanner page](https://neurrone.github.io/soc-access/scanner.html) for details

- The custom scanner category keys (`,`, `.`, `/` and their Shift versions) now move between clusters, each read with the things near it, such as "Pile of Stone. Nearby: Pile of Stone, Stone Deposit. 1 north, 3 east, 56, 43, 1 of 31"; with `Alt`, they move between the things in the current cluster
- Use the new Cluster Announcements group in the Scanner tab in mod settings to configure how clusters are read
- `L` now sweeps around the cursor: it reads every cluster within the look radius

### Adventure Map

- Elevation on the adventure map is now read and sounded only when it differs from the tile the cursor was on before it moved or jumped, and scanner results say their height only when it differs from the cursor's tile. Landing on the map from elsewhere, such as with `Tab` or by closing a dialog, reads the tile's height in full
- On the adventure map, custom category 1 now starts as "Explorer", holding unvisited pickups, special sites, and the resource generators, wielders, settlements, troop sources and buildings that are neutral or an enemy's. It is added once for existing installations, only where the slot is empty. Otherwise, fresh installations start with the first custom category set
- "Blocked" and "blocked by" in scanner results are now part of the Reachability or route preview announcement instead of the directions, so turning that announcement off silences them. The distance and direction keys still say them
- Fresh installations now sort scanner results by walkable path cost instead of straight line distance. Existing installations keep their setting
- Fixed the scanner treating something on top of a cliff as reached from the foot of it, so it was read without "blocked" and ordered as if it were close
- A new setting in the Speech tab of the mod settings, `Speak scanner results in a spatial voice`, off by default, has scanner results on the map spoken by a system voice placed around you: on your left or right by where the result lies, muffled when it is behind the cursor, brighter when it is higher and darker when it is lower.

### Sounds

- The elevation sounds now exist up to height eight
- Fixed the Audio Glossary's table being drawn with its columns squeezed to almost nothing since the game's December update

### Speech

- Updated the Windows version of Prism to 0.18.4 to fix some text never being spoken on newer CPUs, mostly in translations, because Prism wrongly reported it as invalid UTF-8. Text with typographic quotes or dashes, such as `„“` or `–`, was affected

## V1.1.0

### Multiplayer

Multiplayer games are now fully supported, see the [multiplayer page](https://neurrone.github.io/soc-access/multiplayer.html) for details.

- In hot-seat games, each player's map cursor, scanner position and UI review buffer are now their own and are where the player left them on their next turn
- Fixed the Players menu sometimes listing an ally under Enemies, or players out of order, when it is first opened after loading a game
- Sending resources to an ally, or asking an AI ally for them, now says the amount moved, such as "-500", as the game shows it
- The turn order on the adventure map now says each player's state, such as playing, waiting, ready or in battle, and their claimed Beacons of Power on maps won by beacons
- With an ally in the game, including an AI ally, the movement of their wielders and what they uncover is no longer announced. Other wielders are announced as revealed or no longer visible when they come into or leave the sight of your own wielders and structures
- The scanner and the tile under the map cursor now read an ally's structures and wielders as "allied" instead of "friendly"; the scanner still lists them under Friendly
- In Spanish, French, Italian, Brazilian Portuguese, Japanese, Korean and Chinese, your own structures and wielders on the map, and your own troops and gates in battle, are now read with a word for your own, instead of one that can also mean an ally's
- In Spanish, French, Italian, Brazilian Portuguese and Chinese, the Friendly subcategory of the adventure map's scanner is now named for both your own and allied things
- In German, Polish, Russian and Ukrainian, your own troops in an attack preview are now read as friendly instead of allied

### Combat

- Fixed troops of an army without a wielder, such as neutral hostiles, being announced as generating essence even though they don't have any
- Fixed battlefield descriptions that named two terrain features with the same words, such as "impassable cells and impassable cells block the top"; each is now named by where it is
- Fixed troops played by Auto Battle being announced as acting, as if they were waiting for your orders
- Fixed `\` on an enemy your troop must walk to only moving the troop next to it; it now moves and attacks in one press, as a right click does

### Adventure Map

- Fixed the menu of a building on the map not showing the tooltip of its first line, such as the unit it recruits, on screen when the menu opens
- Fixed the build menu not showing on screen the tooltip of the line you move to, such as the unit a building recruits
- Fixed the custom scanner category keys (`,`, `.`, `/` and their Shift versions) going on from the middle of the list when the category has new results; they now start again from the nearest one
- Fixed the scanner still listing enemy and neutral buildings and troop dwellings that were already pillaged under Enemy and Neutral; they are now only under All, read as "Pillaged", until repaired, and are no longer listed among the reachable entities
- The towns on the adventure map's HUD now say each town's level and the icon the game shows on it, such as "Can upgrade", "Available build sites", "Build queue full", or "being occupied" for your town under siege and "occupying" for a town you are taking
- Fixed the towns on the adventure map's HUD having no tooltip; each town's details, such as its buildings, build sites and troops, are now read as the game shows them on hover
- Fixed the threat level of an army on the adventure map being read as "Threat Level Threat Level towards ..."
- Fixed the wielder count, such as "Wielders 1/1", not being reachable while your only wielder is selected

### macOS

The mod now works with the Apple Silicon and Intel Mac versions of the game thanks to Rashad Naqeeb. Install it with the macOS release zip and its `install.sh`; see [Playing on a Mac](https://neurrone.github.io/soc-access/macos.html)

- On a Mac the mod speaks with the Spoken Content voice and rate from System Settings, with no gap between queued lines, unless another screen reader installed a speech plugin for it. A new Speech tab in the mod settings can send speech through VoiceOver instead while VoiceOver is running
- The review buffer keys are `Cmd+Arrow keys` and the table keys `Cmd+Option+Arrow keys` on a Mac, because macOS keeps `Ctrl+Arrow keys` for Mission Control; every other key is unchanged, and key names say `Option` and `Cmd`

### Other

- Fixed tutorial slideshows reading the previous page's text when moving to a page
- Fixed various redundant announcements of the previous scene during scene transitions
- Fixed a town or settlement opening on the Draft or Upgrade button after the previous one was closed from one of its troop pages
- Fixed the campaigns on the Community Campaigns page disappearing after the game's language is changed
- Fixed a save in the load menu being read as selected after switching tabs, when no save is selected
- When reading of long tooltips is off, towns and troop tooltips no longer read automatically
- The bug report, report player and credits screen are now supported
- The DLCs section of the main menu screen is now read
- In multiline edit fields, `enter` inserts a new line and `escape` now exits editing
- The modal message shown while the game waits for something is now read properly

## V1.0.2

- Fixes for the major 2026-12-04 update:
  - Fixed most adventure map menus not being read, such as settlements, building, trading, research, the marketplace, level up and the screens before and after battles
  - Fixed the codex, bug report, quit to desktop and some other dialogs not being read
  - Fixed some tooltips not being read
  - Fixed the mod's sounds not playing
  - Fixed campaign mission details and the conquest map list not being read
  - The number of completed missions for campaigns and tales now matches what the game shows
  - Fixed experience gained after a battle being read as +0
  - Fixed income and other details missing when selecting a building on the adventure map
  - Fixed some messages reading placeholder text
  - Fixed the camera not following the cursor when it is moved right after jumping to a scanner result or bookmark
- Added the Discord link, changelog, game version and version switching to the main menu

## V1.0.1

- Fixed regression that broke reding of the sell building confirmation dialog
- Fixed Blaze of Fire's ability input state not being properly recognized
- Attack previews for abilities that affect tiles other than the target are now read properly
- Damage previews for spells are now read
- Troops not on the battlefield due to abilities like Blaze of Fire no longer read an invalid position on the battle timeline or at the start of their turn
- On the level up screen When command is already at max level, extraneous text like "SkillChoiceHeaderRight" or "Skill name. level 8" is no longer read
- The world choice screen no longer selects rewards on focus

## V1.0.0

### UI

The UI was rewritten and now provides the following:

- Screens are panels navigated with the arrow keys. `Tab` and `Shift+Tab` move between tab stops, and `Alt+Up` and `Alt+Down` move between the regions of a panel. Screens have far fewer tab stops, especially large ones like the options dialog
- Some elements are groups that expand with `Right` to show child controls, for example when recruiting and upgrading troops or conquest map filters
- Typing moves focus to the next thing in the tab stop that matches the typed search term. This is not available on the adventure map, troop deployment grid and combat screens due to conflicts with existing keys
- Usage hints read which hotkey performs each action on the focused control. They are also at the bottom of the UI buffer and can be disabled in mod settings
- Tooltips are read automatically. A new mod setting controls automatic reading of long tooltips such as troop and wielder information
- The inventory, equipment, trade and army exchange widgets use multiple tab stops. Drag and drop works the same way, and `Left` and `Right` still move between armies
- In tables, `Ctrl+Alt` with the arrow keys moves to the first or last column of the current row, or to the first or last row of the current column
- The mod's options dialog is a visible game window opened from the main or pause menus. Mod commands can be rebound there
- Commands respond to both the normal and numpad variants of the number keys and `Enter`

### Game Screens

- The loading screen reads tips and progress information
- Technologies in the research screen are buttons that perform the research when activated
- The marketplace screen is a table
- Adjusting of built-in game keybinds is now supported

### Adventure map

Route, road and movement cost changes contributed by Rashad Naqeeb.

- Setting a wielder's destination reads the route, its cost per turn, and the action at the end if there is one, for example `Cost: 5.5 this turn. Aurelia will move 2n, ne and Claim Gold Mine.`
- Route preview turn counts say how long the wait is for clarity. A tile you arrive at on the next turn reads as `next turn` and not `in 2 turns`
- Road tiles name the neighbouring tiles the road carries on into, so a road reads as `Dirt road, e w` and can be followed a step at a time. This can be disabled in mod settings
- Movement costs are read to two decimal places
- Decorative terrain such as ruins, tombstones or birch forest is read as the tile's terrain
- Decorative effects such as fog, burn marks or fireflies are read after the terrain. This can be disabled in mod settings
- Tiles no longer say "blocked"

### Scanner

Most changes in this section were contributed by Rashad Naqeeb.

- Results are grouped into items and instances of an item. `Page Up` and `Page Down` move between different items, and `Alt+Page Up` and `Alt+Page Down` move between the instances of an item
- Results describe the thing that was scanned and not everything else on its tile. On the adventure map, they also indicate whether the selected wielder can reach it
- Added custom categories, defined from the scanner tab of the mod settings screen and built from subcategories you pick and keywords you type. See the documentation for details
- A new sort setting chooses between straight line distance (the default) and walkable path cost
- If the path from the cursor to a result is blocked, the blocker is named if visible
- `Backspace` returns the accessibility cursor to the tile it was on before the last scanner or bookmark jump
- `J` jumps the accessibility cursor to the current result like `Home` does
- Scanner and road directions are spoken in a short form such as `3ne`. The new `Long directions` mod setting restores the full wording
- Added merchants to the adventure map scanner

### Sounds

- Moving the cursor plays a sound cue for an empty tile's terrain, or for the entity occupying the tile
- `P` on the adventure map plays a sonar sweep: every entity the scanner can see within the look around radius plays its sound
- Moving through scanner results plays each result's sound positioned relative to the cursor
- Added an audio glossary, reachable from the new Audio tab in mod settings

### Combat

- All 69 battlefields have AI written descriptions of important terrain features, choke points and spawn points. Read them with `Ctrl+D` in troop deployment or combat, or from the description tab stop in troop deployment
- Active abilities, buffs, debuffs and restrictions (invulnerable, reloading, magic immunity) are indicated for troops on the combat grid and in scanner results. This information was already in the buffer
- Choke points are indicated and can be found in the scanner
- Decorations on tiles are read, so a tile can read as `Gatepost, impassable`. Impassable tiles no longer speak a height
- Occupied tiles no longer say "blocked". Impassable terrain is still indicated
- Tiles and troops affected by Mother's scorn and Mother's Embrace are now read
- The spread of roots for seeds and roots of the mother are now read

### Bookmarks

- Added a bookmarks tab to the mod settings screen to import or export bookmarks

### Breaking Changes

- Swapped the bookmark commands: `Ctrl+1` through `0` goes to a bookmark, `Shift+1` through `0` sets one
- The default key for describe map changed from `D` to `Ctrl+D`, so the same key works on the adventure map and in combat
- `End` reads the distance from the cursor to the current scanner result, replacing `Shift+Home`. The `End` refresh was removed because results already refresh on every scanner key press
- Removed `Ctrl+M`. Open mod options from the main or pause menus
- Removed the tooltip actions menu, replaced by usage hints
- Removed the "Scanner plays directional beep" setting, replaced by scanner result sounds

### Fixes

- Fixed being stuck on the post-combat screen when attacked while your wielder was defending a settlement
- Fixed `Shift+Tab` activating several times when pressed once
- Fixed the adventure map speaking the current tile when transitioning between the troop placement and combat screens or quitting a game
- Fixed the adventure map speaking before story dialog when starting campaigns
- Fixed combat screen speaking when loading or quitting a game
- Fixed "blocked" being spoken 6 times when a ranged unit's attack is obstructed by elevated terrain
- Improved reliability of reading and displaying attack previews and troop tooltips in combat

## V0.7.4

- Fixed tiles no longer being announced when returning to them after passing over tiles that announce nothing, which could happen when announcement elements such as coordinates and terrain are disabled

## V0.7.3

- Added `D` command on the adventure map that describes the position of the accessibility cursor and the size of the map
- Fixed movement between two tiles on the adventure map and battlefield that announce identically being silent when coordinate announcements are disabled

## V0.7.2

- Information spoken on the focused tile or in scanner results are now a composable set of announcements that you can toggle, reorder, and customize individually from the mod settings screen
- Using the composable announcements setting introduced above, added an option to read the movement cost on the adventure map. There are two settings for controlling whether it is read when focusing on adventure map tiles and on the scanner. This is disabled by default
- Fixed untranslated caster and effect names being narrated in combat
- Increase log verbosity to help with debug Prism issues when it doesn't detect screen readers properly
- Update Prism to 0.16.7 to fix issues with Baoyi screen reader support

## V0.7.1

- Fixed combat grid tooltips lingering after combat ends or while loading another game. This caused the game to hang while loading a game from the combat screen
- Make the faction selector on the research screen accessible when playing in mixed factions mode
- Group announcements of effects caused by aura buffs like Fortune and Inspire together, instead of announcing it individually per stack
- Try fixing edge cases where if combat ends in story text or level ups, the adventure map screen did not get initialized. Please let me know if you still see this happening
- Added `Ctrl+Space` shortcut to move focus to the centre tile on troop placement and combat hex grids
- Added announcement when cancelling ability targeting
- Fixed combat narration using untranslated spell, ability, and modifier names
- Update known issues to mention `Shift+Tab` being too responsive
- Work around Prism not detecting the Baoyi screen reader by bundling its controler DLL
- Fixed use of untranslated text for dismissing adventure map notifications and cancelling spellcast messages

## V0.7.0

- Updates to support the Yulan DLC:
  - Fixed reading of Yulan troop upgrade costs and building upgrade choices
  - Upgraded Yulan buildings now include the essence type if applicable on the adventure map
  - Add label for Yulan maps on the lobby screen
- Changed command to focus the objectives widget from `O` to `B` to avoid overriding the game hotkey for opening the chat window
- Added support for the chat window
- Text on story screens are now buttons, allowing `Enter` to advance to the next screen. Fixes having to `tab` to the next button to advance to the next screen
- The first line of tooltips is no longer suppressed in cases where doing so would cause confusion. Previously, the first line was hidden if it was a substring of the current widget's label. This is now done only if it is an exact match with the widget's label
- Combat improvements:
  - Enemies that are attackable by the current troop are indicated when focused
  - Mention which direction beam troops face
  - Improved narration of beam attacks
  - Fixed narration of leap ability
- Fixed the secondary action command being impossible to use on misbehaving systems that don't send an actual `\` key code when pressing it on the keyboard
- Rewrote troop management section in the documentation to mention the disband tooltip action
- Improved Portuguese translations for generated essence and hostile troop labels

## V0.6.5

- Fixed incorrect use of a helper to join strings, causing strange wording in objectives, build, spellbook and quickbar screens
- Localize message on build screen for no build slot being selected

## V0.6.4

- The mod now has an automated GUI-based installer
- The scanner now identifies unexplored tiles
- Translation fixes

## V0.6.3

- Fixed scanner bug where hitting `End` would say "No scanner results" if there are no pickups in view, but there are results in other categories
- Add support for artifact market screen
- Add support for portals that allow selection between multiple teleport destinations

## V0.6.2

- Downgrade Prism from 0.16.5 to 0.16.1 to fix a [Prism regression](https://github.com/ethindp/prism/issues/49) causing other screen readers besides NVDA not to be properly detected

## V0.6.1

- Fixed language translations using mojibake accents or ASCII fallbacks

## V0.6.0

- Switched from Tolk to Prism to support more screen readers
- Added support for hostile join screen when hostiles propose to join for gold
- Documentation updates to prepare for public release

## V0.5.0

- Experimental support for starting multiplayer games. Will need other players to test actual games with to ensure this works properly
- Support screens for trading resources and settlements in the players menu
- Added support for community campaigns
- Pressing shift with a movement key skips to the next interesting tile in that direction
- Added two new commands on the adventure map grid:
  - `A` summarizes entities reachable by the current wielder. This excludes visited pickups or claimed resource generators
  - `L` looks around from the current tile and places results into a temporary `Look around` scanner category. `K` and `Shift+K` adjust the look radius. Results are sorted clockwise, starting from the north.
- Fix troop rewards being unselectable when your army has no slots, even after you disband a troop to make room
- Fixed an edge case where cycling through your own stacks with `,` would miss some if initiative buffs cause the current stack to act sooner next round
- In combat, abbreviations like enemy ranged troops are only used when the group has two or more stacks
- To help with fighting enemies with the same units as you, the battle timeline now specifically indicates if a troop is an enemy
- The current troop indicator and timeline entries now include the troop's coordinates
- Navigating back to a previously visited column in the army exchange and inventory grids restores focus to the last visited row
- When narrating enemy spellcasting, just say "Enemy" instead of "Enemy wielder"
- In the post-game victory / defeat screen, clear all other screens in the stack to prevent the adventure map from being heard after the game ends
- More spellcast narration fixes
- Condense effects applied to troops when abilities like protect are used, similar to how effects from spells are already being read
- Fixed some help text not reading on defences screen
- The post-game player stats screen is now accessible
- Hide the map editor option in the main menu, since that isn't supported

## V0.4.1

- Fixed adventure map fog handling for explored-but-not-currently-visible entities:
  - Resource generators and other remembered entities are now read on focused tiles and kept in revealed/scanner results while in explored fog.
  - Tooltip-derived details are only exposed when part of the entity is actively visible.
  - Enemy wielder visibility announcements continue to distinguish wielders that are no longer actively visible.

## V0.4.0

- Add support for conquest, challenge and random maps
- Wielders being recruited are now announced. This is mainly for situations where they join via story events
- Fixed resource generating buildings not appearing in the scanner. Results are in a dedicated "Resource generators" category
- Revealed entity readouts:
  - Multi-tile entities are no longer considered as revealed unless they are fully revealed
  - Artifact names are now announced when visible
  - Dead wielders are no longer announced as no longer being visible
  - The revealed buffer is no longer being reset after combat
- Combat narration:
  - Effects being removed from a destroyed troop stack are no longer announced
  - If a spell is cast multiple times on the same tile, that tile is now only announced once
  - Recognize situations where your / enemy melee / ranged troops are affected by effects to avoid announcing each troop individually
  - When moving from a high ground tile to another tile that is on high ground, don't say that the high ground effect was added and then removed
  - Fixed more cases where the casting of the spell was read after narration of its effects
  - Shorten essence gain notifications for units that generate multiple types of essence. "+1 order essence and +1 arcana essence" would now be read as "+1 order, +1 arcana essence"
  - Read wielder essence generation at the start of their turn. Due to game limitations, this works from the second round.
  - Don't announce individual tiles spawning Acid cloudss when casting the acid cloud spell
- Shorten combat influence readouts.

  Before: "in movement range of 59 enemy Plague Rats at 6, 8, zone of control and movement range of 15 enemy Oathbound at 9, 6, movement range of 19 enemy Oathbound at 7, 4, movement range of 5 enemy Spectres at 11.5, 3."

  After: Zone of control: 15 Oathbound at 9, 6. Movement range: 59 Plague Rats at 6, 8, 19 Oathbound at 7, 4, 5 Spectres at 11.5, 3."

- Fixed combat screens not being properly cleaned up if doing a quick battle, followed by a manual battle. This was causing the hotkey to read resources out of combat to fail
- Fixed regression in V0.2.0 that broke reading of marketplace screen button labels
- Fixed placeholder titles being read on story screens when no title was actually visually shown
- Artifact colours should now be read everywhere
- On the adventure map, revealed announcements and reading the focused tile now respect scouting level and no longer reads full artifact names unless the game would actually show it
- Restored reading of some decorative and effect types on tiles. This fixes walls being only read as "impassable"
- Fix missing close button label for options and a reward choice screen
- Support random events popup
- Many translation string fixes

## V0.3.0

- Added `Ctrl+f` command on the adventure map grid to search all scanner categories
- Newly revealed entities will now be announced. This includes entities spawning in areas visible to the player, although this is subject to change in case this provides information typically not available to a sighted player
- The scanner now has a Revealed category where revealed entities are placed
- Added support for bookmarking specific positions on the adventure map:
  - There are 10 bookmark slots, 1 through 0
  - `Ctrl+number`: saves a bookmark at that slot
  - `Shift+number`: jump to bookmarked position
  - `Alt+number`: read directions from the currently focused tile to the bookmarked position
  - `Ctrl+shift+number`: toggle playback of an audio beacon at the bookmarked position
- Add setting to control playback of a positional beep when moving through scanner result entries. This is turned off by default
- The troop purchase and upgrade screens have been rewritten to work similar to the marketplace instead of being a faithful translation of the game's UI. The number of tab stops no longer scales with the available troops
- On the troop deployment screen:
  - Fix wrong enemy names
  - Fix opponent wielder portrait tooltips not being reliably shown in cases where you are the defender
- Fix being stuck on the victory screen after successfully laying siege to a settlement
- In combat, tile effects like Acid Clouds are now read
- Edit fields no longer require pressing enter to edit them, just type text into them when focused

## V0.2.0

- Localization support for all languages supported by the game
- Fix move troop amount dialog not being detected when troops are looking to join your army, and made escape only cancel the move instead of also exiting from the "troops are looking to join" screen
- Stop reading effect and decorative features on adventure map tiles to reduce verbosity, since they have no gameplay effect
- Objectives now indicate approximate direction and distance relative to the currently selected wielder. This provides information similar to objective markers rendered on the minimap.
- Added the following hotkeys on the combat grid to move focus to various troops:
  - `,` and `shift+,` moves focus between your troops in initiative order
  - `Space` moves focus to your currently acting troop
  - `.` and `Shift+.` moves focus between enemy troops in initiative order
- Added the following hotkeys for the adventure map to move focus to various HUD controls:
  - `O`: objectives
  - `N`: notifications
  - `R`: resources
  - `T`: troops
- Added new setting to control whether story camera focus events are read. This is enabled by default
- Fix various things in the defences screen not reading correctly
- Fixed wrong label for spellbook screen checkbox
- Add missing label for the wielder list menu in adventure map HUD

## V0.1.4

- Don't announce a story camera focus event if it is identical to the last announced camera movement
- When setting a destination, the route preview indicators on tiles from the wielder to the destination are now indicated
- When reading tiles, "impassable" now describes impassable terrain. "Blocked" now indicates tiles that can't be accessed due to dynamic game state like an occupying or blocking entity, and no longer describes impassable terrain.
- Scanner improvements:
  - Scanner results now refresh automatically when using scanner commands, so a separate refresh step is no longer required
  - Scanner navigation now wraps between results, subcategories, and categories
  - Scanner results are now tracked by stable identity, so stale results are pruned more reliably after the game state changes
  - Added `All` subcategories to all categories with more than one subcategory for adventure map, troop placement, and combat
  - Improved adventure map terrain scanning performance
- For hex grids, the mod now uses a half-x hex coordinate system. Diagonal movement changes x by 0.5 instead of exposing the game's staggered raw grid coordinates
- The scanner now recognizes beacons of power, results will be in a beacons category
- Add mod settings screen accessed by `ctrl+m`. It currently contains a setting that controls whether enemy influence (attack, deadly, movement range and zone of control information) is read on tiles in combat. If disabled, such threatened tiles are indicated by "threatened"
- Introduce an `s` hotkey in combat to read enemy influence

## V0.1.3

- Remove brackets around coordinate announcements, so `x, y` instead of `(x, y)`. This shortens speech when the screen reader is configured to announce more punctuation
- Tab and shift+tab now wrap for convenience. A sound is played to indicate when this happens
- When focus is not on the grid in the adventure map or combat screens, pressing escape now moves focus back to the grid
- Enemy wielders moving outside your view range will no longer be announced, woops
- Teleports are now announced as teleports instead of move. The accessibility cursor also follows the wielder to the teleport destination
- Teleports and movement events from wielders that don't belong to you are now saved to the notifications buffer
- Shortened "Not visible" indicator for fog of war tiles to "unseen" for brevity. Also added documentation about fog of war
- Added sound indicator when cancelling a drag
- When unchecking the auto populate quickvar option in the spellbook, fix add to quickbar action not being exposed unless the spellbook was reopened
- Documentation updates:
  - Move changelog to documentation site
  - Add development status and list of known issues
  - Add a separate section for tooltips
  - Clarify the 3 tile visibility states and "fog" is a decorative terrain feature, not an indication of fog of war

## V0.1.2

This is an emergency release because I left out a critical config file, so this wasn't working for anyone else. Woops.

## V0.1.1

- Fixed regression that broke support for popup dialogs
- Make the claim menu accessible. This screen appears when interacting with an enemy settlement
- Fix notifications widget in adventure map HUD not appearing even when there were notifications to display

## V0.1.0

Initial release
