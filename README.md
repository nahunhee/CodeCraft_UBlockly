# CodeCraft WebGL demo

**[Play CodeCraft](https://nahunhee.github.io/CodeCraft_UBlockly/)** · [Unity source and setup guide](https://github.com/nahunhee/CodeCraft_UBlockly/tree/main)

GitHub Pages serves this branch from its root. The demo uses Unity 6000.6.0f1 with Brotli compression, Decompression Fallback, and Disk Size with LTO. Development Build is off.

To update the demo, duplicate the Web development profile in the [source project](https://github.com/nahunhee/CodeCraft_UBlockly/blob/main/DEVELOPMENT.md#run-in-a-browser), apply those settings and build to a folder named `CodeCraft`. Replace `Build/` and `StreamingAssets/` together. Keep `.nojekyll` and the full-window `index.html`. If Unity changes the generated filenames, update the matching URLs in `index.html`.

To preview locally, run `python -m http.server 8000 --bind 127.0.0.1` in this directory and open [the local demo](http://127.0.0.1:8000/).
