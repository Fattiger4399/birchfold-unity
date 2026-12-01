"""DXC-fold the shipping gradient and skirt at both ends, at their join and at a distant ridge."""
from itertools import product
from pathlib import Path
import re
import subprocess
import tempfile

from check_groundcover_shader import ROOT, compile_shader, dxc_path, mount_packages

SHADERS = ROOT / 'Assets/_Project/Shaders'
SKY, VISTA = (SHADERS / f'Birchfold{name}.shader' for name in ('GradientSky', 'VistaHaze'))


def probes(dxc):
    sky, vista = (p.read_text(encoding='utf-8') for p in (SKY, VISTA))
    def stops(shader):
        return [tuple(map(float, re.search(name + r'\([^\n]+?\)\s*=\s*\(([^)]+)\)', shader)[1].split(',')))[:3]
                for name in ('_ZenithColor','_HorizonColor','_NadirColor')]
    palette = stops(sky)
    assert palette == stops(vista) and [tuple(round(c*255) for c in rgb) for rgb in palette] == [(60,77,99),(151,143,132),(94,89,83)]
    exponent, = re.findall(r'_HorizonExponent\([^\n]+?\)\s*=\s*([.\d]+)', sky)
    assert f'= {exponent}' in vista
    common = vista.split('HLSLINCLUDE',1)[1].split('ENDHLSL',1)[0]
    # Set the synthetic uniform *after* importing Unity globals, before compiling our real horizon function.
    common = common.replace('#include "BirchfoldSkyGradient.hlsl"', '#undef unity_FogColor\n#define unity_FogColor testFog\n#define IsFogEnabled() true\nstatic float4 testFog;\n#include "BirchfoldSkyGradient.hlsl"')
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp); mount_packages(tmp)
        for gamma in (True,False):
            def linear(v): return v if gamma else ((v+.055)/1.055)**2.4
            z,h,n = ('float3(' + ','.join(f'{linear(c):.9f}' for c in rgb) + ')' for rgb in palette)
            body = f'''uint Probe() : SV_Target {{
                float3 z={z}, h={h}, n={n}, matte=float3(.12,.17,.06); testFog=float4(h,1);
                float2 zw=float2(-1./605.,680./605.), edge=float2(.5+250./2800.,.5), ridge=float2(.82,.5);
                float exponent={exponent};
                float3 fog=BirchfoldHorizon(0), sky=BirchfoldSky(.17,z,fog,n,exponent);
                uint errors=0;
            '''
            cases = [
                ('engine fog horizon','fog','h'),
                ('sky horizon','BirchfoldSky(0,z,fog,n,exponent)','h'),
                ('sky zenith','BirchfoldSky(1,z,fog,n,exponent)','z'),
                ('sky nadir','BirchfoldSky(-1,z,fog,n,exponent)','n'),
                ('upper gradient exponent','sky',f'lerp(h,z,{.17**float(exponent):.9f})'),
                ('unfogged 75 m seam','BirchfoldVistaColor(matte,fog,sky,75,zw,edge)','matte'),
                ('half-fog seam','BirchfoldVistaColor(matte,fog,sky,377.5,zw,edge)','(h+matte)*.5'),
                ('fully fogged 680 m seam','BirchfoldVistaColor(matte,fog,sky,680,zw,edge)','h'),
                ('mist stays on far seam','BirchfoldVistaColor(matte,fog,sky,1300,zw,edge)','h'),
                ('ridge survives 1100 m','BirchfoldVistaColor(matte,fog,sky,1100,zw,ridge)',f'lerp(sky,matte,{390/(390+1025):.9f})'),
                ('outer shell dissolves into sky','BirchfoldVistaColor(matte,fog,sky,1400,zw,float2(1,.5))','sky')]
            for i,(_,expr,required) in enumerate(cases):
                body += f'if(any(abs(({expr}) - ({required})) > .00001)) errors |= {1<<i};\n'
            src = tmp/'probe.hlsl'; listing=tmp/'probe.ll'; src.write_text(common+body+'return errors; }',encoding='utf-8')
            args = [dxc,'-nologo','-HV','2016','-flegacy-macro-expansion','-T','ps_6_0','-E','Probe','-DSHADER_API_D3D11','-DUNITY_COMPILER_HLSL','-DSHADER_TARGET=35','-DUNITY_VERSION=60000084','-DSHADER_STAGE_FRAGMENT','-DFOG_LINEAR','-I',str(tmp),'-I',str(SHADERS),'-Fc',str(listing),'-Fo',str(tmp/'probe.dxil'),str(src)]
            if gamma: args.insert(1,'-DUNITY_COLORSPACE_GAMMA')
            subprocess.run(args,check=True)
            stores = [line for line in listing.read_text().splitlines() if 'call void @dx.op.storeOutput.i32' in line]
            assert len(stores) == 1 and re.search(r', i32 (\d+)\)',stores[0]), listing.read_text().partition('define void @Probe()')[2].partition('ret void')[0]
            result = re.search(r', i32 (\d+)\)',stores[0])[1]
            assert int(result)==0,[label for i,(label,_,_) in enumerate(cases) if int(result)&1<<i]
            print(f'PASS: {len(cases)} production HLSL boundary probes ({"Gamma" if gamma else "Linear"} uniforms)')


if __name__ == '__main__':
    dxc=dxc_path()
    def variants(name,stage):
        if name == 'DepthOnly': return ('','INSTANCING_ON')
        if name == 'DepthNormalsOnly': return (' '.join(keys) for keys in product(('','INSTANCING_ON'),('','_GBUFFER_NORMALS_OCT _WRITE_RENDERING_LAYERS')))
        return (' '.join(keys) for keys in product(('','UNITY_COLORSPACE_GAMMA'),('','INSTANCING_ON'),('','FOG_LINEAR','FOG_EXP','FOG_EXP2')))
    compile_shader(dxc,SKY,dict(Sky='SRPDefaultUnlit'),variants)
    compile_shader(dxc,VISTA,dict(MatteVista='UniversalForwardOnly',DepthOnly='DepthOnly',DepthNormalsOnly='DepthNormalsOnly'),variants)
    probes(dxc)
