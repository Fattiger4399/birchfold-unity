using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TextCore.Text;

namespace Sin.BattleHud.Tests
{
    public sealed class VellumTests
    {
        const string UI = "Assets/_Project/UI/";
        [Test]
        public void AllPaintingsResolveToManifestSources()
        {
            var art = Resources.Load<HudArt>("VellumArt");
            var expected = ScriptableObject.CreateInstance<HudArt>();
            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(UI + "Textures/Icons/icons_manifest.json"), expected);
                Assert.AreEqual(27, art.icons.Length);
                Assert.AreEqual(27, expected.icons.Select(i => i.id).Distinct().Count());
                foreach (var item in expected.icons)
                {
                    var icon = art.Find(item.id);
                    Assert.IsNotNull(icon, item.id);
                    Assert.IsTrue(icon.texture, item.id);
                    Assert.AreEqual(UI + item.path, AssetDatabase.GetAssetPath(icon.texture));
                    var imp = (TextureImporter)AssetImporter.GetAtPath(UI + item.path);
                    Assert.AreEqual(TextureImporterType.Sprite, imp.textureType);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed, imp.textureCompression);
                }
                foreach (var job in OriginCatalog.All)
                    foreach (var skill in job.Skills)
                        Assert.AreEqual(job.Id, art.Find(skill.Name).class_id);
            }
            finally { Object.DestroyImmediate(expected); }
        }

        [Test]
        public void TextCoreSourcesAndFallbacksArePackaged()
        {
            var paths = Directory.GetFiles(UI + "Fonts", "*.ttf");
            Assert.AreEqual(8, paths.Length);
            foreach (var file in paths)
            {
                var path = file.Replace('\\','/');
                var font = AssetDatabase.LoadAssetAtPath<FontAsset>(Path.ChangeExtension(path, ".asset"));
                Assert.IsTrue(font && font.atlasTexture && font.material);
                Assert.AreEqual(path, AssetDatabase.GetAssetPath(font.sourceFontFile));
                Assert.AreEqual(AtlasPopulationMode.Dynamic, font.atlasPopulationMode);
                if (path.Contains("Noto"))
                    Assert.IsTrue(font.TryAddCharacters("守门人桦坡村风灯庇护灰烬誓约麦茬净水洒扫暗紫爆燃ABC"));
                else Assert.IsTrue(font.fallbackFontAssetTable[0].name.StartsWith("Noto"));
            }
        }

        [Test]
        public void RuntimeAssemblyIsIndependentAndClassSelectUsesPackagedFaces()
        {
            var refs = typeof(BattleHudView).Assembly.GetReferencedAssemblies().Select(a => a.Name);
            CollectionAssert.DoesNotContain(refs, "Sin.BattleCore");
            CollectionAssert.DoesNotContain(refs, "Sin.BattleUnity");
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/Data/ExplorationPanel.asset"));
            var target = new RenderTexture(1920, 1080, 0);
            var go = new GameObject("Class fonts") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                settings.targetTexture = target;
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = settings;
                var root = doc.rootVisualElement;
                using var view = new ClassSelectView(root);
                foreach (var job in OriginCatalog.All)
                {
                    view.SelectClass(job.Id);
                    root.panel.Pick(Vector2.zero);
                    Assert.AreEqual("NotoSerifSC-SemiBold", root.Q("className").resolvedStyle.unityFontDefinition.fontAsset.name);
                    Assert.AreEqual("EBGaramond-SemiBold", root.Q("englishName").resolvedStyle.unityFontDefinition.fontAsset.name);
                    Assert.AreEqual("NotoSansSC-Regular", root.Q("passive").resolvedStyle.unityFontDefinition.fontAsset.name);
                    Assert.AreEqual("Inter-Medium", root.Q(className: "fact-cost").resolvedStyle.unityFontDefinition.fontAsset.name);
                    foreach (var label in root.Q("classSelect").Query<Label>().ToList())
                    {
                        if (string.IsNullOrEmpty(label.text)) continue;
                        var face = label.resolvedStyle.unityFontDefinition.fontAsset;
                        Assert.IsTrue(face && face.TryAddCharacters(label.text), label.text);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(target);
            }
        }

        [TestCase(1920,1080)]
        [TestCase(2560,1440)]
        public void LivePanelKeepsSlicesSlotRoutingAndLongChineseInBounds(int width, int height)
        {
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/Data/ExplorationPanel.asset"));
            var target = new RenderTexture(width, height, 0);
            var go = new GameObject("Vellum test") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                settings.targetTexture = target;
                settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                settings.scale = 1;
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = settings;
                var root = doc.rootVisualElement;
                using var view = new BattleHudView(root, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UI + "BattleHUD/BattleHud.uxml"));
                var requests = new List<int>();
                view.SkillRequested += requests.Add;
                var hero = new TurnUnitViewData("class.gatekeeper", "极长中文姓名守门人旧誓的见证者", HudFaction.Player, 3, 73, 100);
                var statuses = Enumerable.Range(1, 9).Select(i => new StatusViewData("水","极长状态名称测试", i, 2));
                var skills = OriginCatalog.All[0].Skills.ToList();
                skills.Add(new SkillSlotViewData("净水洒扫 · 北境旧誓的灰烬与寒水净化仪式", "测试描述", 1, 3, HudTrajectory.Line));
                skills.Add(new SkillSlotViewData("不可用", "", 4, 0, HudTrajectory.Line, false));
                view.Render(new BattleHudSnapshot(1, HudPhase.Fast, new[] { hero }, hero.Id, hero, 8, 21, 28, 1, 1, 0, 6, 8, statuses, skills));
                root.panel.Pick(Vector2.zero);
                root.Q<Button>("skill3").Focus();
                root.panel.Pick(Vector2.zero);
                Assert.AreEqual("火球", root.Q<Label>("tooltipName").text);
                Assert.AreEqual("Skill_Fireball", root.Q("tooltipIcon").style.backgroundImage.value.texture.name);
                Assert.AreEqual("skill.fireball", root.Q("skill3").style.backgroundImage.value.texture.name);
                foreach (string id in new[] { "shove", "jump", "inspect", "disengage", "bloom", "scroll" })
                {
                    var background = root.Q<Button>(id).resolvedStyle.backgroundImage;
                    Assert.IsTrue(background.texture || background.sprite, id);
                }
                Assert.AreEqual(6, root.Query<Button>(className: "skill-slot").ToList().Count);
                foreach (string id in new[] { "skill3", "skill6", "Act_Guard", "Item_LanternOil" })
                {
                    using var evt = NavigationSubmitEvent.GetPooled();
                    evt.target = root.Q<Button>(id);
                    root.Q<Button>(id).SendEvent(evt);
                }
                CollectionAssert.AreEqual(new[] { 3 }, requests);
                root.Q<Button>("skill5").Focus();
                root.panel.Pick(Vector2.zero);
                Assert.AreEqual(skills[4].Name, root.Q<Label>("tooltipName").text);
                foreach (var id in new[] { "hero", "actions", "skillTooltip", "map" })
                {
                    var panel = root.Q(id);
                    var style = panel.resolvedStyle;
                    int edge = id == "hero" || id == "actions" ? 92 : 82;
                    Assert.AreEqual(edge, style.unitySliceLeft);
                    Assert.AreEqual(edge, style.unitySliceRight);
                    Assert.AreEqual(edge, style.unitySliceTop);
                    Assert.AreEqual(edge, style.unitySliceBottom);
                    Assert.AreEqual(edge == 92 ? .609f : .707f, style.unitySliceScale, .001f);
                    var box = panel.worldBound;
                    Assert.Greater(box.width, 0);
                    Assert.IsTrue(box.xMin >= 0 && box.yMin >= 0 && box.xMax <= width && box.yMax <= height, id + box);
                }
                var tip = root.Q("skillTooltip").worldBound;
                Assert.Less(tip.yMax, root.Q("hero").worldBound.yMin);
                Assert.LessOrEqual(root.Q("tooltipName").worldBound.xMax, tip.xMax);
                Assert.LessOrEqual(root.Q("statuses").worldBound.xMax, root.Q("actions").worldBound.xMax);
                Assert.AreEqual("NotoSerifSC-SemiBold", root.Q("tooltipName").resolvedStyle.unityFontDefinition.fontAsset.name);
                Assert.IsFalse(view.IsPointerOverHud(root.worldBound.center));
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