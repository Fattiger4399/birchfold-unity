using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed class FuzzAndAuditTests
    {
        const string Room = ChapterOneReplayTests.EncounterId;
        const int Games = 240, MaxRounds = 40, MaxSteps = 4096;
        static readonly string[] Cores = { "protagonist", "warden" };
        static bool Finite(double d) => !double.IsNaN(d) && !double.IsInfinity(d);
        static bool Finite(Vec3 p) => Finite(p.X) && Finite(p.Y) && Finite(p.Z);
        static string Json(object o) => JsonConvert.SerializeObject(o);
        static BattleEngine Start(ChapterPack pack, uint seed) => new BattleEngine(pack, Room, seed, new MathSpatialQuery());

        static string StateHash(BattleState s)
        {
            var snapshot = new {
                s.EncounterId, s.CoreUnitIds, s.Round, s.Phase, s.Winner,
                units = s.Units.Select(u => new { sheet = s.Snapshot(u), u.NonCombatant, u.DespawnOnOwnerDeath,
                    u.JoinedRound, u.SummonRemaining, u.SummonActNow, u.PresetCursor, once = u.OnceUsed.OrderBy(i => i),
                    statuses = u.ActiveStatuses.Select(v => new { v.Id, v.SourceId, v.Remaining, v.Level, v.Values }) }),
                hostility = s.Units.SelectMany(a => s.Units.Select(b => s.Hostility.IsHostile(a.FactionId, b.FactionId))),
                surfaces = s.Surfaces.Nodes.Select(n => new { node = n, n.WaterOwner, n.WaterRemaining })
            };
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(Json(snapshot))));
        }

        // Include private RNG and surface allocation cursors: identical visible state can still diverge on the next call.
        static T Hidden<T>(object o, string name) => (T)o.GetType().GetField(name,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(o);
        static string ReplayState(BattleEngine e) => Json(new { digest = StateHash(e.State), e.Window, e.ActiveUnitId, e.AwaitingCommand,
            rng = Hidden<BattleRng>(e, "rng").State, nextSurface = Hidden<int>(e.State.Surfaces, "sequence") });

        static bool SameBits(double a, double b) => BitConverter.DoubleToInt64Bits(a) == BitConverter.DoubleToInt64Bits(b);
        static bool SameEvent(BattleEvent a, BattleEvent b) => a.Kind == b.Kind && a.SourceId == b.SourceId && a.TargetId == b.TargetId
            && SameBits(a.Amount, b.Amount) && a.Detail == b.Detail && a.PresentationId == b.PresentationId && a.Cause == b.Cause
            && a.Position.HasValue == b.Position.HasValue && (!a.Position.HasValue || SameBits(a.Position.Value.X, b.Position.Value.X)
                && SameBits(a.Position.Value.Y, b.Position.Value.Y) && SameBits(a.Position.Value.Z, b.Position.Value.Z));

        // The policy and hover generator never draw from the engine's RNG. Replays reuse the actual immutable commands.
        static IBattleCommand Choose(BattleEngine e, Random r, int rejected)
        {
            var a = e.State.Unit(e.ActiveUnitId);
            var foes = e.State.Units.Where(u => u.CanAct && e.State.Hostility.IsHostile(a.FactionId, u.FactionId)).ToArray();
            var foe = foes[r.Next(foes.Length)];
            int pick = r.Next(100);
            if (pick < 13 || rejected >= 5) return new EndTurnCommand(a.Id, e.Window);
            if (pick < 22) return new CastSkillCommand(a.Id, r.Next(2) == 0 ? "invalid.audit" : "skill.fireball", foe.Position, e.Window - r.Next(2), "absent");
            if (pick < 46 && a.MoveMeters > .01) {
                double angle = r.NextDouble() * Math.PI * 2, meters = Math.Min(a.MoveMeters, .25 + r.NextDouble() * 3.75);
                return new MoveCommand(a.Id, a.Position + new Vec3(Math.Cos(angle), 0, Math.Sin(angle)) * meters, e.Window);
            }
            var skills = a.Def.Skills.Values<string>().Where(id => {
                var s = e.State.Pack.Skills[id];
                return (int)s["mpCost"] <= a.MP && ((string)s["actionKind"] == "primary" ? a.Primary : a.Secondary) > 0;
            }).ToArray();
            if (skills.Length == 0) return new EndTurnCommand(a.Id, e.Window);
            return new CastSkillCommand(a.Id, skills[r.Next(skills.Length)], foe.Position, e.Window, foe.Id);
        }

        static void CheckBatch(BattleEngine e, StepResult result, HashSet<string> down)
        {
            foreach (var x in result.Events) {
                if (!Finite(x.Amount) || (x.Position.HasValue && !Finite(x.Position.Value))) Assert.Fail("Nonfinite event: " + Json(x));
                if (x.Kind == "Defeat" || x.Kind == "Despawn") down.Add(x.TargetId);
                if ((x.Kind == "AwaitCommand" || x.Kind == "SkillCast" || x.Kind == "Opportunity") && down.Contains(x.SourceId))
                    Assert.Fail("Downed actor entered action: " + Json(x));
                if (x.Kind == "Damage" && x.Amount < 0) Assert.Fail("Negative damage: " + Json(x));
            }
            foreach (var u in e.State.Units) {
                if (!Finite(u.Position) || !Finite(u.Initiative) || !Finite(u.MoveMeters) || u.MoveMeters < 0 || !Finite(u.Radius)
                    || u.Damage < 0 || u.MpSpent < 0 || u.Primary < 0 || u.Secondary < 0 || u.Reaction < 0 || u.Order < 0
                    || u.HP > u.MaxHP || u.MP > u.MaxMP || u.MpSpent > u.MaxMP || u.ActiveStatuses.Any(v => v.Values.Properties().Any(p => !Finite((double)p.Value))))
                    Assert.Fail("Invalid state: " + u.Id);
                if ((!u.Alive || u.Dying) && e.ActiveUnitId == u.Id) Assert.Fail("Downed actor retained window: " + u.Id);
            }
            if (e.AwaitingCommand && (e.ActiveUnitId == null || !e.State.Unit(e.ActiveUnitId).CanAct)) Assert.Fail("Invalid manual window");
            foreach (var n in e.State.Surfaces.Nodes) {
                var f = n.Shape;
                if (!Finite(f.A) || !Finite(f.B) || !Finite(f.Radius) || !Finite(f.BounceRange) || !Finite(f.AngleDegrees)) Assert.Fail("Nonfinite surface: " + n.Id);
            }
        }

        static void Reach(BattleEngine b, Func<bool> at)
        {
            for (int i = 0; i < 128 && !at(); i++) {
                Assert.IsNull(b.State.Winner, "Ended before checkpoint");
                var step = b.AwaitingCommand ? b.Submit(new EndTurnCommand(b.ActiveUnitId, b.Window)) : b.Advance();
                Assert.IsTrue(step.Accepted, step.Error);
            }
            Assert.IsTrue(at(), "Scheduler missed checkpoint");
        }

        static BattleEngine SpatialBattle(MathSpatialQuery space = null)
        {
            var b = new BattleEngine(ChapterOneReplayTests.LoadPack(), Room, 7, space ?? new MathSpatialQuery());
            foreach (var u in b.State.Units) u.ControlMode = ControlMode.Manual;
            return b;
        }

        [Test] public void ConsecutiveFireballsCannotLeaveActiveFireOnTheReturningCreek()
        {
            var b = SpatialBattle(); var g = b.State.Surfaces;
            var aim = new Vec3(8, 0, -4.4); // Only creek.shallows intersects the fireball.
            bool Hero() => b.AwaitingCommand && b.ActiveUnitId == "protagonist";
            bool WaterHere() => g.At(aim).Any(n => n.Id == "creek.shallows" && n.Kind == SurfaceKind.Water);
            void Fire() {
                var s = b.Submit(new CastSkillCommand("protagonist", "skill.fireball", aim, b.Window));
                Assert.IsTrue(s.Accepted, s.Error);
            }
            Assert.IsTrue(WaterHere()); Reach(b, Hero); Fire(); Assert.IsFalse(WaterHere());
            Assert.AreEqual(1, g.Nodes.Count(n => n.Kind == SurfaceKind.SteamCloud));
            Assert.IsTrue(g.Nodes.Where(n => n.Id.StartsWith("creek.") && n.Id != "creek.shallows").All(n => n.SuppressedTurns == 0));
            Reach(b, () => b.State.Round == 2 && Hero()); Assert.IsFalse(WaterHere()); Fire();
            var returning = g.Nodes.Single(n => n.Id == "creek.shallows");
            var liveFire = g.Nodes.Single(n => n.Kind == SurfaceKind.Fire && n.Shape.Covers(aim));
            Assert.IsTrue(returning.Shape.TryContact(liveFire.Shape, out var contact));
            Reach(b, WaterHere);
            var steam = g.Nodes.Single(n => n.Kind == SurfaceKind.SteamCloud);
            Assert.That(Vec3.Distance(steam.Shape.A, contact), Is.LessThan(1e-8));
            Assert.AreEqual((int)b.State.Pack.Rules["steamTurns"], steam.Remaining, "A newly generated cloud has its full lifetime");
            Assert.AreEqual(-1, g.Nodes.Single(n => n.Id == "creek.shallows").Remaining);
            Assert.IsFalse(g.At(aim).Any(n => n.Kind == SurfaceKind.Fire), "Active water and fire coexist at the same point on creek restoration, round " + b.State.Round);
        }

        [Test] public void WaterDragonStopsAtTwoWallsAndNextActorConductsBeyondTheCorner()
        {
            const double wallX = 7.4, wallZ = -3, bodyRadius = .52;
            bool Reachable(Vec3 p) => p.X <= wallX - bodyRadius && p.Z <= wallZ - bodyRadius;
            // Pin the original HP oracle for this geometry regression; Game() still uses the unmodified release.
            var fixture = ChapterOneReplayTests.LoadPack().ToJson();
            fixture["units"]["enemy.ooze_spitter"]["stats"]["MAX_HP"] = 42;
            fixture["units"]["enemy.crazed_farmer"]["stats"]["MAX_HP"] = 36;
            var b = new BattleEngine(PackLoader.Parse(fixture.ToString()), Room, 7, new MathSpatialQuery(
                path: (a, d) => Reachable(d) ? new MovePath(new[] { a, d }) : new MovePath(new[] { a }, false),
                sight: (a, d, t) => t != TrajectoryType.Linear || d.X <= wallX && d.Z <= wallZ));
            foreach (var u in b.State.Units) u.ControlMode = ControlMode.Manual;
            var hero = b.State.Unit("protagonist"); var w = b.State.Unit("warden"); var near = b.State.Unit("spitter");
            var far = b.State.Unit("farmer_a"); var isolated = b.State.Unit("farmer_b");
            hero.Position = new Vec3(1.4, 0, -9); near.Position = new Vec3(6.4, 0, -4); w.Position = new Vec3(1, 0, -3.6);
            far.Position = new Vec3(14, 0, 6); isolated.Position = new Vec3(16, 0, -8);
            b.State.Surfaces.Add(new SurfaceNode("isolated", SurfaceKind.Water, SpatialShape.Circle(isolated.Position, 2.75), null, -1, true));
            Reach(b, () => b.AwaitingCommand && b.ActiveUnitId == hero.Id);
            var water = b.Submit(new CastSkillCommand(hero.Id, "skill.water_dragon", near.Position, b.Window, near.Id));
            Assert.IsTrue(water.Accepted, water.Error);
            Assert.That(near.Position.X + near.Radius, Is.EqualTo(wallX).Within(1e-7));
            Assert.That(near.Position.Z + near.Radius, Is.EqualTo(wallZ).Within(1e-7));
            Assert.AreEqual(22, near.HP); Assert.IsTrue(near.HasStatus("Wet"));
            Assert.IsTrue(b.State.Surfaces.Nodes.Any(n => n.Owner == hero.Id && n.Kind == SurfaceKind.Water && n.Shape.Kind == ShapeKind.Capsule && n.Shape.Covers(near.Position)));
            b.Advance(); Assert.IsTrue(b.AwaitingCommand); Assert.AreEqual(w.Id, b.ActiveUnitId);
            int order = near.Order; Assert.Greater(order, 0);
            var zap = new CastSkillCommand(w.Id, "skill.chain_lightning", near.Position, b.Window, near.Id);
            var preview = b.PreviewCommand(zap); Assert.IsTrue(preview.Legal, preview.Error);
            CollectionAssert.Contains(preview.SurfaceIds, "creek.ford"); CollectionAssert.DoesNotContain(preview.SurfaceIds, "isolated");
            var result = b.Submit(zap); Assert.IsTrue(result.Accepted, result.Error);
            Assert.AreEqual(2, near.HP); Assert.AreEqual(order - 1, near.Order); Assert.IsTrue(near.HasStatus("Shocked"));
            Assert.AreEqual(30, far.HP); Assert.IsTrue(far.HasStatus("Shocked"));
            Assert.IsFalse(result.Events.Any(x => (x.Kind == "Hit" || x.Kind == "Crit" || x.Kind == "Miss") && x.TargetId == far.Id));
            Assert.AreEqual(36, isolated.HP); Assert.IsFalse(isolated.HasStatus("Shocked"));
        }

        [Test] public void ThreeRealOozeCastsChainOncePerBodyAndSelfWipeIsDefeat()
        {
            var b = SpatialBattle(); var g = b.State.Surfaces;
            var hero = b.State.Unit("protagonist"); var spitter = b.State.Unit("spitter");
            hero.Position = new Vec3(2, 0, 0); spitter.Position = new Vec3(-2, 0, 0);
            b.State.Unit("warden").Position = new Vec3(4, 0, 0);
            b.State.Unit("farmer_a").Position = new Vec3(-3, 0, 0); b.State.Unit("farmer_b").Position = new Vec3(0, 0, 0);
            for (int round = 1; round <= 3; ++round) {
                Reach(b, () => b.State.Round == round && b.AwaitingCommand && b.ActiveUnitId == spitter.Id);
                var toss = b.Submit(new CastSkillCommand(spitter.Id, "skill.purple_toss", new Vec3(4 * (round - 2), 0, 0), b.Window));
                Assert.IsTrue(toss.Accepted, toss.Error);
            }
            Reach(b, () => b.State.Round == 3 && b.State.Phase == "Slow" && b.AwaitingCommand && b.ActiveUnitId == hero.Id);
            var ooze = g.Nodes.Where(n => n.Kind == SurfaceKind.PurpleOoze).OrderBy(n => n.Shape.A.X).ToArray();
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, ooze.Select(n => n.Remaining));
            var aim = new Vec3(-9, 0, 0); var fire = SpatialShape.Circle(aim, 3.5);
            CollectionAssert.AreEqual(new[] { ooze[0].Id }, ooze.Where(n => fire.Intersects(n.Shape)).Select(n => n.Id));
            Assert.IsFalse(b.State.Units.Any(u => fire.Covers(u.Position, u.Radius)));
            foreach (var u in b.State.Units) u.Damage = u.MaxHP - 19; // Wounded party and foes, not modified damage or max HP.
            var cast = new CastSkillCommand(hero.Id, "skill.fireball", aim, b.Window);
            var preview = b.PreviewCommand(cast); Assert.IsTrue(preview.Legal, preview.Error);
            CollectionAssert.AreEquivalent(ooze.Select(n => n.Id), preview.SurfaceIds);
            var result = b.Submit(cast); Assert.IsTrue(result.Accepted, result.Error);
            var events = result.Events.ToList(); var explosion = events.Single(x => x.Kind == "Reaction" && x.Detail == "explode");
            var hits = events.Where(x => x.Kind == "Damage" && x.Cause == events.IndexOf(explosion)).ToArray();
            CollectionAssert.AreEquivalent(b.State.Units.Select(u => u.Id), hits.Select(x => x.TargetId));
            Assert.IsTrue(hits.All(x => x.SourceId == hero.Id && x.Amount == 19));
            Assert.IsFalse(g.Nodes.Any(n => n.Kind == SurfaceKind.PurpleOoze));
            Assert.IsTrue(b.State.Units.All(u => u.HP == 0 && u.Dying)); Assert.AreEqual("Defeat", b.State.Winner);
            Assert.AreEqual("Defeat", events.Single(x => x.Kind == "Victory").Detail);
            Assert.IsFalse(b.AwaitingCommand); Assert.IsEmpty(b.Advance().Events);
        }

        static BattleEngine OpenHero(JObject data)
        {
            data["units"]["hero.protagonist"]["stats"]["INITIATIVE"] = 50;
            var e = Start(PackLoader.Parse(data.ToString()), 7);
            Reach(e, () => e.AwaitingCommand && e.ActiveUnitId == "protagonist");
            return e;
        }
        static CastSkillCommand Fireball(BattleEngine e) => new CastSkillCommand("protagonist", "skill.fireball", e.State.Unit("farmer_a").Position, e.Window);

        [TestCase(255)] [TestCase(256)]
        public void RealProcessLimitCommitsOrRollsBackWithoutPublishingPartialBatch(int items)
        {
            var data = ChapterOneReplayTests.LoadPack().ToJson();
            var table = new JObject(); var equip = new JArray();
            data["items"] = table; data["units"]["hero.protagonist"]["equipment"] = equip;
            JObject Invoke(int i) => new JObject { ["op"] = "invokeItem", ["slot"] = "slot" + i };
            data["skills"]["skill.fireball"]["steps"] = new JArray(Invoke(0));
            // Root action=0, skill=1, item 0=2. The final item is at depth 256 or 257.
            for (int i = 0; i < items; i++) {
                string id = "item" + i;
                equip.Add(new JObject { ["itemId"] = id });
                table[id] = new JObject { ["id"] = id, ["slot"] = "slot" + i, ["battleUses"] = 1,
                    ["useSteps"] = i + 1 == items ? new JArray() : new JArray(Invoke(i + 1)) };
            }
            var e = OpenHero(data); var cmd = Fireball(e); var held = e.State; var hero = held.Unit("protagonist");
            var before = StateHash(held); StepResult published = null; Exception error = null;
            Assert.IsTrue(e.PreviewCommand(cmd).Legal);
            // Exercise the engine's depth guard, not a platform-dependent native test-thread stack limit.
            var worker = new System.Threading.Thread(() => { try { published = e.Submit(cmd); } catch (Exception ex) { error = ex; } }, 32 << 20) { IsBackground = true };
            worker.Start(); Assert.IsTrue(worker.Join(TimeSpan.FromSeconds(30)), "Process did not unwind");
            if (items == 255) {
                Assert.IsNull(error, error?.ToString()); Assert.IsTrue(published.Accepted);
                Assert.AreEqual(255, published.Events.Count(x => x.Kind == "ItemUsed")); Assert.AreEqual(5, hero.MpSpent);
                return;
            }
            Assert.IsInstanceOf<InvalidOperationException>(error); StringAssert.Contains("depth exceeded 256", error.Message);
            Assert.IsNull(published, "Partial event batch escaped"); Assert.AreEqual(before, StateHash(e.State));
            Assert.IsFalse(e.AwaitingCommand); Assert.IsNull(e.ActiveUnitId); Assert.AreEqual("battle.faulted", e.PreviewCommand(cmd).Error);
            Assert.IsEmpty(e.Submit(cmd).Events); Assert.Throws<InvalidOperationException>(() => e.Advance());
            Assert.AreEqual(0, hero.MpSpent, "Cached public UnitState exposes the failed cast's cost");
            Assert.AreEqual(before, StateHash(held), "Cached public BattleState exposes uncommitted changes");
            Assert.AreSame(held, e.State); Assert.AreSame(hero, e.State.Unit("protagonist"));
        }

        [TestCase(1.0)] [TestCase(1.5)]
        public void PositiveFractionalDamagePassesThroughMinimumOneThenSpendsIntegerShield(double initial)
        {
            var p = ChapterOneReplayTests.LoadPack().ToJson();
            p["statuses"]["Shield"] = new JObject { ["id"] = "Shield", ["stacking"] = "stack", ["duration"] = JValue.CreateNull(),
                ["flags"] = new JArray("tempHp"), ["values"] = new JObject { ["hp"] = new JObject { ["initial"] = initial } } };
            p["skills"]["skill.fireball"]["steps"] = JArray.Parse(@"[{op:'applyStatus',target:'self',statusId:'Shield'},
                {op:'damage',target:'self',damageType:'fire',amount:{t:'num',v:0}},
                {op:'damage',target:'self',damageType:'fire',amount:{t:'num',v:0.25}},
                {op:'damage',target:'self',damageType:'fire',amount:{t:'num',v:0.25}}]");
            var e = OpenHero(p); var b = e.Submit(Fireball(e)); Assert.IsTrue(b.Accepted, b.Error);
            CollectionAssert.AreEqual(new[] { 0d, 0d, 1d }, b.Events.Where(x => x.Kind == "Damage").Select(x => x.Amount));
            CollectionAssert.AreEqual(new[] { 1d }, b.Events.Where(x => x.Kind == "ShieldAbsorbed").Select(x => x.Amount));
            Assert.AreEqual(1, e.State.Unit("protagonist").Damage); Assert.IsFalse(e.State.Unit("protagonist").HasStatus("Shield"));
        }

        [Test] public void StatusBeforePermanentTriggerWhenBothRewriteRawDamage()
        {
            var p = ChapterOneReplayTests.LoadPack().ToJson();
            var permanent = JArray.Parse("[{id:'base',point:'pre:damage',effects:[{op:'ctx.set',key:'rawDamage',value:{t:'num',v:9}}]}]");
            var wet = (JArray)permanent.DeepClone(); wet[0]["id"] = "wet"; wet[0]["effects"][0]["value"]["v"] = 4;
            p["units"]["hero.protagonist"]["triggers"] = permanent; p["statuses"]["Wet"]["triggers"] = wet;
            p["skills"]["skill.fireball"]["steps"] = JArray.Parse("[{op:'applyStatus',target:'self',statusId:'Wet'},{op:'damage',target:'self',damageType:'arcane',amount:{t:'num',v:1}}]");
            var e = OpenHero(p); var b = e.Submit(Fireball(e)); Assert.IsTrue(b.Accepted, b.Error);
            Assert.AreEqual(9, b.Events.Single(x => x.Kind == "Damage").Amount, "Mortis: owner's status first, permanent trigger last");
        }

        [Test] public void OwnedTagMatchingAnUnownedTemplateDoesNotFaultAnOrdinaryCast()
        {
            var p = ChapterOneReplayTests.LoadPack().ToJson(); const string key = "enemy.ooze_spitter";
            p["tags"] = new JArray(key); p["units"]["ally.spirit_warden"]["tags"] = new JArray(key);
            p["encounters"][Room]["units"].Single(u => (string)u["id"] == "warden")["ownerUnitId"] = "protagonist";
            var e = OpenHero(p); var cast = Fireball(e); Assert.IsTrue(e.PreviewCommand(cast).Legal);
            var b = e.Submit(cast); Assert.IsTrue(b.Accepted, b.Error);
            Assert.AreEqual(1, b.Events.Count(x => x.Kind == "SkillCast" && x.Detail == "skill.fireball"));
        }

        [Test] public void NegativeStatusDeltaTruncatesTowardZero()
        {
            var p = ChapterOneReplayTests.LoadPack().ToJson();
            p["statuses"]["Wet"]["values"] = JObject.Parse("{signed:{initial:0}}");
            p["skills"]["skill.fireball"]["steps"] = JArray.Parse("[{op:'applyStatus',target:'self',statusId:'Wet'},{op:'modifyStatusValue',target:'self',statusId:'Wet',name:'signed',delta:{t:'num',v:-1.75}}]");
            var e = OpenHero(p); var b = e.Submit(Fireball(e)); Assert.IsTrue(b.Accepted, b.Error);
            Assert.AreEqual(-1d, e.State.Unit("protagonist").ActiveStatuses.Single(s => s.Id == "Wet").Value("signed"));
        }

        [Test] public void RoundHonoursAdjacentDoublesAndRoundsMinusHalfToZero()
        {
            var round = JObject.Parse("{t:'call',fn:'round',args:[{t:'num',v:0}]}");
            double Round(double v) { round["args"][0]["v"] = v; return Expr.Number(round, null); }
            Assert.AreEqual(-1, Round(-.5000000000000001)); Assert.AreEqual(0, Round(.49999999999999994)); Assert.AreEqual(3, Round(2.5));
            Assert.AreEqual(0d, Round(-.5));
        }

        [Test] public void ShortCircuitSkipsOnlyTheUnevaluatedOperandAndNeverCoercesANumber()
        {
            var expr = JObject.Parse("{t:'bin',op:'&&',l:{t:'bool',v:false},r:{t:'num',v:1}}");
            Assert.IsFalse(Expr.Bool(expr, null)); expr["l"]["v"] = true;
            Assert.Throws<System.IO.InvalidDataException>(() => Expr.Bool(expr, null));
            expr["op"] = "||"; Assert.IsTrue(Expr.Bool(expr, null)); expr["l"]["v"] = false;
            Assert.Throws<System.IO.InvalidDataException>(() => Expr.Bool(expr, null));
        }

        sealed class Totals
        {
            public int Wins, Losses, Caps, Rounds, Steps, MaxStepsSeen, MaxRoundsSeen, Replays, Events, ReplayEvents, Moves, Casts, RejectedCasts, EarlyEnds, Hovers;
            public int MarkedLashDamageEvents;
            public readonly int[] RoundCounts = new int[MaxRounds + 1];
            public readonly int[] Spent = new int[2], Zero = new int[2], ZeroRound = new int[2], Dry = new int[2], DryRound = new int[2];
            public readonly Dictionary<string, (int attempts, double pct)> Hits = new Dictionary<string, (int, double)>();
            public readonly Dictionary<string, int> CastCounts = new Dictionary<string, int>();
            public readonly Dictionary<string, (int casts, double foeHp, double allyHp)> Impact = new Dictionary<string, (int, double, double)>();

            public void Observe(BattleState state, IReadOnlyList<BattleEvent> batch)
            {
                Events += batch.Count;
                for (int i = 0; i < batch.Count; i++) {
                    var x = batch[i];
                    if (x.Kind == "SkillCast") {
                        CastCounts.TryGetValue(x.Detail, out int count); CastCounts[x.Detail] = count + 1;
                        if (state.Unit(x.SourceId).FactionId == "Player") { Impact.TryGetValue(x.Detail, out var v); Impact[x.Detail] = (v.casts + 1, v.foeHp, v.allyHp); }
                    }
                    if (x.Kind == "Damage") {
                        int k = i;
                        while (batch[k].Kind != "SkillCast" && batch[k].Cause.HasValue) {
                            int parentIndex = batch[k].Cause.Value;
                            Assert.That(parentIndex, Is.InRange(0, k - 1), "Causal link must point backward within batch"); k = parentIndex;
                        }
                        if (x.Amount > 0 && x.Cause == k && batch[k].Kind == "SkillCast" && batch[k].Detail == "skill.corrosive_lash")
                            MarkedLashDamageEvents++; // Base attack damage is parented to Hit/Crit; only the conditional bonus is parented to SkillCast.
                        if (batch[k].Kind == "SkillCast" && state.Unit(batch[k].SourceId).FactionId == "Player") {
                            string skill = batch[k].Detail; var v = Impact[skill]; bool enemy = state.Unit(x.TargetId).FactionId == "Corrupted";
                            Impact[skill] = (v.casts, v.foeHp + (enemy ? x.Amount : 0), v.allyHp + (enemy ? 0 : x.Amount));
                        }
                    }
                    if (x.TargetId == null || x.SourceId == null) continue;
                    var u = state.Unit(x.TargetId);
                    if (u.FactionId != "Corrupted" || state.Unit(x.SourceId).FactionId != "Player") continue;
                    bool attempt = x.Kind == "Hit" || x.Kind == "Crit" || x.Kind == "Miss";
                    if (!x.Cause.HasValue) continue;
                    var parent = batch[x.Cause.Value];
                    bool direct = x.Kind == "Damage" && (parent.Kind == "Hit" || parent.Kind == "Crit");
                    if (!attempt && !direct) continue;
                    var cast = direct ? batch[parent.Cause.Value] : parent;
                    Assert.AreEqual("SkillCast", cast.Kind, "Direct-damage attribution");
                    string key = cast.Detail + "/" + u.Def.Id;
                    Hits.TryGetValue(key, out var row);
                    Hits[key] = (row.attempts + (attempt ? 1 : 0), row.pct + (direct ? 100 * x.Amount / u.MaxHP : 0));
                }
            }
        }

        static void Game(ChapterPack pack, int seed, Totals t)
        {
            var e = Start(pack, (uint)seed);
            var replay = seed % 8 == 0 ? Start(pack, (uint)seed) : null;
            var policy = new Random(3359 + seed); var hover = new Random(7283 + seed);
            var down = new HashSet<string>();
            var firstZero = new int[2]; var firstDry = new int[2];
            int calls = 0, rejected = 0, roundStart = 0, priorRound = 0;
            while (e.State.Winner == null && !(e.State.Round == MaxRounds && e.State.Phase == "End")) {
                Assert.Less(++calls, MaxSteps, "Match step budget");
                if (priorRound != e.State.Round) { priorRound = e.State.Round; roundStart = calls; }
                Assert.Less(calls - roundStart, 200, "No round progress");
                bool manual = e.AwaitingCommand;
                IBattleCommand cmd = null;
                bool couldCast = false;
                if (manual) {
                    var a = e.State.Unit(e.ActiveUnitId);
                    couldCast = a.Primary + a.Secondary > 0;
                    cmd = Choose(e, policy, rejected);
                    int count = hover.Next(5);
                    string beforeHover = replay != null && count > 0 ? ReplayState(e) : null;
                    for (int j = 0; j < count; j++) {
                        var p = e.PreviewCommand(j % 2 == 0 ? cmd : Choose(e, hover, 0));
                        if (!Finite(p.MoveCost) || p.Path.Any(v => !Finite(v))) Assert.Fail("Nonfinite preview");
                    }
                    if (beforeHover != null) Assert.AreEqual(beforeHover, ReplayState(e), "Hover changed state before Submit");
                    t.Hovers += count;
                }
                bool deliberatelyInvalid = cmd is CastSkillCommand cast && cast.TargetId == "absent";
                string beforeInvalid = deliberatelyInvalid && replay != null ? ReplayState(e) : null;
                StepResult b = manual ? e.Submit(cmd) : e.Advance();
                if (deliberatelyInvalid) Assert.IsFalse(b.Accepted, "Accepted an invalid cast");
                if (beforeInvalid != null) Assert.AreEqual(beforeInvalid, ReplayState(e), "Rejected cast mutated battle");
                if (!b.Accepted) {
                    Assert.IsTrue(manual && e.AwaitingCommand && e.ActiveUnitId == cmd.ActorId, "Rejection closed or transferred window");
                    Assert.IsEmpty(b.Events); rejected++;
                    if (cmd is CastSkillCommand) t.RejectedCasts++;
                } else {
                    rejected = 0;
                    if (cmd is MoveCommand) t.Moves++;
                    if (cmd is CastSkillCommand) t.Casts++;
                    if (cmd is EndTurnCommand && couldCast) t.EarlyEnds++;
                }
                CheckBatch(e, b, down);
                t.Observe(e.State, b.Events);
                if (replay != null) {
                    var other = manual ? replay.Submit(cmd) : replay.Advance();
                    Assert.AreEqual(b.Error, other.Error, "Rejected/accepted stream @" + calls);
                    Assert.AreEqual(b.Events.Count, other.Events.Count, "Batch length @" + calls);
                    for (int i = 0; i < b.Events.Count; i++)
                        if (!SameEvent(b.Events[i], other.Events[i])) Assert.Fail($"Batch {calls} event {i}: {Json(b.Events[i])} vs {Json(other.Events[i])}");
                    Assert.AreEqual(e.Window, replay.Window); Assert.AreEqual(e.ActiveUnitId, replay.ActiveUnitId); Assert.AreEqual(e.AwaitingCommand, replay.AwaitingCommand);
                    t.ReplayEvents += b.Events.Count;
                }
                for (int i = 0; i < Cores.Length; i++) {
                    int mp = e.State.Unit(Cores[i]).MP;
                    if (mp == 0 && firstZero[i] == 0) firstZero[i] = e.State.Round;
                    if (mp < 3 && firstDry[i] == 0) firstDry[i] = e.State.Round;
                }
            }
            if (replay != null) { Assert.AreEqual(ReplayState(e), ReplayState(replay), "Final SHA-256 and cursors"); t.Replays++; }
            if (e.State.Winner == "Player") t.Wins++;
            else if (e.State.Winner == "Defeat") { t.Losses++; UnityEngine.Debug.Log($"AUDIT defeat seed={seed} round={e.State.Round}"); }
            else { Assert.IsNull(e.State.Winner); Assert.AreEqual(MaxRounds, e.State.Round); t.Caps++; }
            t.RoundCounts[e.State.Round]++;
            t.Rounds += e.State.Round; t.Steps += calls; t.MaxStepsSeen = Math.Max(t.MaxStepsSeen, calls); t.MaxRoundsSeen = Math.Max(t.MaxRoundsSeen, e.State.Round);
            for (int i = 0; i < Cores.Length; i++) {
                t.Spent[i] += e.State.Unit(Cores[i]).MpSpent;
                if (firstZero[i] > 0) { t.Zero[i]++; t.ZeroRound[i] += firstZero[i]; }
                if (firstDry[i] > 0) { t.Dry[i]++; t.DryRound[i] += firstDry[i]; }
            }
        }

        [Test]
        public void ChapterOne240MatchesAnd30LiteralCommandReplays()
        {
            var pack = ChapterOneReplayTests.LoadPack(); var t = new Totals(); var failures = new List<string>();
            for (int seed = 0; seed < Games; seed++) {
                try { Game(pack, seed, t); }
                catch (Exception ex) { failures.Add("seed=" + seed + ": " + ex); }
            }
            var log = new StringBuilder();
            log.AppendLine($"AUDIT seeds=0..{Games-1} wins={t.Wins} defeats={t.Losses} roundCaps={t.Caps} failures={failures.Count} rounds={t.Rounds} maxRound={t.MaxRoundsSeen} steps={t.Steps} maxSteps={t.MaxStepsSeen} events={t.Events}");
            log.AppendLine($"markedLashDamageEvents={t.MarkedLashDamageEvents}");
            log.AppendLine("roundHistogram=" + string.Join(",", Enumerable.Range(0,t.RoundCounts.Length).Where(r=>t.RoundCounts[r]>0).Select(r=>r+":"+t.RoundCounts[r])));
            log.AppendLine($"replays={t.Replays} replayEvents={t.ReplayEvents} hovers={t.Hovers} moves={t.Moves} acceptedCasts={t.Casts} rejectedCasts={t.RejectedCasts} earlyEnds={t.EarlyEnds}");
            for (int i = 0; i < Cores.Length; i++) log.AppendLine($"{Cores[i]} spent={t.Spent[i]} firstZeroCount={t.Zero[i]} firstZeroRoundSum={t.ZeroRound[i]} firstBelow3Count={t.Dry[i]} firstBelow3RoundSum={t.DryRound[i]}");
            foreach (var pair in t.Hits.OrderBy(k => k.Key, StringComparer.Ordinal)) log.AppendLine($"{pair.Key} attempts={pair.Value.attempts} meanDirectNetHpPct=" + (pair.Value.pct / pair.Value.attempts).ToString("F3", CultureInfo.InvariantCulture));
            foreach (var pair in t.CastCounts.OrderBy(k => k.Key, StringComparer.Ordinal)) log.AppendLine($"{pair.Key} castsAllActors={pair.Value}");
            foreach (var pair in t.Impact.OrderBy(k => k.Key, StringComparer.Ordinal)) log.AppendLine($"{pair.Key} playerCasts={pair.Value.casts} sameBatchFoeHpLost={pair.Value.foeHp} sameBatchAllyHpLost={pair.Value.allyHp}");
            UnityEngine.Debug.Log(log.ToString());
            Assert.IsEmpty(failures, string.Join("\n", failures.Take(3)));
            Assert.Greater(t.MarkedLashDamageEvents, 0, "Spitter must cash in at least one real marked target");
            Assert.AreEqual(0, t.Caps, "A released encounter must finish rather than exhaust the round budget");
            Assert.Greater(t.RoundCounts[3] + t.RoundCounts[4], Games / 2, "Most release encounters should finish in three or four rounds");
            Assert.AreEqual(Games, t.Wins + t.Losses + t.Caps); Assert.AreEqual(30, t.Replays);
            Assert.Greater(t.Moves, 0); Assert.Greater(t.Casts, 0); Assert.Greater(t.RejectedCasts, 0); Assert.Greater(t.EarlyEnds, 0); Assert.Greater(t.Hovers, 0);
        }
    }
}
