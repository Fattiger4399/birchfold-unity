"""Exercise the production normal baker on every shipped GPU mesh, without opening Unity."""
from pathlib import Path
import json
import os
import re
import runpy
import struct
import subprocess
import tempfile

import numpy as np
from check_tree_alpha import ART, ROOT, UNITY, FBX_READER, layer

DATA = ROOT/'Assets/_Project/Data'
EXPECTED = {'Asset_Forest_Grass': 169215, 'Asset_Fern_Cluster': 168716, 'Asset_Curled_Sedge': 147,
            'Eco_Dry_Stubble': 128, 'Asset_Stream_Pebbles': 4427}
TYPES = {'Asset_Forest_Grass': 'grass_sedges', 'Asset_Fern_Cluster': 'ferns_groundcover',
         'Asset_Curled_Sedge': 'grass_sedges', 'Eco_Dry_Stubble': 'grass_sedges',
         'Asset_Stream_Pebbles': 'woodland_rocks'}
DRIVER = '''using System; using System.IO; using UnityEngine; using Birchfold;
class Check { static void Main(string[] args) { foreach (string path in args) {
    using var r = new BinaryReader(File.OpenRead(path)); int count = r.ReadInt32(); bool stone = r.ReadBoolean();
    Vector3 V() => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()); var b = new Bounds(V(),V());
    var p = new Vector3[count]; var n = new Vector3[count];
    for(int i=0;i<count;i++){p[i]=V();n[i]=V();}
    var baked = BirchfoldGroundcoverMesh.Smooth(p,n,Matrix4x4.identity,b,stone);
    using var w = new BinaryWriter(File.Create(path+".out")); foreach(var v in baked){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
} } }'''


def near_mesh(name):
    parse = runpy.run_path(FBX_READER)['parse']
    g = layer(layer(parse(ART/'foliage'/TYPES[name]/'models'/(name+'.fbx'))[0], b'Objects'), b'Geometry')
    indices = np.asarray(layer(g,b'PolygonVertexIndex').props[0]); assert np.all(indices.reshape(-1,3)[:,2]<0)
    indices = np.where(indices<0,~indices,indices)
    p = np.asarray(layer(g,b'Vertices').props[0], dtype='<f4').reshape(-1,3)[indices] * .01
    ln = layer(g,b'LayerElementNormal'); assert layer(ln,b'MappingInformationType').props[0] == b'ByPolygonVertex'
    n = np.asarray(layer(ln,b'Normals').props[0], dtype='<f4').reshape(-1,3)[layer(ln,b'NormalsIndex').props[0]]
    return p,n


def actual_groups():
    with (DATA/'Birchfold_GN.bytes').open('rb') as f:
        assert f.read(4) == b'BFG1'
        def integer(): return struct.unpack('<i',f.read(4))[0]
        groups = {}
        for _ in range(integer()):
            name = f.read(f.read(1)[0]).decode(); count = 0
            for _ in range(integer()):
                rows = integer(); count += rows; f.seek(rows*36,1)
            groups[name] = count
        assert not f.read(1) and groups == EXPECTED
        return groups


