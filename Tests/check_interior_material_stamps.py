"""Run the real C# stamp recovery on generated material bytes, without starting Unity or writing assets."""
import base64
import hashlib
import os
from pathlib import Path
import re
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
UNITY = Path('D:/Unity/Editors/6000.0.84f1/Editor/Data')
ART = ROOT/'Assets/_Project/Art'
DRIVER = '''using System;
class MaterialCheck {
    static void Main() {
        while (Console.ReadLine() is string line) {
            var args = line.Split('|');
            Console.WriteLine(Birchfold.BirchfoldInteriorSync.RecoveredMaterialStamp(Convert.FromBase64String(args[1]),args[0]) ?? "refused");
        }
    }
}'''


def run():
    cases = []
    sha = lambda b: hashlib.sha256(b).hexdigest()
    materials = sorted((ART/'architecture/Generated/EnterableVista').glob('*.mat'))
    materials.append(ART/'worlds/birchfold/Generated/EnterableVista/MAT_Vista_Surround_Mountains.mat')
    for p in materials:
        data = p.read_bytes()
        stamp = re.search(r'(?m)^  userData: (Birchfold8:\w+:)([a-f0-9]{64})$', p.with_suffix('.mat.meta').read_text())
        header, *docs = re.split(br'(?m)(?=^--- !u!)', data)
        if len(docs) == 1:  # Vista's custom shader has no URP AssetVersion.
            assert stamp[2] == sha(data)
            cases.append((data, stamp[1] + stamp[2], 'refused'))
            continue
        material, = (d for d in docs if d.startswith(b'--- !u!21 '))
        assert len(docs) == 2
        old = stamp[1] + sha(header + material); new = stamp[1] + sha(data)
        assert stamp[1] + stamp[2] in (old, new), p
        cases.extend([(data, old, new), (data, new, 'refused'), (data, '', 'refused'),
                      (data, 'Artist:' + old, 'refused'), (data, old[:-1] + 'x', 'refused'),
                      (data.replace(b'  m_EnableInstancingVariants: 1', b'  m_EnableInstancingVariants: 0'), old, 'refused'),
                      (data.replace(b'  version: 10', b'  version: 11'), old, 'refused'), (data+b'\n', old, 'refused')])
    assert any(expect != 'refused' for _, _, expect in cases), 'need a generated URP material from menu 8'
    rsp = next((ROOT/'Library/Bee/artifacts').glob('*/Assembly-CSharp-Editor.rsp'))
    with tempfile.TemporaryDirectory(prefix='birchfold-material-check-') as tmp:
        tmp = Path(tmp); driver = tmp/'Check.cs'; driver.write_text(DRIVER); exe = tmp/'Check.exe'
        options = [s for s in rsp.read_text(encoding='utf-8-sig').splitlines() if s.startswith(('-r:', '-define:', '"Assets/'))]
        # The open Editor may still reference yesterday's runtime API; test the current source on disk.
        options = [s for s in options if not s.endswith('/Assembly-CSharp.ref.dll"')]
        runtime = rsp.with_name('Assembly-CSharp.rsp').read_text(encoding='utf-8-sig').splitlines()
        options.extend(s for s in runtime if s.startswith('"Assets/_Project/Scripts/Runtime/') and s.endswith('.cs"'))
        (tmp/'check.rsp').write_text('\n'.join(options), encoding='utf-8')
        subprocess.run([UNITY/'NetCoreRuntime/dotnet.exe', UNITY/'DotNetSdkRoslyn/csc.dll', '-nologo', '-nostdlib+', '-langversion:9',
                        '-out:'+str(exe), '@'+str(tmp/'check.rsp'), driver], cwd=ROOT, check=True)
        results = subprocess.run([UNITY/'MonoBleedingEdge/bin/mono.exe', exe], check=True, capture_output=True,
            env={**os.environ, 'MONO_PATH': os.pathsep.join(map(str, (UNITY/'Managed', UNITY/'Managed/UnityEngine', ROOT/'Library/ScriptAssemblies')))},
            input=b''.join(info.encode() + b'|' + base64.b64encode(data) + b'\n' for data, info, _ in cases))
    assert results.stdout.decode('utf-8-sig').splitlines() == [expect for _, _, expect in cases], results.stdout
    print(f'PASS: {len(cases)} material stamp cases, no Editor or asset writes.')


if __name__ == '__main__':
    run()
