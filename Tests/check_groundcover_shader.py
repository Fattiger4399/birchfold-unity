"""Offline DXC checks against this project's installed URP, not a substitute for camera captures."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import os
import re
import shutil
import subprocess
import sys
import tempfile


ROOT = Path(__file__).resolve().parents[1]
SHADER = ROOT / 'Assets/_Project/Shaders/BirchfoldGroundcover.shader'


def mount_packages(tmp):
    (tmp / 'Packages').mkdir()
    for package in ('core', 'universal', 'universal-config'):
        source, = (ROOT / 'Library/PackageCache').glob('com.unity.render-pipelines.' + package + '@*')
        link = tmp / 'Packages' / source.name.split('@')[0]
        if os.name == 'nt':
            subprocess.run(['cmd', '/c', 'mklink', '/J', str(link), str(source)], check=True, stdout=subprocess.DEVNULL)
        else:
            link.symlink_to(source, target_is_directory=True)


def compile_shader(dxc, shader, light_modes, variants):
    text = shader.read_text(encoding='utf-8')
    common = re.search(r'HLSLINCLUDE(.*?)ENDHLSL', text, re.S)[1]
    blocks = re.findall(r'Name "(\w+)"(.*?)HLSLPROGRAM(.*?)ENDHLSL', text, re.S)
    assert len(blocks) == len(light_modes) and {b[0] for b in blocks} == light_modes.keys()
    with tempfile.TemporaryDirectory(prefix='birchfold-foliage-dxc-') as tmp:
        tmp = Path(tmp)
        mount_packages(tmp)
        jobs = []
        for name, tags, program in blocks:
            assert re.search(r'"LightMode"\s*=\s*"' + light_modes[name] + '"', tags)
            assert '#pragma multi_compile_instancing' in program
            entries = re.findall(r'#pragma (vertex|fragment) (\w+)', program)
            assert [stage for stage, _ in entries] == ['vertex', 'fragment']
            source = tmp / (name + '.hlsl')
            source.write_text((common + program).replace('#include_with_pragmas', '#include'), encoding='utf-8')
            for stage, entry in entries:
                for keys in variants(name, stage):
                    jobs.append((source, stage, entry, keys))

        def run(job):
            index, (source, stage, entry, keys) = job
            target = 45 if '_WRITE_RENDERING_LAYERS' in keys else 35
            flags = f'SHADER_API_D3D11 UNITY_COMPILER_HLSL SHADER_TARGET={target} UNITY_VERSION=60000084 SHADER_STAGE_{stage.upper()} {keys}'
            args = [dxc, '-nologo', '-HV', '2016', '-flegacy-macro-expansion', '-I', str(tmp), '-I', str(shader.parent), '-T', ('vs' if stage == 'vertex' else 'ps') + '_6_0', '-E', entry]
            result = subprocess.run(args + ['-D' + key for key in flags.split()] + ['-Fo', str(tmp/f'{index}.dxil'), str(source)], capture_output=True, text=True)
            if result.returncode:
                raise SystemExit(f'{source.stem} {entry} {keys}:\n{result.stderr}')
            return {line for line in result.stderr.splitlines() if ': warning:' in line}

        with ThreadPoolExecutor(max_workers=min(8, os.cpu_count() or 1)) as workers:
            warnings = set().union(*workers.map(run, enumerate(jobs)))
        print('\n'.join(sorted(warnings)))
        print(f'PASS: {len(jobs)} {shader.stem} shader stages/variants, using installed URP and {dxc}')


def check(dxc):
    tags = dict(ForwardLit='UniversalForwardOnly', ShadowCaster='ShadowCaster', DepthOnly='DepthOnly', DepthNormalsOnly='DepthNormalsOnly')
    extra = {
        'ForwardLit': [
            'INSTANCING_ON _MAIN_LIGHT_SHADOWS_CASCADE _SHADOWS_SOFT_HIGH _ADDITIONAL_LIGHTS _SCREEN_SPACE_OCCLUSION FOG_EXP',
            'INSTANCING_ON _MAIN_LIGHT_SHADOWS_SCREEN _FORWARD_PLUS _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHT_SHADOWS _SCREEN_SPACE_OCCLUSION FOG_EXP2',
            'INSTANCING_ON _MAIN_LIGHT_SHADOWS _ADDITIONAL_LIGHTS_VERTEX FOG_LINEAR',
        ],
        'ShadowCaster': ['INSTANCING_ON _CASTING_PUNCTUAL_LIGHT_SHADOW'],
        'DepthNormalsOnly': ['INSTANCING_ON _GBUFFER_NORMALS_OCT _WRITE_RENDERING_LAYERS'],
    }
    compile_shader(dxc, SHADER, tags, lambda name, stage: ['', 'INSTANCING_ON', *extra.get(name, [])])


def dxc_path():
    return sys.argv[1] if len(sys.argv) == 2 else shutil.which('dxc') or sys.exit('Pass the path to dxc (Windows SDK).')


if __name__ == '__main__':
    check(dxc_path())
