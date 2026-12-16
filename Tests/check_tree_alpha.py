"""Offline regression: run the production footprint counter on the nine original tree FBXs + RGBA maps.
Uses Blender's standalone FBX reader and Unity's standalone C# compiler/Mono, not either editor.
"""
from pathlib import Path
import filecmp
import json
import os
import struct
import subprocess
import runpy
import tempfile

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/_Project/Art'
EXPORT = ROOT.parent / '05_unity_export'
UNITY = Path('D:/Unity/Editors/6000.0.84f1/Editor/Data')
FBX_READER = 'C:/Program Files/Blender Foundation/Blender 5.2/5.2/scripts/addons_core/io_scene_fbx/fbx2json.py'

DRIVER = '''using System; using System.IO; using System.Collections.Generic; using UnityEngine;
class AlphaCheck {
    static void Main(string[] args) {
        foreach (var path in args) {
            using var f = new BinaryReader(File.OpenRead(path));
            int w = f.ReadInt32(), h = f.ReadInt32();
            var below = Array.ConvertAll(f.ReadBytes(w*h), b => b != 0);
            var faces = new HashSet<(Vector2,Vector2,Vector2)>();
            Vector2 UV() => new Vector2(f.ReadSingle(), f.ReadSingle());
            while (f.BaseStream.Position < f.BaseStream.Length) faces.Add((UV(), UV(), UV()));
            var s = Birchfold.BirchfoldTreeAlpha.Measure(w,h,below,faces);
            Console.WriteLine($"{Array.FindAll(below,b=>b).Length} {s.clipped} {s.total} {s.innerClipped} {s.inner}");
        }
    }
}'''


def layer(node, key):
    return next(c for c in node.elems if c.id == key)


def leaf_uvs(fbx, material):
    root, _ = runpy.run_path(FBX_READER)['parse'](fbx)
    objects = layer(root, b'Objects'); geom = layer(objects, b'Geometry'); model = layer(objects, b'Model').props[0]
    names = {m.props[0]: m.props[1].split(b'\0')[0].decode() for m in objects.elems if m.id == b'Material'}
    slots = [names[i] for c in layer(root, b'Connections').elems for kind, i, parent in [c.props[:3]]
             if kind == b'OO' and parent == model and i in names]
    polygons = np.asarray(layer(geom, b'PolygonVertexIndex').props[0])
    assert np.array_equal(np.flatnonzero(polygons < 0), np.arange(2, len(polygons), 3)), 'Expected triangles'
    by_face = np.asarray(layer(layer(geom, b'LayerElementMaterial'), b'Materials').props[0]); uv = layer(geom, b'LayerElementUV')
    corners = np.asarray(layer(uv, b'UVIndex').props[0]).reshape(-1, 3)[by_face == slots.index(material)]
    return np.asarray(layer(uv, b'UV').props[0], dtype='<f4').reshape(-1, 2)[corners]


def run():
    assert filecmp.cmp(EXPORT/'material_manifest.json', ART/'worlds/birchfold/material_manifest.json', shallow=False)
    models = [m for m in json.loads((EXPORT/'material_manifest.json').read_text(encoding='utf-8'))['models']
              if m['name'].startswith(('Asset_Birch_', 'Asset_Spruce_'))]
    assert len(models) == 9
    with tempfile.TemporaryDirectory(prefix='birchfold-tree-alpha-') as tmp:
        tmp = Path(tmp); src = tmp/'Check.cs'; src.write_text(DRIVER)
        # Reuse Unity's resolved references, never its output paths or response-file build options.
        rsp = next((ROOT/'Library/Bee/artifacts').glob('*/Assembly-CSharp-Editor.rsp'))
        refs = [s for s in rsp.read_text(encoding='utf-8-sig').splitlines() if s.startswith('-r:')]
        (tmp/'refs.rsp').write_text('\n'.join(refs), encoding='utf-8')
        exe = tmp/'Check.exe'
        subprocess.run([UNITY/'NetCoreRuntime/dotnet.exe', UNITY/'DotNetSdkRoslyn/csc.dll', '-nologo', '-nostdlib+',
                        '-optimize+', '-langversion:9', '-out:'+str(exe), '@'+str(tmp/'refs.rsp'), src,
                        'Assets/_Project/Scripts/Editor/BirchfoldTreeAlpha.cs',
                        'Assets/_Project/Scripts/Editor/BirchfoldLibraryPaths.cs'], cwd=ROOT, check=True)
        cases = []; expected = []; faces = []
        def case(name, below, tris, counts):
            path = tmp/name
            path.write_bytes(struct.pack('<ii', *below.shape[::-1]) + below.tobytes() + np.asarray(tris, dtype='<f4').tobytes())
            cases.append(path); expected.append(counts); faces.append(len(tris))
        for model in models:
            slot, = (s for s in model['materials'] if s['alpha_clip'])
            kind = 'conifer_trees' if model['name'].startswith('Asset_Spruce_') else 'broadleaf_trees'
            for rel in (model['fbx'], slot['base_color'], slot['alpha']):
                assert filecmp.cmp(EXPORT/rel, ART/'foliage'/kind/rel, shallow=False), rel
            triangles = leaf_uvs(EXPORT/model['fbx'], slot['name'])
            assert len(triangles) > 1000 and len(np.unique(triangles.reshape(-1, 6), axis=0)) == 12
            alpha = np.asarray(Image.open(EXPORT/slot['base_color']))[:, :, 3]
            assert np.array_equal(alpha, np.asarray(Image.open(EXPORT/slot['alpha']))[:, :, 0])
            spruce = model['name'].startswith('Asset_Spruce_')
            case(model['name'], alpha[::-1] < 255*(.6 if spruce else .45), triangles,
                 (694310,356125,690842,75144,290361) if spruce else (605809,288827,690842,130172,348098))
        # Identical padded tile, two slot footprints; neither has internal holes.
        below = np.ones((8,8), dtype=bool); below[2:6,2:6] = False
        square = np.array([[(0,0),(0,1),(1,1)],[(0,0),(1,0),(1,1)]])
        case('padded-control', below, square, (48,48,64,0,16))
        case('island-control', below, square*.5 + .25, (48,0,16,0,16))
        result = subprocess.check_output([UNITY/'MonoBleedingEdge/bin/mono.exe', exe, *cases], encoding='utf-8-sig',
            env={**os.environ, 'MONO_PATH': str(UNITY/'Managed/UnityEngine')})
        lines = result.strip().splitlines(); assert len(lines) == len(cases), result
        for path, line, counts, n in zip(cases, lines, expected, faces):
            actual = tuple(map(int, line.split())); assert actual == counts, (path.name, actual, counts)
            full, foot, used, inside, core = actual
            total = 64 if path.name.endswith('-control') else 1024**2
            print(f'{path.name}: {n} tris; below cutoff atlas {full}/{total} ({full/total:.2%}), '
                  f'UV {foot}/{used} ({foot/used:.2%}), inner {inside}/{core} ({inside/core:.2%})')
        print('PASS: all nine shipped leaf slots plus two solid-interior controls; no Unity/importer invocation.')


if __name__ == '__main__':
    run()
