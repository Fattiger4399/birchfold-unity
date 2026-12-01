"""Compile the installed Unity runtime sources and exercise production picking/door states without an Editor."""
import os
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
UNITY = Path('D:/Unity/Editors/6000.0.84f1/Editor/Data')
DRIVER = r'''
using System;
using Birchfold;
using UnityEngine;
using R = Birchfold.RoofPick.Result;
class Check {
    static int checks;
    static void Test(bool ok, string name) { if (!ok) throw new Exception(name); checks++; }
    static R Ray(params (int owner, bool roof, bool target)[] hits) {
        int cover = 0;
        foreach (var hit in hits) {
            R r = RoofPick.Decide(ref cover, hit.owner, hit.roof, hit.target);
            if (r != R.Continue) return r;
        }
        return R.Block;
    }
    static void Main() {
        var roof = (1,true,false); var ownFloorOrDoor = (1,false,true);
        Test(Ray(roof, roof, ownFloorOrDoor) == R.Select, "multi-part roof accepts own target");
        Test(Ray(roof, (2,false,true)) == R.Block, "never pick another building's floor or door");
        Test(Ray(roof, (2,true,false), ownFloorOrDoor) == R.Block, "second building roof occludes original floor");
        Test(Ray(roof, (0,false,false), ownFloorOrDoor) == R.Block, "intervening outdoor solid");
        Test(Ray(roof, (1,false,false), ownFloorOrDoor) == R.Block, "bench or lower wall before floor");
        Test(Ray(roof) == R.Block, "no background hit through roof");
        Test(Ray((0,false,false), roof) == R.Select, "old clue/ground in front remains selectable");
        Test(!EnterableBuilding.Reveal(false, false, true), "locked/closed room cannot be hovered open");
        Test(EnterableBuilding.Reveal(false, true, true), "open door and floor hover");
        Test(EnterableBuilding.Reveal(true, false, false), "spawn inside closed room without pointer");
        Test(!EnterableBuilding.Reveal(false, true, false), "exit and leave pointer restores roof");
        var goal = new Vector3(208,18,63); const float radius = .27f, height = 1.71f;
        foreach (float slope in new[]{0f,30f,50f}) {
            PlayerExplorationController.LandingCapsule(goal,radius,height,slope,out var bottom,out var top);
            Test(bottom.x == goal.x && bottom.z == goal.z && top.x == goal.x && top.z == goal.z, "check the clicked destination, not the departure point");
            Test((bottom.y-goal.y)*Math.Cos(slope*Math.PI/180) > radius, "the walkable slope below the destination is not an obstacle");
            Test(top.y >= bottom.y && Math.Abs(top.y+radius-goal.y-height)<.0001, "the destination probe checks head clearance");
        }
        var door = new DoorMotion();
        Test(!door.Open && !door.Moving && !door.TryToggle(true), "start closed and refuse occupied swing");
        Test(door.TryToggle(false) && !door.TryToggle(false), "one request consumed before first frame");
        door.Step(.19f,false);
        Test(door.Moving && !door.Open && Math.Abs(door.Phase - .5f) < .001f, "passage remains gated mid-open");
        door.Step(.19f,true);
        Test(Math.Abs(door.Phase - .5f) < .001f, "pause opening over an actor");
        door.Step(.19f,false);
        Test(door.Open && !door.Moving && !door.TryToggle(true), "fully open; refuse close on actor");
        Test(door.TryToggle(false) && !door.Open, "repeat click closes traversal immediately");
        door.Step(.38f,true);
        Test(door.Open && !door.Moving, "actor arriving on first closing frame restores open passage");
        door.TryToggle(false); door.Step(.19f,false); door.Step(.1f,true);
        Test(door.Moving && Math.Abs(door.Phase - .5f) < .001f, "actor crossing mid-close gets no clipping");
        door.Step(.19f,false);
        Test(door.Open && door.TryToggle(false), "reopened after obstruction; repeat closes");
        door.Step(.38f,false);
        Test(!door.Open && !door.Moving && door.Phase == 0, "rest rotation and blocked passage after close");
        Console.WriteLine($"PASS: {checks} interior input/motion checks; all runtime scripts compiled offline.");
    }
}'''


def run():
    rsp = next((ROOT/'Library/Bee/artifacts').glob('*/Assembly-CSharp.rsp'))
    lines = rsp.read_text(encoding='utf-8-sig').splitlines()
    options = [s for s in lines if s.startswith(('-r:', '-define:'))]
    sources = [s.strip('"') for s in lines if s.startswith('"Assets/_Project/Scripts/Runtime/') and s.endswith('.cs"')]
    with tempfile.TemporaryDirectory(prefix='birchfold-interior-') as tmp:
        tmp = Path(tmp)
        (tmp/'Check.cs').write_text(DRIVER, encoding='utf-8')
        (tmp/'refs.rsp').write_text('\n'.join(options), encoding='utf-8')
        exe = tmp/'Check.exe'
        subprocess.run([UNITY/'NetCoreRuntime/dotnet.exe', UNITY/'DotNetSdkRoslyn/csc.dll', '-nologo', '-nostdlib+',
                        '-langversion:9', '-out:'+str(exe), '@'+str(tmp/'refs.rsp'), tmp/'Check.cs', *sources], cwd=ROOT, check=True)
        subprocess.run([UNITY/'MonoBleedingEdge/bin/mono.exe', exe], check=True,
                       env={**os.environ, 'MONO_PATH': str(UNITY/'Managed/UnityEngine')})


if __name__ == '__main__':
    run()
