// The game's own types, reduced to what the mods use. Names that exist in several game namespaces are kept in
// all of them, so that an ambiguous reference fails here too.
using System;
using System.Collections.Generic;
using Colossal;
using Colossal.Collections;
using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace Game
{
    public enum GameMode { None, Game, Editor }
    public enum SystemUpdatePhase { ToolUpdate, PostTool, UIUpdate, UITooltip, ModificationEnd, Serialize }
    public class UpdateSystem
    {
        public void UpdateAt<T>(SystemUpdatePhase phase) where T : ComponentSystemBase => throw null;
        public void UpdateBefore<T, TOther>(SystemUpdatePhase phase) where T : ComponentSystemBase where TOther : ComponentSystemBase => throw null;
    }
    public abstract class GameSystemBase : SystemBase
    {
        protected virtual void OnGamePreload(Purpose purpose, GameMode mode) => throw null;
        protected virtual void OnGameLoadingComplete(Purpose purpose, GameMode mode) => throw null;
    }
    public class SafeCommandBufferSystem : SystemBase
    {
        public EntityCommandBuffer CreateCommandBuffer() => throw null;
        protected override void OnUpdate() => throw null;
    }
}
namespace Game.Serialization { public class SerializerSystem : GameSystemBase { protected override void OnUpdate() => throw null; } }
namespace Game.City { public class CityConfigurationSystem : GameSystemBase { public bool leftHandTraffic => throw null; protected override void OnUpdate() => throw null; } }
namespace Game.Modding
{
    public interface IMod { void OnLoad(UpdateSystem updateSystem); void OnDispose(); }
    public abstract class ModSetting : Settings.Setting
    {
        public ModSetting(IMod mod) { }
        public void RegisterInOptionsUI() => throw null;
        public void UnregisterInOptionsUI() => throw null;
        public void RegisterKeyBindings() => throw null;
        public Input.ProxyAction GetAction(string name) => throw null;
        public string GetSettingsLocaleID() => throw null;
        public string GetOptionTabLocaleID(string tab) => throw null;
        public string GetOptionLabelLocaleID(string option) => throw null;
        public string GetOptionDescLocaleID(string option) => throw null;
        public string GetBindingMapLocaleID() => throw null;
        public string GetBindingKeyLocaleID(string action) => throw null;
        public string GetEnumValueLocaleID<T>(T value) where T : Enum => throw null;
    }
}
namespace Game.Settings
{
    public delegate void OnSettingsAppliedHandler(Setting setting);
    public abstract class Setting { public event OnSettingsAppliedHandler onSettingsApplied; public abstract void SetDefaults(); }
    public class SettingsUISectionAttribute : Attribute { public SettingsUISectionAttribute(string tab, string group) { } }
    public class SettingsUIButtonAttribute : Attribute { }
    public class SettingsUISliderAttribute : Attribute { public float min, max, step; public string unit; }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class SettingsUIKeyboardActionAttribute : Attribute
    {
        public SettingsUIKeyboardActionAttribute(string name, Input.ActionType type, string[] usages = null) { }
    }
    public class SettingsUIKeyboardBindingAttribute : Attribute
    {
        public SettingsUIKeyboardBindingAttribute(Input.BindingKeyboard defaultKey, string actionName = null, bool alt = false, bool ctrl = false, bool shift = false) { }
    }
}
namespace Game.Input
{
    public enum ActionType { Button }
    public enum BindingKeyboard { None, B, E, F, I, Z }
    public struct ProxyBinding { }
    public interface IProxyAction
    {
        bool shouldBeEnabled { get; set; }
        bool WasPressedThisFrame();
        bool IsPressed();
    }
    public class ProxyAction : IProxyAction
    {
        public bool shouldBeEnabled { get; set; }
        public event Action<ProxyAction, UnityEngine.InputSystem.InputActionPhase> onInteraction;
        public bool WasPressedThisFrame() => throw null;
        public bool IsPressed() => throw null;
    }
    public class InputManager
    {
        public static InputManager instance => throw null;
        public bool controlOverWorld => throw null;
        public bool hasInputFieldFocus => throw null;
    }
}
namespace Game.SceneFlow
{
    public class GameManager
    {
        public static GameManager instance => throw null;
        public Colossal.Localization.LocalizationManager localizationManager => throw null;
    }
}
namespace Colossal.Localization
{
    public class LocalizationManager { public string[] GetSupportedLocales() => throw null; public void AddSource(string locale, IDictionarySource source) => throw null; }
}
namespace Game.Common
{
    public struct Created : IComponentData { }
    public struct Updated : IComponentData { }
    public struct Applied : IComponentData { }
    public struct Deleted : IComponentData { }
    public struct Owner : IComponentData { public Entity m_Owner; }
    [Flags] public enum TypeMask { Terrain = 1, Net = 2 }
    [Flags] public enum CollisionMask { OnGround = 1, Overground = 2 }
    public struct RaycastHit { public float3 m_HitPosition; public float m_CurvePosition; }
    public struct QuadTreeBoundsXZ { public Bounds3 m_Bounds; }
}
namespace Game.Areas
{
    public enum AreaType { None, Surface }
    public struct Area : IComponentData { }
    public struct Node : IBufferElementData { public Node(float3 position, float elevation) => throw null; }
    public struct SubArea : IBufferElementData { public Entity m_Area; }
    public class SearchSystem : GameSystemBase { protected override void OnUpdate() => throw null; }
}
namespace Game.Objects
{
    public struct Object : IComponentData { }
    public struct Color : IComponentData { }
    public struct Elevation : IComponentData { public float m_Elevation; }
    public struct SubObject : IBufferElementData { public Entity m_SubObject; }
    public struct Transform : IComponentData { public float3 m_Position; public quaternion m_Rotation; }
    public class SearchSystem : GameSystemBase
    {
        public NativeQuadTree<Entity, Common.QuadTreeBoundsXZ> GetStaticSearchTree(bool readOnly, out JobHandle dependencies) => throw null;
        protected override void OnUpdate() => throw null;
    }
}
namespace Game.Net
{
    [Flags] public enum Layer : uint { None }
    public struct Edge : IComponentData { public Entity m_Start, m_End; }
    public struct Node : IComponentData { public float3 m_Position; }
    public struct Curve : IComponentData { public Bezier4x3 m_Bezier; public float m_Length; }
    public struct Elevation : IComponentData { public float2 m_Elevation; }
    public struct ConnectedEdge : IBufferElementData { public Entity m_Edge; }
    public struct SubNet : IBufferElementData { public Entity m_SubNet; }
    public struct Upgraded : IComponentData { public Prefabs.CompositionFlags m_Flags; }
    public static class NetUtils
    {
        public static Prefabs.SubNet GetSubNet(DynamicBuffer<Prefabs.SubNet> subNets, int index, bool lefthandTraffic, ref ComponentLookup<Prefabs.NetGeometryData> netGeometryLookup) => throw null;
        public static quaternion GetNodeRotation(float3 tangent) => throw null;
        public static Bezier4x3 StraightCurve(float3 start, float3 end) => throw null;
    }
    public class SearchSystem : GameSystemBase
    {
        public NativeQuadTree<Entity, Common.QuadTreeBoundsXZ> GetNetSearchTree(bool readOnly, out JobHandle dependencies) => throw null;
        protected override void OnUpdate() => throw null;
    }
}
namespace Game.Zones
{
    public enum AreaType : byte { None, Residential, Commercial, Industrial }
    [Flags] public enum CellFlags : ushort { None = 0, Blocked = 1, Roadside = 2, Visible = 4, Occupied = 8, RoadLeft = 16, RoadRight = 32 }
    public struct ZoneType { public ushort m_Index; }
    public struct Block : IComponentData { public float3 m_Position; public float2 m_Direction; public int2 m_Size; }
    public struct Cell : IBufferElementData { public CellFlags m_State; public ZoneType m_Zone; }
    public static class ZoneUtils
    {
        public static float3 GetCellPosition(Block block, int2 cellIndex) => throw null;
        public static int2 GetCellIndex(Block block, float2 position) => throw null;
    }
    public class SearchSystem : GameSystemBase
    {
        public NativeQuadTree<Entity, Bounds2> GetSearchTree(bool readOnly, out JobHandle dependencies) => throw null;
        protected override void OnUpdate() => throw null;
    }
}
namespace Game.Economy { [Flags] public enum Resource : ulong { NoResource = 0 } }
namespace Game.Prefabs
{
    public abstract class PrefabBase { public string name; public bool isBuiltin => throw null; }
    public class StaticObjectPrefab : PrefabBase { }
    public class BuildingPrefab : StaticObjectPrefab { }
    public class NetPrefab : PrefabBase { }
    public class PrefabSystem : GameSystemBase
    {
        public bool TryGetPrefab<T>(Entity entity, out T prefab) where T : PrefabBase => throw null;
        public Entity GetEntity(PrefabBase prefab) => throw null;
        protected override void OnUpdate() => throw null;
    }
    [Flags] public enum BuildingFlags : uint { LeftAccess = 1, RightAccess = 2 }
    public struct PrefabData : IComponentData { }
    public struct PrefabRef : IComponentData { public Entity m_Prefab; }
    public struct Locked : IComponentData, IEnableableComponent { }
    public struct TreeData : IComponentData { }
    public struct PlantData : IComponentData { }
    public struct FenceData : IComponentData { }
    public struct NetFenceData : IComponentData { }
    public struct SignatureBuildingData : IComponentData { }
    public struct PlaceholderObjectElement : IBufferElementData { public Entity m_Object; }
    public struct AreaGeometryData : IComponentData { public Areas.AreaType m_Type; }
    public struct ObjectGeometryData : IComponentData { public Bounds3 m_Bounds; public float3 m_Size; }
    public struct BuildingData : IComponentData { public int2 m_LotSize; public BuildingFlags m_Flags; }
    public struct SpawnableBuildingData : IComponentData { public Entity m_ZonePrefab; public byte m_Level; }
    public struct ZoneData : IComponentData { public Zones.ZoneType m_ZoneType; public Zones.AreaType m_AreaType; public bool IsOffice() => throw null; }
    public struct ZonePropertiesData : IComponentData { public bool m_ScaleResidentials; public float m_ResidentialProperties; public Economy.Resource m_AllowedSold; }
    public struct NetData : IComponentData { public Net.Layer m_ConnectLayers; }
    public struct NetGeometryData : IComponentData { public float m_DefaultWidth; }
    public struct SubArea : IBufferElementData { public Entity m_Prefab; public int2 m_NodeRange; }
    public struct SubAreaNode : IBufferElementData { public float3 m_Position; }
    public struct CompositionFlags { }
    public struct SubNet : IBufferElementData { public Entity m_Prefab; public Bezier4x3 m_Curve; public int2 m_NodeIndex, m_ParentMesh; public CompositionFlags m_Upgrades; }
}
namespace Game.Simulation
{
    public struct TerrainHeightData { public bool isCreated => throw null; }
    public static class TerrainUtils { public static float SampleHeight(ref TerrainHeightData data, float3 position) => throw null; }
    public class TerrainSystem : GameSystemBase
    {
        public UnityEngine.Texture heightmap => throw null;
        public float2 heightScaleOffset => throw null;
        public float2 playableArea => throw null;
        public float2 playableOffset => throw null;
        public TerrainHeightData GetHeightData(bool waitForPending = false) => throw null;
        public void ReplaceHeightmap(UnityEngine.Texture2D map) => throw null;
        protected override void OnUpdate() => throw null;
    }
    public class ResidentialDemandSystem : GameSystemBase
    {
        public int3 buildingDemand => throw null;
        public NativeArray<int> GetLowDensityDemandFactors(out JobHandle deps) => throw null;
        public NativeArray<int> GetMediumDensityDemandFactors(out JobHandle deps) => throw null;
        public NativeArray<int> GetHighDensityDemandFactors(out JobHandle deps) => throw null;
        protected override void OnUpdate() => throw null;
    }
    public class CommercialDemandSystem : GameSystemBase
    {
        public int buildingDemand => throw null;
        public NativeArray<int> GetDemandFactors(out JobHandle deps) => throw null;
        protected override void OnUpdate() => throw null;
    }
    public class IndustrialDemandSystem : GameSystemBase
    {
        public int industrialBuildingDemand => throw null;
        public int officeBuildingDemand => throw null;
        public NativeArray<int> GetIndustrialDemandFactors(out JobHandle deps) => throw null;
        public NativeArray<int> GetOfficeDemandFactors(out JobHandle deps) => throw null;
        protected override void OnUpdate() => throw null;
    }
}
namespace Game.Rendering
{
    public class OverlayRenderSystem : GameSystemBase
    {
        [Flags] public enum StyleFlags { Grid = 1, Projected = 2 }
        public struct Buffer
        {
            public void DrawLine(UnityEngine.Color outline, UnityEngine.Color fill, float outlineWidth, StyleFlags style, Line3.Segment line, float width, float2 roundness) => throw null;
            public void DrawCircle(UnityEngine.Color outline, UnityEngine.Color fill, float outlineWidth, StyleFlags style, float2 direction, float3 position, float diameter) => throw null;
        }
        public Buffer GetBuffer(out JobHandle dependencies) => throw null;
        protected override void OnUpdate() => throw null;
    }
}
namespace Game.Tools
{
    public enum ApplyMode { None, Clear, Apply }
    [Flags] public enum CoursePosFlags : uint { IsFirst = 1, IsLast = 2, IsLeft = 4, IsRight = 8 }
    public struct Temp : IComponentData { }
    public struct ControlPoint { public float3 m_Position, m_HitPosition; }
    public struct CreationDefinition : IComponentData { public Entity m_Prefab; public int m_RandomSeed; }
    public struct OwnerDefinition : IComponentData { public Entity m_Prefab; public float3 m_Position; public quaternion m_Rotation; }
    public struct ObjectDefinition : IComponentData
    {
        public float3 m_Position, m_LocalPosition, m_Scale;
        public quaternion m_Rotation, m_LocalRotation;
        public float m_Intensity, m_Age;
        public int m_Probability, m_PrefabSubIndex, m_ParentMesh;
    }
    public struct CoursePos
    {
        public Entity m_Entity;
        public float3 m_Position;
        public quaternion m_Rotation;
        public float2 m_Elevation;
        public float m_CourseDelta, m_SplitPosition;
        public CoursePosFlags m_Flags;
        public int m_ParentMesh;
    }
    public struct NetCourse : IComponentData { public CoursePos m_StartPosition, m_EndPosition; public Bezier4x3 m_Curve; public float2 m_Elevation; public float m_Length; public int m_FixedIndex; }
    public class ToolOutputBarrier : SafeCommandBufferSystem { }
    public class ToolRaycastSystem : GameSystemBase
    {
        public Common.TypeMask typeMask { get; set; }
        public Common.CollisionMask collisionMask { get; set; }
        public Net.Layer netLayerMask { get; set; }
        protected override void OnUpdate() => throw null;
    }
    public class ToolSystem : GameSystemBase { public ToolBaseSystem activeTool { get; set; } protected override void OnUpdate() => throw null; }
    public abstract class ToolBaseSystem : GameSystemBase
    {
        protected ToolSystem m_ToolSystem;
        protected Prefabs.PrefabSystem m_PrefabSystem;
        protected ToolRaycastSystem m_ToolRaycastSystem;
        protected DefaultToolSystem m_DefaultToolSystem;
        protected Input.IProxyAction applyAction => throw null;
        protected Input.IProxyAction secondaryApplyAction => throw null;
        protected Input.IProxyAction cancelAction => throw null;
        public bool requireZones { get; protected set; }
        public ApplyMode applyMode { get; protected set; }
        public abstract string toolID { get; }
        public abstract Prefabs.PrefabBase GetPrefab();
        public abstract bool TrySetPrefab(Prefabs.PrefabBase prefab);
        public virtual void InitializeRaycast() => throw null;
        protected virtual bool GetRaycastResult(out ControlPoint controlPoint) => throw null;
        protected virtual bool GetRaycastResult(out Entity entity, out Common.RaycastHit hit) => throw null;
        protected virtual bool GetAllowApply() => throw null;
        protected EntityQuery GetDefinitionQuery() => throw null;
        protected JobHandle DestroyDefinitions(EntityQuery group, ToolOutputBarrier barrier, JobHandle inputDeps) => throw null;
        protected virtual JobHandle OnUpdate(JobHandle inputDeps) => throw null;
        protected sealed override void OnUpdate() => throw null;
    }

    public class DefaultToolSystem : ToolBaseSystem
    {
        public override string toolID => throw null;
        public override Prefabs.PrefabBase GetPrefab() => throw null;
        public override bool TrySetPrefab(Prefabs.PrefabBase prefab) => throw null;
    }
    public class NetToolSystem : ToolBaseSystem
    {
        public override string toolID => throw null;
        public override Prefabs.PrefabBase GetPrefab() => throw null;
        public override bool TrySetPrefab(Prefabs.PrefabBase prefab) => throw null;
    }
}
namespace Game.UI
{
    public abstract class UISystemBase : GameSystemBase
    {
        public virtual GameMode gameMode => throw null;
        protected void AddBinding(Colossal.UI.Binding.IBinding binding) => throw null;
        protected override void OnUpdate() => throw null;
    }
}
namespace Game.UI.Localization { public struct LocalizedString { public static LocalizedString Value(string value) => throw null; } }
namespace Game.UI.Tooltip
{
    public interface IWidget { }
    public class StringTooltip : IWidget { public string path { get; set; } public Localization.LocalizedString value { get; set; } }
    public abstract class TooltipSystemBase : GameSystemBase { protected void AddMouseTooltip(IWidget tooltip) => throw null; }
}
