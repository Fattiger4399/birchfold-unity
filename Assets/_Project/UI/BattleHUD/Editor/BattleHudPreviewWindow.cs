using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Sin.BattleHud
{
    public sealed class BattleHudPreviewWindow : EditorWindow
    {
        const string Folder = "Assets/_Project/UI/BattleHUD/";
        static readonly string[] Cases = {
            "快段主角瞄准火球", "快段灵魂队友预览水龙+闪电感电", "慢段低蓝状态", "含护盾与多层灼烧"
        };
        static readonly string[] PortraitNames = { "PortraitGatekeeper", "PortraitOathSpirit", "PortraitReaper", "PortraitHerbalist" };
        readonly Texture2D[] portraits = new Texture2D[PortraitNames.Length];
        readonly Button[] buttons = new Button[Cases.Length];
        BattleHudView view;
        VisualElement host;
        Label note;
        FontAsset font;
        Texture2D village;
        BattleHudSnapshot snapshot;
        int sceneIndex, aimingSlot;

        [MenuItem("Sin/UI/Battle HUD Preview")]
        static void Open()
        {
            var window = GetWindow<BattleHudPreviewWindow>("战斗 HUD 预览");
            window.minSize = new Vector2(480, 530);
        }

        public void CreateGUI()
        {
            ReleaseView();
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "BattleHud.uxml");
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(Folder + "Editor/Preview.uss");
            if (!layout || !style)
            {
                rootVisualElement.Add(new HelpBox("预览缺少 BattleHud.uxml 或 Editor/Preview.uss，请确认资源已导入。", HelpBoxMessageType.Error));
                return;
            }
            for (int i = 0; i < portraits.Length; i++)
            {
                portraits[i] = i == 0
                    ? Resources.Load<Texture2D>("ClassSelect/Portraits/Gatekeeper")
                    : AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Editor/" + PortraitNames[i] + ".png");
                Debug.Assert(portraits[i], "缺少预览头像：" + PortraitNames[i]);
            }

            var page = new VisualElement();
            page.AddToClassList("bh-preview");
            page.styleSheets.Add(style);
            rootVisualElement.Add(page);
            var bar = new VisualElement();
            bar.AddToClassList("bh-preview-bar");
            page.Add(bar);
            for (int i = 0; i < Cases.Length; i++)
            {
                int index = i;
                buttons[i] = new Button(() => SelectCase(index)) { text = Cases[i] };
                buttons[i].AddToClassList("bh-preview-case");
                bar.Add(buttons[i]);
            }
            var narrow = new Toggle("窄幅 · 640");
            bar.Add(narrow);
            var stage = new VisualElement();
            stage.AddToClassList("bh-preview-stage");
            page.Add(stage);
            host = new VisualElement();
            host.AddToClassList("bh-preview-host");
            stage.Add(host);
            narrow.RegisterValueChangedCallback(e => {
                host.EnableInClassList("bh-preview-narrow", e.newValue);
                view.Focus();
            });
            note = new Label();
            note.AddToClassList("bh-preview-note");
            page.Add(note);

            view = new BattleHudView(host, layout);
            view.SkillRequested += OnSkill;
            view.EndRequested += OnEnd;
            stage.RegisterCallback<PointerDownEvent>(e => {
                Vector2 point = e.position;
                if (host.worldBound.Contains(point) && !view.IsPointerOverHud(point))
                    note.text = "已点击战场空白处，HUD 未拦截。";
            });
            font = FindPreviewFont();
            if (font) page.style.unityFontDefinition = new StyleFontDefinition(font);
            const string vista = "VerificationRenders/02_bg3_tactical_village.png";
            if (File.Exists(vista))
            {
                village = new Texture2D(2, 2);
                village.LoadImage(File.ReadAllBytes(vista));
            }
            SelectCase(0);
        }

        internal static FontAsset FindPreviewFont()
        {
            return AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/_Project/UI/Fonts/NotoSansSC-Regular.asset");
        }

        void SelectCase(int index)
        {
            sceneIndex = index;
            if (index == 0)
            {
                snapshot = VellumCapture.Fireball();
                aimingSlot = 3;
                view.Render(snapshot);
                if (village) host.style.backgroundImage = village;
                host.Q<Button>("skill3").Focus();
                note.text = Cases[index] + "　｜　1–4 选择技能，空格切换预设。";
                for (int i = 0; i < buttons.Length; i++) buttons[i].EnableInClassList("bh-preview-current", i == index);
                return;
            }
            aimingSlot = index == 1 ? 3 : 0;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].EnableInClassList("bh-preview-current", i == index);
            note.text = Cases[index] + "　｜　1–6 选择技能，再选取消瞄准；空格结束并切到下一例。";
            RenderMock();
            view.Focus();
        }

        void OnSkill(int slot)
        {
            Debug.Assert(slot >= 1 && slot <= 6, "技能请求必须是 1–6 号槽位。");
            if (slot < 1 || slot > snapshot.Skills.Count) return;
            var skill = snapshot.Skills[slot - 1];
            if (!skill.Available || skill.MpCost > snapshot.Mp) return;
            aimingSlot = slot == aimingSlot ? 0 : slot;
            note.text = aimingSlot == 0 ? "已取消瞄准。" : "预览技能：" + skill.Name;
            if (sceneIndex != 0) RenderMock();
            else
            {
                var s = VellumCapture.Fireball();
                snapshot = new BattleHudSnapshot(s.Round, s.Phase, s.TurnOrder, s.ActingUnitId, s.ControlledUnit, s.TempHp,
                    s.Mp, s.MaxMp, s.Primary, s.Secondary, s.Reaction, s.MoveMeters, s.MaxMoveMeters, s.Statuses, s.Skills,
                    aimingSlot, aimingSlot == 3 ? s.Preview : null);
                view.Render(snapshot);
            }
        }

        void OnEnd() => SelectCase((sceneIndex + 1) % Cases.Length);

        void RenderMock()
        {
            bool soulTurn = sceneIndex == 1, slow = sceneIndex == 2, shield = sceneIndex == 3;
            var hero = new TurnUnitViewData("protagonist", "守门人", HudFaction.Player, slow ? 0 : 4, shield ? 59 : 83, 100, portraits[0]);
            var soul = new TurnUnitViewData("warden", "守誓之灵", HudFaction.Soul, slow ? 0 : soulTurn ? 5 : 2, 62, 78, portraits[1]);
            var reaper = new TurnUnitViewData("reaper", "失心农夫", HudFaction.Enemy, slow ? 0 : 3, 25, 36, portraits[2]);
            var herbalist = new TurnUnitViewData("herbalist", "采药人", HudFaction.Neutral, slow ? 0 : 1, 30, 30, portraits[3]);
            var order = soulTurn ? new[] { soul, hero, reaper, herbalist } : new[] { hero, reaper, soul, herbalist };
            var actor = soulTurn ? soul : hero;
            int mp = slow ? 1 : soulTurn ? 15 : 21;
            var skills = new[] {
                new SkillSlotViewData("水龙", "沿直线铺设水道，击退目标并使其湿透。", 4, 12, HudTrajectory.Line),
                new SkillSlotViewData("火球", "抛射火球；引燃麦茬，或引爆成片的暗紫污液。", 5, 14, HudTrajectory.Arc, !soulTurn),
                new SkillSlotViewData("连锁闪电", "对水龙留下的水道放电，感电目标顺位降低。", 5, 12, HudTrajectory.Line),
                new SkillSlotViewData("挥击", "斩击近处目标，不消耗魔力。", 0, 2, HudTrajectory.Line),
                new SkillSlotViewData("污液抛投", "敌方专属：抛出一滩易燃的暗紫污液。", 2, 11, HudTrajectory.Arc, false),
                new SkillSlotViewData("守势", "原地架盾，准备抵挡攻击。", 0, 0, HudTrajectory.Line)
            };
            var statuses = shield ? new[] { new StatusViewData("盾", "护盾", 1, 2), new StatusViewData("火", "灼烧", 3, 2) }
                : soulTurn ? new[] { new StatusViewData("水", "湿透", 1, 2) } : System.Array.Empty<StatusViewData>();
            Debug.Assert(order[0].Id == actor.Id && (!soulTurn || soul.Order > hero.Order), "行动者应排在队首，灵魂变位需提升真实顺位。");
            Debug.Assert(skills.Length == 6 && (aimingSlot == 0 || skills[aimingSlot - 1].Available), "每个预设应有六槽且只能瞄准可用技能。");
            snapshot = new BattleHudSnapshot(slow || shield ? 2 : 1, slow ? HudPhase.Slow : HudPhase.Fast,
                order, actor.Id, actor, shield ? 14 : 0, mp, soulTurn ? 24 : 28,
                1, slow ? 0 : 1, shield ? 0 : 1, slow ? 1.5f : 6, 8, statuses, skills, aimingSlot, PreviewFor(aimingSlot));
            view.Render(snapshot);
        }

        static PreviewTooltipData PreviewFor(int slot)
        {
            switch (slot)
            {
                case 1: return new PreviewTooltipData(92, "铺设水道", "击退 2 米");
                case 2: return new PreviewTooltipData(84, "引燃麦茬", "暗紫爆燃 · 敌我不分");
                case 3: return new PreviewTooltipData(91, "水龙水道", "感电传导 · 顺位 -1");
                case 4: return new PreviewTooltipData(88);
                case 6: return new PreviewTooltipData(100, "自身护盾");
                default: return null;
            }
        }

        void OnDisable() => ReleaseView();

        void ReleaseView()
        {
            if (view != null)
            {
                view.SkillRequested -= OnSkill;
                view.EndRequested -= OnEnd;
                view.Dispose();
                view = null;
            }
            rootVisualElement.Clear();
            if (village) DestroyImmediate(village);
            village = null;
            font = null;
        }
    }
}