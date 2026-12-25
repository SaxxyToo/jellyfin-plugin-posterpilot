# PosterPilot for Jellyfin

Adds MediUX and ThePosterDB artwork from a [PosterPilot](https://github.com/SaxxyToo/posterpilot)
server to Jellyfin's own **Edit images** search. PosterPilot does the searching, logins and
request limits; this plugin only passes its results on.

- Movies and shows: posters and backgrounds. Seasons: posters. Episodes: title cards.
- Images are only used when somebody picks one. Library scans never receive any.
- The address in the plugin's settings must be reachable from Jellyfin **and** from the
  browser, because Jellyfin's page loads previews straight from it.

Built for Jellyfin 12.4. Build with `./build.sh` (needs Docker only), then copy `dist/` into a
`PosterPilot` folder inside Jellyfin's `plugins` folder and restart Jellyfin.
