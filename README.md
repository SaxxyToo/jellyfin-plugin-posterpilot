# PosterPilot for Jellyfin

Adds MediUX and ThePosterDB artwork from a [PosterPilot](https://github.com/SaxxyToo/posterpilot)
server to Jellyfin's own **Edit images** search. PosterPilot does the searching, logins and
request limits; this plugin only passes its results on.

- Movies and shows: posters and backgrounds. Seasons: posters. Episodes: title cards.
- Images are only used when somebody picks one. Library scans never receive any.
- Previews load through Jellyfin itself, so they work behind an `https` reverse proxy. Only
  Jellyfin has to reach PosterPilot.

## Install

1. In Jellyfin, open **Dashboard → Plugins → Repositories** and add
   `https://raw.githubusercontent.com/SaxxyToo/jellyfin-plugin-posterpilot/main/manifest.json`
2. Install **PosterPilot** from the catalog and restart Jellyfin.
3. Copy the picker address from PosterPilot's **Settings → Media server** into the plugin's settings.
4. On a movie or show, choose **Edit images**, then search. Pick **PosterPilot** as the source.

Needs Jellyfin 12.4. The first search of a title can take several seconds. If a proxy in front
of Jellyfin changes the `Host` header, or does not send `X-Forwarded-Proto`, previews may stay
blank.

## Build

`./build.sh` needs only Docker and writes `dist/`.

## License

GPL-3.0, like the Jellyfin libraries it builds on.
