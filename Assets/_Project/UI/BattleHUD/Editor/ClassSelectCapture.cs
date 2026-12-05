using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Sin.BattleHud
{
    public static class ClassSelectCapture
    {
        const string Output = "VerificationRenders/UI_ClassSelect";
        const string HudLayout = "Assets/_Project/UI/BattleHUD/BattleHud.uxml";

        [MenuItem("Sin/UI/Capture Class Select Verification")]
        public static void Export()
        {
            Directory.CreateDirectory(Output);
            var font = BattleHudPreviewWindow.FindPreviewFont();
            if (!font) throw new InvalidOperationException("需要可渲染简体中文的字体。");
            try
            {
                foreach (int width in new[] { 1920, 2560 }) CaptureSize(width, width * 9 / 16, font);
                Debug.Log("Class Select verification passed: " + Path.GetFullPath(Output));
            }
            finally { Object.DestroyImmediate(font); }
        }

        static void CaptureSize(int width, int height, FontAsset font)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/Data/ExplorationPanel.asset"));
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Texture2D backdrop = null;
            try
            {
                rt.Create();
                settings.targetTexture = rt;
                settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                settings.scale = width / 1440f;
                settings.clearColor = true;
                settings.colorClearValue = new Color(.09f, .12f, .12f, 1);
                var go = new GameObject("UI verification") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(go, scene);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = settings;
                var root = doc.rootVisualElement;
                root.StretchToParentSize();
                root.style.unityFontDefinition = new StyleFontDefinition(font);
                using (var view = new ClassSelectView(root))
                {
                    string requested = null;
                    view.BattleRequested += id => requested = id;
                    int[] slots = width == 1920 ? new[] { 3, 2, 3, 2 } : new[] { 4, 4, 2, 3 };
                    for (int i = 0; i < OriginCatalog.All.Count; i++)
                    {
                        var origin = OriginCatalog.All[i];
                        Submit(root.Q<Button>(origin.PortraitKey));
                        if (view.SelectedId != origin.Id || !root.Q<Image>("portrait").image)
                            throw new InvalidOperationException("Incomplete class selection: " + origin.Id);
                        for (int slot = 1; slot <= origin.Skills.Count; slot++)
                        {
                            root.Q<Button>("skill" + slot).Focus();
                            Paint(root, font);
                            RequireVisible(root.Q("confirmClass"), root.Q<ScrollView>("dossierScroll").contentViewport.worldBound);
                            RequireVisible(root.Q("skillDescription"), root.Q("skillTooltip").worldBound);
                            if (root.Q<Label>("skillName").text != origin.Skills[slot - 1].Name)
                                throw new InvalidOperationException($"Missing tooltip: {origin.Id}, slot {slot}");
                            if (slot == slots[i]) Save(rt, origin.PortraitKey);
                        }
                        requested = null;
                        Submit(root.Q<Button>("confirmClass"));
                        if (requested != origin.Id) throw new InvalidOperationException("Incorrect confirmation: " + requested);
                    }
                }

                const string vista = "VerificationRenders/02_bg3_tactical_village.png";
                if (File.Exists(vista))
                {
                    backdrop = new Texture2D(2, 2);
                    backdrop.LoadImage(File.ReadAllBytes(vista));
                    root.style.backgroundImage = new StyleBackground(backdrop);
                }
                using var hud = new BattleHudView(root, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudLayout));
                var hero = new TurnUnitViewData("hero", "守门人", HudFaction.Player, 1, 62, 100,
                    Resources.Load<Texture2D>("ClassSelect/Portraits/Gatekeeper"));
                var skill = new SkillSlotViewData("净水洒扫 · 北境旧誓的灰烬与寒水净化仪式",
                    OriginCatalog.All[3].Skills[1].Description, 4, 10, HudTrajectory.Line, HudActionKind.Primary,
                    surfaceTags: OriginCatalog.All[3].Skills[1].SurfaceTags);
                var statuses = new[] { new StatusViewData("水", "湿透", 2, 2), new StatusViewData("盾", "护盾", 2, 3),
                    new StatusViewData("火", "灼烧", 3, 2), new StatusViewData("污", "暗紫污痕", 4, 2) };
                hud.Render(new BattleHudSnapshot(3, HudPhase.Fast, new[] { hero }, hero.Id, hero, 14, 15, 28,
                    1, 1, 0, 6, 8, statuses, new[] { skill }, 1, new PreviewTooltipData(92, "冲刷稀释", "火水相消")));
                root.Q<Button>(className: "skill-slot").Focus();
                Paint(root, font);
                RequireVisible(root.Q("tooltipName"), root.Q("skillTooltip").worldBound);
                foreach (var chip in root.Q("statuses").Children()) RequireVisible(chip, root.Q("tacticalDock").worldBound);
                Save(rt, "BattleHUD_States");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                RenderTexture.active = previous;
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(rt);
                if (backdrop) Object.DestroyImmediate(backdrop);
            }
        }

        static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        static void RequireVisible(VisualElement item, Rect viewport)
        {
            Rect bounds = item.worldBound;
            if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < viewport.xMin - 1 || bounds.yMin < viewport.yMin - 1
                || bounds.xMax > viewport.xMax + 1 || bounds.yMax > viewport.yMax + 1)
                throw new InvalidOperationException($"{item.name} outside viewport: {bounds} / {viewport}");
        }

        static void Paint(VisualElement root, FontAsset font)
        {
            root.Query<TextElement>().ForEach(text => {
                text.style.unityFontDefinition = new StyleFontDefinition(font);
                if (!string.IsNullOrEmpty(text.text) && !font.TryAddCharacters(text.text))
                    throw new InvalidOperationException("Missing glyph in " + text.text);
            });
            var panel = root.panel;
            panel.Pick(Vector2.zero);
            // In Edit Mode there is no player render loop. Drive only this offscreen panel on 6000.0.
            var type = panel.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            type.GetMethod("Update", flags, null, Type.EmptyTypes, null).Invoke(panel, null);
            type.GetMethod("Repaint", flags, null, new[] { typeof(Event) }, null).Invoke(panel, new object[] { new Event { type = EventType.Repaint } });
            type.GetMethod("Render", flags, null, Type.EmptyTypes, null).Invoke(panel, null);
        }

        static void Save(RenderTexture rt, string name)
        {
            var pixels = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = rt;
                pixels.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(Output, $"{name}_{rt.width}x{rt.height}.png"), pixels.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(pixels); }
        }
    }
}
