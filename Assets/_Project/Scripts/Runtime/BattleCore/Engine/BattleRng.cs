using System;

namespace Sin.BattleCore
{
    internal sealed class BattleRng
    {
        internal uint State { get; private set; }
        internal BattleRng(uint seed) => State = seed;
        internal double Next()
        {
            unchecked {
                uint t = State += 0x6d2b79f5u;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        internal int Int(int n) => n > 0 ? (int)(Next() * n) : throw new ArgumentOutOfRangeException(nameof(n));
    }
}
