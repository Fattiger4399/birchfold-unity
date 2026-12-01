"""Compile the distinct URP tree foliage paths (including all meaningful Forward pixel combinations)."""
from itertools import product
from pathlib import Path
import re
import subprocess
import tempfile

from check_groundcover_shader import ROOT, compile_shader, dxc_path, mount_packages


SHADER = ROOT / 'Assets/_Project/Shaders/BirchfoldFoliage.shader'
TAGS = dict(UniversalForward='UniversalForwardOnly', ShadowCaster='ShadowCaster', DepthOnly='DepthOnly', DepthNormals='DepthNormalsOnly')


def variants(name, stage):
    for instance, fade in product(('', 'INSTANCING_ON'), ('', 'LOD_FADE_CROSSFADE')):
        inst = ' '.join((instance, fade, 'UNITY_INSTANCED_LOD_FADE' if instance and fade else ''))
        if name == 'UniversalForward' and stage == 'fragment':
            # Forward+ enables pixel lights in URP Core; screen-space shadow filtering happened before this draw.
            for sun, lights, fog, ao in product(
                    ('', '_MAIN_LIGHT_SHADOWS', '_MAIN_LIGHT_SHADOWS_CASCADE', '_MAIN_LIGHT_SHADOWS_SCREEN'),
                    ('', '_ADDITIONAL_LIGHTS_VERTEX', '_ADDITIONAL_LIGHTS', '_ADDITIONAL_LIGHTS _ADDITIONAL_LIGHT_SHADOWS',
                     '_FORWARD_PLUS', '_FORWARD_PLUS _ADDITIONAL_LIGHT_SHADOWS'),
                    ('', 'FOG_LINEAR', 'FOG_EXP', 'FOG_EXP2'), ('', '_SCREEN_SPACE_OCCLUSION')):
                soft = ['', '_SHADOWS_SOFT', '_SHADOWS_SOFT_LOW', '_SHADOWS_SOFT_MEDIUM', '_SHADOWS_SOFT_HIGH'] if (
                    sun in ('_MAIN_LIGHT_SHADOWS', '_MAIN_LIGHT_SHADOWS_CASCADE') or '_ADDITIONAL_LIGHT_SHADOWS' in lights) else ['']
                for quality in soft:
                    yield ' '.join((inst, sun, lights, fog, ao, quality))
        elif name == 'UniversalForward':
            for lights in ('', '_ADDITIONAL_LIGHTS_VERTEX', '_ADDITIONAL_LIGHTS', '_FORWARD_PLUS'):
                yield f'{inst} {lights}'
        elif name == 'ShadowCaster' and stage == 'vertex':
            for punctual in ('', '_CASTING_PUNCTUAL_LIGHT_SHADOW'):
                yield f'{inst} {punctual}'
        elif name == 'DepthNormals':
            # Unity emits this define for the pass's instancing_options renderinglayer.
            rendering_layer = 'UNITY_INSTANCED_RENDERING_LAYER' if instance else ''
            normals = ('', '_GBUFFER_NORMALS_OCT') if stage == 'fragment' else ('',)
            for oct_normal, layers in product(normals, ('', '_WRITE_RENDERING_LAYERS')):
                yield f'{inst} {rendering_layer} {oct_normal} {layers}'
        else:
            yield inst


