using System;
using System.Collections.Generic;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace OpenTools.Kit
{
    /// <summary>Remembers what the last builds of this tool created and removes it on request.</summary>
    public partial class UndoLog : GameSystemBase
    {
        private const int Levels = 10;

        private sealed class Build
        {
            public readonly List<Entity> Entities = new List<Entity>();
            public Action Extra;
        }

        private readonly List<Build> builds = new List<Build>();
        private EntityQuery created;
        private Func<Entity, bool> mine;
        private Action extra;
        private int framesLeft;

        protected override void OnCreate()
        {
            base.OnCreate();
            created = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<Applied>(), ComponentType.ReadOnly<Created>() },
                Any = new[]
                {
                    ComponentType.ReadOnly<global::Game.Objects.Object>(), ComponentType.ReadOnly<Edge>(),
                    ComponentType.ReadOnly<global::Game.Areas.Area>(),
                },
                None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Owner>(), ComponentType.ReadOnly<Deleted>() },
            });
        }

        /// <summary>
        /// Call in the frame of the apply. mine tells the tool's own entities from others the game makes at
        /// the same time, such as the two halves of an existing road that was split.
        /// </summary>
        public void CaptureNext(Func<Entity, bool> mine, Action extra = null)
        {
            this.mine = mine;
            this.extra = extra;
            framesLeft = 2;
        }

        public void Clear()
        {
            builds.Clear();
            framesLeft = 0;
        }

        protected override void OnUpdate()
        {
            if (framesLeft <= 0) return;
            framesLeft--;
            if (created.IsEmptyIgnoreFilter) return;
            framesLeft = 0;
            var build = new Build { Extra = extra };
            using (var found = created.ToEntityArray(Allocator.Temp))
                foreach (var e in found)
                    if (mine(e)) build.Entities.Add(e);
            if (build.Entities.Count == 0) return;
            builds.Add(build);
            if (builds.Count > Levels) builds.RemoveAt(0);
        }

        /// <summary>Removes the newest build. Returns how many things were removed.</summary>
        public int Undo()
        {
            if (builds.Count == 0) return 0;
            var build = builds[builds.Count - 1];
            builds.RemoveAt(builds.Count - 1);

            var gone = new HashSet<Entity>();
            var nodes = new HashSet<Entity>();
            foreach (var e in build.Entities)
            {
                if (!EntityManager.Exists(e) || EntityManager.HasComponent<Deleted>(e)) continue;
                gone.Add(e);
                if (EntityManager.HasComponent<Edge>(e))
                {
                    var edge = EntityManager.GetComponentData<Edge>(e);
                    nodes.Add(edge.m_Start);
                    nodes.Add(edge.m_End);
                }
            }
            int count = gone.Count;
            foreach (var e in new List<Entity>(gone)) AddParts(e, gone);

            var refresh = new HashSet<Entity>();
            foreach (var node in nodes)
            {
                if (!EntityManager.Exists(node)) continue;
                bool shared = false;
                if (EntityManager.HasBuffer<ConnectedEdge>(node))
                {
                    var edges = EntityManager.GetBuffer<ConnectedEdge>(node, true);
                    for (int i = 0; i < edges.Length; i++)
                        if (!gone.Contains(edges[i].m_Edge)) { shared = true; refresh.Add(edges[i].m_Edge); }
                }
                if (shared) refresh.Add(node);
                else gone.Add(node);
            }
            foreach (var e in gone) EntityManager.AddComponent<Deleted>(e);
            foreach (var e in refresh) if (EntityManager.Exists(e)) EntityManager.AddComponent<Updated>(e);
            build.Extra?.Invoke();
            return count;
        }

        private void AddParts(Entity owner, HashSet<Entity> gone)
        {
            if (EntityManager.HasBuffer<global::Game.Areas.SubArea>(owner))
                foreach (var part in EntityManager.GetBuffer<global::Game.Areas.SubArea>(owner, true).AsNativeArray()) gone.Add(part.m_Area);
            if (EntityManager.HasBuffer<global::Game.Net.SubNet>(owner))
                foreach (var part in EntityManager.GetBuffer<global::Game.Net.SubNet>(owner, true).AsNativeArray()) gone.Add(part.m_SubNet);
        }
    }
}
