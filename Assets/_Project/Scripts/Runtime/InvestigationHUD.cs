using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Birchfold
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class InvestigationHUD : MonoBehaviour
    {
        const string Hidden = "is-hidden";
        const int TotalClues = 5;
        readonly HashSet<string> investigated = new HashSet<string>(StringComparer.Ordinal);
        VisualElement root, stage, previousFocus;
        Label progress, hoverName, title, body;
        ScrollView scroll;
        Button closeButton;
        FontAsset systemFont;
        bool triedSystemFont;
        int closedFrame = -1;
        public bool IsOpen { get; private set; }

        void OnEnable()
        {
            var document = GetComponent<UIDocument>();
            root = document.panelSettings ? document.rootVisualElement?.Q("investigationHud") : null;
            stage = root?.Q("journalStage");
            progress = root?.Q<Label>("progressSeal");
            hoverName = root?.Q<Label>("hoverName");
            title = root?.Q<Label>("clueTitle");
            body = root?.Q<Label>("clueBody");
            scroll = root?.Q<ScrollView>("journalScroll");
            closeButton = root?.Q<Button>("closeCard");
            if (stage == null || progress == null || hoverName == null || title == null || body == null || scroll == null || closeButton == null)
            {
                Debug.LogError("调查 HUD 缺少界面元素：请给 UIDocument 指定 InvestigationHUD UXML 和 PanelSettings。", this);
                enabled = false;
                return;
            }
            ApplyFont();
            root.RemoveFromClassList(Hidden);
            stage.AddToClassList(Hidden);
            hoverName.AddToClassList(Hidden);
            closeButton.clicked += Close;
            UpdateProgress();
        }

        void ApplyFont()
        {
            if (!triedSystemFont)
            {
                triedSystemFont = true;
                foreach (var family in new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC", "SimHei", "SimSun" })
                {
                    var candidate = FontAsset.CreateFontAsset(family, "Regular", 48);
                    if (!candidate) continue;
                    if (candidate.TryAddCharacters("桦坡村调查进度：关闭")) { systemFont = candidate; break; }
                    Destroy(candidate);
                }
                if (!systemFont) Debug.LogWarning("未找到可用中文系统字体，已保留面板字体。请给 Panel Text Settings 配置简中 fallback。", this);
            }
            if (systemFont) root.Query<TextElement>().ForEach(text => text.style.unityFontDefinition = new StyleFontDefinition(systemFont));
        }

        public void Show(InteractableClue clue)
        {
            if (!clue || root?.panel == null || string.IsNullOrWhiteSpace(clue.Id)) return;
            if (!IsOpen) previousFocus = root.focusController?.focusedElement as VisualElement;
            IsOpen = true;
            hoverName.AddToClassList(Hidden);
            title.text = clue.DisplayName;
            body.text = clue.Body;
            if (investigated.Add(clue.Id)) UpdateProgress();
            stage.RemoveFromClassList(Hidden);
            scroll.scrollOffset = Vector2.zero;
            closeButton.Focus();
        }

        void UpdateProgress()
        {
            Debug.Assert(investigated.Count <= TotalClues, "调查点 ID 总数超过了五个。", this);
            progress.text = $"调查进度：{investigated.Count} / {TotalClues}";
        }

        string notice;
        float noticeUntil;

        internal void SetCombatHidden(bool hidden)
        {
            noticeUntil = 0;
            if (root != null) root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void FlashLock(string text, Vector2 screenPosition)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + 2.25f;
            SetHover(null, screenPosition);
        }

        public void SetHover(InteractableClue clue, Vector2 screenPosition, string action = null)
        {
            if (root?.panel == null) return;
            string label = Time.unscaledTime < noticeUntil ? notice : clue ? clue.DisplayName : action;
            bool show = !string.IsNullOrEmpty(label) && !BlocksWorldInput(screenPosition);
            hoverName.EnableInClassList(Hidden, !show);
            if (!show) return;
            hoverName.text = label;
            var p = root.WorldToLocal(PanelPoint(screenPosition));
            var size = root.contentRect.size;
            bool right = p.x < size.x / 2, below = p.y < size.y / 2;
            hoverName.style.left = right ? p.x + 14 : StyleKeyword.Auto;
            hoverName.style.right = right ? StyleKeyword.Auto : size.x - p.x + 14;
            hoverName.style.top = below ? p.y + 16 : StyleKeyword.Auto;
            hoverName.style.bottom = below ? StyleKeyword.Auto : size.y - p.y + 16;
        }

        // Input.mousePosition is bottom-left; runtime panels use top-left screen coordinates.
        Vector2 PanelPoint(Vector2 screenPosition) => RuntimePanelUtils.ScreenToPanel(root.panel,
            new Vector2(screenPosition.x, Screen.height - screenPosition.y));

        public bool BlocksWorldInput(Vector2 screenPosition) => root?.panel != null && root.style.display.value != DisplayStyle.None &&
            (IsOpen || Time.frameCount == closedFrame || progress.worldBound.Contains(PanelPoint(screenPosition)));

        void Update()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            if (IsOpen && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
#else
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
#endif
        }

        void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closedFrame = Time.frameCount;
            closeButton.Blur();
            stage.AddToClassList(Hidden);
            if (previousFocus?.panel != null) previousFocus.Focus();
            previousFocus = null;
        }

        void OnDisable()
        {
            Close();
            if (closeButton != null) closeButton.clicked -= Close;
            root?.AddToClassList(Hidden);
            root = null;
        }

        void OnDestroy() { if (systemFont) Destroy(systemFont); }
    }
}
