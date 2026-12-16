# Birchfold external tree donors

Two real downloadable tree models from [tevy](https://tevy.dev), credited to the publisher [tevy / iruizsalinas](https://github.com/iruizsalinas/tevy). The publisher releases **models under CC0 1.0 Universal** ([source documentation](https://tevy.dev/docs), [legal text](LICENSE.txt)); its separate website-code license does not apply to these assets. These are textured game models, not advertised photogrammetry. No Unity package, importer, executable or network access is needed to use the delivered FBXs and PNGs.

| Donor | LOD0 size (width × height × depth) | Triangles LOD0 / 1 / 2 | Pixels passing original crown alpha cutoff 0.5, LOD0 / 1 / 2 |
| --- | --- | --- | --- |
| [Norway spruce](https://tevy.dev/models/norway-spruce) → [Spruce_Norway](conifer_trees/NorwaySpruce/Spruce_Norway.fbx) | 9.991 × 20.595 × 9.077 m | 41,432 / 14,282 / 2,520 | 18.40% / 24.82% / 33.26% |
| [Silver birch](https://tevy.dev/models/silver-birch) → [Birch_Silver](broadleaf_trees/SilverBirch/Birch_Silver.fbx) | 10.995 × 18.204 × 10.474 m | 34,726 / 11,108 / 5,446 | 18.29% / 20.14% / 22.79% |

One original specimen of each species; the three renderer children are **the author's supplied LOD meshes**, not alternative specimens or newly decimated approximations. Blighted spruce reuses the Norway spruce mesh with separate project-side shading; it is not a third authored specimen. Birch starts green, not from a separate autumn scan. The project-owned originals are not overwritten here.

## Source integrity

The exact pinned upstream downloads used, checked byte-for-byte against the publisher's [catalogue](https://tevy.dev/models.json):

| Original input | SHA-256 |
| --- | --- |
| [Norway spruce v1 LOD0](https://tevy.dev/models/norway-spruce/v1/lod0.glb) | `63d364cdec9bbcef366c25ed0397d17f3cff57d3e62cf8aff2ce06fc987fbbf7` |
| [Norway spruce v1 LOD1](https://tevy.dev/models/norway-spruce/v1/lod1.glb) | `1a99b9b1d8c5307337c204e4db26cecaf6493e4c2e11f51f6254d822dd1e6d07` |
| [Norway spruce v1 LOD2](https://tevy.dev/models/norway-spruce/v1/lod2.glb) | `2dbb026f880470e94924e9eb99acba144a7486ecc27908487235a1558b91285f` |
| [Silver birch v1 LOD0](https://tevy.dev/models/silver-birch/v1/lod0.glb) | `e12466d3c07083acdbb248b252b8129fb72808d4d2bf9d08580ff646ab34e44b` |
| [Silver birch v1 LOD1](https://tevy.dev/models/silver-birch/v1/lod1.glb) | `ba9ccd03ba2d0ad21f82eb6fd9934712822946b6c869069a17f3d5580b7ddedc` |
| [Silver birch v1 LOD2](https://tevy.dev/models/silver-birch/v1/lod2.glb) | `a6ae6b4384feeb955fdd5e23d21fa5d1feb821ddda1dd1d95892b82a1728bb92` |

[SHA256SUMS.txt](SHA256SUMS.txt) lists the shipped FBXs and PNGs, not the upstream GLBs. The compressed originals are not duplicated in the Unity import tree.

## Conversion, scale and verification

- Decoded original meshopt buffers and Basis Universal KTX2 mip 0 in temporary storage; stored unchanged decoded pixels as PNG. Converted to FBX 7.4 with Blender 5.2.5. Baked each source node's transform into geometry, combined objects by LOD without reducing faces, and recentered each LOD on the bottom of its trunk. Y-up / metres; import with unit conversion on, global scale 1, bake-axis conversion on. Renderer and mesh names end `_LOD0`, `_LOD1`, `_LOD2`. The complete levels must never render together.
- Original UVs, custom normals, vertex colors (`Color`, original COLOR_0), a second FBX color set (`_WIND`), and named material slots were retained. Unity need not expose the second FBX color set; the original wind attribute was not baked as a replacement for vertex color. No authored animation was added. The FBX has no external path dependency beyond its actual sibling PNGs.
- Basecolor maps are sRGB; leaf/needle alpha comes from the PNG **A channel**, not grayscale luminance; use double-sided alpha clipping, not transparency blending. All six input masks span 0–255. The cutout atlases are 2048², 1024², 512²; the increasingly thick silhouettes in the source LOD1/2 are deliberately retained. Use normal-map import (tangent-space glTF/OpenGL convention), not sRGB. No roughness image was supplied; use the scalar roughness. No invented map is shipped.
- Offline check reopened both FBXs in a fresh Blender process with texture search disabled. For all six levels it checked every triangle count and per-slot allocation, source extents, bottom y=0 (within 0.1 mm), UV variation, both color layers, normal presence, and every serialized file path against the sibling PNGs. Bark normals are non-flat: R/G channel standard deviation (8-bit) is 30.89/25.57 for spruce and 32.66/20.09 for birch. These are donor checks, not a substitute for engine-side performance or lighting verification.

## Slot → texture contract

`<slot>_basecolor.png` means the file in the same species folder. Common source bark maps remain shared across LODs, retaining the highest source resolution with Unity-generated mips. Leaf normals that decode identically at different levels are physically deduplicated. Source colors below are **linear multipliers** on the decoded albedo, not sRGB picker values. Apply seasonal/blighted styling to the prefab's materials rather than editing donor PNGs.

| FBX slot | Basecolor | Normal | Source linear RGB tint |
| --- | --- | --- | --- |
| `spruce_bark`, `spruce_branch`, `spruce_deadwood` | `spruce_bark_basecolor.png` (512×2048) | `spruce_bark_normal.png` (256×1024) | bark white; branch (.25,.23,.22); deadwood (.45,.44,.43) |
| `spruce_needles`, `spruce_needles_lod1`, `spruce_needles_lod2` | `<slot>_basecolor.png` (RGBA) | LOD0/1: `spruce_needles_normal.png` (1024²); LOD2: `spruce_needles_lod2_normal.png` (512²) | white |
| `birch_bark`, `birch_twig` | `birch_bark_basecolor.png` (1024×2048) | `birch_bark_normal.png` (512×1024) | bark white; twig (.42,.36,.33) |
| `birch_leaves`, `birch_leaves_lod1`, `birch_leaves_lod2` | `<slot>_basecolor.png` (RGBA) | `birch_leaves_normal.png` (512²), all levels | white |

The library's green foliage and material factors are inputs, not a guarantee of the final autumn palette. The original preview and every original variant are available at the model pages above.
