using System.IO;
using System.Linq;
using NUnit.Framework;
using Sin.BattleCore;
using UnityEngine;

namespace Sin.BattleUnity.Tests
{
    public sealed class BattlePresentationTests
    {
        static BattleEngine Open(ISpatialQuery space)
        {
            using var stream = File.OpenRead(Path.Combine(Application.streamingAssetsPath,"chapter1_release.json"));
            var json = new PackLoader().Load(stream).ToJson();
            json["units"]["hero.protagonist"]["stats"]["INITIATIVE"] = 100;
            json["units"]["hero.protagonist"]["stats"]["HIT_CHANCE"] = 1;
            var battle = new BattleEngine(PackLoader.Parse(json.ToString()),"encounter.harvest_creek",7,space);
            for (int i = 0; i < 20 && !battle.AwaitingCommand; i++) battle.Advance();
            Assert.AreEqual("protagonist",battle.ActiveUnitId);
            return battle;
        }

        [Test] public void MovementEventKeepsTheCommittedCornerForPlayback()
        {
            var corner = new Vec3(-1,0,0); var end = new Vec3(-1,0,1);
            var engine = Open(new MathSpatialQuery(path:(a,b)=>new MovePath(new[]{a,corner,b})));
            var step = engine.Submit(new MoveCommand(engine.ActiveUnitId,end,engine.Window));
            Assert.IsTrue(step.Accepted,step.Error);
            var move = step.Events.Single(e=>e.Kind=="Move");
            CollectionAssert.AreEqual(new[]{new Vec3(0,0,0),corner,end},move.Path);
            Assert.AreEqual(2,move.Amount);
        }

        [Test] public void FireballFootprintAndIgnitedWheatBelongToDifferentBeats()
        {
            var engine = Open(new MathSpatialQuery());
            var wheat = engine.State.Surfaces.Nodes.Single(n=>n.Id=="wheat.row");
            var aim = wheat.Shape.B;
            var step = engine.Submit(new CastSkillCommand(engine.ActiveUnitId,"skill.fireball",aim,engine.Window));
            Assert.IsTrue(step.Accepted,step.Error);
            var events = step.Events.ToList();
            var cast = events.Single(e=>e.Kind=="SkillCast");
            Assert.AreEqual(aim,cast.Footprint.Value.A);
            var surface = events.Single(e=>e.Kind=="Surface");
            var ignition = events.Single(e=>e.Kind=="Reaction" && e.Detail=="ignite");
            Assert.AreEqual(surface,events[ignition.Cause.Value]);
            CollectionAssert.IsSubsetOf(new[]{"wheat.row","wheat.edge"},ignition.SurfaceIds);
            Assert.That(surface.SurfaceIds.Intersect(ignition.SurfaceIds),Is.Empty);
            Assert.That(surface.SurfaceIds,Is.Not.Empty);
        }
    }
}
