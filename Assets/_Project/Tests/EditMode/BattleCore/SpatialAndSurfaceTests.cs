using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public class SpatialAndSurfaceTests
    {
        static Vec3 P(double x, double z=0) => new Vec3(x,0,z);
        static SpatialShape Disc(double x,double radius=1) => SpatialShape.Circle(P(x),radius);
        static SurfaceNode Node(string id,SurfaceKind kind,double x,double radius=1,bool fixedTile=false) => new SurfaceNode(id,kind,Disc(x,radius),"initial",4,fixedTile);
        static SpatialUnit U(string id,double x,double r=0,bool wet=false,bool burning=false) => new SpatialUnit(id,P(x),r,wet,burning);
        static JObject Rules() => new JObject { ["steamTurns"]=2,["electrifiedTurns"]=2,["fireTurns"]=3,["steamRadius"]=1.0 };
        static SurfaceReaction[] Hit(SurfaceGraph g,SurfaceKind k,SpatialShape shape,params SpatialUnit[] units) => g.Apply(k,shape,"caster",3,units,Rules()).ToArray();

        [Test] public void CircleCapsuleTangencyCrossingContainmentAndVerticalSeparation()
        {
            var line=SpatialShape.Capsule(P(1,-5),P(1,5),.5);
            foreach(var shape in new[]{Disc(2,.5),SpatialShape.Capsule(P(-2),P(3),0),Disc(1,.1),SpatialShape.Circle(new Vec3(1,100,3),.1)}) {
                Assert.That(line.TryContact(shape,out var contact),Is.True);
                Assert.That(shape.Covers(contact) && line.Covers(contact),Is.True);
                Assert.That(shape.Intersects(line),Is.True);
            }
            Assert.That(line.Intersects(Disc(2.001,.5)),Is.False);
            // Near-parallel & collinear spines are not infinite lines.
            Assert.That(line.Intersects(SpatialShape.Capsule(P(1,6),P(1,9),.5)),Is.True);
            Assert.That(line.Intersects(SpatialShape.Capsule(P(1,7),P(1,9),.5)),Is.False);
        }
        [Test] public void ConeCatchesDiskGrazingItsSideButNotTheRearOrFarArc()
        {
            var cone=SpatialShape.Cone(P(0),P(1),3,90);
            Assert.That(cone.Covers(P(1,1.1),.1),Is.True);
            Assert.That(cone.Covers(P(-1),.1),Is.False);
            Assert.That(cone.Covers(P(3.51),.5),Is.False);
            Assert.That(cone.Covers(P(3.5),.5),Is.True);
        }
        [Test] public void ShapeAndChainAreDeterministicWithPerHopLosAndNoRevisits()
        {
            var q=new MathSpatialQuery(sight:(from,to,type)=> !(from.X==1 && to.X==2));
            var units=new[]{U("z",3.5),U("a",1),U("skip",2),U("b",3.5)};
            var chain=SpatialShape.Chain(P(0),1,2.5,2);
            Assert.That(q.QueryUnitsInShape(chain,units),Is.EqualTo(new[]{"a","b","z"}));
            Assert.That(q.QueryUnitsInShape(chain,units.Reverse()),Is.EqualTo(new[]{"a","b","z"}));
            Assert.That(q.QueryUnitsInShape(Disc(2,1),units),Is.EqualTo(new[]{"a","skip"}));
            Assert.That(q.GetEdgeToEdgeDistance(U("one",0,.7),U("two",2,1)),Is.EqualTo(.3).Within(1e-10));
            Assert.That(q.GetEdgeToEdgeDistance(U("one",0,4),U("two",2,1)),Is.Zero);
            Assert.That(q.CheckLineOfSight(P(1),P(2),TrajectoryType.Parabolic),Is.False);
            q=new MathSpatialQuery(sight:(a,b,t)=>t==TrajectoryType.Parabolic);
            Assert.That(q.CheckLineOfSight(P(0),P(1),TrajectoryType.Parabolic),Is.True);
            Assert.That(q.CheckLineOfSight(P(0),P(1),TrajectoryType.Linear),Is.False);
        }
        [Test] public void SamplesUse3dArcLengthAcrossCornersExcludeOriginAndIncludeRemainder()
        {
            var p=new MovePath(new[]{P(0),P(.25),P(.25),new Vec3(.25,1,0)});
            var samples=p.Samples().ToArray();
            Assert.That(p.Meters,Is.EqualTo(1.25));
            Assert.That(samples.Select(s=>s.Meters),Is.EqualTo(new[]{.5,1,1.25}));
            Assert.That(samples.Select(s=>s.Position.Y),Is.EqualTo(new[]{.25,.75,1}));
            Assert.That(new MovePath(new[]{P(0),P(1)}).Samples().Count(),Is.EqualTo(2));
            Assert.That(new MovePath(new[]{P(0),P(0)}).Samples(),Is.Empty);
            Assert.Throws<InvalidOperationException>(()=>new MovePath(new[]{P(0)},false).Samples().ToArray());
        }
        [Test] public void PathBudgetRejectsOverflowAndOversizeBeforeEnumeratingSamples()
        {
            Assert.That(new MovePath(new[]{P(0),P(32768)}).Samples().Count(),Is.EqualTo(65536));
            var error=Assert.Throws<ArgumentOutOfRangeException>(()=>new MovePath(new[]{P(0),P(16384),P(0),P(.001)}));
            Assert.That(error.Message,Does.Contain("65536 samples per path"));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new MovePath(new[]{P(0),P(double.MaxValue)}));
        }
        [Test] public void KnockbackCannotUseCompleteButBentPathAroundWall()
        {
            var q=new MathSpatialQuery(path:(a,b)=>new MovePath(b.X<=1.2 ? new[]{a,b} : new[]{a,P(1,3),b}));
            Assert.That(q.CalculateMovePath(P(0),P(2)).Complete,Is.True);
            Assert.That(q.ClampDisplacement(P(0),P(2),.35).X,Is.EqualTo(1.2).Within(1e-7));
            var stop=new MathSpatialQuery(path:(a,b)=>new MovePath(new[]{a},false));
            Assert.That(stop.ClampDisplacement(P(0),P(2),.35),Is.EqualTo(P(0)));
        }
        [Test] public void FireHitsOnlyImmediateWaterTileAndStaticOverrideRestoresAfterExactlyTwoEnds()
        {
            var g=new SurfaceGraph(); g.Add(Node("river1",SurfaceKind.Water,0,2.5,true)); g.Add(Node("river2",SurfaceKind.Water,4.8,2.5,true));
            g.Add(Node("puddle",SurfaceKind.Water,-3,.7));
            var steam=Hit(g,SurfaceKind.Fire,Disc(-2.5,.2));
            Assert.That(steam.Length,Is.EqualTo(2)); Assert.That(steam.All(r=>r.Kind=="steam"),Is.True);
            Assert.That(g.Nodes.Any(n=>n.Id=="puddle"),Is.False);
            Assert.That(g.At(P(-1)).Any(n=>n.Kind==SurfaceKind.Water),Is.False);
            Assert.That(g.At(P(4)).Single().Id,Is.EqualTo("river2"));
            Assert.That(g.BlocksLinear(P(-4),P(0)),Is.True); Assert.That(g.InSteam(P(-2.5)),Is.True);
            var preview=g.Clone(); preview.TickEnd(); preview.TickEnd();
            Assert.That(g.InSteam(P(-2.5)),Is.True); Assert.That(preview.BlocksLinear(P(-4),P(0)),Is.False);
            g.TickEnd(); Assert.That(g.Nodes.Single(n=>n.Id=="river1").SuppressedTurns,Is.EqualTo(1));
            g.TickEnd(); Assert.That(g.At(P(0)).Single().Id,Is.EqualTo("river1"));
            Assert.That(g.Nodes.Count,Is.EqualTo(2));
        }
        [TestCase(SurfaceKind.Water,SurfaceKind.Fire,"steam")]
        [TestCase(SurfaceKind.Fire,SurfaceKind.Water,"extinguish")]
        public void ContactVictimsNeedNoWetStatusAndMustTouchBothFootprints(SurfaceKind field,SurfaceKind cast,string kind)
        {
            var g=new SurfaceGraph(); g.Add(Node("field",field,0,2));
            var reaction=Hit(g,cast,Disc(2,1),U("both",1.5),U("fieldOnly",-1.5),U("castOnly",2.9),U("large",.8,.3)).Single();
            Assert.That(reaction.Kind,Is.EqualTo(kind)); Assert.That(reaction.UnitIds,Is.EqualTo(new[]{"both","large"}));
        }
        [Test] public void ElectricFloodUsesStableNodeOrderAndHitsEachOccupiedBodyOnce()
        {
            var g=new SurfaceGraph(); g.Add(Node("b",SurfaceKind.Water,2)); g.Add(Node("x",SurfaceKind.Water,20));
            g.Add(Node("a",SurfaceKind.Water,0,1,true)); g.Add(Node("c",SurfaceKind.Water,4));
            var reaction=Hit(g,SurfaceKind.Lightning,Disc(-1,0),U("self",0),U("both",1,.2),U("far",4),U("dry",8)).Single();
            Assert.That(reaction.NodeIds,Is.EqualTo(new[]{"a","b","c"}));
            Assert.That(reaction.UnitIds,Is.EqualTo(new[]{"both","far","self"}));
            Assert.That(g.Nodes.Count(n=>n.Kind==SurfaceKind.ElectrifiedWater),Is.EqualTo(3));
            g.TickEnd(); Assert.That(g.At(P(0)).Single().Kind,Is.EqualTo(SurfaceKind.ElectrifiedWater));
            g.TickEnd(); Assert.That(g.At(P(0)).Single().Kind,Is.EqualTo(SurfaceKind.Water)); Assert.That(g.At(P(0)).Single().Remaining,Is.EqualTo(-1));
            var single=Hit(g,SurfaceKind.Lightning,Disc(12,0),U("wet",12,0,wet:true)).Single();
            Assert.That(single.UnitIds,Is.EqualTo(new[]{"wet"})); Assert.That(single.NodeIds,Is.Empty);
        }
        [Test] public void WheatSpreadsButPurpleBlastConsumesOnlyConnectedOozeRegardlessOfFaction()
        {
            var g=new SurfaceGraph(); g.Add(Node("w0",SurfaceKind.DryWheat,0,1,true)); g.Add(Node("w1",SurfaceKind.DryWheat,1.8,1,true));
            g.Add(Node("p0",SurfaceKind.PurpleOoze,0)); g.Add(Node("p1",SurfaceKind.PurpleOoze,2)); g.Add(Node("isolated",SurfaceKind.PurpleOoze,5));
            var events=Hit(g,SurfaceKind.Fire,Disc(-1,.2),U("friend",0),U("foe",2),U("neutral",1),U("outside",5));
            Assert.That(events.Select(r=>r.Kind),Is.EqualTo(new[]{"ignite","explode"}));
            Assert.That(events[0].NodeIds,Is.EqualTo(new[]{"w0","w1"})); Assert.That(events[1].NodeIds,Is.EqualTo(new[]{"p0","p1"}));
            Assert.That(events[0].UnitIds,Is.EqualTo(new[]{"foe","friend","neutral"}),"Standing on newly ignited wheat is enough to catch fire");
            Assert.That(events[1].UnitIds,Is.EqualTo(new[]{"foe","friend","neutral"}));
            Assert.That(g.Nodes.Single(n=>n.Id=="w1").Remaining,Is.EqualTo(3));
            for(int i=0;i<3;i++) g.TickEnd();
            Assert.That(g.Nodes.Select(n=>n.Id),Is.EqualTo(new[]{"isolated"}));
        }
        [Test] public void WheatFireReachesOozeAndStaticWaterWithoutRecursingThroughTheCreek()
        {
            var g=new SurfaceGraph();
            g.Add(Node("field0",SurfaceKind.DryWheat,1,1,true)); g.Add(Node("field1",SurfaceKind.DryWheat,3,1,true));
            g.Add(Node("oil",SurfaceKind.PurpleOoze,4.5)); g.Add(Node("bank",SurfaceKind.Water,4.5,1,true)); g.Add(Node("backwater",SurfaceKind.Water,6.5,1,true));
            var events=Hit(g,SurfaceKind.Fire,Disc(-.1,.2),U("wet",3.8,0,wet:true),U("bystander",5));
            Assert.That(events.Select(r=>r.Kind),Is.EqualTo(new[]{"ignite","steam","explode"}));
            Assert.That(events[1].UnitIds,Is.EqualTo(new[]{"wet"}),"One cloud from both the wet victim and the touching water node.");
            Assert.That(events[2].UnitIds,Is.EqualTo(new[]{"bystander","wet"}));
            Assert.That(g.Nodes.Single(n=>n.Id=="backwater").SuppressedTurns,Is.Zero);
            Assert.That(g.Nodes.Any(n=>n.Id=="field1"),Is.False,"The burning tile was extinguished.");
        }
        [Test] public void WaterExtinguishesBurningDilutesOozeAndLetsLightningTravel()
        {
            var g=new SurfaceGraph(); g.Add(Node("fire",SurfaceKind.Fire,0)); g.Add(Node("ooze",SurfaceKind.PurpleOoze,1));
            var events=Hit(g,SurfaceKind.Water,Disc(0,.1),U("burn",0,0,burning:true),U("other",5));
            Assert.That(events.Where(r=>r.Kind=="extinguish").SelectMany(r=>r.UnitIds),Is.EqualTo(new[]{"burn"}));
            Assert.That(g.Nodes.Any(n=>n.Id=="fire"),Is.False); Assert.That(g.Nodes.Single(n=>n.Id=="ooze").Kind,Is.EqualTo(SurfaceKind.Water));
            Assert.That(Hit(g,SurfaceKind.Lightning,Disc(2,0),U("in",1)).Single().UnitIds,Is.EqualTo(new[]{"in"}));
            Assert.That(Hit(g,SurfaceKind.Fire,Disc(10,.5),U("wet",10,0,wet:true)).Single().UnitIds,Is.EqualTo(new[]{"wet"}));
        }
        [Test] public void LoadedShapesAndGeneratedIdsSurvivePreviewAndRejectInvalidData()
        {
            var g=SurfaceGraph.Load(JArray.Parse("[{id:'bank',kind:'Water',a:[0,0,0],b:[3,0,0],radius:2.5,isStatic:true}]"));
            Assert.That(g.At(P(2)).Single().Shape.Kind,Is.EqualTo(ShapeKind.Capsule));
            var copy=g.Clone(); Hit(copy,SurfaceKind.PurpleOoze,Disc(5)); Hit(g,SurfaceKind.PurpleOoze,Disc(5));
            Assert.That(g.Nodes.Select(n=>n.Id),Is.EqualTo(copy.Nodes.Select(n=>n.Id)));
            Assert.Throws<ArgumentException>(()=>SurfaceGraph.Load(JArray.Parse("[{id:'x',kind:'Water',a:[0,0],radius:1,isStatic:true}]")));
            Assert.Throws<ArgumentException>(()=>g.Add(Node("bank",SurfaceKind.Water,0)));
        }
    }
}
