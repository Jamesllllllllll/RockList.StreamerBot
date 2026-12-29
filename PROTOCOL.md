# Connection protocol

Each client consumes JSON text frames. The extension uses one blocking queue to preserve delivery order. The two sources have separate trigger registrations and global variables.

## Gameplay v1

On connection, the receiver sends `{"type":"hello","version":"0.1.0"}` with its own extension version. The server sends a state snapshot with an empty event list on connect. Subsequent frames carry full live state and zero or more ordered events. Sequence numbers increase for the lifetime of the connection and may skip values. Reopening the socket resets the receiver's counter.

```json
{
  "type": "gameplay",
  "version": 1,
  "sequence": 2,
  "test": false,
  "state": {"rlGame":"Rocksmith","rlIsPlaying":true,"rlSection":"Solo 1"},
  "events": [
    {"name":"SectionChanged","rlSection":"Solo 1"},
    {"name":"SoloStarted","rlSection":"Solo 1"}
  ]
}
```

Each event carries its own arguments. Event identifiers use the registered display label with spaces removed. Only known identifiers and the scalar fields in the [variable reference](README.md#variables) are accepted. No incoming string specifies an action to execute.

## Playlist v1

The live feed sends full snapshots. The receiver compares consecutive snapshots using request IDs and ignores unrelated fields. An empty or absent next title is normal when the next song is unknown.

```json
{
  "type": "snapshot",
  "version": 1,
  "settings": {"requestsEnabled":true},
  "playback": {"nextSongTitle":null},
  "items": []
}
```

An item includes `id` (string), `status` (queued or current), `songTitle`, `songArtist`, `requestedByDisplayName`, `requestKind` (regular or vip) and `isBumped` (boolean). The receiver sends no playlist commands. Stream Deck uses the optional stable UUID `connectionId` and `keyStates` map for button graphics. Rotating a private URL changes the access token but preserves the button UUID. The snapshot contains no action URLs. Keys send their own HTTPS requests only on a press. Earlier snapshots without a connection ID still drive playlist triggers.
