# Mod Settings

Open the mod's settings screen with the `Mod options` button on the main menu or the pause menu.

## Detailed Threat Info

This option is enabled by default. Focusing a tile will indicate if it is within zone of control, attack, deadly or movement range by an enemy troop stack. These are known as threatened tiles. However, this can be very spammy.

Disabling this option shortens the readout for the focus tile to only mention if it is threatened by an enemy. The full details are still available with the `S` key.

## Audio

The Audio tab holds `Play tile sound cues`, the master switch for the mod's tile sounds, and the `Audio glossary` button, where every tile sound can be played and tuned individually. Below them, `Play scanner beep` turns the scanner's beep on and off, and `Configure Scanner beep` sets its volume, pitch and length; the tile sounds switch does not affect it.

## Long Directions

Scanner directions are spoken in a short form by default, such as `3ne` for three tiles to the northeast. Enable this option to hear the full wording instead, such as `3 northeast`.

## Speech

On a Mac, the Speech tab starts with `Speak through VoiceOver`, off by default. Turn it on to hear the mod through VoiceOver while VoiceOver is running; VoiceOver cannot queue speech, so one line can cut off the next. See [Playing on a Mac](macos.md#speech).

`Speak scanner results in a spatial voice`, off by default, has the scanner's results on the adventure map spoken by a system voice placed around you instead of by your screen reader, so you hear where a result lies as well as what it is. A result to the east is heard on your right and one to the west on your left, as with headphones; one behind the cursor (to the south) sounds muffled; one on higher ground than the cursor's tile sounds brighter and one on lower ground darker. This covers every scanner key that lands on a result: `Page Up` and `Page Down` and the other scanner keys, the custom category keys `,`, `.` and `/` with `Shift`, `Ctrl` and `Alt`, the distance and direction keys, and the look around sweep `L`, whose clusters are each spoken from where they lie, one after another. Any key press stops the spatial voice, and each new result cuts off the one before. Headphones are recommended.

The rest of the tab sets the spatial voice up, and can be tried before turning it on:

- `Voice`: which of the system's voices speaks. On Windows these are the voices installed for Windows' own speech (Settings, Time and language, Speech).
- `Rate` and `Volume`: how fast and how loud it speaks.
- `Boost` (Windows only): makes the voice louder than full volume, up to 300%, without clipping.
- `Rear cue`: how muffled a result behind the cursor sounds, down to 0% for no difference.
- `Elevation cue`: how much brighter or darker a result above or below the cursor's tile sounds, down to 0% for no difference.
- `Preview`: speaks "Ahead", "Right", "Behind", "Left", "Higher" and "Lower" from each of those places in turn.
