using System;
using System.Collections.Generic;

namespace Sin.BattleCore
{
    public sealed class HostilityMatrix
    {
        readonly HashSet<(string,string)> pairs;
        public HostilityMatrix() => pairs = new HashSet<(string,string)>();
        HostilityMatrix(HostilityMatrix matrix) => pairs = new HashSet<(string,string)>(matrix.pairs);
        static (string,string) Pair(string a, string b) => string.CompareOrdinal(a,b) < 0 ? (a,b) : (b,a);
        public bool IsHostile(string a, string b) => pairs.Contains(Pair(a,b));
        public void Set(string a, string b, bool hostile)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b) || (hostile && a == b)) throw new ArgumentException("Invalid faction pair");
            if (hostile) pairs.Add(Pair(a,b)); else pairs.Remove(Pair(a,b));
        }
        internal HostilityMatrix Clone() => new HostilityMatrix(this);
        internal void Restore(HostilityMatrix before) { pairs.Clear(); pairs.UnionWith(before.pairs); }
    }
}
