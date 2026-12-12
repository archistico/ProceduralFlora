# Third-party notices

## fishdraw — Lingdong Huang

Parts of the geometry code in `ProceduralFlora.Core` are C# ports of functions from
[fishdraw](https://github.com/LingDong-/fishdraw):

- `Geometry/Clip.cs` — `clip()`, `binclip()` (polyline/polygon clipping used for hidden-line removal)
- `Geometry/Hatching.cs` — `shade_shape()` (crescent shading)
- `Mathx/Perlin.cs` — `noise()` (p5.js-style value noise)
- `Rendering/Drawing.cs` — `cleanup()`
- `Naming/Binomen.cs` — idea of `binomen()` (syllable tables are new, botanical rather than ichthyological)

The ideas behind `Export/StrokeSorter.cs` (pen-travel ordering) come from
[linedraw](https://github.com/LingDong-/linedraw), same author, MIT License.

```
MIT License

Copyright (c) 2021 Lingdong Huang

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Modulor scale figure

The optional scale figure is derived from the SVG supplied by the user (`docs/reference/Le_Corbusier_Modulor.svg`). Its redistribution license has not been independently established. Verify rights before public distribution. This notice does not claim that the figure is licensed under the fishdraw MIT license.
