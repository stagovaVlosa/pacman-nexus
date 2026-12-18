# PC Man – Nexus: build and hosting

## 1. Make the browser build (Unity)

1. Stop Play mode. Menu **Nexus > Build WebGL** (or File > Build Profiles > Web > Build into `Builds/WebGL`).
2. Wait until the Console shows `[WebGLBuilder] Succeeded, … MB, 0 errors` (the first build takes 10–30 minutes).
3. The folder `Builds/WebGL` must now contain `index.html`, a `TemplateData` folder and a `Build` folder with
   `*.loader.js`, `*.framework.js.unityweb`, `*.wasm.unityweb` and `*.data.unityweb`.
   If `index.html` or the `.wasm` file is missing, the build did not finish – check the Console for the first red error.

## 2. Test it on your own computer first

A browser cannot run the build by double-clicking `index.html`. Serve the folder:

```
cd C:\zhvillimi_Pac-Man\Pac-Man3D\Builds\WebGL
python -m http.server 8000
```

Open http://localhost:8000 in Chrome. Check: the intro and info hub, the 3D city map, Level 1 plays, sound starts after the first click or key press, TAB map, Energy Blast.

## 3. Upload to itch.io (primary host)

1. Sign in at https://itch.io, then **Dashboard > Create new project**.
2. Title: **PC Man – Nexus**. Kind of project: **HTML**. Classification: Games.
3. Zip the *contents* of `Builds/WebGL` (so `index.html` is at the top of the zip, not inside a folder):
   select `index.html`, `Build`, `TemplateData` → right-click → *Send to > Compressed (zipped) folder* → `PC-Man-Nexus-web.zip`.
4. **Uploads > Upload files** → choose the zip → tick **This file will be played in the browser**.
5. **Embed options**: Embed in page, viewport **960 × 540** (16:9, same as the build), tick **Fullscreen button**; leave Mobile friendly off (keyboard game). The NexusFit WebGL template fills whatever frame itch gives it.
6. Add a short description and 3–4 screenshots (`Claude outputs/` has some), set **Visibility: Public** (or *Restricted* with a password for the class), **Save**.
7. Open the public page and play once in Chrome, Edge and Firefox.

Limits that matter: one file at most 200 MB, the whole game at most 500 MB, at most 1,000 files. itch.io serves the
gzip files with the right headers, so loading is fast.

**Updating later:** build again, zip again, upload the new zip on the same page, tick "played in the browser" for the
new file and delete (or hide) the old one.

## 4. Backup link: GitHub Pages

1. In the GitHub repository: create a branch `gh-pages` that contains only the contents of `Builds/WebGL`
   (or a `docs/` folder on `main` with those files).
2. Repository **Settings > Pages** → Source: that branch / folder → Save.
3. The game appears at `https://<user>.github.io/<repo>/` after a minute or two.

GitHub Pages cannot send compression headers; the build already has *Decompression Fallback* on, so it still works,
it just loads a little slower than on itch.io. Updating = commit the new build files and push.

## 5. Before the presentation

- Play the hosted version once on the presentation laptop and browser.
- Keep the Windows/editor version open as a fallback in case the room has no internet.