def run():
    groups = actual_groups(); manifest = json.loads((ART/'worlds/birchfold/material_manifest.json').read_text(encoding='utf8'))
    scene = (ROOT/'Assets/_Project/Scenes/Birchfold_Main.unity').read_text(encoding='utf8')
    refs = scene.split('  sources:\n',1)[1].split('  castShadows:',1)[0].split('  distantMeshes:\n')
    prefab_refs = re.findall(r'guid: (\w+)',refs[0]); lod_refs = re.findall(r'^  - (.+)$',refs[1],re.M)[:len(groups)]
    assert len(prefab_refs) == len(lod_refs) == len(groups)
    with tempfile.TemporaryDirectory(prefix='birchfold-groundcover-') as tmp:
        tmp = Path(tmp); cases = {}; slots = 0
        def case(key, p, n, center, size, stone=False):
            path = tmp/key; path.write_bytes(struct.pack('<i?6f',len(p),stone,*center,*size)+np.column_stack((p,n)).astype('<f4').tobytes())
            cases[path] = p,n,center,size,stone
        for i,name in enumerate(groups):
            meta = ROOT/'Assets/_Project/Prefabs/foliage'/TYPES[name]/(name+'.prefab.meta')
            assert 'guid: '+prefab_refs[i] in meta.read_text(encoding='utf8'); model, = (m for m in manifest['models'] if m['name']==name)
            for slot in model['materials']:
                mat = (ART/'foliage'/TYPES[name]/'Generated/Materials'/(slot['name'].rstrip()+'.mat')).read_text(encoding='utf8')
                assert '_Smoothness: 1' in mat and '  - _METALLICSPECGLOSSMAP' in mat
                slots += 1
            p,n = near_mesh(name); size = np.ptp(p,axis=0); center = p.min(0)+size*.5
            assert len(p)==len(n)==model['triangles']*3
            case(name,p,n,center,size,name=='Asset_Stream_Pebbles')
            if name in ('Asset_Forest_Grass','Asset_Fern_Cluster'):
                lod = DATA/(name+'_Distant.asset'); guid = re.search(r'guid: (\w+)',lod_refs[i])[1]
                assert 'guid: '+guid in Path(str(lod)+'.meta').read_text(encoding='utf8')
                rows = np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: ([\da-f]+)',lod.read_text())[1]),dtype='<f4').reshape(-1,12)
                case(lod.stem,rows[:,:3],rows[:,3:6],center,size)
            else: assert lod_refs[i]=='{fileID: 0}'
        assert slots==7 and len(cases)==7
        rsp = next((ROOT/'Library/Bee/artifacts').glob('*/Assembly-CSharp-Editor.rsp'))
        (tmp/'refs.rsp').write_text('\n'.join(s for s in rsp.read_text(encoding='utf-8-sig').splitlines() if s.startswith('-r:')))
        (tmp/'Driver.cs').write_text(DRIVER); exe=tmp/'Check.exe'
        subprocess.run([UNITY/'NetCoreRuntime/dotnet.exe',UNITY/'DotNetSdkRoslyn/csc.dll','-nologo','-langversion:9','-nostdlib+',
                        '-out:'+str(exe),'@'+str(tmp/'refs.rsp'),tmp/'Driver.cs','Assets/_Project/Scripts/Editor/BirchfoldGroundcoverMesh.cs'],cwd=ROOT,check=True)
        subprocess.run([UNITY/'MonoBleedingEdge/bin/mono.exe',exe,*cases],check=True,env={**os.environ,'MONO_PATH':str(UNITY/'Managed/UnityEngine')})
        for path,(p,n,c,size,stone) in cases.items():
            baked=np.fromfile(str(path)+'.out',dtype='<f4').reshape(-1,3); np.testing.assert_allclose(np.linalg.norm(baked,axis=1),1,atol=1e-6)
            if stone:
                # Existing rounded individual stones must not inherit the vegetation dome.
                assert (baked*n).sum(1).min() > .98 and baked[:,1].min() < -.5
            else:
                expected=(p-c)*.45; expected[:,1]=max(size[0],size[2])*.5
                np.testing.assert_allclose(baked,expected/np.linalg.norm(expected,axis=1)[:,None],atol=2e-6)
                faces=baked.reshape(-1,3,3); assert not np.any((faces==faces[:,:1]).all(axis=(1,2)))
            def flat(x):
                tri=x.reshape(-1,3,3); return (np.min((tri*tri[:,0:1]).sum(2),axis=1)>.999999).sum()
            print(f'{path.name}: nearly constant face normals {flat(n)}/{len(n)//3} -> {flat(baked)}/{len(baked)//3}')
        print(f'PASS: {sum(groups.values()):,} unchanged source instances; 5 near meshes, 2 actual distant LODs and 7 original material slots.')


if __name__ == '__main__': run()
