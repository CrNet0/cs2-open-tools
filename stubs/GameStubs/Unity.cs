// Unity engine, ECS and input system, reduced to what the mods use.
using System;
using System.Collections;
using System.Collections.Generic;

namespace Unity.Jobs { public struct JobHandle { public void Complete() => throw null; } }

namespace Unity.Collections
{
    public enum Allocator { Temp, TempJob, Persistent }
    public struct NativeArray<T> : IDisposable, IEnumerable<T> where T : struct
    {
        public int Length => throw null;
        public T this[int i] { get => throw null; set => throw null; }
        public T[] ToArray() => throw null;
        public void Dispose() => throw null;
        public IEnumerator<T> GetEnumerator() => throw null;
        IEnumerator IEnumerable.GetEnumerator() => throw null;
    }
    public struct NativeList<T> : IDisposable where T : unmanaged
    {
        public NativeList(int capacity, Allocator allocator) => throw null;
        public void Add(in T value) => throw null;
        public NativeArray<T> AsArray() => throw null;
        public void Dispose() => throw null;
    }
}

namespace Unity.Entities
{
    using Unity.Collections;
    using Unity.Jobs;

    public interface IComponentData { }
    public interface IBufferElementData { }
    public interface IEnableableComponent { }
    public struct Entity : IEquatable<Entity>
    {
        public int Index, Version;
        public static Entity Null => throw null;
        public bool Equals(Entity other) => throw null;
        public static bool operator ==(Entity a, Entity b) => throw null;
        public static bool operator !=(Entity a, Entity b) => throw null;
    }
    public struct ComponentType
    {
        public static ComponentType ReadOnly<T>() => throw null;
        public static ComponentType Exclude<T>() => throw null;
    }
    public class EntityQueryDesc { public ComponentType[] All, Any, None; }
    public struct EntityQuery
    {
        public bool IsEmptyIgnoreFilter => throw null;
        public NativeArray<Entity> ToEntityArray(Allocator allocator) => throw null;
    }
    public struct DynamicBuffer<T> where T : unmanaged
    {
        public int Length => throw null;
        public T this[int i] { get => throw null; set => throw null; }
        public void ResizeUninitialized(int length) => throw null;
        public NativeArray<T> AsNativeArray() => throw null;
    }
    public struct EntityManager
    {
        public bool Exists(Entity e) => throw null;
        public bool HasComponent<T>(Entity e) => throw null;
        public bool HasBuffer<T>(Entity e) where T : unmanaged, IBufferElementData => throw null;
        public bool IsComponentEnabled<T>(Entity e) where T : unmanaged, IEnableableComponent => throw null;
        public T GetComponentData<T>(Entity e) where T : unmanaged, IComponentData => throw null;
        public DynamicBuffer<T> GetBuffer<T>(Entity e, bool isReadOnly = false) where T : unmanaged, IBufferElementData => throw null;
        public bool AddComponent<T>(Entity e) where T : unmanaged, IComponentData => throw null;
        public void DestroyEntity(EntityQuery query) => throw null;
    }
    public struct EntityCommandBuffer
    {
        public Entity CreateEntity() => throw null;
        public void AddComponent<T>(Entity e, T data) where T : unmanaged, IComponentData => throw null;
        public DynamicBuffer<T> AddBuffer<T>(Entity e) where T : unmanaged, IBufferElementData => throw null;
    }
    public struct ComponentLookup<T> where T : unmanaged, IComponentData { }
    public class World
    {
        public static World DefaultGameObjectInjectionWorld => throw null;
        public T GetOrCreateSystemManaged<T>() where T : ComponentSystemBase => throw null;
        public T GetExistingSystemManaged<T>() where T : ComponentSystemBase => throw null;
    }
    public abstract class ComponentSystemBase
    {
        public World World => throw null;
        public EntityManager EntityManager => throw null;
        public bool Enabled { get; set; }
        protected EntityQuery GetEntityQuery(params ComponentType[] types) => throw null;
        protected EntityQuery GetEntityQuery(params EntityQueryDesc[] desc) => throw null;
        protected ComponentLookup<T> GetComponentLookup<T>(bool isReadOnly = false) where T : unmanaged, IComponentData => throw null;
        protected virtual void OnCreate() => throw null;
        protected virtual void OnDestroy() => throw null;
        protected virtual void OnStartRunning() => throw null;
        protected virtual void OnStopRunning() => throw null;
    }
    public abstract class SystemBase : ComponentSystemBase
    {
        protected JobHandle Dependency { get; set; }
        protected abstract void OnUpdate();
    }
}

namespace UnityEngine
{
    public class Object { public static void Destroy(Object o) => throw null; }
    public class Transform : Object { }
    public struct RaycastHit { }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a) => throw null; }
    public static class Time { public static float unscaledTime => throw null; }
    public class Texture : Object { public virtual int width => throw null; public virtual int height => throw null; }
    public class Texture2D : Texture
    {
        public Texture2D(int width, int height, Experimental.Rendering.GraphicsFormat format, Experimental.Rendering.TextureCreationFlags flags) => throw null;
        public void SetPixelData<T>(T[] data, int mipLevel, int sourceDataStartIndex = 0) => throw null;
        public void Apply(bool updateMipmaps) => throw null;
    }
}
namespace UnityEngine.Experimental.Rendering
{
    public enum GraphicsFormat { R16_UNorm }
    public enum TextureCreationFlags { None }
}
namespace UnityEngine.Rendering
{
    public struct AsyncGPUReadbackRequest
    {
        public bool hasError => throw null;
        public void WaitForCompletion() => throw null;
        public Unity.Collections.NativeArray<T> GetData<T>(int layer = 0) where T : struct => throw null;
    }
    public static class AsyncGPUReadback { public static AsyncGPUReadbackRequest Request(Texture src, int mipIndex = 0) => throw null; }
}
namespace UnityEngine.InputSystem
{
    public enum InputActionPhase { Performed }
    public enum Key { Enter, NumpadEnter, Escape, Tab, LeftBracket, RightBracket, PageUp, PageDown, M, N, R, T, V, Z }
    public class ButtonControl { public bool wasPressedThisFrame => throw null; public bool isPressed => throw null; }
    public class Keyboard
    {
        public static Keyboard current => throw null;
        public ButtonControl this[Key key] => throw null;
        public ButtonControl shiftKey => throw null;
        public ButtonControl ctrlKey => throw null;
    }
}
