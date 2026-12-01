using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sin.BattleCore.Tests
{
    public class UnitStateTests
    {
        static JObject Seed() => ChapterOneReplayTests.LoadPack().ToJson();

        [Test]
        public void CoreAssemblyHasNoUnityOrEditorReferences()
        {
            Assert.That(typeof(BattleState).Assembly.GetReferencedAssemblies().Select(r=>r.Name), Has.None.StartsWith("Unity"));
        }

        [Test]
        public void DamageAndMpSpentSurviveChangingLimitsAndDoNotAliasOnClone()
        {
            var data=Seed();
            data["statuses"]["Burning"]["stats"]=new JObject { ["MAX_HP_PCT"]=20, ["MAX_MP"]=-4 };
            var pack=PackLoader.Parse(data.ToString());
            var state=new BattleState(pack,"encounter.harvest_creek"); var hero=state.Unit("protagonist");
            var baseHp=hero.MaxHP; var baseMp=hero.MaxMP;
            hero.Damage=7; hero.MpSpent=3;
            hero.Statuses.Add(new StatusInstance { Id="Burning", Values=new JObject { ["hp"]=2 } });
            hero.Statuses.Add(new StatusInstance { Id="Burning" });
            Assert.AreEqual((int)(baseHp*(1+.2+.2*(double)data["rules"]["statusDecay"]))-7,hero.HP);
            Assert.AreEqual(baseMp-8-3,hero.MP);
            var copy=state.Clone(); var other=copy.Unit(hero.Id);
            other.Statuses[0].Values["hp"]=0; other.Statuses.Clear(); other.Damage=0;
            Assert.AreEqual(2,hero.Statuses[0].Value("hp")); Assert.AreEqual(7,hero.Damage);
            Assert.AreEqual(baseHp,other.HP); Assert.AreEqual(baseMp-3,other.MP);
            data["units"][hero.Def.Id]["stats"]["MAX_HP"]=1; pack.ToJson()["units"][hero.Def.Id]["stats"]["MAX_HP"]=2;
            Assert.AreEqual(baseHp,other.MaxHP);
        }

        [Test]
        public void HostilityIsSymmetricAndCanChangeWithoutChangingControlOrOtherPairs()
        {
            var state=new BattleState(PackLoader.Parse(Seed().ToString()),"encounter.harvest_creek");
            var clone=state.Clone(); clone.Hostility.Set("Player","Villager",true);
            Assert.IsTrue(clone.Hostility.IsHostile("Villager","Player"));
            Assert.IsFalse(state.Hostility.IsHostile("Villager","Player"));
            Assert.IsFalse(clone.Hostility.IsHostile("Villager","Corrupted"));
            Assert.IsTrue(clone.Hostility.IsHostile("Corrupted","Player"));
            Assert.AreEqual(ControlMode.Manual,clone.Unit("warden").ControlMode);
        }
    }
}
