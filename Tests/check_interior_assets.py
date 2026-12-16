"""Check the installed bytes and real FBX geometry in metres (no Unity/Blender process). Run with py Tests/check_interior_assets.py."""
import hashlib
import json
from pathlib import Path
import re
import sys
import types
import numpy as np

ART = Path(__file__).resolve().parents[1] / 'Assets/_Project/Art'
BUNDLE = ART / 'architecture/EnterableVista'
VISTA = ART / 'worlds/birchfold/EnterableVista'


def installed(relative):
    folder = VISTA if relative in ('Vista_Surround_Mountains.fbx', 'vista_surround_albedo.png') else BUNDLE
    return folder / relative

# Blender ships a pure-Python binary FBX reader. Load it without importing bpy or starting the editor.
parser = types.ModuleType('offline_fbx')
parser.__path__ = [r'C:\Program Files\Blender Foundation\Blender 5.2\5.2\scripts\addons_core\io_scene_fbx']
sys.modules[parser.__name__] = parser
from offline_fbx.parse_fbx import parse


def child(node, tag):
    return next(n for n in node.elems if n.id == tag)


def digest(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


def surface_height(triangles, xz):
    hits = []
    for a,b,c in triangles:
        ab,ac=b-a,c-a; projected=np.column_stack([ab,ac])[[0,2]]
        if abs(np.linalg.det(projected)) < 1e-9: continue
        u,v=np.linalg.solve(projected,xz-a[[0,2]])
        if min(u,v,1-u-v) >= -1e-7: hits.append(a[1]+u*ab[1]+v*ac[1])
    assert hits, 'outside approach misses the ramp mesh'
    return max(hits)


def inspect(row, building):
    tree, _ = parse(str(installed(row['fbx'])))
    objs = child(tree, b'Objects').elems
    src = {n.props[0]: n for n in objs}
    links = [(n.props[1], n.props[2]) for n in child(tree, b'Connections').elems if n.props[0] == b'OO']
    parent = {a: b for a, b in links if src[a].id in (b'Model', b'Geometry')}
    name = lambda node: node.props[1].split(b'\0')[0].decode()
    def trs(id):
        if not id:
            return np.eye(4)
        p = {a.props[0]: a.props[4:] for a in child(src[id], b'Properties70').elems}
        rx, ry, rz = p.get(b'Lcl Rotation', (0, 0, 0)); assert abs(ry) + abs(rz) < 1e-3
        c, s = np.cos(np.deg2rad(rx)), np.sin(np.deg2rad(rx)); m = np.eye(4); m[1:3, 1:3] = [[c, -s], [s, c]]
        assert np.allclose(p.get(b'Lcl Scaling', [1]*3), 1)
        m[:3, 3] = p.get(b'Lcl Translation', (0, 0, 0)); return trs(parent[id]) @ m
    axis = {n.props[0]: n.props[-1] for n in child(child(tree, b'GlobalSettings'), b'Properties70').elems}
    assert [axis[k] for k in (b'CoordAxis', b'UpAxis', b'FrontAxis', b'UnitScaleFactor')] == [0, 1, 2, 1]
    # Production stage-7 Unity mesh AABBs (binary2text) correspond to (+FBX X, +FBX Y, -FBX Z) metres.
    units = np.array([.01, .01, -.01]); nodes = {}; geo = {}; triangles = {}; mats = {}
    for id, node in src.items():
        if node.id == b'Model': nodes[name(node)] = trs(id)[:3, 3] * units
        if node.id != b'Geometry': continue
        o = parent[id]; key = name(src[o]); m = trs(o); verts = np.asarray(child(node, b'Vertices').props[0]).reshape(-1, 3)
        geo[key] = (verts @ m[:3,:3].T + m[:3,3]) * units
        faces = np.asarray(child(node, b'PolygonVertexIndex').props[0]).reshape(-1,3); assert (faces[:,2]<0).all()
        triangles[key] = np.where(faces<0, ~faces, faces)
        slots = [name(src[a]) for a,b in links if b==o and src[a].id==b'Material']
        indices = child(child(node,b'LayerElementMaterial'),b'Materials').props[0]; mats[key] = np.array(slots)[indices]
    surf = np.concatenate([v for k,v in geo.items() if k!='COL_StairRamp']); bounds = np.stack([surf.min(0),surf.max(0)])
    raw_expected = row['source_bounds_blender' if building else 'bounds_blender']; np.testing.assert_allclose(bounds, np.array(raw_expected)[:,[0,2,1]], atol=.001)
    if not building:
        print('vista:', np.round(bounds[1]-bounds[0],3), 'metres'); return
    assert set(geo)=={'EXT_Foundation_Floor','EXT_LowerWalls','EXT_UpperWalls_Roof','INT_Props','INT_Door_Pivot','COL_StairRamp'}
    slots = {m['name'] for m in row['materials']}; assert slots=={name(n) for n in objs if n.id==b'Material'}
    assert all(re.fullmatch('[A-Za-z0-9_][A-Za-z0-9_ ·-]*',s) for s in slots)
    for key, expected in {**row['light_anchors'], 'INT_Door_Pivot':row['hinge_local_position']}.items():
        np.testing.assert_allclose(nodes[key], expected, atol=.00002)
    floor='EXT_Foundation_Floor'; ramp=geo['COL_StairRamp']; foundation=geo[floor][triangles[floor]]; plank=mats[floor]=='BF8_INT_walnut'
    assert plank.any() and not plank.all(); rmin=ramp.min(0)-.005; rmax=ramp.max(0)+.005
    # The exact church centre is a seam; menu 8 must still prove a real plank within the aisle.
    boards=foundation[plank]; probes=[(0,0),(0,.12),(0,-.12),(.12,0),(-.12,0)]; supported=[]
    for xz in probes:
        nearby=boards[(boards[:,:,[0,2]].min(1)<=xz).all(1) & (boards[:,:,[0,2]].max(1)>=xz).all(1)]
        if len(nearby) and abs(surface_height(nearby,xz))<.08: supported.append(xz)
    assert supported and supported[0]==((0,.12) if 'Church' in row['fbx'] else (0,0)), (row['fbx'],supported)
    lo=foundation.min(1); hi=foundation.max(1); removed=~plank & (hi[:,0]>=rmin[0]) & (lo[:,0]<=rmax[0]) & (hi[:,2]>=rmin[2]) & (lo[:,2]<=rmax[2]); assert removed.any()
    shell=row['shell']; inward=np.array(shell['inward_blender'])[[0,2,1]]; opening=np.array(shell['opening_center_blender'])[[0,2,1]]
    outside=opening-inward*1.65; stations=np.array(shell['ramp_stations_blender_axis_z']); outside[1]=np.interp(outside@inward,stations[:,0],stations[:,1]); assert np.all((outside>rmin)&(outside<rmax))
    height=surface_height(ramp[triangles['COL_StairRamp']],outside[[0,2]]); np.testing.assert_allclose(height,outside[1],atol=.0001)
    # Apply the runtime's post-multiplied local-Y swing, not a rotation about world up.
    hinge='INT_Door_Pivot'; basis=np.diag(np.sign(units)); model=next(i for i,n in src.items() if n.id==b'Model' and name(n)==hinge)
    rest=basis @ trs(model)[:3,:3] @ basis; np.testing.assert_allclose(rest[:,1],[0,-1,0],atol=.0001)
    local=(geo[hinge]-nodes[hinge]) @ rest; center=(local.max(0)+local.min(0))*.5
    angle=np.deg2rad(shell['door_open_unity_local_y_deg']); c,s=np.cos(angle),np.sin(angle)
    swing=(rest @ (np.array([[c,0,s],[0,1,0],[-s,0,c]]) @ center-center)) @ inward
    assert swing>.35*shell['door_width_m'], 'door swings away from the room'
    if 'Farmhouse' in row['fbx']:
        # Test the full occupied strip (not a centre ray), including the door leaf at the runtime's 95 degrees.
        angle=np.deg2rad(95); c,s=np.cos(angle),np.sin(angle); R=np.array([[c,0,s],[0,1,0],[-s,0,c]])
        opened=(local @ R.T) @ rest.T+nodes[hinge]; scale=.94; radius=.31/scale
        solids=np.concatenate([geo[k][triangles[k]] for k in ('EXT_LowerWalls','EXT_UpperWalls_Roof','INT_Props')]+[opened[triangles[hinge]]]); lower,upper=solids.min(1),solids.max(1)
        for z in np.linspace(-5.80,-3.85,41):
            x=-1.60; y=np.interp(z,stations[:,0],stations[:,1]); r=radius
            if z<=stations[-1,0]: np.testing.assert_allclose(surface_height(ramp[triangles['COL_StairRamp']],(x,z)),y,atol=.0001)
            occupied=(upper>=[x-r,y+r,z-r]).all(1)&(lower<=[x+r,y+1.75/scale,z+r]).all(1)
            assert not occupied.any(), ('farmhouse jamb, furniture, lintel or open door blocks crossing',z)
        print('farmhouse: 1.83 m surveyed crossing clear of jambs, lintel, furniture and open leaf')
    print(f'{row["fbx"]}: actual ramp top {height:.6f} m; open leaf moves {swing:.3f} m inward')
    rug=row['furnishing']['component_bounds'].get('Madder_Runner')
    if rug:
        bounds_rug=np.array(rug)[:,[0,2,1]]; prop='INT_Props'; p=geo[prop][triangles[prop]]
        omit=(p.min(1)>=bounds_rug[0]-.002).all(1)&(p.max(1)<=bounds_rug[1]+.002).all(1); assert 0<omit.sum()<len(p)
        # No remaining furniture in the centre of the nave within one character height above the floor.
        lo,hi=p[~omit].min(1),p[~omit].max(1)
        assert not ((hi[:,0]>-.85)&(lo[:,0]<.85)&(hi[:,2]>-4)&(lo[:,2]<3.16)&(lo[:,1]<1.75)).any()
        print('church: omitted',omit.sum(),'runner triangles from solid furniture; nave clear')
    print(f"{row['fbx']}: bounds {np.round(bounds[1]-bounds[0],3)} m; {len(slots)} slots; {len(row['light_anchors'])} anchors; {plank.sum()} plank and {removed.sum()} excluded stair/foundation triangles")


if __name__ == '__main__':
    receipt=json.loads((BUNDLE/'stage8_generated.json').read_bytes()); data=json.loads((BUNDLE/'enterable_manifest.json').read_bytes())
    for k,d in receipt.items(): assert digest(installed(k))==d, k
    assert len([k for k in receipt if k.endswith('.fbx')])==3
    for b in data['buildings'].values():
        for s in b['materials']:
            for k in ('base_color','normal','roughness','emission','metallic_map'):
                if k not in s: continue
                rel=s[k]; assert rel in receipt
                if s['name'].startswith('BF7_'): assert digest(ART/'architecture'/rel)==receipt[rel]
        inspect(b,True)
    inspect(data['vista'],False); print(f'PASS: {len(receipt)} SHA-256 records; staged meshes, material names, metric anchors and ramp separation.')
