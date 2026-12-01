using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public class WaterLightningSequenceTests
    {
        [Test]
        public void WaterDragonStopsAtWallThenLightningConductsPastRangeOnlyThroughJoinedWater()
        {
            var json=ChapterOneReplayTests.LoadPack().ToJson();
            const string room="encounter.harvest_creek";
            var enc=json["encounters"][room];
            var placements=(JArray)enc["units"];
            var heroStats=json["units"]["hero.protagonist"]["stats"];
            heroStats["INITIATIVE"]=90; heroStats["HIT_CHANCE"]=1; heroStats["CRIT_CHANCE"]=0;
            json["units"]["enemy.crazed_farmer"]["stats"]["MAX_HP"]=200;
            void Place(string id,int x,int z) => placements.Single(p=>(string)p["id"]==id)["position"]=new JArray(x,0,z);
            Place("farmer_a",4,0); Place("farmer_b",18,0); Place("spitter",18,9);
            JObject Water(string id,int x,int z) => new JObject { ["id"]=id, ["kind"]="Water", ["a"]=new JArray(x,0,z), ["radius"]=2.75, ["isStatic"]=true };
            enc["surfaces"]=new JArray(Water("creek.1",10,0),Water("creek.2",14,0),Water("creek.3",18,0),Water("isolated",18,9));
            var space=new MathSpatialQuery(clamp:(a,b,r)=>new Vec3(Math.Min(b.X,5),b.Y,b.Z));
            var battle=new BattleEngine(PackLoader.Parse(json.ToString()),room,7,space);
            void WaitForHero()
            {
                for(int i=0;i<32;i++) { if(battle.AwaitingCommand && battle.ActiveUnitId=="protagonist") return; battle.Advance(); }
                Assert.Fail("The highest-order hero did not receive a fast window");
            }
            WaitForHero(); var near=battle.State.Unit("farmer_a");
            var water=new CastSkillCommand("protagonist","skill.water_dragon",near.Position,battle.Window,near.Id);
            Assert.IsTrue(battle.Submit(water).Accepted);
            near=battle.State.Unit("farmer_a");
            Assert.AreEqual(5,near.Position.X,1e-8,"2 m knockback must stop at the wall after 1 m");
            Assert.IsTrue(near.HasStatus("Wet"));
            Assert.That(battle.State.Surfaces.Nodes.Any(n=>n.Kind==SurfaceKind.Water && n.Shape.Kind==ShapeKind.Capsule));
            WaitForHero(); var far=battle.State.Unit("farmer_b"); var isolated=battle.State.Unit("spitter");
            var zap=new CastSkillCommand("protagonist","skill.chain_lightning",near.Position,battle.Window,near.Id);
            var preview=battle.PreviewCommand(zap);
            Assert.IsTrue(preview.Legal,preview.Error); CollectionAssert.Contains(preview.SurfaceIds,"creek.3");
            CollectionAssert.DoesNotContain(preview.SurfaceIds,"isolated");
            int hp=far.HP, order=far.Order, isolatedHp=isolated.HP;
            Assert.IsTrue(battle.Submit(zap).Accepted);
            // Fetch from the committed state, not a potentially stale pre-command snapshot.
            far=battle.State.Unit("farmer_b"); isolated=battle.State.Unit("spitter");
            Assert.Less(far.HP,hp); Assert.AreEqual(order-1,far.Order); Assert.IsTrue(far.HasStatus("Shocked"));
            Assert.AreEqual(isolatedHp,isolated.HP); Assert.IsFalse(isolated.HasStatus("Shocked"));
        }
    }
}
