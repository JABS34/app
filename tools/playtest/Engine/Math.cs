using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 Scale(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 zero => new Vector2();
        public static Vector2 one => new Vector2(1f, 1f);
        public static Vector2 up => new Vector2(0f, 1f);
        public static Vector2 right => new Vector2(1f, 0f);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector2 ClampMagnitude(Vector2 v, float max) => v.sqrMagnitude > max * max ? v.normalized * max : v;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static Vector2 operator *(float b, Vector2 a) => a * b;
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static Vector2 operator /(Vector2 a, float b) => new Vector2(a.x / b, a.y / b);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public bool Equals(Vector2 o) => x == o.x && y == o.y;
        public override string ToString() => $"({x:0.##}, {y:0.##})";
    }

    public struct Vector3Int : IEquatable<Vector3Int>
    {
        public int x { get; set; }
        public int y { get; set; }
        public int z { get; set; }
        public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public bool Equals(Vector3Int o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3Int v && Equals(v);
        public override int GetHashCode() => (x * 397 ^ y) * 397 ^ z;
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x { get; set; }
        public int y { get; set; }
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
        public bool Equals(Vector2Int o) => this == o;
        public override bool Equals(object o) => o is Vector2Int v && v == this;
        public override int GetHashCode() => x * 397 ^ y;
    }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => new Vector4();
        public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0f);
        public static implicit operator Vector4(Vector2 v) => new Vector4(v.x, v.y, 0f, 0f);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y), MathF.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y), MathF.Max(a.z, b.z));
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) : this(x, y, 0f) { }
        public static Vector3 zero => new Vector3();
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public float this[int i] => i == 0 ? x : i == 1 ? y : z;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 speed, float smoothTime, float maxSpeed, float delta) => new Vector3(
            Mathf.SmoothDamp(current.x, target.x, ref speed.x, smoothTime, maxSpeed, delta), Mathf.SmoothDamp(current.y, target.y, ref speed.y, smoothTime, maxSpeed, delta), Mathf.SmoothDamp(current.z, target.z, ref speed.z, smoothTime, maxSpeed, delta));
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t)
        {
            float dot = Mathf.Clamp(Dot(a.normalized, b.normalized), -1f, 1f), angle = MathF.Acos(dot);
            if (angle < 0.001f || angle > 3.14f) return Lerp(a, b, t);
            t = Mathf.Clamp01(t);
            Vector3 way = (a.normalized * MathF.Sin((1f - t) * angle) + b.normalized * MathF.Sin(t * angle)) / MathF.Sin(angle);
            return way * (a.magnitude + (b.magnitude - a.magnitude) * t);
        }
        public static Vector3 ClampMagnitude(Vector3 v, float max) => v.sqrMagnitude > max * max ? v.normalized * max : v;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float step)
        {
            Vector3 gap = b - a;
            return gap.sqrMagnitude <= step * step ? b : a + gap.normalized * step;
        }
        public static Vector3 RotateTowards(Vector3 a, Vector3 b, float radians, float metres)
        {
            float size = Mathf.MoveTowards(a.magnitude, b.magnitude, metres);
            if (a.sqrMagnitude < 1e-10f || b.sqrMagnitude < 1e-10f) return MoveTowards(a, b, metres);
            Vector3 from = a.normalized, to = b.normalized;
            float angle = MathF.Acos(Mathf.Clamp(Dot(from, to), -1f, 1f));
            if (angle <= radians) return to * size;
            Vector3 axis = Cross(from, to);
            if (axis.sqrMagnitude < 1e-10f) axis = MathF.Abs(from.y) < 0.9f ? Cross(from, up) : Cross(from, right);
            return Quaternion.AngleAxis(radians * Mathf.Rad2Deg, axis.normalized) * from * size;
        }
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 velocity, float smoothTime)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return current;
            float omega = 2f / Mathf.Max(0.0001f, smoothTime), n = omega * dt;
            float decay = 1f / (1f + n + 0.48f * n * n + 0.235f * n * n * n);
            Vector3 change = current - target, temp = (velocity + change * omega) * dt;
            velocity = (velocity - temp * omega) * decay;
            return target + (change + temp) * decay;
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float b, Vector3 a) => a * b;
        public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);
        public static Quaternion FromToRotation(Vector3 from, Vector3 to)
        {
            Vector3 axis = Vector3.Cross(from.normalized, to.normalized);
            float sine = axis.magnitude, cosine = Vector3.Dot(from.normalized, to.normalized);
            return sine < 1e-7f ? identity : AngleAxis(MathF.Atan2(sine, cosine) * Mathf.Rad2Deg, axis);
        }
        public static Quaternion AngleAxis(float degrees, Vector3 axis)
        {
            axis = axis.normalized * MathF.Sin(degrees * Mathf.Deg2Rad * 0.5f);
            return new Quaternion(axis.x, axis.y, axis.z, MathF.Cos(degrees * Mathf.Deg2Rad * 0.5f));
        }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 v) => Euler(v.x, v.y, v.z);
        public static Quaternion LookRotation(Vector3 forward) => LookRotation(forward, Vector3.up);
        public static Quaternion LookRotation(Vector3 forward, Vector3 up)
        {
            if (forward.sqrMagnitude < 1e-10f) return identity;
            Vector3 f = forward.normalized, r = Vector3.Cross(up, f).normalized;
            if (r.sqrMagnitude < 0.5f) r = Vector3.Cross(Vector3.forward, f).normalized;
            if (r.sqrMagnitude < 0.5f) r = Vector3.right;
            Vector3 u = Vector3.Cross(f, r);
            float trace = r.x + u.y + f.z;
            if (trace > 0f)
            {
                float s = MathF.Sqrt(trace + 1f) * 2f;
                return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s * 0.25f);
            }
            if (r.x > u.y && r.x > f.z)
            {
                float s = MathF.Sqrt(1f + r.x - u.y - f.z) * 2f;
                return new Quaternion(s * 0.25f, (r.y + u.x) / s, (f.x + r.z) / s, (u.z - f.y) / s);
            }
            if (u.y > f.z)
            {
                float s = MathF.Sqrt(1f + u.y - r.x - f.z) * 2f;
                return new Quaternion((r.y + u.x) / s, s * 0.25f, (u.z + f.y) / s, (f.x - r.z) / s);
            }
            else
            {
                float s = MathF.Sqrt(1f + f.z - r.x - u.y) * 2f;
                return new Quaternion((f.x + r.z) / s, (u.z + f.y) / s, s * 0.25f, (r.y - u.x) / s);
            }
        }
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float degrees)
        {
            float apart = 2f * MathF.Acos(Math.Min(1f, MathF.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * Mathf.Rad2Deg;
            return apart < 0.001f ? b : Slerp(a, b, Math.Min(1f, degrees / apart));
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
            if (dot < 0f) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); dot = -dot; }
            float ka = 1f - t, kb = t;
            if (dot < 0.9995f)
            {
                float angle = MathF.Acos(dot), sin = MathF.Sin(angle);
                ka = MathF.Sin(ka * angle) / sin;
                kb = MathF.Sin(kb * angle) / sin;
            }
            Quaternion q = new Quaternion(a.x * ka + b.x * kb, a.y * ka + b.y * kb, a.z * ka + b.z * kb, a.w * ka + b.w * kb);
            float m = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
        }
        public Vector3 eulerAngles
        {
            get
            {
                Vector3 f = this * Vector3.forward, u = this * Vector3.up, r = this * Vector3.right;
                float pitch = MathF.Asin(Mathf.Clamp(-f.y, -1f, 1f)), yaw, roll;
                if (MathF.Abs(f.y) < 0.9999f) { yaw = MathF.Atan2(f.x, f.z); roll = MathF.Atan2(r.y, u.y); }
                else { yaw = MathF.Atan2(-r.z, r.x); roll = 0f; }
                return new Vector3(Wrap(pitch), Wrap(yaw), Wrap(roll));
            }
        }
        private static float Wrap(float radians) => ((radians * Mathf.Rad2Deg) % 360f + 360f) % 360f;
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            Vector3 u = new Vector3(q.x, q.y, q.z), t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
    }

    public struct Pose { public Vector3 position; public Quaternion rotation; public Pose(Vector3 p, Quaternion r) { position = p; rotation = r; } }

    public struct Ray
    {
        public Vector3 origin { get; set; }
        public Vector3 direction { get; set; }
        public Ray(Vector3 origin, Vector3 direction) { this.origin = origin; this.direction = direction.normalized; }
        public Vector3 GetPoint(float distance) => origin + direction * distance;
    }

    public struct Plane
    {
        public Vector3 normal { get; }
        public float distance => offset;
        private readonly float offset;
        public Plane(Vector3 normal, Vector3 point) { this.normal = normal.normalized; offset = -Vector3.Dot(this.normal, point); }
        public float GetDistanceToPoint(Vector3 point) => Vector3.Dot(normal, point) + offset;
        public bool Raycast(Ray ray, out float enter)
        {
            float slope = Vector3.Dot(ray.direction, normal);
            enter = 0f;
            if (Mathf.Abs(slope) < 1e-6f) return false;
            enter = -(Vector3.Dot(ray.origin, normal) + offset) / slope;
            return enter > 0f;
        }
    }

    public struct Bounds
    {
        public Vector3 center { get; set; }
        public Vector3 extents { get; set; }
        public Vector3 size => extents * 2f;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; extents = size * 0.5f; }
        public void Expand(float amount) => extents += Vector3.one * amount * 0.5f;
        public void Encapsulate(Bounds other)
        {
            Vector3 low = Vector3.Min(min, other.min), high = Vector3.Max(max, other.max);
            center = (low + high) * 0.5f;
            extents = (high - low) * 0.5f;
        }
        public bool IntersectRay(Ray ray, out float distance)
        {
            float near = float.MinValue, far = float.MaxValue;
            for (int axis = 0; axis < 3; axis++)
            {
                float o = Axis(ray.origin, axis), d = Axis(ray.direction, axis), a = Axis(min, axis), b = Axis(max, axis);
                if (MathF.Abs(d) < 1e-7f) { if (o < a || o > b) { distance = 0f; return false; } continue; }
                float first = (a - o) / d, second = (b - o) / d;
                near = MathF.Max(near, MathF.Min(first, second));
                far = MathF.Min(far, MathF.Max(first, second));
            }
            distance = near;
            return near <= far && far >= 0f;
        }
        private static float Axis(Vector3 v, int axis) => axis == 0 ? v.x : axis == 1 ? v.y : v.z;
    }

    public struct Rect
    {
        public float x { get; set; }
        public float y { get; set; }
        public float width { get; set; }
        public float height { get; set; }
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public float xMin => x;
        public float yMin => y;
        public float xMax => x + width;
        public float yMax => y + height;
        public Vector2 center => new Vector2(x + width * 0.5f, y + height * 0.5f);
        public Vector2 size => new Vector2(width, height);
        public bool Contains(Vector2 p) => p.x >= xMin && p.x < xMax && p.y >= yMin && p.y < yMax;
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
        public Color linear => new Color(Linear(r), Linear(g), Linear(b), a);
        private static float Linear(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static bool operator ==(Color x, Color y) => x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
        public static bool operator !=(Color x, Color y) => !(x == y);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) => new Color32(Byte(c.r), Byte(c.g), Byte(c.b), Byte(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        private static byte Byte(float v) => (byte)MathF.Round(Mathf.Clamp01(v) * 255f);
        public static Color32 Lerp(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t));
        }
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity;
        public static float Abs(float v) => MathF.Abs(v);
        public static float Ceil(float v) => MathF.Ceiling(v);
        public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return a + (b - a) * t; }
        public static float MoveTowards(float a, float b, float step) => Abs(b - a) <= step ? b : a + MathF.Sign(b - a) * step;
        public static float Repeat(float t, float length) => Clamp(t - MathF.Floor(t / length) * length, 0f, length);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float Atan(float f) => MathF.Atan(f);
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        /// <summary>The spring that Unity documents: critically damped, and it never goes past its goal.</summary>
        public static float SmoothDamp(float current, float target, ref float speed, float smoothTime, float maxSpeed, float delta)
        {
            smoothTime = Max(0.0001f, smoothTime);
            float omega = 2f / smoothTime, x = omega * delta, exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float most = maxSpeed * smoothTime, change = Clamp(current - target, -most, most), goal = target;
            target = current - change;
            float temp = (speed + omega * change) * delta;
            speed = (speed - omega * temp) * exp;
            float next = target + (change + temp) * exp;
            if (goal - current > 0f == next > goal) { next = goal; speed = (next - goal) / delta; }
            return next;
        }
        public static float SmoothDampAngle(float current, float target, ref float speed, float smoothTime, float maxSpeed, float delta)
            => SmoothDamp(current, current + DeltaAngle(current, target), ref speed, smoothTime, maxSpeed, delta);
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1e-6f * Max(Abs(a), Abs(b)), 1e-6f);
        public static float Sin(float v) => MathF.Sin(v);
        public static float Cos(float v) => MathF.Cos(v);
        public static float Tan(float v) => MathF.Tan(v);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float v) => MathF.Sqrt(v);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Exp(float v) => MathF.Exp(v);
        public static float Sign(float v) => v >= 0f ? 1f : -1f;
        public static float Round(float v) => MathF.Round(v);
        public static float Floor(float v) => MathF.Floor(v);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
        public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
        public static float PerlinNoise(float x, float y) => 0.5f + 0.25f * (Sin(x * 1.7f + y * 2.3f) + Sin(x * 3.1f - y * 1.9f));
    }

    public static class Random
    {
        private static System.Random source = new System.Random(1);
        public static void InitState(int seed) => source = new System.Random(seed);
        public static float value => (float)source.NextDouble();
        public static Vector3 insideUnitSphere
        {
            get
            {
                Vector3 v;
                do v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); while (v.sqrMagnitude > 1f);
                return v;
            }
        }
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => a >= b ? a : source.Next(a, b);
        public static Vector2 insideUnitCircle { get { float a = value * 6.2832f, r = MathF.Sqrt(value); return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r); } }
    }
}
