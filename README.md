# System Media

<a href="https://macro-deck.app/store/com.pyflat.system-media">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://assets.macro-deck.app/branding/Open%20in%20the%20Macro%20Deck%20Store%20Badge%20Dark.png">
    <img alt="Open in the Macro Deck Store" src="https://assets.macro-deck.app/branding/Open%20in%20the%20Macro%20Deck%20Store%20Badge%20Light.png" height="56">
  </picture>
</a>

Control whatever is playing on your computer from your [Macro Deck 3](https://macro-deck.app/) deck.
System Media connects Macro Deck's **Music Player** widget to the operating system's own media controls,
so Spotify, browsers (YouTube, SoundCloud, Netflix, ...), Apple Music, TIDAL, foobar2000, MusicBee and
most other players work without setup.

- **Music Player widget:** title, artist, album, cover, progress, play/pause, next, previous, seek,
  shuffle, repeat and volume, for whatever plays or pinned to one app.
- **Variables, events and actions** for the current track and every app, plus the default sound devices,
  which you can also switch.
- Runs on **Windows**, **macOS** and **Linux**.

## Getting started

1. Install **System Media** from the Macro Deck Store.
2. **macOS only:** install [media-control](https://github.com/ungive/media-control) with
   [Homebrew](https://brew.sh). Since macOS 15.4 only Apple's own programs may read Now Playing, so the
   plugin needs it:

   ```sh
   brew install media-control
   ```

3. Put a **Music Player** widget on your deck and pick an instance:
   - **System Media - Any app** follows whatever is playing.
   - **System Media - Spotify**, **System Media - Firefox**, ... stays on one app. An app is listed once
     it has played something and stays listed while it is closed.

What works depends on what the app exposes: a browser tab often cannot skip, and some apps report no
progress. A command the app declines shows up as a failed action.

## Supported players

|        | Windows                                         | macOS                                | Linux                                     |
| ------ | ----------------------------------------------- | ------------------------------------ | ----------------------------------------- |
| Apps   | every app in the media overlay, several at once | the one app Now Playing shows        | every MPRIS player, several at once       |
| Volume | the app's volume mixer level                    | hidden (macOS has no per-app volume) | the player's own volume, where it has one |

On top of that, System Media talks directly to two players the system does not see. **SMPlayer** works
without setup. **mpv** needs `input-ipc-server=mpvsocket` in its `mpv.conf`
(`/tmp/mpvsocket` on macOS and Linux). Missing a player?
[Request it](https://github.com/PyFlat/System-Media/issues/new?template=player_request.yml), no coding
needed.

## Problems?

- **macOS: the integration shows an issue about media-control.** Install it as above, then press
  **Check again**.
- **Linux: the integration shows an issue with a Try again button.** Macro Deck has to run inside your
  desktop session to reach the players. Start it from your desktop, not over SSH or as a system service.
- **VLC does not show up on Windows.** VLC needs a small add-on to report to Windows. The integration
  page shows what is missing, with a download link and a **Turn on** button.
- **YouTube shows a video you only hovered over.** Switch on **Exact YouTube info** in System Media's
  settings on its integration page (Windows), or turn off YouTube's *Inline playback* setting.
- **mpv is listed twice on Linux.** Use either `mpv-mpris` or `input-ipc-server`, not both.
- **Two apps play and the widget stays on one.** Turn on **Cycle through playing apps** in the widget's
  editor, or put the **Show the next playing app** action on a button.
- **The sound device variables stay empty on Linux.** They need `pactl`, which comes with PulseAudio and
  with PipeWire's `pipewire-pulse`.

Still stuck? [Open an issue](https://github.com/PyFlat/System-Media/issues) with your player and
operating system.

## Privacy

Everything runs on your computer. Only with **Exact YouTube info** switched on does the plugin contact
YouTube, and on Linux it downloads a cover a player reports as a web address (Spotify does). The
[user guide](https://github.com/PyFlat/System-Media/blob/main/docs/guide.md#privacy) lists every network
call and every file the plugin stores.

## More

- [User guide](https://github.com/PyFlat/System-Media/blob/main/docs/guide.md): several apps at once,
  all variables, events and actions, sound devices, browsers, VLC, and how each system is read
- [Development](https://github.com/PyFlat/System-Media/blob/main/docs/development.md) and
  [adding a player](https://github.com/PyFlat/System-Media/blob/main/docs/adding-a-player.md): building
  the plugin and supporting a new player

MIT licensed, see [LICENSE](https://github.com/PyFlat/System-Media/blob/main/LICENSE).
