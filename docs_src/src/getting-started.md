# Getting Started

## Screens

Every screen is divided into tab stops

A stop is one panel of the game. Use the arrow keys to explore the contents of a panel. Panels may be subdivided into regions for easier navigation. For instance, a region could be a list, table or a row of buttons.

- `Tab`: next stop
- `Shift+Tab`: previous stop
- `Up` / `Down` / `Left` / `Right`: navigates items in a stop, `Left` and `Right` also collapses and expands grouped content or adjusts sliders
- `Shift+Left` / `Shift+Right`: a larger adjustment on an adjustable slider
- `Home` / `End`: first or last item of the stop or region
- `Alt+Up` / `Alt+Down`: previous and next region of a stop

## Acting on things

`Enter` corresponds to a left click and activates buttons. `Escape` cancels the current context or screen. `\` performs a right-click.

The mod speaks usage hints when there are additional commands available for the focused element. These hints are also written to the bottom of the buffer.

Controls are read with their type, such as button or checkbox, and their position in their list, such as 3 of 12. Either can be turned off in the Interface tab of the mod settings.

## Listing available commands

Press `Ctrl+H` on any screen for a list of the mod's commands that work there, with their current keys. Commands specific to the screen come first, followed by the ones shared by most screens. Commands with a longer explanation have it as their tooltip.

Press `Escape` to close the list. It also works while you are editing text: closing the list puts you back in the edit field where you left off.

## Type-ahead search

Start typing to find something in the current tab stop. This is especially useful in long lists like the research or recruitment screens.

- keep typing to narrow the search
- `Up` / `Down`: previous and next match
- `Home` / `End`: first and last match
- `Escape` or `Backspace`: ends the search
- any other command ends the search

Note that typeahead search is disabled in the adventure map and combat screens as well as the troop deployment grid because they conflict with other commands.

## Drag and drop

The mod announces draggable items as "draggable". To drag an item:

1. Press `Space` to start dragging.
2. Move to the destination.
3. Press `Enter` to drop.
4. Press `Escape` to cancel the drag.

## Tables

- Use the arrow keys to navigate
- `Ctrl+Alt+Left`: move to first column of current row
- `Ctrl+Alt+Right`: move to last column of current row
- `Ctrl+Alt+Up`: move to first row of current column, `Home` also works
- `Ctrl+Alt+Down`: move to lastt row of current column, `End` also works

## Editing text

Press `Enter` to start editing, `Enter` to commit and `Escape` to cancel editing which restores the previous contents of the edit field.

In edit fields with several lines, such as the bug description in the bug reporter, `Enter` starts a new line. Press `Escape` to stop editing; what you typed is kept.

## Turning the mod off and on

Press `Ctrl+Alt+Shift+A` to turn the mod off, and press it again to turn it back on. The mod says "Mod disabled" or "Mod enabled".

While the mod is off, the keyboard and mouse work as if it were not installed, nothing is spoken, and the cursors it draws on the map and battlefield are hidden. The only key it still responds to is the one that turns it back on. The mod is always on when the game starts.

The key does not turn the mod off while you are editing text. Finish editing first.
