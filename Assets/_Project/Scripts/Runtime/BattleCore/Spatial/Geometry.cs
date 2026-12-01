using System;

namespace Sin.BattleCore
{
    public readonly struct Vec3 : IEquatable<Vec3>
    {
        public readonly double X, Y, Z;
        public Vec3(double x, double y, double z)
        {
            if (!Finite(x) || !Finite(y) || !Finite(z)) throw new ArgumentOutOfRangeException(nameof(x), "Position must be finite.");
            X = x; Y = y; Z = z;
        }
        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, double n) => new Vec3(a.X * n, a.Y * n, a.Z * n);
        public static double Distance(Vec3 a, Vec3 b) { var d = b - a; return Math.Sqrt(d.X*d.X + d.Y*d.Y + d.Z*d.Z); }
        public static double DistanceXZ(Vec3 a, Vec3 b) => Math.Sqrt(DotXZ(b - a, b - a));
        internal static double DotXZ(Vec3 a, Vec3 b) => a.X*b.X + a.Z*b.Z;
        internal static double CrossXZ(Vec3 a, Vec3 b) => a.X*b.Z - a.Z*b.X;
        public bool Equals(Vec3 other) => X == other.X && Y == other.Y && Z == other.Z;
        public override bool Equals(object obj) => obj is Vec3 v && Equals(v);
        public override int GetHashCode() => (X.GetHashCode()*397 ^ Y.GetHashCode())*397 ^ Z.GetHashCode();
        public override string ToString() => $"({X:R}, {Y:R}, {Z:R})";
    }

    public enum ShapeKind { Circle, Capsule, Cone, Chain }
    public readonly struct SpatialShape
    {
        public readonly ShapeKind Kind;
        public readonly Vec3 A, B;
        public readonly double Radius, AngleDegrees, BounceRange;
        public readonly int Bounces;
        private SpatialShape(ShapeKind kind, Vec3 a, Vec3 b, double radius, double angle = 0, double bounceRange = 0, int bounces = 0)
        {
            if (!Vec3.Finite(radius) || radius < 0) throw new ArgumentOutOfRangeException(nameof(radius));
            Kind = kind; A = a; B = b; Radius = radius; AngleDegrees = angle; BounceRange = bounceRange; Bounces = bounces;
        }
        public static SpatialShape Circle(Vec3 center, double radius) => new SpatialShape(ShapeKind.Circle, center, center, radius);
        public static SpatialShape Capsule(Vec3 from, Vec3 to, double radius) => new SpatialShape(ShapeKind.Capsule, from, to, radius);
        // B is a point on the forward ray; angleDegrees is the full opening angle.
        public static SpatialShape Cone(Vec3 origin, Vec3 toward, double reach, double angleDegrees)
        {
            if (Vec3.DistanceXZ(origin, toward) == 0 || !Vec3.Finite(angleDegrees) || angleDegrees <= 0 || angleDegrees > 360)
                throw new ArgumentException("Cone requires a horizontal direction and an opening angle in (0,360].");
            return new SpatialShape(ShapeKind.Cone, origin, toward, reach, angleDegrees);
        }
        public static SpatialShape Chain(Vec3 origin, double firstRange, double bounceRange, int bounces)
        {
            if (!Vec3.Finite(bounceRange) || bounceRange < 0 || bounces < 0) throw new ArgumentOutOfRangeException(nameof(bounces));
            return new SpatialShape(ShapeKind.Chain, origin, origin, firstRange, bounceRange:bounceRange, bounces:bounces);
        }
        public bool IsSurface => Kind == ShapeKind.Circle || Kind == ShapeKind.Capsule;
        internal static Vec3 Closest(Vec3 p, Vec3 a, Vec3 b)
        {
            Vec3 ab = b - a;
            double lenSq = Vec3.DotXZ(ab, ab);
            return lenSq == 0 ? a : a + ab * Math.Min(1, Math.Max(0, Vec3.DotXZ(p-a, ab)/lenSq));
        }
        public bool Covers(Vec3 point, double unitRadius = 0)
        {
            if (!Vec3.Finite(unitRadius) || unitRadius < 0) throw new ArgumentOutOfRangeException(nameof(unitRadius));
            if (IsSurface) return Vec3.DistanceXZ(Closest(point, A, B), point) <= Radius + unitRadius;
            if (Kind == ShapeKind.Chain) throw new InvalidOperationException("A chain needs an ordered target selection, not containment.");
            Vec3 toward = B-A, offset = point-A;
            double range = Vec3.DistanceXZ(A,point), half = AngleDegrees * Math.PI / 360;
            if (range > Radius + unitRadius) return false;
            double bearing = Math.Atan2(Math.Abs(Vec3.CrossXZ(toward,offset)),Vec3.DotXZ(toward,offset));
            if (bearing <= half) return true;
            double yaw = Math.Atan2(toward.Z, toward.X);
            foreach (double angle in new[]{yaw-half, yaw+half}) {
                var edge = A + new Vec3(Math.Cos(angle),0,Math.Sin(angle))*Radius;
                if (Vec3.DistanceXZ(point,Closest(point,A,edge)) <= unitRadius) return true;
            }
            return false;
        }
        // Closest spine pair in XZ: an interior crossing or one endpoint projected onto the other segment.
        public bool TryContact(SpatialShape other, out Vec3 point)
        {
            if (!IsSurface || !other.IsSurface) throw new InvalidOperationException("Surface contact requires circles or capsules.");
            Vec3 u = B-A, v = other.B-other.A, w = other.A-A, p = A, q = Closest(A,other.A,other.B);
            double best = Vec3.DistanceXZ(p,q), cross = Vec3.CrossXZ(u,v);
            void Consider(Vec3 left, Vec3 right) {
                double gap = Vec3.DistanceXZ(left,right);
                if (gap < best) { p=left; q=right; best=gap; }
            }
            Consider(B,Closest(B,other.A,other.B));
            Consider(Closest(other.A,A,B),other.A); Consider(Closest(other.B,A,B),other.B);
            if (cross != 0) {
                double t = Vec3.CrossXZ(w,v)/cross, s = Vec3.CrossXZ(w,u)/cross;
                if (t >= 0 && t <= 1 && s >= 0 && s <= 1) { p=A+u*t; q=p; best=0; }
            }
            if (best > Radius+other.Radius) { point=default; return false; }
            // Midpoint of the common spine interval is inside both footprints, including total containment.
            double low = Math.Max(0,best-other.Radius), high = Math.Min(best,Radius);
            point = best == 0 ? p : p + (q-p)*((low+high)/(2*best));
            return true;
        }
        public bool Intersects(SpatialShape other) => TryContact(other,out _);
    }
}
