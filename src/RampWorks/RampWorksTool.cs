using System;
using System.Collections.Generic;
using System.Linq;
using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using Game.Simulation;
using Game.Tools;
using OpenTools.Core;
using OpenTools.Kit;
using RampWorks.Core;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.InputSystem;

namespace RampWorks
{
    public sealed partial class RampWorksTool : PlacementTool
    {
        private enum Shape { Straight, Curve, SCurve, UTurn, Loop, Roundabout, FreeDraw, Parallel }

        /// <summary>A clicked point: on the ground, on a node, or on an edge.</summary>
        private struct Anchor
        {
            public float3 Position;
            public Entity Net;      // node or edge, or Null for the ground
            public float Delta;     // place on the edge
            public Entity Edge;     // edge under the cursor, for Parallel
            public Vec2[] Ways;     // directions in which a road can go on from here
        }

        private const float NodeReach = 8f;

        private readonly List<Anchor> anchors = new List<Anchor>();
        private NetToolSystem netTool;
        private Shape shape;
        private Anchor cursor;
        private RampPath path;
        private Entity prefab;
        private double radius = 40;
        private float startLift, lift;
        private bool mirrored, finished;

        public override string toolID => "RampWorks";
        protected override global::Game.Settings.Setting Options => Mod.Settings;

        protected override void OnCreate()
        {
            base.OnCreate();
            netTool = World.GetOrCreateSystemManaged<NetToolSystem>();
        }

        protected override void OnStartRunning()
        {
            base.OnStartRunning();
            var picked = netTool.GetPrefab();
            prefab = picked != null ? m_PrefabSystem.GetEntity(picked) : Entity.Null;
            if (prefab != Entity.Null && !EntityManager.HasComponent<NetGeometryData>(prefab)) prefab = Entity.Null;
            Restart();
        }

        private void Restart()
        {
            anchors.Clear();
            finished = false;
            lift = 0;
            startLift = 0;
            Changed();
        }

        public override void InitializeRaycast()
        {
            base.InitializeRaycast();
            if (prefab == Entity.Null || !(Mod.Settings.Snap || shape == Shape.Parallel)) return;
            m_ToolRaycastSystem.typeMask |= TypeMask.Net;
            m_ToolRaycastSystem.collisionMask |= CollisionMask.Overground;
            m_ToolRaycastSystem.netLayerMask = EntityManager.GetComponentData<NetData>(prefab).m_ConnectLayers;
        }

        protected override bool FindCursor(out float3 position)
        {
            position = default;
            if (!GetRaycastResult(out Entity entity, out RaycastHit hit)) return false;
            var found = new Anchor { Position = hit.m_HitPosition, Ways = new Vec2[0] };
            if (EntityManager.HasComponent<Edge>(entity) && EntityManager.HasComponent<Curve>(entity)) SnapToEdge(ref found, entity, hit.m_CurvePosition);
            else if (EntityManager.HasComponent<Node>(entity)) SnapToNode(ref found, entity);
            position = found.Position;
            // The preview follows the cursor until the last point is set.
            if (!finished && (math.distance(position, cursor.Position) > 0.05f || found.Net != cursor.Net)) Changed();
            cursor = found;
            return true;
        }

        private void SnapToEdge(ref Anchor a, Entity edge, float delta)
        {
            var curve = EntityManager.GetComponentData<Curve>(edge).m_Bezier;
            a.Edge = edge;
            delta = math.saturate(delta);
            var ends = EntityManager.GetComponentData<Edge>(edge);
            var p = MathUtils.Position(curve, delta);
            if (math.distance(p.xz, curve.a.xz) < NodeReach) { SnapToNode(ref a, ends.m_Start); return; }
            if (math.distance(p.xz, curve.d.xz) < NodeReach) { SnapToNode(ref a, ends.m_End); return; }
            var way = Flat(MathUtils.Tangent(curve, delta)).Normalized;
            a.Position = p;
            a.Net = edge;
            a.Delta = delta;
            a.Ways = new[] { way, way * -1 };
        }

        private void SnapToNode(ref Anchor a, Entity node)
        {
            a.Net = node;
            a.Position = EntityManager.GetComponentData<Node>(node).m_Position;
            var ways = new List<Vec2>();
            if (EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                var edges = EntityManager.GetBuffer<ConnectedEdge>(node, true);
                for (int i = 0; i < edges.Length; i++)
                {
                    var edge = EntityManager.GetComponentData<Edge>(edges[i].m_Edge);
                    var curve = EntityManager.GetComponentData<Curve>(edges[i].m_Edge).m_Bezier;
                    // Straight on past the end of each road.
                    if (edge.m_End == node) ways.Add(Flat(MathUtils.EndTangent(curve)).Normalized);
                    else if (edge.m_Start == node) ways.Add(Flat(MathUtils.StartTangent(curve)).Normalized * -1);
                }
            }
            a.Ways = ways.ToArray();
        }

        protected override bool Cancel()
        {
            if (anchors.Count == 0) return false;
            Restart();
            return true;
        }

