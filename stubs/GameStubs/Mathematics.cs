// Unity.Mathematics, reduced to what the mods use.
namespace Unity.Mathematics
{
    public struct bool2 { }
    public struct bool3 { }
    public struct quaternion
    {
        public static quaternion RotateY(float a) => throw null;
        public static quaternion LookRotationSafe(float3 forward, float3 up) => throw null;
    }
    public struct float2
    {
        public float x, y;
        public float2(float x, float y) => throw null;
        public static implicit operator float2(float v) => throw null;
        public static float2 operator +(float2 a, float2 b) => throw null;
        public static float2 operator +(float2 a, float b) => throw null;
        public static float2 operator +(float a, float2 b) => throw null;
        public static float2 operator -(float2 a, float2 b) => throw null;
        public static float2 operator -(float2 a, float b) => throw null;
        public static float2 operator -(float a, float2 b) => throw null;
        public static float2 operator *(float2 a, float2 b) => throw null;
        public static float2 operator *(float2 a, float b) => throw null;
        public static float2 operator *(float a, float2 b) => throw null;
        public static float2 operator /(float2 a, float2 b) => throw null;
        public static float2 operator /(float2 a, float b) => throw null;
        public static float2 operator /(float a, float2 b) => throw null;
        public static bool2 operator <(float2 a, float2 b) => throw null;
        public static bool2 operator <(float2 a, float b) => throw null;
        public static bool2 operator >(float2 a, float2 b) => throw null;
        public static bool2 operator >(float2 a, float b) => throw null;
    }
    public struct float3
    {
        public float x, y, z;
        public float3(float x, float y, float z) => throw null;
        public static implicit operator float3(float v) => throw null;
        public static float3 operator +(float3 a, float3 b) => throw null;
        public static float3 operator +(float3 a, float b) => throw null;
        public static float3 operator +(float a, float3 b) => throw null;
        public static float3 operator -(float3 a, float3 b) => throw null;
        public static float3 operator -(float3 a, float b) => throw null;
        public static float3 operator -(float a, float3 b) => throw null;
        public static float3 operator *(float3 a, float3 b) => throw null;
        public static float3 operator *(float3 a, float b) => throw null;
        public static float3 operator *(float a, float3 b) => throw null;
        public static float3 operator /(float3 a, float3 b) => throw null;
        public static float3 operator /(float3 a, float b) => throw null;
        public static float3 operator /(float a, float3 b) => throw null;
        public static bool3 operator <(float3 a, float3 b) => throw null;
        public static bool3 operator <(float3 a, float b) => throw null;
        public static bool3 operator >(float3 a, float3 b) => throw null;
        public static bool3 operator >(float3 a, float b) => throw null;
        public float2 xz => throw null;
    }
    public struct int2
    {
        public int x, y;
        public int2(int x, int y) => throw null;
        public static implicit operator int2(int v) => throw null;
        public static explicit operator int2(float2 v) => throw null;
        public static implicit operator float2(int2 v) => throw null;
        public static int2 operator +(int2 a, int2 b) => throw null;
        public static int2 operator +(int2 a, int b) => throw null;
        public static int2 operator +(int a, int2 b) => throw null;
        public static int2 operator -(int2 a, int2 b) => throw null;
        public static int2 operator -(int2 a, int b) => throw null;
        public static int2 operator -(int a, int2 b) => throw null;
        public static int2 operator *(int2 a, int2 b) => throw null;
        public static int2 operator *(int2 a, int b) => throw null;
        public static int2 operator *(int a, int2 b) => throw null;
        public static int2 operator /(int2 a, int2 b) => throw null;
        public static int2 operator /(int2 a, int b) => throw null;
        public static int2 operator /(int a, int2 b) => throw null;
        public static bool2 operator <(int2 a, int2 b) => throw null;
        public static bool2 operator <(int2 a, int b) => throw null;
        public static bool2 operator >(int2 a, int2 b) => throw null;
        public static bool2 operator >(int2 a, int b) => throw null;
    }
    public struct int3
    {
        public int x, y, z;
        public int3(int x, int y, int z) => throw null;
        public static implicit operator int3(int v) => throw null;
        public static explicit operator int3(float3 v) => throw null;
        public static implicit operator float3(int3 v) => throw null;
        public static int3 operator +(int3 a, int3 b) => throw null;
        public static int3 operator +(int3 a, int b) => throw null;
        public static int3 operator +(int a, int3 b) => throw null;
        public static int3 operator -(int3 a, int3 b) => throw null;
        public static int3 operator -(int3 a, int b) => throw null;
        public static int3 operator -(int a, int3 b) => throw null;
        public static int3 operator *(int3 a, int3 b) => throw null;
        public static int3 operator *(int3 a, int b) => throw null;
        public static int3 operator *(int a, int3 b) => throw null;
        public static int3 operator /(int3 a, int3 b) => throw null;
        public static int3 operator /(int3 a, int b) => throw null;
        public static int3 operator /(int a, int3 b) => throw null;
        public static bool3 operator <(int3 a, int3 b) => throw null;
        public static bool3 operator <(int3 a, int b) => throw null;
        public static bool3 operator >(int3 a, int3 b) => throw null;
        public static bool3 operator >(int3 a, int b) => throw null;
    }
    public static class math
    {
        public static bool any(bool2 v) => throw null;
        public static bool all(bool2 v) => throw null;
        public static bool2 isfinite(float2 v) => throw null;
        public static float distance(float2 a, float2 b) => throw null;
        public static float2 normalize(float2 a) => throw null;
        public static bool any(bool3 v) => throw null;
        public static bool all(bool3 v) => throw null;
        public static bool3 isfinite(float3 v) => throw null;
        public static float distance(float3 a, float3 b) => throw null;
        public static float3 normalize(float3 a) => throw null;
        public static float min(float a, float b) => throw null;
        public static float max(float a, float b) => throw null;
        public static float abs(float a) => throw null;
        public static int min(int a, int b) => throw null;
        public static int max(int a, int b) => throw null;
        public static int abs(int a) => throw null;
        public static float2 min(float2 a, float2 b) => throw null;
        public static float2 max(float2 a, float2 b) => throw null;
        public static float2 abs(float2 a) => throw null;
        public static int2 min(int2 a, int2 b) => throw null;
        public static int2 max(int2 a, int2 b) => throw null;
        public static int2 abs(int2 a) => throw null;
        public static float3 min(float3 a, float3 b) => throw null;
        public static float3 max(float3 a, float3 b) => throw null;
        public static float3 abs(float3 a) => throw null;
        public static int3 min(int3 a, int3 b) => throw null;
        public static int3 max(int3 a, int3 b) => throw null;
        public static int3 abs(int3 a) => throw null;
        public static float floor(float a) => throw null;
        public static float ceil(float a) => throw null;
        public static float round(float a) => throw null;
        public static float saturate(float a) => throw null;
        public static float2 floor(float2 a) => throw null;
        public static float2 ceil(float2 a) => throw null;
        public static float2 round(float2 a) => throw null;
        public static float2 saturate(float2 a) => throw null;
        public static float3 floor(float3 a) => throw null;
        public static float3 ceil(float3 a) => throw null;
        public static float3 round(float3 a) => throw null;
        public static float3 saturate(float3 a) => throw null;
        public static float3 mul(quaternion q, float3 v) => throw null;
        public static float3 up() => throw null;
    }
}
