using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;

namespace OpenTools.Kit
{
    /// <summary>
    /// Writes creation definitions, the game's own way to describe something a tool wants to place.
    /// The game turns them into a preview, checks them, shows the cost, and builds them on apply.
    /// </summary>
    public sealed class Definitions
    {
        private readonly EntityManager entities;
        private readonly EntityCommandBuffer commands;
        private readonly bool leftHandTraffic;
        private ComponentLookup<NetGeometryData> netGeometry;

        public Definitions(EntityManager entities, EntityCommandBuffer commands, bool leftHandTraffic, ComponentLookup<NetGeometryData> netGeometry)
        {
            this.entities = entities;
            this.commands = commands;
            this.leftHandTraffic = leftHandTraffic;
            this.netGeometry = netGeometry;
        }

        private Entity New(Entity prefab, int seed, OwnerDefinition? owner)
        {
            var e = commands.CreateEntity();
            commands.AddComponent(e, new CreationDefinition { m_Prefab = prefab, m_RandomSeed = seed });
            commands.AddComponent(e, default(Updated));
            if (owner.HasValue) commands.AddComponent(e, owner.Value);
            return e;
        }

        public void Object(Entity prefab, float3 position, quaternion rotation, int seed, float age = 0f)
            => commands.AddComponent(New(prefab, seed, null), new ObjectDefinition
            {
                m_Position = position,
                m_LocalPosition = position,
                m_Rotation = rotation,
                m_LocalRotation = rotation,
                m_Scale = 1f,
                m_Intensity = 1f,
                m_Age = age,
                m_Probability = 100,
                m_PrefabSubIndex = -1,
                m_ParentMesh = -1,
            });

        public void Net(Entity prefab, Bezier4x3 curve, CoursePos start, CoursePos end, int seed)
        {
            start.m_ParentMesh = -1;
            end.m_ParentMesh = -1;
            Course(New(prefab, seed, null), curve, start, end);
        }

        private void Course(Entity definition, Bezier4x3 curve, CoursePos start, CoursePos end)
        {
            start.m_Position = curve.a;
            start.m_Rotation = NetUtils.GetNodeRotation(MathUtils.StartTangent(curve));
            start.m_CourseDelta = 0f;
            start.m_Flags |= CoursePosFlags.IsFirst | CoursePosFlags.IsLeft | CoursePosFlags.IsRight;
            end.m_Position = curve.d;
            end.m_Rotation = NetUtils.GetNodeRotation(MathUtils.EndTangent(curve));
            end.m_CourseDelta = 1f;
            end.m_Flags |= CoursePosFlags.IsLast | CoursePosFlags.IsLeft | CoursePosFlags.IsRight;
            commands.AddComponent(definition, new NetCourse
            {
                m_Curve = curve,
                m_Length = MathUtils.Length(curve),
                m_FixedIndex = -1,
                m_Elevation = (start.m_Elevation + end.m_Elevation) * 0.5f,
                m_StartPosition = start,
                m_EndPosition = end,
            });
        }

        /// <summary>An area; the corners are given once, without repeating the first.</summary>
        public void Area(Entity prefab, IReadOnlyList<float3> corners, int seed, OwnerDefinition? owner = null)
        {
            var nodes = commands.AddBuffer<global::Game.Areas.Node>(New(prefab, seed, owner));
            nodes.ResizeUninitialized(corners.Count + 1);
            for (int i = 0; i <= corners.Count; i++)
                nodes[i] = new global::Game.Areas.Node(corners[i % corners.Count], float.MinValue);
        }

        /// <summary>One of the variants behind a placeholder prefab, or the prefab itself.</summary>
        private Entity Real(Entity prefab, int seed)
        {
            if (!entities.HasBuffer<PlaceholderObjectElement>(prefab)) return prefab;
            var variants = entities.GetBuffer<PlaceholderObjectElement>(prefab, true);
            return variants.Length == 0 ? prefab : variants[(seed & 0x7fffffff) % variants.Length].m_Object;
        }

        /// <summary>A building with the ground areas and the paths that belong to its prefab.</summary>
        public void Building(Entity prefab, float3 position, quaternion rotation, int seed)
        {
            Object(prefab, position, rotation, seed);
            var owner = new OwnerDefinition { m_Prefab = prefab, m_Position = position, m_Rotation = rotation };
            float3 World(float3 local) => position + math.mul(rotation, local);

            if (entities.HasBuffer<global::Game.Prefabs.SubArea>(prefab) && entities.HasBuffer<SubAreaNode>(prefab))
            {
                var areas = entities.GetBuffer<global::Game.Prefabs.SubArea>(prefab, true);
                var points = entities.GetBuffer<SubAreaNode>(prefab, true);
                for (int i = 0; i < areas.Length; i++)
                {
                    var corners = new List<float3>();
                    for (int k = areas[i].m_NodeRange.x; k < areas[i].m_NodeRange.y; k++) corners.Add(World(points[k].m_Position));
                    if (corners.Count >= 3) Area(Real(areas[i].m_Prefab, seed), corners, seed, owner);
                }
            }
            if (!entities.HasBuffer<global::Game.Prefabs.SubNet>(prefab)) return;
            var nets = entities.GetBuffer<global::Game.Prefabs.SubNet>(prefab, true);
            // Ends with the same node index are one junction, but their stored positions can differ a little.
            var joints = new Dictionary<int, (float3 Sum, int Count)>();
            void Meet(int node, float3 p)
            {
                if (node < 0) return;
                joints.TryGetValue(node, out var j);
                joints[node] = (j.Sum + p, j.Count + 1);
            }
            float3 Joint(int node, float3 p) => node < 0 ? p : joints[node].Sum / joints[node].Count;
            for (int i = 0; i < nets.Length; i++)
            {
                Meet(nets[i].m_NodeIndex.x, nets[i].m_Curve.a);
                Meet(nets[i].m_NodeIndex.y, nets[i].m_Curve.d);
            }
            for (int i = 0; i < nets.Length; i++)
            {
                // Turns one-way driveways round where people drive on the left.
                var net = NetUtils.GetSubNet(nets, i, leftHandTraffic, ref netGeometry);
                var c = net.m_Curve;
                c.a = Joint(net.m_NodeIndex.x, c.a);
                c.d = Joint(net.m_NodeIndex.y, c.d);
                var curve = new Bezier4x3(World(c.a), World(c.b), World(c.c), World(c.d));
                if (net.m_Prefab == Entity.Null || MathUtils.Length(curve) <= 0.1f) continue;
                var definition = New(net.m_Prefab, seed, owner);
                Course(definition, curve,
                    new CoursePos { m_Elevation = c.a.y, m_ParentMesh = net.m_ParentMesh.x },
                    new CoursePos { m_Elevation = c.d.y, m_ParentMesh = net.m_ParentMesh.y });
                if (!net.m_Upgrades.Equals(default(CompositionFlags))) commands.AddComponent(definition, new Upgraded { m_Flags = net.m_Upgrades });
            }
        }
    }
}
