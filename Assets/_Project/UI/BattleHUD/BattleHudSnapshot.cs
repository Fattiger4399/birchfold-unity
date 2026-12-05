using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sin.BattleHud
{
    public enum HudPhase { Fast, Slow }
    public enum HudFaction { Player, Soul, Enemy, Neutral }
    public enum HudTrajectory { Line, Arc }
    public enum HudActionKind { Unspecified, Primary, Secondary }

    public sealed class TurnUnitViewData
    {
        public string Id { get; }
        public string Name { get; }
        public HudFaction Faction { get; }
        public int Order { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public Texture2D Portrait { get; }

        public TurnUnitViewData(string id, string name, HudFaction faction, int order, int hp, int maxHp, Texture2D portrait = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Expected a stable unit ID.", nameof(id));
            if (hp < 0 || hp > maxHp) throw new ArgumentOutOfRangeException(nameof(hp));
            Id = id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Faction = faction;
            Order = order;
            Hp = hp;
            MaxHp = maxHp;
            Portrait = portrait;
        }
    }

    public sealed class SkillSlotViewData
    {
        public string Name { get; }
        public string Description { get; }
        public int MpCost { get; }
        public float RangeMeters { get; }
        public HudTrajectory Trajectory { get; }
        public bool Available { get; }
        public HudActionKind ActionKind { get; }
        public IReadOnlyList<string> SurfaceTags { get; }

        public SkillSlotViewData(string name, string description, int mpCost, float rangeMeters, HudTrajectory trajectory, bool available = true)
            : this(name, description, mpCost, rangeMeters, trajectory, HudActionKind.Unspecified, available)
        {
            var known = OriginCatalog.FindSkill(name);
            if (known == null) return;
            ActionKind = known.ActionKind;
            SurfaceTags = known.SurfaceTags;
        }

        public SkillSlotViewData(string name, string description, int mpCost, float rangeMeters, HudTrajectory trajectory,
            HudActionKind actionKind, bool available = true, IEnumerable<string> surfaceTags = null)
        {
            if (mpCost < 0) throw new ArgumentOutOfRangeException(nameof(mpCost));
            if (!(rangeMeters >= 0) || float.IsInfinity(rangeMeters)) throw new ArgumentOutOfRangeException(nameof(rangeMeters));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Description = description ?? string.Empty;
            MpCost = mpCost;
            RangeMeters = rangeMeters;
            Trajectory = trajectory;
            Available = available;
            ActionKind = actionKind;
            SurfaceTags = BattleHudSnapshot.Copy(surfaceTags);
        }
    }

    public sealed class StatusViewData
    {
        public string Icon { get; }
        public string Name { get; }
        public int Stacks { get; }
        public int RemainingTurns { get; }

        public StatusViewData(string icon, string name, int stacks, int remainingTurns)
        {
            Icon = icon ?? string.Empty;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Stacks = stacks;
            RemainingTurns = remainingTurns;
        }
    }

    public sealed class PreviewTooltipData
    {
        public int HitPercent { get; }
        public IReadOnlyList<string> ReactionTags { get; }

        public PreviewTooltipData(int hitPercent, params string[] reactionTags)
        {
            if (hitPercent < 0 || hitPercent > 100) throw new ArgumentOutOfRangeException(nameof(hitPercent));
            HitPercent = hitPercent;
            ReactionTags = BattleHudSnapshot.Copy(reactionTags);
        }
    }

    public sealed class BattleHudSnapshot
    {
        public const int SlotCount = 6;
        public int Round { get; }
        public HudPhase Phase { get; }
        // Display order is supplied by the caller. Order is the badge value, not a list index.
        public IReadOnlyList<TurnUnitViewData> TurnOrder { get; }
        public string ActingUnitId { get; }
        public TurnUnitViewData ControlledUnit { get; }
        public int TempHp { get; }
        public int Mp { get; }
        public int MaxMp { get; }
        public int Primary { get; }
        public int Secondary { get; }
        public int Reaction { get; }
        public float MoveMeters { get; }
        public float MaxMoveMeters { get; }
        public IReadOnlyList<StatusViewData> Statuses { get; }
        public IReadOnlyList<SkillSlotViewData> Skills { get; }
        // 1–6, or zero for no aim. Missing trailing slots render empty.
        public int AimingSlot { get; }
        public PreviewTooltipData Preview { get; }

        public BattleHudSnapshot(int round, HudPhase phase, IEnumerable<TurnUnitViewData> turnOrder,
            string actingUnitId, TurnUnitViewData controlledUnit, int tempHp, int mp, int maxMp,
            int primary, int secondary, int reaction, float moveMeters, float maxMoveMeters,
            IEnumerable<StatusViewData> statuses, IEnumerable<SkillSlotViewData> skills,
            int aimingSlot = 0, PreviewTooltipData preview = null)
        {
            if (tempHp < 0) throw new ArgumentOutOfRangeException(nameof(tempHp));
            if (mp < 0 || mp > maxMp) throw new ArgumentOutOfRangeException(nameof(mp));
            if (primary < 0 || secondary < 0 || reaction < 0) throw new ArgumentException("Action points cannot be negative.");
            if (!(moveMeters >= 0 && moveMeters <= maxMoveMeters) || float.IsInfinity(maxMoveMeters))
                throw new ArgumentOutOfRangeException(nameof(moveMeters));
            TurnOrder = Copy(turnOrder);
            Statuses = Copy(statuses);
            Skills = Copy(skills);
            if (Skills.Count > SlotCount) throw new ArgumentException("Only six hotbar slots are available.", nameof(skills));
            if (aimingSlot < 0 || aimingSlot > Skills.Count) throw new ArgumentOutOfRangeException(nameof(aimingSlot));
            Round = round;
            Phase = phase;
            ActingUnitId = actingUnitId;
            ControlledUnit = controlledUnit ?? throw new ArgumentNullException(nameof(controlledUnit));
            TempHp = tempHp;
            Mp = mp;
            MaxMp = maxMp;
            Primary = primary;
            Secondary = secondary;
            Reaction = reaction;
            MoveMeters = moveMeters;
            MaxMoveMeters = maxMoveMeters;
            AimingSlot = aimingSlot;
            Preview = preview;
        }

        internal static IReadOnlyList<T> Copy<T>(IEnumerable<T> source) where T : class
        {
            if (source == null) return Array.Empty<T>();
            var copy = new List<T>(source);
            if (copy.Contains(null)) throw new ArgumentException("A display list cannot contain null entries.", nameof(source));
            return copy.AsReadOnly();
        }
    }
}
