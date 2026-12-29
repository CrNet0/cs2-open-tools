using Colossal.Mathematics;
using Game;
using Game.Common;
using Game.Input;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using Game.Simulation;
using Game.Tools;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using OpenTools.Core;

namespace OpenTools.Kit
{
    /// <summary>A tool that follows the cursor on the ground, draws an overlay and shows one text.</summary>
    public abstract partial class PointerTool : ToolBaseSystem
    {
        protected static readonly Color Good = new Color(0.35f, 0.8f, 1f, 0.9f), Bad = new Color(1f, 0.35f, 0.25f, 0.9f);

        protected TerrainSystem Terrain;
        private OverlayRenderSystem overlay;
        private CursorTip tip;

        /// <summary>Ground position under the cursor; only valid while HasCursor.</summary>
        protected float3 Cursor;
        protected bool HasCursor;

        public override PrefabBase GetPrefab() => null;
        public override bool TrySetPrefab(PrefabBase prefab) => false;

        /// <summary>Starts the tool, or goes back to the normal cursor.</summary>
        public void Toggle() => m_ToolSystem.activeTool = m_ToolSystem.activeTool == this ? (ToolBaseSystem)m_DefaultToolSystem : this;

        protected abstract JobHandle Step(JobHandle deps);
        protected abstract void Draw(OverlayRenderSystem.Buffer buffer);
        protected abstract string TipText();
        /// <summary>Esc: undo one level of input. Returns false when there was nothing to cancel, which closes the tool.</summary>
        protected abstract bool Cancel();

        protected override void OnCreate()
        {
            base.OnCreate();
            Terrain = World.GetOrCreateSystemManaged<TerrainSystem>();
            overlay = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            tip = World.GetOrCreateSystemManaged<CursorTip>();
        }

        protected override void OnStartRunning()
        {
            base.OnStartRunning();
            applyAction.shouldBeEnabled = true;
            secondaryApplyAction.shouldBeEnabled = true;
            cancelAction.shouldBeEnabled = true; // claims Esc, so that the game does not react to it as well
        }

        protected override void OnStopRunning()
        {
            tip.Text = null;
            base.OnStopRunning();
        }

        public override void InitializeRaycast()
        {
            base.InitializeRaycast();
            m_ToolRaycastSystem.typeMask = TypeMask.Terrain;
            m_ToolRaycastSystem.collisionMask = CollisionMask.OnGround;
        }

        protected override JobHandle OnUpdate(JobHandle inputDeps)
        {
            applyMode = ApplyMode.None;
            HasCursor = false;
            var input = InputManager.instance;
            if (input != null && input.controlOverWorld) HasCursor = FindCursor(out Cursor) && math.all(math.isfinite(Cursor));

            if (KeyPressed(Key.Escape) && !Cancel())
            {
                m_ToolSystem.activeTool = m_DefaultToolSystem;
                return inputDeps;
            }
            inputDeps = Step(inputDeps);
            tip.Text = HasCursor ? TipText() : null;

            var buffer = overlay.GetBuffer(out var overlayDeps);
            overlayDeps.Complete();
            Draw(buffer);
            return inputDeps;
        }

        protected virtual bool FindCursor(out float3 position)
        {
            bool hit = GetRaycastResult(out ControlPoint point);
            position = point.m_HitPosition;
            return hit;
        }

        protected bool LeftPressed => HasCursor && applyAction.WasPressedThisFrame();
        protected bool RightPressed => HasCursor && secondaryApplyAction.WasPressedThisFrame();
        protected bool LeftHeld => HasCursor && applyAction.IsPressed();
        /// <summary>Still held, even while the cursor is over a panel or off the map.</summary>
        protected bool LeftDown => applyAction.IsPressed();
        protected bool RightHeld => HasCursor && secondaryApplyAction.IsPressed();

        /// <summary>A key that is not going into a text field. Exact: Shift and Ctrl must match.</summary>
        protected static bool KeyPressed(Key key, bool shift = false, bool ctrl = false)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || InputManager.instance == null || InputManager.instance.hasInputFieldFocus) return false;
            return keyboard[key].wasPressedThisFrame && keyboard.shiftKey.isPressed == shift && keyboard.ctrlKey.isPressed == ctrl;
        }

        protected float GroundHeight(ref TerrainHeightData heights, Vec2 p)
            => TerrainUtils.SampleHeight(ref heights, new float3((float)p.X, 0, (float)p.Z));

        protected bool IsAlive(Entity e) => EntityManager.Exists(e) && !EntityManager.HasComponent<Deleted>(e);

        protected static Vec2 Flat(float3 p) => new Vec2(p.x, p.z);

        protected static void Line(OverlayRenderSystem.Buffer buffer, Color color, float3 a, float3 b, float width = 0.6f)
            => buffer.DrawLine(color, color, 0f, OverlayRenderSystem.StyleFlags.Projected, new Line3.Segment(a, b), width, default);

        protected static void Circle(OverlayRenderSystem.Buffer buffer, Color color, float3 centre, float diameter)
            => buffer.DrawCircle(color, new Color(color.r, color.g, color.b, 0.12f), 0.4f,
                OverlayRenderSystem.StyleFlags.Projected, new float2(0f, 1f), centre, diameter);
    }
}