        protected override void ReadInput()
        {
            if (KeyPressed(Key.Tab)) { shape = (Shape)(((int)shape + 1) % 8); Restart(); }
            if (KeyPressed(Key.M)) { mirrored = !mirrored; Changed(); }
            if (KeyPressed(Key.LeftBracket)) { radius = Math.Max(5, radius - (radius > 50 ? 10 : 5)); Changed(); }
            if (KeyPressed(Key.RightBracket)) { radius = Math.Min(1000, radius + (radius >= 50 ? 10 : 5)); Changed(); }
            float step = (KeyPressed(Key.PageUp) ? 1 : 0) - (KeyPressed(Key.PageDown) ? 1 : 0);
            if (step != 0)
            {
                // Before the first click the start moves, afterwards the end.
                if (anchors.Count == 0) startLift += step * Mod.Settings.HeightStep;
                lift += step * Mod.Settings.HeightStep;
                Changed();
            }
            if (RightPressed)
            {
                finished = false;
                if (anchors.Count > 0) anchors.RemoveAt(anchors.Count - 1);
                Changed();
            }
            if (!LeftPressed || prefab == Entity.Null) return;
            if (finished) Restart();
            anchors.Add(cursor);
            finished = shape != Shape.FreeDraw && anchors.Count >= PointsNeeded;
            Changed();
        }

        /// <summary>A start on the bare ground has no direction, so one more click gives it.</summary>
        private bool NeedsDirection => (shape == Shape.Curve || shape == Shape.SCurve || shape == Shape.UTurn || shape == Shape.Loop)
            && (anchors.Count > 0 ? anchors[0] : cursor).Ways?.Length == 0;

        private int PointsNeeded => (shape == Shape.Roundabout ? 1 : 2) + (NeedsDirection ? 1 : 0);

        private static Vec2 Way(Anchor a, Vec2 towards)
        {
            var best = towards.Normalized;
            double most = double.MinValue;
            foreach (var way in a.Ways)
            {
                double dot = Vec2.Dot(way, towards);
                if (dot > most) { most = dot; best = way; }
            }
            return best;
        }

        private List<Curve2> Draft()
        {
            var points = new List<Anchor>(anchors);
            if (!finished && HasCursor) points.Add(cursor);
            if (points.Count == 0) return new List<Curve2>();
            var a = points[0];
            var start = Flat(a.Position);
            if (shape == Shape.Roundabout) return Shapes.Roundabout(start, radius, clockwise: LeftHandTraffic != mirrored);
            if (points.Count < 2) return new List<Curve2>();

            var last = points[points.Count - 1];
            var end = Flat(last.Position);
            // With a start on the ground the second point only gives the direction.
            if (NeedsDirection && points.Count < 3) return Shapes.Straight(start, end);
            var direction = NeedsDirection ? (Flat(points[1].Position) - start).Normalized : Way(a, end - start);
            double side = (Vec2.Cross(direction, end - start) >= 0 ? 1 : -1) * (mirrored ? -1 : 1);
            switch (shape)
            {
                case Shape.Straight: return Shapes.Straight(start, end);
                case Shape.Curve: return Shapes.Curve(start, direction, end, radius);
                case Shape.SCurve:
                    // Joins a road along its direction; on the ground it ends parallel to the start.
                    return Shapes.SCurve(start, direction, end, last.Ways.Length > 0 ? Way(last, end - start) : direction);
                case Shape.UTurn:
                    return Shapes.UTurn(start, direction, side * Math.Max(10, Math.Abs(Vec2.Dot(end - start, direction.Left))));
                case Shape.Loop: return Shapes.Loop(start, direction, side * radius, Mod.Settings.LoopAngle * Math.PI / 180);
                case Shape.FreeDraw: return Shapes.FreeDraw(points.Select(p => Flat(p.Position)).ToList());
                default: // Parallel: the distance and the side come from the cursor
                    if (a.Edge == Entity.Null || !IsAlive(a.Edge)) return new List<Curve2>();
                    var c = EntityManager.GetComponentData<Curve>(a.Edge).m_Bezier;
                    var road = new Curve2(Flat(c.a), Flat(c.b), Flat(c.c), Flat(c.d));
                    double nearest = double.MaxValue, offset = 0;
                    for (int i = 0; i <= 32; i++)
                    {
                        var away = end - road.Point(i / 32.0);
                        if (away.Length >= nearest) continue;
                        nearest = away.Length;
                        offset = away.Length * Math.Sign(Vec2.Dot(away, road.Tangent(i / 32.0).Left));
                    }
                    return Shapes.Parallel(new[] { road }, mirrored ? -offset : offset);
            }
        }

