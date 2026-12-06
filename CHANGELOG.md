# Changelog

## 1.0.0

- Initial release.
- Press a key to force every player within `Range` into the game's tumble
  state. Dead and already-tumbling players are skipped.
- Anyone can trip, not just the host. Only the player pressing the key needs
  the mod; guests' trips are routed through the host by the game itself.
- `TripKey` accepts any Unity Input System key name, with optional
  `Ctrl`/`Shift`/`Alt` modifiers, and re-reads itself when changed, so no
  relaunch is needed. Defaults to `G`, since R.E.P.O. uses `T` for chat.
- `IgnoreWhileTyping` (on by default) suppresses the trip key while the
  in-game chat box is open.
