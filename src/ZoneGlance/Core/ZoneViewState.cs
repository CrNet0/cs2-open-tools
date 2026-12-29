namespace ZoneGlance.Core
{
    public enum ZoneViewMode { FollowGame, Show, Hide }

    /// <summary>
    /// Decides the value of a tool's "needs the zoning grid" flag and remembers the value the tool itself wanted.
    /// </summary>
    public sealed class ZoneViewState
    {
        private object tool;
        private bool wanted, written;

        public ZoneViewMode Mode { get; set; }

        /// <summary>Flips what is on screen now.</summary>
        public void Toggle(bool visibleNow) => Mode = visibleNow ? ZoneViewMode.Hide : ZoneViewMode.Show;

        /// <summary>Returns the value to write. restoreTool is a tool that must get restoreValue back, or null.</summary>
        public bool Resolve(object active, bool current, out object restoreTool, out bool restoreValue)
        {
            restoreTool = null;
            restoreValue = false;
            if (!ReferenceEquals(tool, active))
            {
                restoreTool = tool;
                restoreValue = wanted;
                tool = active;
                wanted = current;
            }
            else if (current != written)
            {
                wanted = current; // the tool changed its own flag since we wrote
            }
            written = Mode == ZoneViewMode.FollowGame ? wanted : Mode == ZoneViewMode.Show;
            return written;
        }

        /// <summary>Forgets the active tool and says which value it must get back.</summary>
        public void Release(out object restoreTool, out bool restoreValue)
        {
            restoreTool = tool;
            restoreValue = wanted;
            tool = null;
        }
    }
}