def check_response(dxc, shader):
    # DXC folds the production HLSL and real URP lighting into a literal pixel. No Python copy of the lobe.
    common = shader.split('HLSLINCLUDE', 1)[1].split('ENDHLSL', 1)[0]
    forward = shader.split('HLSLPROGRAM', 1)[1].split('ENDHLSL', 1)[0]
    material = '\nstatic half strength = 1;\n#define _WaxStrength strength\n#define _TranslucencyPower 3\n#define _TranslucencyColor half4(1,1,1,1)\n'
    probe = '''uint Probe() : SV_Target {
        half3 N=half3(0,0,1), X=half3(1,0,0), V=N;
        Light sun=(Light)0; sun.color=1; sun.direction=N; sun.distanceAttenuation=1; sun.shadowAttenuation=1;
        half rim=0, ao=1;
    '''
    response = 'LeafSunResponse(sun,N,V,1,rim,ao).x'
    cases = [  # label, synthetic light/view/quad setup, expression, acceptable linear output
        ('wrap at terminator', '', 'WrappedLight(sun,X).x', .152, .154),
        ('deep shadow side', '', 'WrappedLight(sun,-N).x', 0, 0),
        ('needle wax peak', '', response, .0249, .0251),
        ('broadleaf wax', 'strength=.2;', response, .0049, .0051),
        ('waxy lobe at 45 degrees', 'V=normalize(N+X);', response, .009, .0105),
        ('wax at NdotL=0', 'sun.direction=X;', response, 0, 0),
        ('wax in shadow', 'sun.shadowAttenuation=0;', response, 0, 0),
        ('wax under AO', 'ao=.5;', response, .0124, .0126),
        ('backlit opaque interior', 'sun.direction=-N; rim=CutoutRim(.55,0);', response, 0, 0),
        ('backlit flat threshold alpha', 'sun.direction=-N; rim=CutoutRim(0,0);', response, 0, 0),
        ('backlit binary edge', 'sun.direction=-N; rim=CutoutRim(1-.45,1);', response, .112, .113),
        ('front-lit edge without wax', 'strength=0; rim=1;', response, 0, 0),
        ('backlit edge viewed sideways', 'sun.direction=-N; V=X; rim=1;', response, 0, 0),
        ('backlit attenuated edge', 'sun.direction=-N; rim=1; sun.distanceAttenuation=.5; sun.shadowAttenuation=.5; ao=.5;', response, .0312, .0313),
    ]
    with tempfile.TemporaryDirectory(prefix='birchfold-tree-response-') as folder:
        tmp = Path(folder); mount_packages(tmp)
        src = tmp/'probe.hlsl'; asm = tmp/'probe.ll'
        flags = 'SHADER_API_D3D11 UNITY_COMPILER_HLSL SHADER_TARGET=35 UNITY_VERSION=60000084 SHADER_STAGE_FRAGMENT'
        def listing(program, entry, keys=''):
            src.write_text(common + program.replace('#include_with_pragmas', '#include'), encoding='utf-8')
            cmd = [dxc, '-nologo', '-HV', '2016', '-flegacy-macro-expansion', '-T', 'ps_6_0', '-E', entry,
                   *['-D'+flag for flag in (flags+' '+keys).split()], '-I', str(tmp), '-Fc', str(asm), '-Fo', str(tmp/'probe.dxil'), str(src)]
            result = subprocess.run(cmd, capture_output=True, text=True)
            assert result.returncode == 0, result.stderr
            return asm.read_text()

        for label, setup, expression, lo, hi in cases:
            code = listing(material + forward + probe + setup + f' return (uint)round(({expression})*100000); }}', 'Probe')
            store, = re.findall(r'call void @dx\.op\.storeOutput\.i32\([^)]*, i32 (\d+)\)', code)
            value = int(store)/100000
            assert lo <= value <= hi, (label, value, lo, hi)
            print(f'{label}: {value:.5f}')
        for name, program in re.findall(r'Name "(\w+)".*?HLSLPROGRAM(.*?)ENDHLSL', shader, re.S):
            entry = re.search(r'#pragma fragment (\w+)', program)[1]
            for fade in (False, True):
                keys = 'INSTANCING_ON UNITY_INSTANCED_LOD_FADE' + (' LOD_FADE_CROSSFADE' if fade else '')
                code = listing(program, entry, keys)
                assert '_BaseMap ' in code and 'dx.op.discard' in code, name
                assert ('_DitheringTexture ' in code) == fade and ('unity_LODFadeArray' in code) == fade, name
    print(f'PASS: {len(cases)} numerical production-HLSL lighting probes; all four instanced pixel paths consume URP fade only when active')


def check(dxc):
    urp, = (ROOT / 'Library/PackageCache').glob('com.unity.render-pipelines.universal@*')
    passes = urp / 'Runtime/Passes'
    assert 'new ShaderTagId("UniversalForwardOnly")' in (passes/'DrawObjectsPass.cs').read_text(encoding='utf-8-sig')
    assert 'new ShaderTagId("DepthNormalsOnly")' in (passes/'DepthNormalOnlyPass.cs').read_text(encoding='utf-8-sig')
    deferred = (urp/'Runtime/UniversalRenderer.cs').read_text(encoding='utf-8-sig')
    assert 'new ShaderTagId("UniversalForwardOnly")' in deferred and 'shaderTagIds = k_DepthNormalsOnly;' in deferred
    shader = SHADER.read_text(encoding='utf-8')
    assert 'Shader "Birchfold/Tree Foliage"' in shader and shader.count('Cull ') == 1 and 'Cull Off' in shader
    assert shader.count('#pragma multi_compile _ LOD_FADE_CROSSFADE') == len(TAGS)
    check_response(dxc, shader)
    compile_shader(dxc, SHADER, TAGS, variants)


if __name__ == '__main__':
    check(dxc_path())
