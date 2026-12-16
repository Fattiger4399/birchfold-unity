using System;
using UnityEngine;

namespace Sin.BattleVfx.Chapter2
{
    public sealed class Chapter2Registry : ScriptableObject
    {
        // The generated prefab names are the case-sensitive contract IDs.
        public GameObject[] surfaces = Array.Empty<GameObject>();
        public GameObject[] spells = Array.Empty<GameObject>();

        public GameObject Surface(string id) => Array.Find(surfaces, p => p && p.name == id);
        public GameObject Spell(string key) => Array.Find(spells, p => p && p.name == key);
    }
}
