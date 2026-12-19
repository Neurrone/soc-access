# Audio

The mod settings screen has an audio tab with a glossary to learn what the various sounds mean.

## Sonar Sweep

Press `P` on the adventure map to sweep the area around the cursor. Every entity the [scanner](scanner.md) can see within the look around radius plays its sound from west to east.

The sweep uses the look around radius, so `K` and `Shift+K` widen and narrow it. Non friendly wielders, settlements and other interactive buildings, resource deposits and pickups are included.

### Scanner Results

Paging through [scanner](scanner.md) results plays a short beep pointing toward the result you land on, relative to the accessibility cursor: on your left or right for west or east, higher or lower for north or south, and quieter the farther away it is. The beep has its own settings in the Audio tab of the mod settings.

## Tile Sounds

Each tile plays a recorded sound of what it is: grass, dirt, sand, water, trees, rock, a road, a building and so on. A tile out of sight plays the fog sound with its own, and an unexplored tile is silent. A short tone gliding up or down says the tile is higher or lower than the one you came from, and a wielder, an ally or enemy, a threatened hex and the active troop each add their own short sound just after the tile's. A tile plays its sound when the cursor lands on it, not again while the cursor stays there.

## Bookmark Beacons

Beacons are looping sounds that turn [bookmarks](adventure-map.md#bookmarks) into spatial audio markers. Use `Ctrl+Shift+number` to toggle the beacon for that bookmark slot. Several can run at once.

A beacon's sound changes relative to the currently focused tile, using the same mapping as the cues above: stereo position for east and west, pitch for north and south, and volume for distance.
