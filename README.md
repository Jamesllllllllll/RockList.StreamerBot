# RockList for Streamer.bot

Use RockList events to run your own Streamer.bot actions. For example, switch on a camera when a solo starts, restore the previous scene when it ends, or change lighting when a VIP request arrives.

**Preview for Streamer.bot 1.0.7 or later on Windows.** The playlist connection uses RockList's existing live updates. Gameplay requires a RockList Desktop build with **Settings → Streamer.bot**. That Desktop feature is still in development. The import has automated checks and still needs live Windows testing.

## Installation

1. [Download RockList.sb](https://github.com/Jamesllllllllll/RockList.StreamerBot/raw/refs/heads/develop/RockList.sb). You can also open [the import as text](RockList.sb) and copy its contents.
2. Click **Import** in the Streamer.bot toolbar. Drag the file into **Import String** or paste the code. Review the two actions, two WebSocket clients and action queue, then select **Import**.
3. Under **Servers/Clients → Custom WebSocket Clients**, edit the client for each source you want. Replace its placeholder endpoint with your private URL, enable **Auto Connect on Startup** if desired, and save. Right-click the client and select **Connect**. Leave unused clients disconnected.
4. Create your own action. In its **Triggers** pane, choose **Add → Custom → RockList** and select an event. If the category hasn't appeared, restart Streamer.bot so the imported actions can precompile.

### RockList Playlist

On the RockList website, open **Settings → Stream Deck → Manage connection** and copy the WebSocket URL for live updates. If **Streamer.bot playlist automations** is available, you can also use **Copy private playlist URL** there. Paste it into the **RockList Playlist** client. This works without a Stream Deck, OBS, or RockList Desktop.

### RockList Gameplay

On the PC running Rocksmith, open **RockList Desktop → Settings → Streamer.bot** and switch it on. Choose **This computer** or **Another computer on my private network**. Click **Copy private gameplay URL** and paste it into the **RockList Gameplay** client on the PC running Streamer.bot.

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

Keep your automations in your own actions. The two actions in **RockList Automations** belong to the extension. Back up your Streamer.bot settings before re-importing. Review overwrite choices and preserve configured WebSocket clients or paste your private URLs again. Never share a configured export.

## Development

Node.js 22+ builds the import with `node build.mjs`. Run `node tests/run.mjs` with the .NET 8 SDK installed. The tests decode the packaged actions and exercise them against a simulated host. See [the protocol](PROTOCOL.md) for the message formats.

Distributed under [GPL-3.0-only](LICENSE).
