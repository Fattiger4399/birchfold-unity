using System;
using System.Collections.Generic;
using System.Linq;

namespace Sin.BattleCore
{
    public enum TrajectoryType { Linear, Parabolic }
    public readonly struct SpatialUnit
    {
        public readonly string Id;
        public readonly Vec3 Position;
        public readonly double Radius;
        public readonly bool Wet, Burning;
        public SpatialUnit(string id, Vec3 position, double radius, bool wet = false, bool burning = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing instance id.", nameof(id));
            if (!Vec3.Finite(radius) || radius < 0) throw new ArgumentOutOfRangeException(nameof(radius));
            Id=id; Position=position; Radius=radius; Wet=wet; Burning=burning;
        }
    }
    public readonly struct PathSample
    {
        public readonly Vec3 Position;
        public readonly double Meters;
        public PathSample(Vec3 position, double meters) { Position=position; Meters=meters; }
    }
    public sealed class MovePath
    {
        // Spatial work guard for one path, independent of the instruction and process-stack limits.
        const int MaxPathSamples = 65536;
        const double SampleStep = .5;
        public IReadOnlyList<Vec3> Points { get; }
        public double Meters { get; }
        public bool Complete { get; }
        public MovePath(IEnumerable<Vec3> points, bool complete = true)
        {
            var copy=points.ToArray();
            if (complete && copy.Length == 0) throw new ArgumentException("A complete path must include the origin.", nameof(points));
            Points=Array.AsReadOnly(copy); Complete=complete;
            for (int i=1;i<copy.Length;i++) {
                Meters+=Vec3.Distance(copy[i-1],copy[i]);
                if (!Vec3.Finite(Meters) || Meters>MaxPathSamples*SampleStep)
                    throw new ArgumentOutOfRangeException(nameof(points),$"Nonfinite path length or spatial sampling budget exceeded ({MaxPathSamples} samples per path).");
            }
        }
        public IEnumerable<PathSample> Samples()
        {
            if (!Complete) throw new InvalidOperationException("Cannot walk an incomplete path.");
            double start=0, next=SampleStep;
            for (int i=1;i<Points.Count;i++) {
                Vec3 a=Points[i-1], b=Points[i]; double len=Vec3.Distance(a,b), end=start+len;
                for (;next<=end;next+=SampleStep) yield return new PathSample(a+(b-a)*((next-start)/len), next);
                start=end;
            }
            if (Meters>0 && next-SampleStep != Meters) yield return new PathSample(Points[Points.Count-1],Meters);
        }
    }
    public interface ISpatialQuery
    {
        MovePath CalculateMovePath(Vec3 from, Vec3 to);
        double GetEdgeToEdgeDistance(SpatialUnit a, SpatialUnit b);
        bool CheckLineOfSight(Vec3 from, Vec3 to, TrajectoryType type);
        IReadOnlyList<string> QueryUnitsInShape(SpatialShape shape, IEnumerable<SpatialUnit> units);
        Vec3 ClampDisplacement(Vec3 from, Vec3 to, double radius);
    }
    public sealed class MathSpatialQuery : ISpatialQuery
    {
        readonly Func<Vec3,Vec3,MovePath> path;
        readonly Func<Vec3,Vec3,TrajectoryType,bool> sight;
        readonly Func<Vec3,Vec3,double,Vec3> clamp;
        public MathSpatialQuery(Func<Vec3,Vec3,MovePath> path = null, Func<Vec3,Vec3,TrajectoryType,bool> sight = null, Func<Vec3,Vec3,double,Vec3> clamp = null)
        { this.path=path; this.sight=sight; this.clamp=clamp; }
        public MovePath CalculateMovePath(Vec3 from, Vec3 to) => path == null ? new MovePath(new[]{from,to}) : path(from,to);
        public double GetEdgeToEdgeDistance(SpatialUnit a, SpatialUnit b) => Math.Max(0,Vec3.DistanceXZ(a.Position,b.Position)-a.Radius-b.Radius);
        public bool CheckLineOfSight(Vec3 from, Vec3 to, TrajectoryType type) => sight == null || sight(from,to,type);
        public IReadOnlyList<string> QueryUnitsInShape(SpatialShape shape, IEnumerable<SpatialUnit> units)
        {
            var pool=units.OrderBy(u=>u.Id,StringComparer.Ordinal).ToList();
            if (shape.Kind != ShapeKind.Chain) return pool.Where(u=>shape.Covers(u.Position,u.Radius)).Select(u=>u.Id).ToArray();
            var result=new List<string>(); Vec3 from=shape.A; double radius=0;
            while (pool.Count>0 && result.Count<=shape.Bounces) {
                int pick=-1; double best=double.PositiveInfinity, limit=result.Count==0 ? shape.Radius : shape.BounceRange;
                for (int i=0;i<pool.Count;i++) {
                    var u=pool[i]; double distance=Math.Max(0,Vec3.DistanceXZ(from,u.Position)-radius-u.Radius);
                    if (distance<=limit && distance<best && CheckLineOfSight(from,u.Position,TrajectoryType.Linear)) { pick=i; best=distance; }
                }
                if (pick<0) break;
                var next=pool[pick]; result.Add(next.Id); pool.RemoveAt(pick); from=next.Position; radius=next.Radius;
            }
            return result;
        }
        public Vec3 ClampDisplacement(Vec3 from, Vec3 to, double radius)
        {
            if (!Vec3.Finite(radius) || radius<0) throw new ArgumentOutOfRangeException(nameof(radius));
            if (clamp!=null) return clamp(from,to,radius);
            if (path==null || Direct(to)) return to;
            double lo=0,hi=1;
            for (int i=0;i<32;i++) { double mid=(lo+hi)*.5; if (Direct(from+(to-from)*mid)) lo=mid; else hi=mid; }
            return from+(to-from)*lo;

            bool Direct(Vec3 end) {
                var p=CalculateMovePath(from,end);
                if (!p.Complete || Vec3.Distance(p.Points[0],from)>1e-7 || Vec3.Distance(p.Points[p.Points.Count-1],end)>1e-7) return false;
                Vec3 delta=end-from; double prev=0;
                foreach (var corner in p.Points) {
                    double t=Vec3.DotXZ(corner-from,delta);
                    if (t<prev || Vec3.DistanceXZ(corner,SpatialShape.Closest(corner,from,end))>1e-7) return false;
                    prev=t;
                }
                return true;
            }
        }
    }
}
