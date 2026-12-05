using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleHud
{
    /// <summary>Mount in a dedicated, sized host. Render snapshots on change, not from Update.</summary>
    public sealed class BattleHudView : IDisposable
    {
        const string Hidden = "is-hidden";
        readonly VisualElement host, tree, root, turnBar, dock, tooltip, banner;
        readonly ScrollView turnCards;
        readonly PickingMode originalPicking;
        readonly Button endAction;
        readonly Button[] buttons = new Button[BattleHudSnapshot.SlotCount];
        readonly HashSet<KeyCode> heldKeys = new HashSet<KeyCode>();
        BattleHudSnapshot state;
        int hovered, focused;
        bool disposed;

        public event Action<int> SkillRequested;
        public event Action EndRequested;

        public BattleHudView(VisualElement host, VisualTreeAsset layout, bool useGlobalHotkeys = false)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            if (!layout) throw new ArgumentNullException(nameof(layout));
            originalPicking = host.pickingMode;
            tree = layout.Instantiate();
            tree.pickingMode = PickingMode.Ignore;
            tree.StretchToParentSize();
            root = tree.Q("battleHudRoot") ?? throw new ArgumentException("Missing #battleHudRoot.", nameof(layout));
            turnBar = Get<VisualElement>("turnOrderBar");
            turnCards = Get<ScrollView>("turnCards");
            dock = Get<VisualElement>("tacticalDock");
            tooltip = Get<VisualElement>("skillTooltip");
            banner = Get<VisualElement>("reactionBanner");
            endAction = Get<Button>("endAction");
            endAction.clicked += () => EndRequested?.Invoke();
            var slots = Get<VisualElement>("skillSlots");
            for (int i = 0; i < buttons.Length; i++) AddSlot(slots, i + 1);
            root.focusable = true;
            if (!useGlobalHotkeys) root.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            else
            {
                root.RegisterCallback<KeyDownEvent>(evt => { if (evt.keyCode == KeyCode.Space) evt.StopImmediatePropagation(); }, TrickleDown.TrickleDown);
                // The legacy Submit axis includes Space; do not also activate the focused button.
                root.RegisterCallback<NavigationSubmitEvent>(evt => { if (Input.GetKey(KeyCode.Space)) evt.StopImmediatePropagation(); }, TrickleDown.TrickleDown);
            }
            root.RegisterCallback<KeyUpEvent>(e => heldKeys.Remove(e.keyCode), TrickleDown.TrickleDown);
            root.RegisterCallback<FocusOutEvent>(e =>
            {
                if (!(e.relatedTarget is VisualElement next) || (next != root && !root.Contains(next))) heldKeys.Clear();
            });
            root.RegisterCallback<GeometryChangedEvent>(e =>
            {
                root.EnableInClassList("compact", e.newRect.width < 960);
                root.EnableInClassList("narrow", e.newRect.width < 660);
            });
            root.AddToClassList(Hidden);
            host.pickingMode = PickingMode.Ignore;
            host.Add(tree);
        }

        public void Focus() => root.Focus();

        public void AimReadout(string message, Vector2 panelPoint)
        {
            var label = Get<Label>("aimReadout");
            label.EnableInClassList(Hidden, string.IsNullOrEmpty(message));
            if (string.IsNullOrEmpty(message)) return;
            label.text = message;
            var p = root.WorldToLocal(panelPoint);
            label.style.left = Mathf.Clamp(p.x + 12, 0, Mathf.Max(0, root.contentRect.width - 165));
            label.style.top = Mathf.Clamp(p.y + 15, 0, Mathf.Max(0, root.contentRect.height - 28));
        }

        // Takes panel coordinates (top-left origin), not Input.mousePosition or root-local coordinates.
        public bool IsPointerOverHud(Vector2 panelPos)
        {
            var hit = root.panel?.Pick(panelPos);
            return hit != null && (hit == dock || dock.Contains(hit) || hit == turnBar || turnBar.Contains(hit));
        }

        public void Render(BattleHudSnapshot snapshot)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BattleHudView));
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            bool revealActor = state == null || state.ActingUnitId != snapshot.ActingUnitId;
            state = snapshot;
            root.RemoveFromClassList(Hidden);
            bool fast = state.Phase == HudPhase.Fast;
            Text("roundNumber", $"回合 {state.Round:00}");
            Text("phaseTag", fast ? "[快速阶段]" : "[慢速阶段]");
            Get<Label>("phaseTag").EnableInClassList("slow", !fast);
            endAction.text = fast ? "结束本次顺位 [Space]" : "结束回合 [Space]";
            RenderTurns(revealActor);
            RenderUnit();
            RenderActions();
            RenderTooltip();
            RenderPreview(state.Preview);
        }

        public void RenderPreview(PreviewTooltipData preview)
        {
            var tags = Get<VisualElement>("reactionTags");
            tags.Clear();
            bool showPreview = state != null && state.AimingSlot != 0 && CanRequest(state.AimingSlot) && preview != null;
            banner.EnableInClassList(Hidden, !showPreview);
            if (showPreview)
            {
                Text("hitChance", $"预计命中 {preview.HitPercent}%");
                foreach (var tag in preview.ReactionTags) tags.Add(Caption($"[{tag}]", "reaction-tag"));
            }
        }

        void RenderTurns(bool revealActor)
        {
            turnCards.Clear();
            foreach (var unit in state.TurnOrder)
            {
                var card = Element("turn-card");
                card.AddToClassList(FactionClass(unit.Faction));
                bool acting = unit.Id == state.ActingUnitId;
                card.EnableInClassList("acting", acting);
                var portrait = new Image { pickingMode = PickingMode.Ignore };
                portrait.AddToClassList("turn-portrait");
                var fallback = Caption("", "portrait-fallback");
                SetPortrait(unit, portrait, fallback);
                card.Add(portrait);
                card.Add(fallback);
                card.Add(Caption(unit.Order.ToString(), "order-badge"));
                card.Add(Caption(unit.Name, "card-name"));
                var track = Element("track");
                var hp = Element("hp-fill");
                Fill(hp, unit.Hp, unit.MaxHp);
                track.Add(hp);
                card.Add(track);
                if (acting && revealActor) card.RegisterCallback<GeometryChangedEvent>(RevealCard);
                turnCards.Add(card);
            }
        }

        void RevealCard(GeometryChangedEvent evt)
        {
            var card = (VisualElement)evt.currentTarget;
            card.UnregisterCallback<GeometryChangedEvent>(RevealCard);
            if (card.parent == turnCards.contentContainer) turnCards.ScrollTo(card);
        }

        void RenderUnit()
        {
            var unit = state.ControlledUnit;
            Text("unitName", unit.Name);
            Text("factionName", unit.Faction switch
            {
                HudFaction.Player => "玩家本尊", HudFaction.Soul => "灵魂队友", HudFaction.Enemy => "腐化敌方", _ => "中立单位"
            });
            var frame = Get<VisualElement>("portraitFrame");
            foreach (HudFaction faction in Enum.GetValues(typeof(HudFaction)))
                frame.EnableInClassList(FactionClass(faction), unit.Faction == faction);
            SetPortrait(unit, Get<Image>("unitPortrait"), Get<Label>("portraitFallback"));
            string shield = state.TempHp > 0 ? $"  +{state.TempHp} 盾" : "";
            Text("hpValue", $"{unit.Hp}/{unit.MaxHp}{shield}");
            Text("mpValue", $"{state.Mp}/{state.MaxMp}");
            // Keep the entire shield visible even when base HP is full.
            float capacity = Mathf.Max(unit.MaxHp, (float)unit.Hp + state.TempHp);
            Fill(Get<VisualElement>("hpFill"), unit.Hp, capacity);
            Fill(Get<VisualElement>("shieldFill"), state.TempHp, capacity);
            Fill(Get<VisualElement>("mpFill"), state.Mp, state.MaxMp);
            var statuses = Get<VisualElement>("statuses");
            statuses.Clear();
            foreach (var status in state.Statuses)
            {
                var chip = Element("status-chip");
                chip.Add(Caption(status.Icon, "status-icon"));
                chip.Add(Caption($"{status.Name} ×{status.Stacks} · {status.RemainingTurns}回合", "status-detail"));
                statuses.Add(chip);
            }
        }

        void RenderActions()
        {
            Points("primaryValue", "主要", state.Primary);
            Points("secondaryValue", "次要", state.Secondary);
            Points("reactionValue", "反应", state.Reaction);
            Text("moveValue", $"移动 {state.MoveMeters:0.0#}/{state.MaxMoveMeters:0.0#} m");
            Fill(Get<VisualElement>("moveFill"), state.MoveMeters, state.MaxMoveMeters);
            for (int i = 0; i < buttons.Length; i++)
            {
                int slot = i + 1;
                var skill = Skill(slot);
                var button = buttons[i];
                bool enabled = CanRequest(slot);
                button.SetEnabled(enabled);
                button.parent.focusable = !enabled && skill != null;
                button.EnableInClassList("unavailable", !enabled);
                button.EnableInClassList("aiming", enabled && slot == state.AimingSlot);
                button.Q<Label>(className: "slot-name").text = skill?.Name ?? "空槽";
                button.Q<Label>(className: "slot-cost").text = skill == null ? "—" : $"{skill.MpCost} MP";
                var badge = button.Q<Label>(className: "slot-action");
                bool known = skill != null && skill.ActionKind != HudActionKind.Unspecified;
                badge.EnableInClassList(Hidden, !known);
                badge.EnableInClassList("fact-secondary", known && skill.ActionKind == HudActionKind.Secondary);
                badge.text = known ? SkillFacts.ActionName(skill.ActionKind) : "";
            }
        }

        void Points(string id, string label, int value)
        {
            var field = Get<Label>(id);
            field.text = $"{label}  {value}";
            field.EnableInClassList("spent", value == 0);
        }

        void AddSlot(VisualElement row, int slot)
        {
            // The enabled shell still receives hover/focus when a skill is unaffordable.
            var shell = new VisualElement { pickingMode = PickingMode.Position };
            shell.AddToClassList("skill-shell");
            var button = new Button(() => Request(slot)) { pickingMode = PickingMode.Position };
            button.AddToClassList("skill-slot");
            var heading = Element("slot-heading");
            heading.Add(Caption(slot.ToString(), "slot-key"));
            var badge = Caption("", "slot-action");
            badge.AddToClassList("fact-action");
            heading.Add(badge);
            button.Add(heading);
            button.Add(Caption("", "slot-name"));
            button.Add(Caption("", "slot-cost"));
            shell.RegisterCallback<PointerEnterEvent>(_ => { hovered = slot; RenderTooltip(); });
            shell.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == slot) hovered = 0; RenderTooltip(); });
            shell.RegisterCallback<FocusInEvent>(_ => { focused = slot; RenderTooltip(); });
            shell.RegisterCallback<FocusOutEvent>(_ => { if (focused == slot) focused = 0; RenderTooltip(); });
            shell.Add(button);
            row.Add(shell);
            buttons[slot - 1] = button;
        }

        void RenderTooltip()
        {
            var skill = Skill(hovered != 0 ? hovered : focused);
            tooltip.EnableInClassList(Hidden, skill == null);
            if (skill == null) return;
            string reason = !skill.Available ? " · 不可用" : skill.MpCost > state.Mp ? " · 蓝量不足" : "";
            Text("tooltipName", skill.Name + reason);
            Text("tooltipDescription", skill.Description);
            SkillFacts.Render(Get<VisualElement>("tooltipFacts"), skill);
            Text("tooltipStats", skill.Trajectory == HudTrajectory.Line ? "直线轨迹" : "抛物线轨迹");
        }

        void OnKey(KeyDownEvent evt)
        {
            if (state == null || evt.altKey || evt.ctrlKey || evt.commandKey || evt.shiftKey) return;
            int slot = (int)evt.keyCode - (int)KeyCode.Alpha0;
            if (slot < 1 || slot > buttons.Length) slot = (int)evt.keyCode - (int)KeyCode.Keypad0;
            bool end = evt.keyCode == KeyCode.Space;
            if (!end && (slot < 1 || slot > buttons.Length)) return;
            evt.StopImmediatePropagation();
            if (!heldKeys.Add(evt.keyCode)) return;
            if (end) EndRequested?.Invoke(); else Request(slot);
        }

        SkillSlotViewData Skill(int slot) => state != null && slot > 0 && slot <= state.Skills.Count ? state.Skills[slot - 1] : null;
        bool CanRequest(int slot) => Skill(slot) is SkillSlotViewData skill && skill.Available && skill.MpCost <= state.Mp;
        void Request(int slot) { if (CanRequest(slot)) SkillRequested?.Invoke(slot); }

        T Get<T>(string id) where T : VisualElement => root.Q<T>(id) ?? throw new InvalidOperationException($"Missing HUD {typeof(T).Name}: #{id}");
        void Text(string id, string value) => Get<Label>(id).text = value;
        static void Fill(VisualElement bar, float value, float max) => bar.style.width = Length.Percent(max > 0 ? 100f * (value / max) : 0f);
        static string FactionClass(HudFaction faction) => faction switch
        {
            HudFaction.Player => "faction-player", HudFaction.Soul => "faction-soul", HudFaction.Enemy => "faction-enemy", _ => "faction-neutral"
        };
        static void SetPortrait(TurnUnitViewData unit, Image image, Label fallback)
        {
            image.image = unit.Portrait;
            image.scaleMode = ScaleMode.ScaleToFit;
            fallback.text = unit.Portrait || unit.Name.Length == 0 ? "" : StringInfo.GetNextTextElement(unit.Name);
            fallback.EnableInClassList(Hidden, unit.Portrait != null);
        }
        static VisualElement Element(string css)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(css);
            return element;
        }
        static Label Caption(string text, string css)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(css);
            return label;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            tree.RemoveFromHierarchy();
            host.pickingMode = originalPicking;
            SkillRequested = null;
            EndRequested = null;
        }
    }
}
