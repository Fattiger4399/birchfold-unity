using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Sin.BattleCore
{
    public sealed partial class BattleEngine
    {
        (IBattleCommand command, PreviewResult plan, int row, string target) PollPresets(UnitState actor)
        {
            var enemies=State.Units.Where(u=>u.Alive && !u.Dying && State.Hostility.IsHostile(actor.FactionId,u.FactionId))
                .OrderBy(u=>PresetDistance(actor,u)).ThenBy(u=>u.Id,StringComparer.Ordinal).ToArray();
            var rows=actor.Def.Presets;
            if (pendingPreset>=0) {
                var target=enemies.FirstOrDefault(e=>e.Id==pendingTarget); var row=rows[pendingPreset];
                if (target!=null && PassesGates(actor,enemies,(JArray)row["gates"])) {
                    var cast=new CastSkillCommand(actor.Id,(string)row["skillId"],target.Position,Window,target.Id);
                    var plan=CheckPlan(cast,actor);
                    if (plan.Legal) return (cast,plan,pendingPreset,target.Id);
                }
            }
            for (int step=0;step<rows.Count;step++) {
                int i=(actor.PresetCursor+step)%rows.Count;
                var row=rows[i];
                if (actor.OnceUsed.Contains(i) || !PassesGates(actor,enemies,(JArray)row["gates"])) continue;
                if (row["end"]!=null) return (new EndTurnCommand(actor.Id,Window),new PreviewResult(),i,null);
                var skillId=(string)row["skillId"]; var skill=pack.Skills[skillId];
                if ((bool?)skill["enabled"]==false) continue;
                var kind=(string)skill["actionKind"];
                int points=kind=="primary" ? actor.Primary : kind=="secondary" ? actor.Secondary : 0;
                if (points<(int)skill["actionCost"] || actor.MP<(double)skill["mpCost"]) continue;
                foreach (var target in enemies) {
                    var cast=new CastSkillCommand(actor.Id,skillId,target.Position,Window,target.Id);
                    var plan=CheckPlan(cast,actor);
                    if (plan.Legal) return (cast,plan,i,target.Id);
                }
                if ((bool?)row["approach"]!=true || actor.MoveMeters<=0 || actor.HasFlag("noMoving") || (State.Phase=="Fast" && movedInFast)) continue;
                foreach (var target in enemies) {
                    double standOff=(double)skill["range"];
                    if ((string)skill["shape"]=="Melee" || (string)skill["shape"]=="Chain") standOff+=actor.Radius+target.Radius;
                    var move=Approach(actor,target,standOff);
                    if (move==null) continue;
                    var plan=CheckPlan(move,actor);
                    if (plan.Legal && plan.MoveCost>0) return (move,plan,i,target.Id);
                }
            }
            return (new EndTurnCommand(actor.Id,Window),new PreviewResult(),-1,null);
        }

        MoveCommand Approach(UnitState actor, UnitState enemy, double standOff)
        {
            var delta=enemy.Position-actor.Position;
            double distance=Vec3.DistanceXZ(actor.Position,enemy.Position);
            if (distance<=standOff) return null;
            var goal=actor.Position+delta*((distance-standOff)/distance);
            var path=spatial.CalculateMovePath(actor.Position,goal);
            if (path==null || !path.Complete || path.Meters<=0) return null;
            double remaining=actor.MoveMeters;
            for (int i=1;i<path.Points.Count;i++) {
                var a=path.Points[i-1]; var b=path.Points[i]; double len=Vec3.Distance(a,b);
                if (len<=0) continue;
                if (remaining<=len) return new MoveCommand(actor.Id,a+(b-a)*(remaining/len),Window);
                remaining-=len;
            }
            return new MoveCommand(actor.Id,path.Points[path.Points.Count-1],Window);
        }

        double PresetDistance(UnitState a, UnitState b) => spatial.GetEdgeToEdgeDistance(
            new SpatialUnit(a.Id,a.Position,a.Radius),new SpatialUnit(b.Id,b.Position,b.Radius));
        bool PassesGates(UnitState a, IReadOnlyList<UnitState> enemies, JArray gates)
        {
            foreach (var gate in gates) {
                double n;
                switch ((string)gate["kind"]) {
                    case "selfHasStatus": if (!a.HasStatus((string)gate["statusId"])) return false; continue;
                    case "selfNotHasStatus": if (a.HasStatus((string)gate["statusId"])) return false; continue;
                    case "hpRatio": n=100.0*a.HP/a.MaxHP; break;
                    case "mpRatio": n=a.MaxMP==0 ? 0 : 100.0*a.MP/a.MaxMP; break;
                    case "nearestEnemyDistance": if (enemies.Count==0) return false; n=PresetDistance(a,enemies[0]); break;
                    case "enemyCount": n=enemies.Count; break;
                    default: throw new InvalidOperationException("Unknown gate: "+gate["kind"]);
                }
                var value=(double)gate["value"];
                bool pass=(string)gate["op"] switch {
                    "<"=>n<value, "<="=>n<=value, "=="=>n==value, "!="=>n!=value, ">="=>n>=value, ">"=>n>value,
                    _=>throw new InvalidOperationException("Unknown comparison: "+gate["op"])
                };
                if (!pass) return false;
            }
            return true;
        }
    }
}
