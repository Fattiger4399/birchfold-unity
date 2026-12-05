using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleHud.Tests
{
    public sealed class ClassSelectTests
    {
        [TestCase(0, "class.gatekeeper", "主行动,主行动,主行动,副行动", "0,4,5,5", "2,12,14,12")]
        [TestCase(1, "class.bailiff", "主行动,主行动,副行动,主行动", "0,3,3,4", "2,2,8,10")]
        [TestCase(2, "class.woodsman", "主行动,主行动,副行动,主行动", "0,3,3,4", "14,14,6,10")]
        [TestCase(3, "class.ash_penitent", "主行动,主行动,副行动,主行动", "0,4,3,5", "2,10,10,11")]
        public void ClassCardsConfirmOnlyTheSelectedIdAndShowAllFourTooltips(int index, string id,
            string actions, string mp, string ranges)
        {
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/Data/ExplorationPanel.asset"));
            var owner = new GameObject("Class Selection Test") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var doc = owner.AddComponent<UIDocument>();
                doc.panelSettings = settings;
                var root = doc.rootVisualElement;
                var requests = new List<string>();
                using (var view = new ClassSelectView(root))
                {
                    view.BattleRequested += requests.Add;
                    var origin = OriginCatalog.All[index];
                    Submit(root.Q<Button>(origin.PortraitKey));
                    Assert.That(view.SelectedId, Is.EqualTo(id));
                    Assert.That(root.Q<Image>("portrait").image.name, Is.EqualTo(origin.PortraitKey));
                    Assert.That(root.Q<Label>("passive").text, Is.EqualTo(origin.Passive));
                    for (int i = 0; i < 4; i++)
                    {
                        root.Q<Button>("skill" + (i + 1)).Focus();
                        var facts = root.Q("skillFacts").Query<Label>().ToList().Select(x => x.text).ToArray();
                        var skill = origin.Skills[i];
                        Assert.That(root.Q<Label>("skillDescription").text, Is.EqualTo(skill.Description));
                        CollectionAssert.IsSubsetOf(new[] { actions.Split(',')[i], mp.Split(',')[i] + " MP",
                            "射程 " + ranges.Split(',')[i] + " m" }, facts);
                        CollectionAssert.IsSubsetOf(skill.SurfaceTags, facts);
                    }
                    Assert.That(requests, Is.Empty);
                    Submit(root.Q<Button>("confirmClass"));
                    CollectionAssert.AreEqual(new[] { id }, requests);
                }
                Assert.That(root.Q("classSelect"), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(settings);
            }
        }

        static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        [Test]
        public void LegacySkillPreservesProducerNumbersAndResolvesKnownDisplayMetadata()
        {
            var skill = new SkillSlotViewData("连锁闪电", "调用方说明", 7, 10, HudTrajectory.Arc, false);
            Assert.That(skill.ActionKind, Is.EqualTo(HudActionKind.Secondary));
            Assert.That(skill.SurfaceTags, Does.Contain("水面传电"));
            Assert.That(skill.MpCost, Is.EqualTo(7));
            Assert.That(skill.RangeMeters, Is.EqualTo(10));
            Assert.That(skill.Available, Is.False);
            var unknown = new SkillSlotViewData("新技能", null, 0, 2, HudTrajectory.Line);
            Assert.That(unknown.ActionKind, Is.EqualTo(HudActionKind.Unspecified));
            Assert.That(unknown.Available, Is.True);
        }

        [Test]
        public void SnapshotRetainsImmutableExplicitSkillMetadata()
        {
            string[] tags = { "测试地表" };
            var skill = new SkillSlotViewData("水龙", "", 0, 1, HudTrajectory.Line, HudActionKind.Secondary, surfaceTags: tags);
            var hero = new TurnUnitViewData("hero", "主角", HudFaction.Player, 1, 10, 10);
            var slots = new[] { skill };
            var snapshot = new BattleHudSnapshot(1, HudPhase.Fast, null, hero.Id, hero, 0, 4, 4, 1, 1, 1, 8, 8, null, slots);
            tags[0] = "已替换";
            slots[0] = null;
            Assert.That(snapshot.Skills[0].SurfaceTags, Is.EqualTo(new[] { "测试地表" }));
            Assert.That(snapshot.Skills[0].ActionKind, Is.EqualTo(HudActionKind.Secondary));
        }
    }
}
