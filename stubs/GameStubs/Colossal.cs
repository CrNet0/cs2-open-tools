// Colossal Order's shared libraries, reduced to what the mods use.
using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Colossal
{
    public interface IDictionaryEntryError { }
    public interface IDictionarySource
    {
        IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts);
        void Unload();
    }
}
namespace Colossal.Logging
{
    public interface ILog
    {
        ILog SetShowsErrorsInUI(bool value);
        void Info(object message);
        void Warn(object message);
        void Error(Exception exception, object message);
    }
    public static class LogManager { public static ILog GetLogger(string name) => throw null; }
}
namespace Colossal.IO.AssetDatabase
{
    public class FileLocationAttribute : Attribute { public FileLocationAttribute(string fileName) { } }
    public class AssetDatabase
    {
        public static AssetDatabase global => throw null;
        public void LoadSettings(string name, object obj, object defaultObj = null) => throw null;
    }
}
namespace Colossal.PSI.Environment { public static class EnvPath { public static string kUserDataPath => throw null; } }
namespace Colossal.Serialization.Entities { public enum Purpose { NewGame, LoadGame } }
namespace Colossal.UI.Binding
{
    public interface IBinding { }
    public interface IWriter<T> { }
    public class ArrayWriter<T> : IWriter<T[]> { }
    public class ValueBinding<T> : IBinding
    {
        public ValueBinding(string group, string name, T initialValue, IWriter<T> writer = null) => throw null;
        public void Update(T newValue) => throw null;
    }
}
namespace Colossal.Mathematics
{
    public struct Bounds2 { public float2 min, max; public Bounds2(float2 min, float2 max) => throw null; }
    public struct Bounds3 { public float3 min, max; public Bounds2 xz => throw null; }
    public struct Bezier4x3 { public float3 a, b, c, d; public Bezier4x3(float3 a, float3 b, float3 c, float3 d) => throw null; }
    public struct Line3 { public struct Segment { public float3 a, b; public Segment(float3 a, float3 b) => throw null; } }
    public static class MathUtils
    {
        public static float3 Position(Bezier4x3 c, float t) => throw null;
        public static float3 Tangent(Bezier4x3 c, float t) => throw null;
        public static float3 StartTangent(Bezier4x3 c) => throw null;
        public static float3 EndTangent(Bezier4x3 c) => throw null;
        public static float Length(Bezier4x3 c) => throw null;
        public static bool Intersect(Bounds2 a, Bounds2 b) => throw null;
    }
}
namespace Colossal.Collections
{
    public interface IUnsafeQuadTreeIterator<TItem, TBounds> { bool Intersect(TBounds bounds); void Iterate(TBounds bounds, TItem item); }
    public interface INativeQuadTreeIterator<TItem, TBounds> : IUnsafeQuadTreeIterator<TItem, TBounds> { }
    public struct NativeQuadTree<TItem, TBounds>
    {
        public void Iterate<TIterator>(ref TIterator iterator, int subData = 0) where TIterator : struct, INativeQuadTreeIterator<TItem, TBounds> => throw null;
    }
}
