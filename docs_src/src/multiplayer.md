# Multiplayer

## Turn Timers

The host can enable turn timers in the lobby or in the host settings menu. When enabled:

- The time you have is spoken when your turn starts, for example "2 minutes 30 seconds remaining". In combat, it is spoken at the start of each of your troops' turns.
- Warnings are spoken at every whole minute, then at 30 seconds and 10 seconds. They do not interrupt other speech.
- Before a battle, each placement phase and the "Ready to battle" page has its own 40 second countdown, spoken the same way. When it runs out, the game moves on by itself; a "Ready to battle" page left to run out is resolved as a quick battle.
- A "Time left" row shows the remaining time: on the map in the turn order tab stop, in combat in the End Turn tab stop, and before a battle in the buttons tab stop.
- `Ctrl+T` speaks the time left, on the map, before a battle and in combat. It says nothing when there is no timer.

### The Online Lobby

You hear what the other players do in the lobby:

- "Neurrone joined" and "Neurrone left", or "Neurrone was kicked" when the host removes them.
- "Neurrone joined, no slot" when they join and every slot is taken.
- "Neurrone moved to slot 3" when they take another slot, or get one after having none.
- "Neurrone has no slot" when they lose their slot or leave it without taking another, and "You have no slot" when that happens to you. This comes about five seconds later, so a quick change of slots does not trigger it.
- "Neurrone chose Rana" when they change their faction, and "Neurrone moved to team 2" when they change their team. If they try several in a row, you hear only the last.

Players without a slot are listed after the slots, for example "Neurrone, no slot". They cannot play unless they get a slot: the game removes them from the lobby when the host starts it.

The starting wielder another player picks is not announced, because the game shows it as unknown to everyone else.

When another player marks themselves ready you hear "Neurrone is ready", or "Neurrone is not ready" when they take it back. When everyone else is ready you hear "All other players ready" instead, and "All players ready" once that includes you. AI players, empty seats and players without a slot do not count.

### Players Menu

`F6` displays the players menu where you can gift resources and towns to allies or propose non-agression pacts with other human players.

In an online game, another human player's row also has "Show Player Actions": expand the row with `Right`, or press `Enter` on the row itself. The menu mutes, blocks or reports that player.

"Report" opens the Report player dialog: choose a reason, write a description, then "Send report", which is unavailable until both are filled in. It sends the report to the game's developers. `Escape` or Cancel closes the dialog without sending anything.

Players you muted or blocked are listed in the Online tab of the options. Press `Enter` on a name to open the same menu and unmute or unblock them. The game only shows the tab when there is something in it, which can also be your Epic Online Services account.

### Simultaneous Turns

With Simultaneous turns on, human players take their turns at the same time.

- End Turn reads "Ready(E)". After you press it, it reads "Ready – Waiting for all players" until the others are done, and your row in the turn order reads ready.
- When another player ends their turn you hear "Neurrone ended their turn", or "Neurrone cancelled their end of turn" when they take it back. If you are the only one still playing you hear "All other players ended their turn" instead. A turn ended while you are in a battle is spoken when you are back on the map.
- With Simultaneous turns off, a turn that passes straight to another human player is spoken as theirs, for example "Neurrone's turn", and not also as the last player's end.
- If you attack an army that a player in the same turn is fighting, the game refuses with "Battlefield is occupied". The army's tooltip says so before you attack.
- When an enemy in the same turn comes close, the game splits the turn. The player who has to wait hears the game's "Enemy nearby" and gets their own turn later.
- When the host changes the turn style, the other players hear the game's notification, for example "Multiplayer turn style changed to simultaneous turns (Round 2)".

### Lost Connections

While the game reconnects you, or moves the game to a new host after the host left, it shows a message over everything, such as "Disconnected". The message is read, and the arrow keys review it. It goes away by itself; nothing can be pressed until then.

### Chat

Press `O` on the map or in combat, or the Chat button, to open the chat. On the map the button is in the Kingdom tab stop, in combat it is in the Menu tab stop, and the lobby panel has one too.

Incoming messages are spoken and can be reviewed in the buffer even without the chat window open.

### Pings

A ping marks a tile on the minimap for you and your allies.

- `G` on the adventure map pings the focused tile.
- When an ally pings, the mod says who pinged and the tile as it looks to you, for example "Neurrone pinged Dirt road, n ne s nw, 14, 48". This is read even when a menu is open, and is kept in the notifications buffer.
- `Ctrl+G` moves focus to the last ping you heard, yours or an ally's. `Backspace` returns to where you were.
