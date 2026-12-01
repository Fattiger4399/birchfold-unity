using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public sealed class ChapterOneReplayTests
    {
        internal const string EncounterId = "encounter.harvest_creek";
        internal static ChapterPack LoadPack()
        {
            const string file = "chapter1_release.json";
            var testDir = TestContext.CurrentContext.TestDirectory;
            var copy = Path.Combine(testDir, file);
            foreach (var start in new[] { Directory.GetCurrentDirectory(), testDir })
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    var path = Path.Combine(dir.FullName, "Assets", "StreamingAssets", file);
                    if (File.Exists(path)) { using var stream = File.OpenRead(path); return new PackLoader().Load(stream); }
                }
            using var copied = File.OpenRead(copy);
            return new PackLoader().Load(copied);
        }

        static BattleEngine Start(ChapterPack pack, uint seed) => new BattleEngine(pack, EncounterId, seed, new MathSpatialQuery());

        [Test]
        public void RealEncounterHasTwoManualCoresAndThreePresetEnemies()
        {
            var state = Start(LoadPack(), 17).State;
            Assert.That(state.Units.Where(u => u.ControlMode == ControlMode.Manual).Select(u => u.Id), Is.EquivalentTo(state.CoreUnitIds));
            Assert.That(state.CoreUnitIds.Count, Is.EqualTo(2));
            Assert.That(state.Units.Count(u => u.ControlMode == ControlMode.AIPreset && state.Hostility.IsHostile("Player", u.FactionId)), Is.EqualTo(3));
            Assert.That(state.Unit("farmer_a"), Is.Not.SameAs(state.Unit("farmer_b")));
            Assert.That(state.Unit("farmer_a").Def, Is.SameAs(state.Unit("farmer_b").Def));
            Assert.That(state.Pack.Units.Count, Is.EqualTo(4));
            Assert.That(state.Pack.ToJson()["skills"].Children<JProperty>().Select(p => p.Name), Is.EquivalentTo(new[] {
                "skill.strike", "skill.water_dragon", "skill.fireball", "skill.chain_lightning", "skill.purple_toss", "skill.corrosive_lash" }));
            Assert.AreEqual(43, state.Unit("farmer_a").MaxHP); Assert.AreEqual(50, state.Unit("spitter").MaxHP);
            var chain = state.Pack.Skills["skill.chain_lightning"];
            Assert.AreEqual("secondary", (string)chain["actionKind"]); Assert.AreEqual(5, (int)chain["mpCost"]); Assert.AreEqual(1, (int)chain["bounces"]);
            var water = state.Surfaces.Nodes.Where(n => n.Kind == SurfaceKind.Water && n.IsStatic).OrderBy(n => n.Shape.A.X).ToArray();
            Assert.That(water.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(water.All(x => x.Shape.Radius >= 2.5 && x.Shape.Radius <= 3.5), Is.True);
            for (int i = 1; i < water.Length; ++i) Assert.That(water[i-1].Shape.Intersects(water[i].Shape), Is.True);
        }

        [Test]
        public void FullChapterBattleYieldsIdenticalBatchesWithAndWithoutAimHover()
        {
            var pack = LoadPack();
            var expected = Play(pack, false);
            Assert.That(Play(pack, true), Is.EqualTo(expected));
        }

        static List<string> Play(ChapterPack pack, bool hover)
        {
            var engine = Start(pack, 0xC1EECu);
            var trace = new List<string>();
            var manualCasters = new HashSet<string>();
            for (int n = 0; n < 400 && engine.State.Winner == null; ++n)
            {
                StepResult result;
                if (!engine.AwaitingCommand) result = engine.Advance();
                else
                {
                    var actor = engine.State.Unit(engine.ActiveUnitId);
                    result = null;
                    foreach (var command in Candidates(engine, actor))
                    {
                        if (hover)
                        {
                            string before = Snapshot(engine);
                            var first = JsonConvert.SerializeObject(engine.PreviewCommand(command));
                            Assert.That(JsonConvert.SerializeObject(engine.PreviewCommand(command)), Is.EqualTo(first));
                            Assert.That(Snapshot(engine), Is.EqualTo(before), "Hover changed the live battle.");
                        }
                        result = engine.Submit(command);
                        if (!result.Accepted) continue;
                        if (command is CastSkillCommand) manualCasters.Add(actor.Id);
                        break;
                    }
                }
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Accepted, Is.True, result.Error);
                trace.Add(JsonConvert.SerializeObject(result.Events) + "\n" + Snapshot(engine));
            }
            Assert.That(engine.State.Winner, Is.EqualTo("Player"), "Battle did not reach victory within 400 engine calls.");
            Assert.That(manualCasters, Is.EquivalentTo(new[] { "protagonist", "warden" }));
            Assert.That(engine.State.Unit("spitter").MpSpent, Is.GreaterThan(0), "The real ranged preset must have taken an action.");
            Assert.That(engine.State.Units.Where(u => u.FactionId == "Corrupted").Any(u => u.Alive && !u.Dying), Is.False);
            return trace;
        }

        static IEnumerable<IBattleCommand> Candidates(BattleEngine engine, UnitState actor)
        {
            var foes = engine.State.Units.Where(u => u.Alive && !u.Dying && engine.State.Hostility.IsHostile(actor.FactionId, u.FactionId))
                .OrderBy(u => Vec3.DistanceXZ(actor.Position, u.Position)).ThenBy(u => u.Id, StringComparer.Ordinal).ToArray();
            foreach (var skill in new[] { "skill.water_dragon", "skill.chain_lightning", "skill.fireball", "skill.strike" })
                foreach (var foe in foes)
                    yield return new CastSkillCommand(actor.Id, skill, foe.Position, engine.Window, foe.Id);
            yield return new EndTurnCommand(actor.Id, engine.Window);
        }

        static string Snapshot(BattleEngine e) => JsonConvert.SerializeObject(new {
            e.Window, e.AwaitingCommand, e.ActiveUnitId, e.State.Round, e.State.Phase, e.State.Winner,
            units = e.State.Units.Select(u => new { u.Id, u.Position, u.HP, u.MP, u.Damage, u.MpSpent, u.Alive, u.Dying,
                u.Initiative, u.Order, u.Primary, u.Secondary, u.Reaction, u.MoveMeters, u.ActiveStatuses }),
            surfaces = e.State.Surfaces.Nodes
        });

        [Test]
        public void GeometricPreviewDoesNotDiscloseWhichSeedWillMissOrCrit()
        {
            var pack = LoadPack().ToJson();
            // Give the first manual unit the first slot so geometry is identical before any random attack.
            var stats = pack["units"]["hero.protagonist"]["stats"];
            stats["INITIATIVE"] = 50;
            stats["HIT_CHANCE"] = 0.5;
            stats["CRIT_CHANCE"] = 0.5;
            var testPack = PackLoader.Parse(pack.ToString());
            string expectedPreview = null;
            var outcomes = new HashSet<string>();
            for (uint seed = 1; seed <= 48; ++seed)
            {
                var e = Start(testPack, seed);
                for (int tick = 0; tick < 12 && !e.AwaitingCommand; ++tick) e.Advance();
                Assert.That(e.ActiveUnitId, Is.EqualTo("protagonist"));
                var target = e.State.Unit("farmer_a");
                var cast = new CastSkillCommand(e.ActiveUnitId, "skill.water_dragon", target.Position, e.Window, target.Id);
                var preview = e.PreviewCommand(cast);
                Assert.That(preview.Legal, Is.True, preview.Error);
                Assert.That(preview.Targets, Does.Contain(target.Id));
                string encoded = JsonConvert.SerializeObject(preview);
                expectedPreview ??= encoded;
                Assert.That(encoded, Is.EqualTo(expectedPreview), "Seed-specific outcomes must not be part of the preview.");
                var executed = e.Submit(cast);
                Assert.That(executed.Accepted, Is.True);
                var kinds = executed.Events.Where(x => x.TargetId == target.Id).Select(x => x.Kind).ToArray();
                string outcome = kinds.Contains("Crit") ? "crit" : kinds.Contains("Miss") ? "miss" : "hit";
                Assert.That(target.Damage > 0, Is.EqualTo(outcome != "miss"));
                outcomes.Add(outcome);
            }
            Assert.That(outcomes, Is.EquivalentTo(new[] { "miss", "hit", "crit" }));
        }
    }
}
