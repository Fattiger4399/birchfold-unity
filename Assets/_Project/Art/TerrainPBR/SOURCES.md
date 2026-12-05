# Terrain PBR sources

The East Stream slice uses four additional Poly Haven CC0 scans at 4096 × 4096. The handoff includes the source asset IDs, physical tile sizes, authors, download URLs and file hashes. [East Stream manifest](EastStream/manifest.json) · [Licenses](EastStream/LICENSES.md)

Three [Poly Haven photoscanned materials](https://polyhaven.com/), all under the [publisher's asset license](https://polyhaven.com/license): [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/).

| Local layer | Material | Artist | Scan width | Official API |
|---|---|---|---:|---|
| grass: Green blades, fallen brown leaves and twigs | [Leafy Grass](https://polyhaven.com/a/leafy_grass) | Charlotte Baglioni | 2.00 m | [metadata](https://api.polyhaven.com/info/leafy_grass) / [files](https://api.polyhaven.com/files/leafy_grass) |
| dirt: Compacted soil, pebbles and autumn litter | [Stony Dirt Path](https://polyhaven.com/a/stony_dirt_path) | eye-candy.xyz | 2.17 m | [metadata](https://api.polyhaven.com/info/stony_dirt_path) / [files](https://api.polyhaven.com/files/stony_dirt_path) |
| farmland: Dry, straw-colored blades over soil; not wheat rows | [Withered Grass](https://polyhaven.com/a/withered_grass) | Charlotte Baglioni | 2.00 m | [metadata](https://api.polyhaven.com/info/withered_grass) / [files](https://api.polyhaven.com/files/withered_grass) |

All nine files are the original 2048 x 2048 images, renamed only. Color = Diffuse JPEG (sRGB); NormalGL = OpenGL tangent-space normal PNG (+Y); Roughness = Rough PNG (linear; not smoothness). No EXR conversion, resampling, channel synthesis, or additional maps.

Verified: magic bytes, full image decode, dimensions, nonconstant pixels, distinct hashes, and byte count + MD5 against the official manifests. Sample count is the number of distinct RGB8 values on a regular 8-pixel grid.

| Local file | Original file | SHA-256 | Sample count |
|---|---|---|---:|
| [grass_Color.jpg](<grass_Color.jpg>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/leafy_grass/leafy_grass_diff_2k.jpg) | `8e1c6d21365d4b89bc5a35ab664da98a78dbc3ab9ba6100474881c8619a5b113` | 33227 |
| [grass_NormalGL.png](<grass_NormalGL.png>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/png/2k/leafy_grass/leafy_grass_nor_gl_2k.png) | `476a34f2f60186f51644c3b9560d7659531a033f993b01f274f939e447f3de25` | 58660 |
| [grass_Roughness.png](<grass_Roughness.png>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/png/2k/leafy_grass/leafy_grass_rough_2k.png) | `71d2c187fd8cb7182c8877710431af23257904fb167c38218ed0abf21c2e73b6` | 45 |
| [dirt_Color.jpg](<dirt_Color.jpg>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/stony_dirt_path/stony_dirt_path_diff_2k.jpg) | `9c35b98628c17382b3a494ae15f17f95410edcaaac2e5922e50e5878f98d4a20` | 13720 |
| [dirt_NormalGL.png](<dirt_NormalGL.png>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/png/2k/stony_dirt_path/stony_dirt_path_nor_gl_2k.png) | `a8fc8c810f97fcbc1088f09b4d506a1acf4638ba25fbca871cf3f618b20ce53c` | 61297 |
| [dirt_Roughness.png](<dirt_Roughness.png>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/png/2k/stony_dirt_path/stony_dirt_path_rough_2k.png) | `85b64d3a10a1e97d5bce3cbb75be6ac3394685fe34b5adb1e5592d69114f0553` | 33 |
| [farmland_Color.jpg](<farmland_Color.jpg>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/withered_grass/withered_grass_diff_2k.jpg) | `0cf0fca68cbf4277199a2b9b7b3a8013357e4087247b1367f86d4a53b4fafa7e` | 8079 |
| [farmland_NormalGL.png](<farmland_NormalGL.png>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/png/2k/withered_grass/withered_grass_nor_gl_2k.png) | `5b4be863674ec322952cc3e0aa2a33980b194ad65d83ff012e348ae4bd38849f` | 63088 |
| [farmland_Roughness.png](<farmland_Roughness.png>) | [2K download](https://dl.polyhaven.org/file/ph-assets/Textures/png/2k/withered_grass/withered_grass_rough_2k.png) | `a1eb44209deb2d423dc70287fefe836468d95e1bb4b51bf7b3d8f906c9d7a7e4` | 116 |
