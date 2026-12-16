"""Offline reference measurements on the actual imported Unity mesh streams; does not start Unity.
Usage: py Tests/check_canopy_mesh.py [path/to/binary2text.exe]. Requires NumPy and this project's Library cache.
The companion NUnit fixture exercises the C# Build itself, including shared indices and non-uniform TRS.
"""
from pathlib import Path
import mmap
import re
import subprocess
import sys
import tempfile

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
FOLIAGE = ROOT / 'Assets/_Project/Art/foliage'
NAMES = {f'Asset_{kind}_{v}' for kind in ('Birch_Autumn', 'Spruce_Healthy', 'Spruce_Blighted') for v in 'ABC'}
NAME = re.compile(rb'Asset_(?:Birch_Autumn|Spruce_(?:Healthy|Blighted))_[ABC]\b')


def cached_meshes():
    found = {}
    for path in (ROOT / 'Library/Artifacts').glob('*/*'):
        if not path.is_file() or not path.stat().st_size:
            continue
        with path.open('rb') as file, mmap.mmap(file.fileno(), 0, access=mmap.ACCESS_READ) as data:
            match = NAME.search(data)
            if not match or data.find(b'BF7 Geometry') < 0 or data.find(b'm_SubMeshes') < 0:
                continue
            name = match[0].decode()
            assert name not in found, f'Ambiguous cached mesh for {name}; test a clean importer cache'
            found[name] = path
    assert found.keys() == NAMES, f'Missing cached imports: {NAMES - found.keys()}'
    return found


def byte_rows(text):
    rows = re.findall(r'data \(UInt8\) #\d+: ([\d ]+)', text)
    return np.fromstring(' '.join(rows), dtype=np.uint8, sep=' ')


def measure(name, text):
    # Resolve the render slot through its external material GUID, not the FBX or renderer slot number.
    kind = 'conifer_trees' if name.startswith('Asset_Spruce_') else 'broadleaf_trees'
    meta = (FOLIAGE / kind / 'models' / (name + '.fbx.meta')).read_text(encoding='utf-8')
    guid, = re.findall(r'name: "[^"\n]*foliage"\s+second: \{fileID: 2100000, guid: (\w+),', meta)
    ext = re.search(r'path\((\d+)\): "" GUID: ' + guid, text)[1]
    slots = re.findall(r'm_FileID (\d+)', text.split('m_Materials  (vector)')[1].split('m_StaticBatchInfo')[0])
    leaf_slot, = (i for i, file_id in enumerate(slots) if file_id == ext)
    assert text.count(' (ClassID: 4) Transform') == 1 and 'm_LocalPosition (0 0 0)' in text and 'm_LocalScale (1 1 1)' in text
    assert re.search(r'm_LocalRotation\s+\(Quaternionf\)\s+x 0 \(float\)\s+y 0 \(float\)\s+z 0 \(float\)\s+w 1', text)
    assert 'm_IsReadable 0 (bool)' in text and 'm_IndexFormat 0 (int)' in text
    sub = re.findall(r'firstByte (\d+).*?indexCount (\d+).*?topology (\d+).*?baseVertex (\d+)', text, re.S)
    index, vertices = text.split('m_IndexBuffer  (vector)')[1].split('m_VertexData  (VertexData)')
    index = byte_rows(index).view('<u2')
    faces = []
    for start, size, topology, base in sub:
        assert topology == '0'
        faces.append(index[int(start)//2:int(start)//2 + int(size)].astype(int).reshape(-1, 3) + int(base))
    channels = [(int(s), int(o), int(f), int(d)) for s, o, f, d in re.findall(
        r'stream (\d+) \(UInt8\)\s+offset (\d+) \(UInt8\)\s+format (\d+) \(UInt8\)\s+dimension (\d+) \(UInt8\)', vertices) if int(d)]
    assert channels == [(0, 0, 0, 3), (0, 12, 0, 3), (0, 24, 0, 4), (0, 40, 2, 4), (0, 44, 0, 2), (0, 52, 0, 2)]
    count = int(re.search(r'm_VertexCount (\d+)', vertices)[1])
    rows = byte_rows(vertices.split('m_CompressedMesh')[0]).reshape(count, 60)
    f = faces.pop(leaf_slot)
    ids = np.unique(f)
    rigid = np.unique(np.concatenate(faces))
    shared = np.intersect1d(ids, rigid)
    p = rows[:, :12].copy().view('<f4').astype(float)
    tri = p[f]
    area = np.linalg.norm(np.cross(tri[:, 1]-tri[:, 0], tri[:, 2]-tri[:, 0]), axis=1)
    h = p[ids, 1]
    origin = np.average(tri.mean(axis=1), weights=area, axis=0)
    origin[1] -= .15 * np.ptp(h)
    q = p[ids] - origin
    radius = np.linalg.norm(q[:, (0, 2)], axis=1)
    w = .65*(h-h.min())/np.ptp(h) + .35*radius/radius.max()
    red = np.rint(255*(w-w.min())/np.ptp(w)).astype(np.uint8)
    assert (red.min(), red.max()) == (0, 255) and np.corrcoef(red, h)[0, 1] > .5
    outward = q/np.linalg.norm(q, axis=1)[:, None]
    normals = rows[ids, 12:24].copy().view('<f4').astype(float)
    normals /= np.linalg.norm(normals, axis=1)[:, None]
    angle = np.arccos(np.clip((outward*normals).sum(1), -1, 1))
    assert np.sin(angle).min() > 1e-7  # none of the imported normals needs an antipodal fallback
    baked = (np.sin(.55*angle)[:, None]*normals + np.sin(.45*angle)[:, None]*outward) / np.sin(angle)[:, None]
    dot = (baked*outward).sum(1)
    np.testing.assert_allclose(np.linalg.norm(baked, axis=1), 1., atol=1e-8)
    np.testing.assert_allclose(np.arccos(dot.clip(-1, 1)), .55*angle, atol=1e-8)
    print(f'{name:24} {count:6} {len(ids):6} {len(shared):5} {leaf_slot:4} {np.ptp(h):6.3f} {origin[1]:7.3f} '
          f'{dot.min():8.4f} {dot.mean():8.4f} {red.min():3}..{red.max():3}')


if __name__ == '__main__':
    tool = Path(sys.argv[1]) if len(sys.argv) == 2 else Path('D:/Unity/Editors/6000.0.84f1/Editor/Data/Tools/binary2text.exe')
    print('tree                      verts   leaf share slot height originY   minDot  meanDot  red')
    with tempfile.TemporaryDirectory(prefix='birchfold-canopy-') as tmp:
        dump = Path(tmp) / 'mesh.txt'
        for name, artifact in sorted(cached_meshes().items()):
            subprocess.run([str(tool), str(artifact), str(dump)], check=True)
            measure(name, dump.read_text(encoding='utf-8'))
    print('PASS: 9 unreadable Unity imports; actual material mapping, channels, root, canopy range and angular response.')