        protected override bool WritePreview(Definitions output)
        {
            path = null;
            var heights = Terrain.GetHeightData(true);
            if (prefab == Entity.Null || !heights.isCreated) return false;
            var curves = Draft();
            if (curves.Count == 0) return false;

            Anchor a = anchors.Count > 0 ? anchors[0] : cursor, b = finished ? anchors[anchors.Count - 1] : cursor;
            double startHeight, endHeight;
            bool joinsStart = false, joinsEnd = false;
            if (shape == Shape.Parallel)
            {
                var c = EntityManager.GetComponentData<Curve>(a.Edge).m_Bezier;
                startHeight = c.a.y + startLift;
                endHeight = c.d.y + lift;
            }
            else
            {
                joinsStart = shape != Shape.Roundabout && a.Net != Entity.Null && IsAlive(a.Net) && startLift == 0;
                // Only shapes that end where the cursor is can join a road there.
                joinsEnd = (shape == Shape.Straight || shape == Shape.Curve || shape == Shape.SCurve || shape == Shape.FreeDraw)
                    && b.Net != Entity.Null && IsAlive(b.Net) && lift == 0 && (curves[curves.Count - 1].D - Flat(b.Position)).Length < 0.1;
                startHeight = a.Position.y + startLift;
                endHeight = shape == Shape.Roundabout ? startHeight
                    : joinsEnd ? b.Position.y : GroundHeight(ref heights, curves[curves.Count - 1].D) + lift;
            }
            path = new RampPath(curves, startHeight, endHeight);

            float Elevation(Vec2 p, double y)
            {
                float e = (float)y - GroundHeight(ref heights, p);
                return Math.Abs(e) < 1f ? 0f : e; // small bumps are levelled, not bridged
            }
            for (int i = 0; i < curves.Count; i++)
            {
                double y0 = path.HeightAt(i, 0), y1 = path.HeightAt(i, 1), third = (y1 - y0) / 3;
                float3 At(Vec2 p, double y) => new float3((float)p.X, (float)y, (float)p.Z);
                var curve = new Bezier4x3(At(curves[i].A, y0), At(curves[i].B, y0 + third), At(curves[i].C, y1 - third), At(curves[i].D, y1));
                var start = new CoursePos { m_Elevation = Elevation(curves[i].A, y0) };
                var end = new CoursePos { m_Elevation = Elevation(curves[i].D, y1) };
                if (i == 0 && joinsStart) { start.m_Entity = a.Net; start.m_SplitPosition = a.Delta; }
                if (i == curves.Count - 1 && joinsEnd) { end.m_Entity = b.Net; end.m_SplitPosition = b.Delta; }
                output.Net(prefab, curve, start, end, i + 1);
            }
            return true;
        }

        /// <summary>New edges that lie on the drawn path. Halves of a road that was split at its ends do not.</summary>
        protected override bool IsMine(Entity e)
        {
            if (path == null || !EntityManager.HasComponent<Curve>(e)) return false;
            if (EntityManager.GetComponentData<PrefabRef>(e).m_Prefab != prefab) return false;
            var middle = Flat(MathUtils.Position(EntityManager.GetComponentData<Curve>(e).m_Bezier, 0.5f));
            foreach (var c in path.Curves)
                for (int i = 0; i < 64; i++)
                    if (Geo.SegmentDistance(c.Point(i / 64.0), c.Point((i + 1) / 64.0), middle) < 0.5) return true;
            return false;
        }

        protected override Action Built()
        {
            Restart();
            Notice = "Built. Ctrl+Z removes it";
            return null;
        }

        protected override string TipText()
        {
            if (prefab == Entity.Null) return "Select a road, path or track in the game's menu first, then open RampWorks";
            string title = $"{shape} (Tab changes)";
            if (Notice != null) return title + "\n" + Notice;
            if (path == null)
                return title + "\n" + (shape == Shape.Parallel && anchors.Count == 0 ? "Click the road to follow" : anchors.Count == 0 ? "Click the start" : "No such curve is possible here");
            string text = title + $"\nLength {path.Length:0} m, grade {path.Grade * 100:0.0} %";
            if (!double.IsInfinity(path.MinRadius)) text += $", smallest radius {path.MinRadius:0} m";
            if (Math.Abs(path.Grade) * 100 > Mod.Settings.MaxGrade) text += $"\nSteeper than {Mod.Settings.MaxGrade} %";
            if (NeedsDirection && !finished) text += anchors.Count < 2 ? "\nClick to give the direction" : "";
            return text + (finished ? "\nEnter builds" : "");
        }

        protected override void Draw(OverlayRenderSystem.Buffer buffer)
        {
            if (HasCursor && !finished) Circle(buffer, cursor.Net != Entity.Null ? Good : Bad, cursor.Position, cursor.Net != Entity.Null ? 6f : 2f);
            foreach (var a in anchors) Circle(buffer, Good, a.Position, 4f);
            if (path == null) return;
            var color = Math.Abs(path.Grade) * 100 > Mod.Settings.MaxGrade ? Bad : Good;
            for (int i = 0; i < path.Curves.Count; i++)
                for (int k = 0; k < 8; k++)
                    Line(buffer, color, Point(i, k / 8.0), Point(i, (k + 1) / 8.0), 0.4f);
        }

        private float3 Point(int curve, double t)
        {
            var p = path.Curves[curve].Point(t);
            return new float3((float)p.X, (float)path.HeightAt(curve, t), (float)p.Z);
        }
    }
}
