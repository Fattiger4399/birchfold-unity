using System;
using UnityEngine;

namespace Sin.BattleHud
{
    public sealed class HudArt : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id, name_zh, name_en, category, path, class_id;
            public Texture2D texture;
        }

        public Entry[] icons;
        public Entry Find(string key)
        {
            foreach (var icon in icons)
                if (icon.id == key || icon.name_zh == key || icon.name_en == key) return icon;
            return null;
        }
    }
}