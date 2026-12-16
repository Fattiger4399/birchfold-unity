using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleHud
{
    public sealed class ClassSelectPreviewWindow : EditorWindow
    {
        ClassSelectView view;

        [MenuItem("Sin/UI/Class Select Preview")]
        static void Open()
        {
            var window = GetWindow<ClassSelectPreviewWindow>("四职业选择");
            window.minSize = new Vector2(800, 450);
            if (!window.docked)
            {
                var bounds = EditorGUIUtility.GetMainWindowPosition();
                float width = Mathf.Clamp(Mathf.Min(bounds.width, bounds.height * 16f / 9f) * .88f, 800, 1920);
                var size = new Vector2(width, width * 9f / 16f);
                window.position = new Rect(bounds.center - size / 2, size);
            }
            window.Focus();
        }

        public void CreateGUI()
        {
            Release();
            var font = BattleHudPreviewWindow.FindPreviewFont();
            if (font) rootVisualElement.style.unityFontDefinition = new StyleFontDefinition(font);
            view = new ClassSelectView(rootVisualElement);
            view.BattleRequested += ShowRequest;
        }

        void ShowRequest(string classId) => ShowNotification(new GUIContent("已请求开战　" + classId));
        void OnDisable() => Release();

        void Release()
        {
            view?.Dispose();
            view = null;
            rootVisualElement.style.unityFontDefinition = StyleKeyword.Null;
        }
    }
}
