# RockList for Streamer.bot

Use RockList events to run your own Streamer.bot actions. For example, switch on a camera when a solo starts, restore the previous scene when it ends, or change lighting when a VIP request arrives.

> **Stream Deck upgrades** - Keep your current import until Settings → Stream Deck on the RockList website offers v2. Older playlist feeds support triggers but lack the connection ID required for key graphics and presses. The gameplay and playlist triggers can be used independently.

One import for **Streamer.bot 1.0.7+ on Windows**. Gameplay and Playlist work independently. Stream Deck keys share Playlist. You can pair either client later without another import.

## Installation

1. Choose **Copy import** in RockList Desktop or on the RockList website. You can also [download RockList.sb](RockList.sb).
2. In Streamer.bot, open **Import**. Paste into **Import String** or drag the file there. Review the nine actions, two WebSocket clients, two queues and disabled timer. If you're upgrading, follow [Updates](#updates) before confirming.
3. Under **Servers/Clients → Custom WebSocket Clients**, edit the client you want. Replace its placeholder endpoint with your private URL, enable **Auto Connect on Startup** and **Reconnect on Disconnect**, then save. Right-click the client and select **Connect**. Leave unused clients disconnected.
4. Create your own action. In **Triggers**, choose **Add → Custom → RockList** and select an event. Restart Streamer.bot if the category hasn't appeared.

### RockList Playlist

On the RockList website, open **Settings → Stream Deck → Copy private playlist URL**. Paste it into **RockList Playlist**. This works without a Stream Deck, OBS or Desktop.

To add keys, connect the Streamer.bot Stream Deck plugin and drag key previews from RockList onto your deck. Each key carries a private action URL. Keep the files and your configured profile private. Key graphics use the connection ID in the playlist feed. Use the website version that offers the 2.0 import before upgrading a deck.

The **RockList live connection** timer is optional. Leave it off for offline use. To follow the first OBS output, turn off **Reconnect on Disconnect** on Playlist, leave **Auto Connect on Startup** on and enable the timer under **Services → Timers**. Connect once after changing the client order so the timer knows the correct index.

### RockList Gameplay

On the PC running Rocksmith, open **RockList Desktop → Streamer.bot** and switch it on. Choose **This computer** or **Another computer on my private network**. Click **Copy private gameplay URL** and paste it into the **RockList Gameplay** client on the PC running Streamer.bot.

For two PCs, use a trusted private network. The local connection uses plain WebSocket on TCP port 19276. Keep the URL off stream and never forward this port to the internet. Changing connection modes or turning the feature off invalidates the old URL.

To check your setup, attach a simple logging action to **Song Sections → Solo Started** and use **Send test** in Desktop. Test events run your attached actions, including any real lighting or audio changes. Their `rlTest` argument is true. They leave live globals alone.

## Triggers

| Group | Events |
| --- | --- |
| Gameplay | Song Started, Song Paused, Song Resumed, Song Completed, Song Abandoned, Song Ended, Tuner Entered, Tuner Exited, Thirty Seconds Left |
| Song Sections | Section Changed and a Started and Ended pair for each of Solo, Verse, Chorus, Riff, Bridge, Breakdown, No Guitar and Default |
| Performance | Streak Milestone, Streak Broken, First Miss |
| Playlist | Request Added, VIP Request Added, Request Bumped, Request Removed, Requests Opened, Requests Closed, Queue Empty, Current Request Changed |

**Song Ended** follows either completion or abandonment. Use this for cleanup. Use **Song Completed** for a celebration. Section events depend on the selected arrangement's chart markers. Unrecognized labels use Default. The game reader samples single-player Rocksmith, so very short transitions can be missed. A streak milestone fires when the best streak reaches a new multiple of 100.

A new VIP request fires both Request Added and VIP Request Added. Request Removed means an item disappeared from the waiting queue without becoming current in the next update. Queue Empty counts waiting requests only. On connection, the first snapshot updates variables silently. Events missed while disconnected are not replayed.

## Variables

Use arguments such as `%rlSongTitle%` in triggered actions. Each client also maintains non-persisted global variables for its live state. Unavailable gameplay fields are omitted. Section and song ending actions receive the departing section or song. Playlist item events carry the affected request, while live playlist globals describe the current request.

| Source | Fields |
| --- | --- |
| Gameplay | `rlGame`, `rlSongTitle`, `rlArtist`, `rlAlbum`, `rlCharter`, `rlInstrument`, `rlTuning`, `rlIsPlaying`, `rlIsPaused`, `rlInTuner` |
| Timing | `rlElapsed`, `rlRemaining`, `rlSectionRemaining` in seconds, `rlProgress` in percent, `rlSection`, `rlNextSection` |
| Performance | `rlAccuracy`, `rlStreak`, `rlHighestStreak`, `rlMisses` |
| Playlist | `rlQueueLength`, `rlNextSong`, `rlRequestsOpen`, `rlPlaylistTitle`, `rlPlaylistArtist`, `rlRequester`, `rlRequestId`, `rlIsVIP`, `rlIsBumped` |
| Event only | `rlTest` on gameplay triggers, `rlMilestone` on streak milestones |

## Updates

Back up Streamer.bot first. Never share a configured export.

- **Already using 2.0?** Pair the other client whenever you need it. No second import.
- **RockList Automations 0.1** — In the import preview, right-click each paired WebSocket client and clear **Include in Import** to keep its URL. Leave new clients included. If a URL was replaced, paste it again.
- **RockList live updates 1.x** — Keep your existing website connection and keys, including the original **RockList - All Requests ON/OFF** action. Disable the old timer, disconnect **RockList live updates** and turn off its auto-connect and reconnect. Pair **RockList Playlist** with that same website connection. If you have both imports, keep your paired **RockList Gameplay** client. Use only one playlist feed.
- Choose **Overwrite** for matching RockList actions and the timer. Local edits to those actions are replaced. Keep your own automations in separate actions. Reconnect both paired clients after the import.

## Development

Node.js 22+ builds the import with `node build.mjs`. Run `node tests/run.mjs` with the .NET 8 SDK installed. The tests decode the packaged actions and exercise them against a simulated host. See [the protocol](PROTOCOL.md) for the message formats.

Distributed under [GPL-3.0-only](LICENSE).
