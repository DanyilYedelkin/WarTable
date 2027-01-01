# Performance

How the demo was measured, what was changed because of it, and what didn't help.

Everything was measured on a PC, not on a phone: Ryzen 7 5800H, RTX 3070 Laptop, 2400x1080, Direct3D 12, Unity 6000.7.1f1, Windows IL2CPP development build, no frame limit. A phone has less memory bandwidth and a tile-based GPU, so the milliseconds can't be carried over to it. The order of the problems would have to be checked there again.

## Results

Each number is the median of at least three runs with 1,500 frames per scenario. The last column is the map with 5,000 points.

| | Before | After | 5,000 points |
|---|---|---|---|
| Texture memory, MB | 106 | 10 | 10 |
| Total memory after loading, MB | 400 | 310 | 316 |
| GPU, map at rest, ms | 0.18 | 0.15 | 0.25 |
| CPU, moving the map, median / worst, ms | 0.71 / 2.7 | 0.84 / 2.9 | 1.36 / 3.7 |
| CPU, zooming, median / worst, ms | 0.53 / 10.9 | 0.71 / 5.4 | 1.16 / 11.0 |
| CPU, zooming, 99th percentile, ms | 1.9 | 2.1 | 7.3 |
| CPU, rally and chat messages arriving, worst, ms | 8.3 | 3.6 | 4.3 |
| CPU, first opening of the chat, ms | 3.7 | 5.4 | 5.7 |
| CPU, pulling an arrow, median / worst, ms | | 0.43 / 3.2 | 0.75 / 4.6 |
| CPU, moving the strategic view, median / worst, ms | | 0.67 / 3.4 | 0.79 / 3.7 |
| CPU, zooming in and out of it, median / worst, ms | | 1.16 / 8.0 | 1.66 / 12.7 |

"Before" had no other players, mini-map or strategic view. They cost more than the optimizations saved when the map moves, and the HUD needs 12 to 16 more SetPass calls at rest.

## 100 MB in a camera that draws nothing

The game used 106 MB of texture memory, but the largest texture of its own, the terrain, takes 4 MB and the UI atlas 1 MB. So the rest was not an asset.

A list of all loaded textures sorted by size (`Resources.FindObjectsOfTypeAll<Texture>` and `Profiler.GetRuntimeMemorySizeLong` in a build) started with this:

| Texture | Size | Format | MB |
|---|---|---|---|
| TempBuffer 1 | 2400x1080 | R16G16B16A16_SFloat | 98.9 |
| Terrain | 2048x2048 | BC7 | 4.0 |
| Font atlas | 1024x1024 | one channel | 1.0 |
| UI atlas | 1024x1024 | DXT5 | 1.0 |

It is the buffer of the camera. The canvases are in Screen Space - Overlay mode and don't go through the camera, which only clears the screen behind them. It still had the default settings, HDR and MSAA, so Unity allocated a floating-point, multisampled buffer as large as the screen.

Turning off only MSAA (together with the map grid, in the same run) left a 39.6 MB buffer because of HDR. With `allowHDR` and `allowMSAA` both off it disappeared. These are the numbers of the version that had this fix and the first two changes of the next section:

| | Before | After |
|---|---|---|
| Texture memory, MB | 106.2 | 7.3 |
| Total memory, MB | 400 | 301 |
| GPU, map at rest, ms | 0.18 | 0.10 |

The buffer grows with the resolution of the screen, so it doesn't show up in the sizes of the assets or in a small Game view.

## Other changes

- Zooming out used to create all missing markers in one frame. Now it creates up to six per frame, so the worst frame is shorter, but a few more frames do some work.
- A closed chat no longer fills its rows for every message. In exchange the first opening takes longer.
- After two seconds without input or movement the game renders every second frame. Input is still read 60 times per second. The player's armies and attacks on allies count as movement, armies that gather resources don't.
- The arrows on a route are moved by a shader, so the mesh is rebuilt only when the marches or the zoom change.
- The armies on the map have their own canvas, so a marching army doesn't rebuild the markers.

## What didn't help

- **Separate canvases while the map moves.** With the markers and armies on canvases of their own, moving the map took 0.79 ms instead of 0.73 and zooming 0.64 instead of 0.59, because everything moves and every canvas is rebuilt anyway. It paid off only when armies march and the map stands still: 0.38 instead of 0.49. That is why the split was kept, but not as a way to make the map faster. This comparison is from one run per variant.
- **Preparing the screens at start.** Enabling every screen once while loading cost 3.8 ms and shortened the first opening of the chat, but not that of the target sheet (11.8 ms instead of 11.6). It was left out.
- **Moving the map and scrolling the lists** didn't get faster. They already ran without allocations in at least 95% of frames, so there was no garbage to remove. Tests now check that it stays this way.
