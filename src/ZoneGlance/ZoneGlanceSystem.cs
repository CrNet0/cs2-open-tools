using System;
using System.Reflection;
using Game;
using Game.Tools;
using ZoneGlance.Core;

namespace ZoneGlance
{
    /// <summary>Overrides the active tool's requireZones flag, which is what makes the game draw the zoning grid.</summary>
    public partial class ZoneGlanceSystem : GameSystemBase
    {
        private readonly ZoneViewState state = new ZoneViewState();
        private ToolSystem tools;
        private Action<ToolBaseSystem, bool> write;
        private bool toggle;

        public void Toggle() => toggle = true;
        public void FollowGame() => state.Mode = ZoneViewMode.FollowGame;

        protected override void OnCreate()
        {
            base.OnCreate();
            tools = World.GetOrCreateSystemManaged<ToolSystem>();
            // The value is public, writing it is reserved to the tools.
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var setter = typeof(ToolBaseSystem).GetProperty("requireZones", any)?.GetSetMethod(true);
            var field = typeof(ToolBaseSystem).GetField("requireZones", any);
            if (setter != null) write = (Action<ToolBaseSystem, bool>)Delegate.CreateDelegate(typeof(Action<ToolBaseSystem, bool>), setter);
            else if (field != null) write = (tool, value) => field.SetValue(tool, value);
            else
            {
                Mod.Log.Warn("ToolBaseSystem.requireZones cannot be written in this game version: the hotkey does nothing");
                Enabled = false;
            }
        }

        protected override void OnUpdate()
        {
            var tool = tools.activeTool;
            if (tool == null) return;
            if (toggle)
            {
                toggle = false;
                state.Toggle(tool.requireZones);
            }
            bool value = state.Resolve(tool, tool.requireZones, out var previous, out bool wanted);
            Restore(previous, wanted);
            if (tool.requireZones != value) write(tool, value);
        }

        protected override void OnDestroy()
        {
            state.Release(out var tool, out bool wanted);
            Restore(tool, wanted);
            base.OnDestroy();
        }

        private void Restore(object tool, bool wanted)
        {
            if (tool != null) write?.Invoke((ToolBaseSystem)tool, wanted);
        }
    }
}
