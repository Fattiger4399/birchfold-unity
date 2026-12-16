using NUnit.Framework;
using Sin.BattleCore;
using UnityEngine;

namespace Sin.BattleUnity.Tests
{
    public class BlackanvilBindingTests
    {
        [Test] public void ShippedRegistryResolvesTheRuntimePackKeys()
        {
            var bindings=Resources.Load<BlackanvilBattles>("Combat/BlackanvilBindings");
            Assert.That(bindings && bindings.presentation);
            var engine=BlackanvilBattles.Start(Blackanvil.Furnace,StartingOrigins.Default,7,new MathSpatialQuery(),new[]{Blackanvil.WhistleFlag});
            var skills=engine.State.Pack.ToJson()["skills"];
            foreach(var id in new[]{"wrath_anvil_slam","oil_flask_toss","quench_flood"}) {
                string key=(string)skills["skill."+id]["presentationId"];
                Assert.AreEqual("vfx."+id,key);
                Assert.IsNotNull(bindings.presentation.Spell(key));
            }
            foreach(var id in new[]{"ThinIce","LampOil","MoltenSlag","CinderAsh"})
                Assert.IsNotNull(bindings.presentation.Surface(id));
        }
    }
}
