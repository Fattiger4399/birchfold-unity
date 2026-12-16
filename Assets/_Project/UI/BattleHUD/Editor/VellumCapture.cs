using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Sin.BattleHud
{
    public static class VellumCapture
    {
        const string UI = "Assets/_Project/UI/";
        const string Output = UI + "VerificationRenders/";
        const string EditorArt = UI + "BattleHUD/Editor/";
        static Texture2D Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(EditorArt + name + ".png");

        [MenuItem("Sin/UI/Capture Arcane Vellum")]
        public static void Export()
        {
            Directory.CreateDirectory(Output);
            foreach (int width in new[] { 1920, 2560 }) Capture(width, width * 9 / 16);
        }

        internal static BattleHudSnapshot Fireball()
        {
            var hero = new TurnUnitViewData("protagonist", "守门人", HudFaction.Player, 4, 83, 100,
                Resources.Load<Texture2D>("ClassSelect/Portraits/Gatekeeper"));
            var order = new[] {
                hero, new TurnUnitViewData("warden", "守誓之灵", HudFaction.Soul, 3, 62, 78, Texture("PortraitOathSpirit")),
                new TurnUnitViewData("reaper", "失心农夫", HudFaction.Enemy, 2, 25, 36, Texture("PortraitReaper")),
                new TurnUnitViewData("spitter", "污液喷吐者", HudFaction.Enemy, 0, 42, 48, Texture("PortraitReaper")),
                new TurnUnitViewData("herbalist", "受惊采药人", HudFaction.Neutral, 0, 30, 30, Texture("PortraitHerbalist"))
            };
            var skills = OriginCatalog.All[0].Skills;
            var fire = new SkillSlotViewData("火球", "越过矮障，引燃落点的麦茬并施加灼烧。\n击中暗紫污液时，引爆相连的整片紫水。",
                5, 14, HudTrajectory.Arc, HudActionKind.Primary, surfaceTags: new[] { "引燃麦茬", "暗紫爆燃", "灼烧" });
            var statuses = new[] { new StatusViewData("lantern", "风灯庇护", 1, 0), new StatusViewData("guard", "誓约护盾", 1, 0),
                new StatusViewData("dash", "轻步", 1, 0) };
            return new BattleHudSnapshot(3, HudPhase.Fast, order, hero.Id, hero, 12, 21, 28, 1, 1, 1, 6, 8,
                statuses, new[] { skills[0], skills[1], fire, skills[3] }, 3, new PreviewTooltipData(86, "暗紫爆燃"));
        }

        // Stage art and fixture-only values absent from the combat snapshot.
        internal static void Stage(VisualElement root, Texture2D village)
        {
            var hud = root.Q("battleHudRoot");
            VisualElement Layer(Texture2D image, float x, float y, float w, float h, int index)
            {
                var e = new VisualElement { pickingMode = PickingMode.Ignore };
                e.style.position = Position.Absolute;
                e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
                e.style.backgroundImage = image;
                hud.Insert(index, e);
                return e;
            }
            Layer(village, -449, -272, 2784, 1566, 0);
            Layer(Texture("Shade"), 0, 0, 1920, 1080, 1);
            Layer(Texture("FieldCounters"), 630, 240, 900, 450, 2);
            hud.Q<Label>("targetName").text = "失心农夫   ·";
            int i = 0;
            float[] mp = { 75, 75, 50, 78, 100 };
            Vector2[] positions = { new(822,624), new(731,428), new(1146,510), new(1360,376), new(1428,642) };
            foreach (var row in hud.Query(className: "unit").ToList())
            {
                var blue = row.Q(className: "blue");
                blue.RemoveFromClassList("is-hidden");
                blue[0].style.width = Length.Percent(mp[i]);
                if (i == 3) row.Q<Image>().tintColor = new Color(.8f,.49f,1);
                var pos = positions[i++];
                var bars = Layer(null, pos.x - 38, pos.y - 124, 76, 18, 3);
                foreach (var track in row.Query(className: "thin").ToList())
                {
                    var bar = new VisualElement();
                    bar.AddToClassList("thin");
                    bar.style.width = 76;
                    bar.style.marginTop = 0;
                    bar.style.height = track == blue ? 4 : 6;
                    var fill = new VisualElement();
                    fill.AddToClassList(track == blue ? "mana" : "life");
                    fill.style.width = track[0].style.width;
                    bar.Add(fill);
                    bars.Add(bar);
                }
            }
            hud.Q("slowUnits").Q<Image>().tintColor = new Color(.8f,.49f,1);
            int[] quantities = { 3, 2, 2, 2, 1, 3 };
            i = 0;
            foreach (var b in hud.Query<Button>(className: "cell").ToList())
            {
                if (!b.name.StartsWith("Item_", StringComparison.Ordinal)) continue;
                var label = new Label(quantities[i++].ToString()) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("quantity");
                label.AddToClassList("roman");
                b.Add(label);
            }
        }

        static void Capture(int width, int height)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/Data/ExplorationPanel.asset"));
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var village = new Texture2D(2, 2);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                if (!village.LoadImage(File.ReadAllBytes("VerificationRenders/02_bg3_tactical_village.png"))) throw new InvalidDataException("Village");
                rt.Create();
                settings.targetTexture = rt;
                settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                settings.scale = width / 1920f;
                settings.clearColor = true;
                var go = new GameObject("Arcane Vellum") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(go, scene);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = settings;
                var root = doc.rootVisualElement;
                root.StretchToParentSize();
                using var view = new BattleHudView(root, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UI+"BattleHUD/BattleHud.uxml"));
                view.Render(Fireball());
                Stage(root, village);
                root.Q<Button>("skill3").Focus();
                for (int i = 0; i < 3; i++) ClassSelectCapture.Paint(root);
                if (root.Q<Label>("tooltipName").text != "火球" || root.Q("skillTooltip").worldBound.height <= 0)
                    throw new InvalidOperationException("Fireball tooltip missing");
                RenderTexture.active = rt;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);
                pixels.Apply();
                File.WriteAllBytes(Output + $"Unity_BattleHUD_ArcaneVellum_{width}x{height}.png", pixels.EncodeToPNG());
                Debug.Log($"Captured Vellum {width}x{height}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                RenderTexture.active = previous;
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(village);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(rt);
            }
        }
    }
}