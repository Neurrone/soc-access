# Playing on a Mac

The mod runs on the Mac version of the game from Steam, on Apple Silicon and Intel Macs. Everything in the [manual](https://neurrone.github.io/soc-access/) applies; this page says what differs.

## Installing

1. Launch Songs of Conquest once from Steam without the mod and quit from the main menu.
2. Download `SongsOfConquestAccess-macOS-v<version>.zip` from the [latest release](https://github.com/Neurrone/soc-access/releases/latest/) and unzip it anywhere.
3. In Terminal, run `./install.sh` from the unzipped folder. It places the mod next to the game, clears the quarantine flag macOS puts on downloaded files, and prints a launch option line. If the game is not in Steam's usual place, pass the folder that contains `SongsOfConquest.app` as the argument.
4. In Steam, right-click Songs of Conquest, choose Properties, General, Launch Options, and paste the line the installer printed, quotes included: `"<game folder>/SongsOfConquestModded.app" %command%`.
5. Launch the game from Steam. You should hear `Songs of Conquest Access <version> ready` once the main menu is up.

To update, run the new version's `install.sh`; your settings are kept. To remove the mod, run `./uninstall.sh` (add `--purge` to remove the settings file too) and clear the launch option in Steam.

## Speech

Unless the mod speaks through VoiceOver or through another screen reader that installed a speech plugin for it, it speaks with the voice and speaking rate chosen in System Settings under Accessibility, Spoken Content. Queued lines follow each other with no gap, and any key press stops this voice, as a screen reader stops its own speech.

Turn on `Speak through VoiceOver` on the Speech tab of the [mod settings](https://neurrone.github.io/soc-access/mod-settings.html) to hear the mod through VoiceOver while VoiceOver is running. It is off by default because VoiceOver cannot queue speech, so one line can cut off the next. The mod never starts VoiceOver itself.

## Keys

- `Ctrl` is the Control key, `Alt` is the Option key and `Shift` is Shift. Key names in the mod say `Option` instead of `Alt`.
- macOS keeps Control plus the arrow keys for Mission Control, so every key that holds `Ctrl` on an arrow uses `Cmd` instead. The review buffer keys are `Cmd+Left` and `Cmd+Right` to change buffer and `Cmd+Up` and `Cmd+Down` to move by line, and the table keys are `Cmd+Option+Arrow keys`. Every other `Ctrl` key stays on Control, and the Keybinds tab always names the key to press.
- `Cmd+Q` quits the game at once, with no prompt. `Cmd+Tab`, `Cmd+Space`, `Cmd+H`, `Cmd+M` and the screenshot keys belong to macOS.
- On a laptop keyboard, Home, End, Page Up and Page Down are `Fn+Left`, `Fn+Right`, `Fn+Up` and `Fn+Down`.

## Keys macOS can take

A few of the mod's keys are also macOS shortcuts. While such a shortcut is turned on, macOS takes the key and the game never receives it. To use the key, turn the shortcut off in System Settings, under Keyboard, Keyboard Shortcuts, or give the mod's command another key on the Keybinds tab.

- `Ctrl+Space` focuses the centre tile in combat, and the Input Sources shortcut Select the previous input source uses it while more than one input source is enabled.
- `F11` is used by the Mission Control shortcut Show Desktop.
- The function keys reach the game as F1 to F12 only while Use F1, F2, etc. keys as standard function keys is on, under Keyboard Shortcuts, Function Keys. Otherwise hold `Fn` while pressing them.

## Known issues

- A letter typed right after an `Option` chord can arrive as an accented character in a type-ahead search, because macOS treats `Option+E`, `Option+U`, `Option+I` and `Option+N` as dead keys. Press the letter again.
- There is no graphical installer for the Mac; `install.sh` runs in Terminal.
