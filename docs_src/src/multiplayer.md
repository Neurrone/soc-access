# Multiplayer

## Hot-Seat Games

In a hot-seat game, two or more players take turns on one computer. Start one from the main menu's Multiplayer group with `Start hotseat game`. Every part of a hot-seat game described on this page is accessible.

### Handing Over

When a player ends their turn with `E` or the End Turn button, the game passes the turn to the next player.

- If the next player is an opponent and turn timers are off, the game shows a popup with "Your turn" and the next player's name. The mod reads it, for example "Your turn, Neurrone (1)". Press `Enter` on the Confirm button to take over. Nothing of the incoming player's map is read until the popup is confirmed.
- If the next player is an ally, or turn timers are on, the game shows no popup. The mod says whose turn it is, for example "Neurrone's turn".

After the hand-over, the mod reads the incoming player's selected wielder and the map at their cursor.

The game disables the End Turn button during other players' turns, including AI turns, so it is read as unavailable then.

### Whose Turn It Is

- At a hand-over on the map: the popup or the mod's "name's turn" line, as above.
- In a battle between two players on this computer: "name's turn" each time control passes from one player to the other.
- The turn order in the HUD lists the players in turn order. Press `Tab` from the map to reach it; it is in the same tab stop as End Turn.
- The Players menu (`F6`) lists the player in control first.
- After loading a hot-seat save, nothing names the player; the game resumes on the turn that was saved.

### What Belongs to Each Player

Each player has their own:

- Map cursor and scanner position. Your turn starts where you left the cursor, with the scanner on the category you left it on.
- Bookmarks and beacons. Beacons you turned on stop at the end of your turn and play again when your next turn starts.
- Revealed entity list. Nothing another player discovered is announced to you as revealed.
- Notifications buffer. You cannot review another player's notifications.
- UI buffer. It holds the lines spoken during your own turns.

A troop picked up on the adventure map's troop bar is released when the turn ends.

Mod settings and keybindings are shared by every player on the computer.

### AI Turns

While an AI takes its turn:

- If any of the human players on this computer are opponents of each other, the AI's turn is silent. The game hides the AI's moves from all of them, so the mod does too.
- If the human players left are all allies, the AI's turn is narrated as it happens, to the player whose view the game is showing.

### Turn Timers

The host can turn on turn timers in the lobby or in the host settings menu. When they are on:

- The time you have is spoken when your turn starts, for example "2 minutes 30 seconds remaining". In combat, it is spoken at the start of each of your troops' turns.
- Warnings are spoken at every whole minute, then at 30 seconds and 10 seconds. They do not interrupt other speech.
- Before a battle, each placement phase and the "Ready to battle" page has its own 40 second countdown, spoken the same way. When it runs out, the game moves on by itself; a "Ready to battle" page left to run out is resolved as a quick battle.
- A "Time left" row shows the remaining time: on the map in the turn order tab stop, in combat in the End Turn tab stop, and before a battle in the buttons tab stop.
- `Ctrl+T` speaks the time left, on the map, before a battle and in combat. It says nothing when there is no timer.

### Host Settings

The host has a Multiplayer settings button in the turn order tab stop, after End Turn. Press `Enter` on it to open the host settings menu, which has:

- Force quickbattles, a combo box
- In online games only, two checkboxes: Human player fight for hostile, and Simultaneous turns. Human player fight for hostile is unavailable unless Force quickbattles is set to Never
- Turn time limits, a checkbox. When checked, the time fields follow, each as minutes and seconds
- The game's note that settings will be applied next round
- A Close button

Changes take effect at the start of the next round, as the menu says.

### Battles Between Two Players

When two players on this computer fight each other:

- Placement: the attacker places their troops and presses Ready, then the page asks the defender to place theirs. The attacker and defender lines name each side's player.
- During the battle, everything is read for the player whose troop is acting. Their troops are friendly, the other player's troops are enemy, and the troop keys (`,`, `.`, `Space`, `S`) work from the acting player's side. See [Combat](combat.md).
- When control passes to the other player, the mod names them, for example "Neurrone (1)'s turn". A side on Auto Battle is not named.
- Result: the page's header is the game's, which it draws for the player whose map turn it is. The attacker and defender rows each say Victory! or Defeat! for that side.

