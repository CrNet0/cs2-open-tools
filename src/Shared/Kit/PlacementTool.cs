using System;
using Colossal.Serialization.Entities;
using Game;
using Game.City;
using Game.Prefabs;
using Game.Settings;
using Game.Tools;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.InputSystem;

namespace OpenTools.Kit
{
    /// <summary>A pointer tool that places things: live preview made by the game, Enter builds, Ctrl+Z undoes.</summary>
    public abstract partial class PlacementTool : PointerTool
    {
        private ToolOutputBarrier barrier;
        private EntityQuery definitions;
        private CityConfigurationSystem city;
        private UndoLog undo;
        private bool dirty = true;

        protected bool LeftHandTraffic => city.leftHandTraffic;
        protected bool HasPreview { get; private set; }
        /// <summary>Short message about the last action, shown until the input changes.</summary>
        protected string Notice;

        /// <summary>The mod's options: the preview is made again when they change.</summary>
        protected abstract Setting Options { get; }
        /// <summary>Reads clicks and keys. Call Changed() when the preview must be made again.</summary>
        protected abstract void ReadInput();
        /// <summary>Writes the definitions of the preview; returns false when there is nothing to build.</summary>
        protected abstract bool WritePreview(Definitions output);
        /// <summary>True for the entities this tool has just built.</summary>
        protected abstract bool IsMine(Entity entity);
        /// <summary>Called when the preview was built; returns extra work for its undo, or null.</summary>
        protected abstract Action Built();

        protected void Changed() { dirty = true; Notice = null; }

        protected override void OnCreate()
        {
            base.OnCreate();
            barrier = World.GetOrCreateSystemManaged<ToolOutputBarrier>();
            undo = World.GetOrCreateSystemManaged<UndoLog>();
            definitions = GetDefinitionQuery();
            city = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            Options.onSettingsApplied += OptionsApplied;
        }

        protected override void OnDestroy()
        {
            Options.onSettingsApplied -= OptionsApplied;
            base.OnDestroy();
        }

        private void OptionsApplied(Setting setting) => Changed();

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            undo.Clear(); // entities of another save
            HasPreview = false;
            dirty = true;
        }

        protected override void OnStartRunning()
        {
            base.OnStartRunning();
            dirty = true;
        }

        protected override void OnStopRunning()
        {
            HasPreview = false;
            // Not through the barrier: it is closed outside the tool phase.
            if (!definitions.IsEmptyIgnoreFilter) EntityManager.DestroyEntity(definitions);
            base.OnStopRunning();
        }

        protected sealed override JobHandle Step(JobHandle deps)
        {
            if (KeyPressed(Key.Z, ctrl: true))
            {
                int removed = undo.Undo();
                Changed();
                Notice = removed == 0 ? "Nothing to undo" : "Removed the last build";
            }
            else ReadInput();

            // Only a preview the game has already checked, and that still matches the input, can be built.
            if (!dirty && HasPreview && (KeyPressed(Key.Enter) || KeyPressed(Key.NumpadEnter)))
            {
                if (!GetAllowApply()) Notice = "The game reports a problem here: see the red marks";
                else
                {
                    undo.CaptureNext(IsMine, Built());
                    applyMode = ApplyMode.Apply;
                    HasPreview = false;
                    dirty = true;
                    return DestroyDefinitions(definitions, barrier, deps);
                }
            }
            if (!dirty) return deps;

            dirty = false;
            applyMode = ApplyMode.Clear;
            deps = DestroyDefinitions(definitions, barrier, deps);
            HasPreview = WritePreview(new Definitions(EntityManager, barrier.CreateCommandBuffer(), LeftHandTraffic, GetComponentLookup<NetGeometryData>(true)));
            return deps;
        }
    }
}
