using System.Collections.Generic;
using Game.Rendering;
using Game.Simulation;
using OpenTools.Core;
using Unity.Mathematics;
using UnityEngine;

namespace OpenTools.Kit
{
    /// <summary>Selects an area: click the corners, or drag a frame.</summary>
    public abstract partial class OutlineTool : PlacementTool
    {
        private const float CloseDistance = 3f, DragDistance = 6f, DoubleClick = 0.35f;

        protected readonly List<Vec2> Outline = new List<Vec2>();
        protected bool Closed { get; private set; }
        private float3 pressed;
        private bool pressing, dragging;
        private float lastClick = -1;

        protected void SetOutline(IEnumerable<Vec2> corners)
        {
            Outline.Clear();
            Outline.AddRange(corners);
            Closed = Outline.Count > 2;
            Changed();
        }

        protected void ClearOutline() => SetOutline(new Vec2[0]);

        protected override bool Cancel()
        {
            if (Outline.Count == 0) return false;
            ClearOutline();
            return true;
        }

        protected void ReadOutline()
        {
            if (RightPressed && Outline.Count > 0)
            {
                if (Closed) Closed = false;
                else Outline.RemoveAt(Outline.Count - 1);
                Changed();
            }
            if (LeftPressed)
            {
                pressed = Cursor;
                pressing = true;
                dragging = false;
            }
            if (!pressing || (!HasCursor && LeftDown)) return;
            if (LeftHeld)
            {
                bool frame = (Outline.Count == 0 || dragging) && math.distance(pressed.xz, Cursor.xz) > DragDistance;
                if (!frame) return;
                dragging = true;
                Outline.Clear();
                Outline.AddRange(new[] { Flat(pressed), new Vec2(Cursor.x, pressed.z), Flat(Cursor), new Vec2(pressed.x, Cursor.z) });
                return;
            }
            pressing = false;
            if (dragging)
            {
                dragging = false;
                Closed = true;
                Changed();
                return;
            }
            if (Closed) ClearOutline(); // a click after closing starts a new area
            float now = Time.unscaledTime;
            bool twice = now - lastClick < DoubleClick;
            lastClick = now;
            var p = Flat(pressed);
            if (Outline.Count > 2 && (twice || (Outline[0] - p).Length < CloseDistance)) Closed = true;
            else if (Outline.Count == 0 || (Outline[Outline.Count - 1] - p).Length > 0.5) Outline.Add(p);
            Changed();
        }

        protected override void Draw(OverlayRenderSystem.Buffer buffer)
        {
            var heights = Terrain.GetHeightData(false);
            if (!heights.isCreated || Outline.Count == 0) return;
            float3 At(Vec2 p) => new float3((float)p.X, GroundHeight(ref heights, p), (float)p.Z);
            var color = Outline.Count < 3 || Geo.IsSimple(Outline) ? Good : Bad;
            bool ring = Closed || dragging;
            for (int i = 0; i < Outline.Count - (ring ? 0 : 1); i++) Line(buffer, color, At(Outline[i]), At(Outline[(i + 1) % Outline.Count]));
            if (ring) return;
            Circle(buffer, color, At(Outline[0]), CloseDistance * 2);
            if (HasCursor) Line(buffer, color, At(Outline[Outline.Count - 1]), Cursor, 0.3f);
        }

        /// <summary>What to do next, or null when the area is ready.</summary>
        protected string OutlineHint()
        {
            if (Outline.Count == 0) return "Click the corners of the area, or drag a frame";
            if (!Closed) return "Click the first corner or double-click to close";
            return Geo.IsSimple(Outline) ? null : "The outline crosses itself";
        }
    }
}