### Allies

Open the Players menu with `F6`. Allies are listed as groups; press `Right` on an ally to expand it. It holds the ally's resources, Resource trading and Trade towns/settlements.

- Resource trading: each button sends a fixed amount, 500 gold or 1 of any other resource. Pressing one says the amount sent, for example "-500", as the game shows it. If you cannot send more, the game's reason is read. With an AI ally, a second row asks the ally for resources and reads how much the ally has; pressing one says the amount received, then how much the ally has left. The receiving player is not notified, as the game does not notify them.
- Trade towns/settlements: gifts a town to the ally after a confirmation. The receiving player hears the game's notification at the start of their turn, for example "Neurrone gifted you Lotus Gate!". The game does not post this notification for a town that the gifting player did not originally own.
- Beacons of Power: when an ally claims a beacon, the game's notification is read to you at the start of your turn.
- When an ally on this computer is defeated, the game shows "Defeat" and "name was defeated", and the mod reads both.

### Saving and Loading

Save with the Game Menu in the Kingdom tab stop, then Save Game. The game saves it as a hot-seat game.

To load, choose Load Game from the main menu, select the Hotseat tab, choose the save and press Load. There is no lobby step; the game resumes on the turn that was saved.

After loading, each player's revealed list and notifications start empty, and beacons are off. Bookmarks are kept.

## Online Games

Online games work with the mod where they match what is described above for hot-seat games, such as turn timers, host settings, battles and allies. Features only found online, such as chat and disconnects, are not covered on this page yet.

### Pings

A ping marks a tile on the minimap for you and your allies. Opponents never receive your pings.

- `G` on the adventure map pings the focused tile, as right-clicking the minimap does. You hear "Pinged" and the tile, for example "Pinged Dirt road, reachable, n ne s nw, 50, 10". The game allows one ping every quarter of a second; a ping sent sooner is dropped without a sound.
- When an ally pings, the mod says who pinged and the tile as it looks to you, for example "Neurrone pinged Dirt road, n ne s nw, 14, 48". This is read even when a menu is open, and is kept in the notifications buffer.
- `Ctrl+G` moves focus to the last ping you heard, yours or an ally's. `Backspace` returns to where you were. If no ping has been heard since the map loaded, the cursor stays where it is and nothing is said.

### Spectating an Ally's Battle

While an ally fights a manual battle, the game lets you watch it.

- In the turn order tab stop, a "Spectate battle" button follows the ally's name while the battle can be watched. Press `Enter` on it to join the battle as a spectator.
- As a spectator, the battle is read as your ally hears it: your ally's troops are friendly and their opponent's are enemy. You cannot act, so End Turn, Auto Battle, spells and abilities are not shown.
- The Menu tab stop in combat starts with "Spectating battle right now" and the number of spectators. The review buffer lists who is watching. Both fighters and spectators see this.
- For a spectator, a "Stop spectating battle" button follows. Press `Enter` on it to return to the map.
- When the battle ends, the game shows a spectator no result and returns you to the map.

### Fighting for Hostiles

With "Humans fight for hostiles" on in the lobby's Game settings, when another player attacks a neutral army with a manual battle, the game may ask you to fight for the army instead of the AI.

- The question is read as soon as it appears: "You have been selected", the message naming the attacker, then "10 seconds remaining". The game answers for you after 10 seconds. `Ctrl+T` speaks the seconds left, and the "Set as AI" button shows them too.
- Fight! gives you the army. There is no placement page for you; the battle starts at once. The army's troops are friendly, the attacker's are enemy, and the troop keys work from the army's side.
- Set as AI, or letting the time run out, gives the army to the AI. You still watch the battle from the army's side.
- When the battle ends, the game shows you only "Victory" or "Defeat", which is read, and returns you to the map. You get no result page. The map's buttons come back once the attacker has closed their own result page.
