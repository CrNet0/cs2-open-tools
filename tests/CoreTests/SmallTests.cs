using DemandHeadroom.Core;
using OpenTools.Core;
using ZoneGlance.Core;

static class GeoTests
{
    static readonly Vec2[] Rect = { new(0, 0), new(20, 0), new(20, 10), new(0, 10) };

    public static void Rectangle()
    {
        Check.Near(200, Geo.Area(Rect), 1e-9);
        Check.That(Geo.Contains(Rect, new Vec2(10, 5)), "centre inside");
        Check.That(!Geo.Contains(Rect, new Vec2(21, 11)), "outside");
        Check.Near(5, Geo.BoundaryDistance(Rect, new Vec2(10, 5)), 1e-9);
        Check.Near(0, Geo.MainAngle(Rect), 1e-9);
        Check.Near(5, Geo.BoundaryDistance(Rect, Geo.Middle(Rect)), 0.3);
    }

    public static void BowTieIsNotSimple()
    {
        Check.That(Geo.IsSimple(Rect), "rectangle");
        Check.That(!Geo.IsSimple(new Vec2[] { new(0, 0), new(10, 10), new(12, 0), new(0, 11) }), "bow tie");
        Check.That(!Geo.IsSimple(new Vec2[] { new(0, 0), new(5, 0), new(10, 0) }), "line");
    }

    public static void RngRepeats()
    {
        Rng a = new(7), b = new(7), c = new(8);
        double x = a.Next();
        Check.Equal(x, b.Next());
        Check.That(x != c.Next(), "other seed");
        for (int i = 0; i < 10000; i++) Check.That(a.Index(3) is >= 0 and < 3, "index");
    }
}

static class ZoneGlanceTests
{
    static readonly object A = new(), B = new();

    public static void Toggle()
    {
        var s = new ZoneViewState();
        s.Toggle(true); Check.Equal(ZoneViewMode.Hide, s.Mode);
        s.Toggle(false); Check.Equal(ZoneViewMode.Show, s.Mode);
    }

    public static void ToolChangeRestoresThePreviousTool()
    {
        var s = new ZoneViewState { Mode = ZoneViewMode.Show };
        Check.Equal(true, s.Resolve(A, false, out var restore, out _));
        Check.That(restore == null, "nothing to restore yet");
        s.Resolve(B, true, out restore, out bool value);
        Check.That(restore == A && value == false, "A gets false back");
    }

    public static void ToolsOwnChangeIsRemembered()
    {
        var s = new ZoneViewState { Mode = ZoneViewMode.Hide };
        s.Resolve(A, false, out _, out _);
        Check.Equal(false, s.Resolve(A, true, out _, out _), "still hidden");
        Check.Equal(false, s.Resolve(A, false, out _, out _), "reads back our own value");
        s.Release(out var tool, out bool value);
        Check.That(tool == A && value, "A gets its own true back");
    }

    public static void FollowGameLeavesTheToolAlone()
    {
        var s = new ZoneViewState();
        Check.Equal(true, s.Resolve(A, true, out _, out _));
        Check.Equal(false, s.Resolve(A, false, out _, out _));
        s.Mode = ZoneViewMode.Show;
        s.Resolve(A, false, out _, out _);
        s.Mode = ZoneViewMode.FollowGame;
        Check.Equal(false, s.Resolve(A, true, out _, out _), "gives the wanted value back");
    }
}

static class DemandHeadroomTests
{
    public static void Level()
    {
        Check.Equal(40, DemandScale.Level(40, 250));
        Check.Equal(250, DemandScale.Level(100, 250));
        Check.Equal(100, DemandScale.Level(100, 60));
        Check.Equal(0, DemandScale.Level(0, 250));
    }

    public static void Bar()
    {
        Check.Equal(0.5f, DemandScale.Bar(150, 300));
        Check.Equal(1f, DemandScale.Bar(900, 300));
        Check.Equal(0f, DemandScale.Bar(-5, 300));
        Check.Equal(0.5f, DemandScale.Bar(50, 0));
    }
}
