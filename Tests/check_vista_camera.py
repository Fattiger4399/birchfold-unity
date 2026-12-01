"""Run the production tactical clamp with Unity's standalone Roslyn/Mono, never the Editor."""
from pathlib import Path
import os
import subprocess
import tempfile

from check_groundcover_shader import ROOT

UNITY = Path('D:/Unity/Editors/6000.0.84f1/Editor/Data')
RUNTIME = ROOT/'Assets/_Project/Scripts/Runtime'
DRIVER = '''using System; using UnityEngine; using Birchfold;
class Check { static void Main() {
    Vector3 origin = new Vector3(-92,6,41), size = new Vector3(500,64,325);
    Vector3 Clamp(float x,float z,float inset) => BirchfoldTacticalCamera.ClampXZ(new Vector3(x,23,z),origin,size,inset);
    void Eq(Vector3 actual,float x,float z) { if (actual.x!=x || actual.y!=23 || actual.z!=z) throw new Exception("incorrect world-space clamp"); }
    Eq(Clamp(-999,999,48), -44,318); Eq(Clamp(999,-999,48),360,89);
    Eq(Clamp(44,190,48),44,190); Eq(Clamp(999,999,0),408,366);
    Eq(Clamp(999,-999,999),158,203.5f); Eq(Clamp(-999,-999,-2),-92,41);
} }'''


def check():
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp); driver = tmp/'Check.cs'; driver.write_text(DRIVER); exe=tmp/'Check.exe'
        rsp, = (ROOT/'Library/Bee/artifacts').glob('*/Assembly-CSharp-Editor.rsp')
        refs=tmp/'refs.rsp'; refs.write_text('\n'.join(s for s in rsp.read_text(encoding='utf-8-sig').splitlines() if s.startswith('-r:')))
        subprocess.run([UNITY/'NetCoreRuntime/dotnet.exe',UNITY/'DotNetSdkRoslyn/csc.dll','-nologo','-langversion:9','-nowarn:0436','-nostdlib+',
                        '-out:'+str(exe),'@'+str(refs),driver,RUNTIME/'BirchfoldTacticalCamera.cs',RUNTIME/'BirchfoldGeneratedWorld.cs'],cwd=ROOT,check=True)
        paths = [UNITY/'Managed/UnityEngine',ROOT/'Library/ScriptAssemblies']
        subprocess.run([UNITY/'MonoBleedingEdge/bin/mono.exe',exe],check=True,env={**os.environ,'MONO_PATH':os.pathsep.join(map(str,paths))})
        print('PASS: real production camera XZ clamp; opposite corners of translated terrain, close focus, 0 m, oversized and negative insets')


if __name__ == '__main__': check()
