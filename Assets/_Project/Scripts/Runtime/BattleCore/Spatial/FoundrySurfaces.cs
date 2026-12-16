using System;
using System.Collections.Generic;
using System.Linq;

namespace Sin.BattleCore
{
    public sealed partial class SurfaceGraph
    {
        internal SurfaceNode OilFireAt(Vec3 point) => nodes.Values.FirstOrDefault(
            n => n.OilFed && n.Kind == SurfaceKind.Fire && n.Shape.Covers(point));

        internal List<SurfaceReaction> FoundryReactions(string trigger, SpatialShape area, string owner,
            SpatialUnit[] units, int fireTurns, int steamTurns)
        {
            var reactions = new List<SurfaceReaction>();
            bool Hit(SurfaceNode n) => n.SuppressedTurns == 0 && area.Intersects(n.Shape);
            void Emit(string reaction, SurfaceNode node, SpatialShape effect)
            {
                reactions.Add(new SurfaceReaction(reaction, node.Shape.A, new[] { node.Id },
                    units.Where(u => effect.Covers(u.Position, u.Radius)).Select(u => u.Id)));
            }

            if (trigger == "Impact" || trigger == "Fire")
                foreach (var n in nodes.Values.Where(n => n.Kind == SurfaceKind.ThinIce && Hit(n))) {
                    n.Kind = SurfaceKind.Water;
                    n.Owner = owner;
                    Emit("shatter_to_water", n, n.Shape);
                }

            if (trigger == "Ember" || trigger == "Fire") {
                // Snapshot the connected oil before consuming any barrel. A barrel has a wider blast.
                var oil = nodes.Values.Where(n => n.Kind == SurfaceKind.LampOil).ToArray();
                var pending = new Queue<SurfaceNode>(oil.Where(Hit));
                var seen = new HashSet<string>(pending.Select(n => n.Id), StringComparer.Ordinal);
                while (pending.Count > 0) {
                    var n = pending.Dequeue();
                    var blast = n.Barrel ? SpatialShape.Circle(n.Shape.A, n.Shape.Radius + 2) : n.Shape;
                    foreach (var next in oil)
                        if (!seen.Contains(next.Id) && blast.Intersects(next.Shape)) {
                            seen.Add(next.Id);
                            pending.Enqueue(next);
                        }
                    n.Kind = SurfaceKind.Fire;
                    n.Barrel = false;
                    n.OilFed = true;
                    n.Remaining = fireTurns;
                    n.Owner = owner;
                    Emit("oil_ignite", n, blast);
                }
            }
            if (trigger == "Water")
                foreach (var n in nodes.Values.Where(n => n.Kind == SurfaceKind.MoltenSlag && Hit(n))) {
                    n.Kind = SurfaceKind.SteamCloud;
                    n.Shape = SpatialShape.Capsule(n.Shape.A, n.Shape.B, n.Shape.Radius + 3);
                    n.Remaining = steamTurns;
                    n.Owner = owner;
                    Emit("quench_steam", n, n.Shape);
                }
            if (trigger == "Lightning")
                foreach (var n in nodes.Values.Where(n => n.Kind == SurfaceKind.CinderAsh && Hit(n)).ToArray()) {
                    nodes.Remove(n.Id);
                    Emit("ash_flash", n, SpatialShape.Capsule(n.Shape.A, n.Shape.B, n.Shape.Radius + 2));
                }
            return reactions;
        }

    }
}
