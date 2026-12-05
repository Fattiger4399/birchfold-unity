using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Sin.BattleHud
{
    public sealed class ClassSelectPreviewWindow : EditorWindow
    {
        ClassSelectView view;
        FontAsset font;

        [MenuItem("Sin/UI/Class Select Preview")]
        static void Open()
        {
            var window = GetWindow<ClassSelectPreviewWindow>("四职业选择");
            window.minSize = new Vector2(700, 520);
        }

        public void CreateGUI()
        {
            Release();
            font = BattleHudPreviewWindow.FindPreviewFont();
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
            if (font) DestroyImmediate(font);
        }
    }
}
