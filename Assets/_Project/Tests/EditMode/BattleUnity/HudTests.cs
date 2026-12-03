using System.IO;
using Sin.BattleCore;
using NUnit.Framework;
using Sin.BattleHud;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleUnity.Tests
{
    public sealed class BattleHudInputTests
    {
        [Test]
        public void PreviewShowsExactOverBudgetPolylineWithoutSpendingMeters()
        {
            var pack = PackLoader.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "chapter1_release.json")));
            var engine = new BattleEngine(pack, "encounter.harvest_creek", 0xC1EEC, new MathSpatialQuery());
            for (int i = 0; i < 40 && !engine.AwaitingCommand; i++) engine.Advance();
            Assert.That(engine.AwaitingCommand, Is.True);
            var unit = engine.State.Unit(engine.ActiveUnitId);
            double before = unit.MoveMeters;
            var end = unit.Position + new Vec3(before + 1, 0, 0);
            var preview = engine.PreviewCommand(new MoveCommand(unit.Id, end, engine.Window));
            Assert.That(preview.Legal, Is.False);
            Assert.That(preview.Path, Is.EqualTo(new[] { unit.Position, end }));
            Assert.That(preview.MoveCost, Is.EqualTo(before + 1).Within(.00001));
            Assert.That(unit.MoveMeters, Is.EqualTo(before));
        }

        [Test]
        public void ScaledRuntimePanelInterceptsEndButtonButNotBattlefield()
        {
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/Data/ExplorationPanel.asset"));
            var target = new RenderTexture(1280, 720, 0);
            settings.targetTexture = target;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = .8f;
            var go = new GameObject("Combat input panel test");
            try
            {
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = settings;
                doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/InvestigationHUD.uxml");
                var root = doc.rootVisualElement;
                Assert.That(root.Q("investigationHud"), Is.Not.Null);
                var host = new VisualElement(); root.Add(host); host.StretchToParentSize();
                using var hud = new BattleHudView(host, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/BattleHUD/BattleHud.uxml"), true);
                var hero = new TurnUnitViewData("hero", "Hero", HudFaction.Player, 2, 10, 10);
                hud.Render(new BattleHudSnapshot(1, HudPhase.Fast, new[] { hero }, hero.Id, hero, 0, 3, 3, 1, 1, 0, 4, 4, null, null));
                var panel = root.panel;
                panel.Pick(Vector2.zero); // Resolve styles and geometry before reading actual button bounds.
                var button = host.Q<Button>("endAction");
                Assert.That(button.worldBound.height, Is.GreaterThan(0));
                Vector2 ScreenPoint(Vector2 panelPoint) => new Vector2(panelPoint.x * settings.scale, Screen.height - panelPoint.y * settings.scale);
                var mouse = ScreenPoint(button.worldBound.center);
                Assert.That(hud.IsPointerOverHud(BattleCombatInput.PanelPoint(panel, mouse)), Is.True, "End action clicked through to the 3D world");
                Assert.That(hud.IsPointerOverHud(BattleCombatInput.PanelPoint(panel, ScreenPoint(host.worldBound.center))), Is.False, "The transparent host swallowed a battlefield click");
                Assert.That(root.Q("investigationHud"), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(target);
            }
        }
    }
}
