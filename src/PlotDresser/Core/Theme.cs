using System;
using System.Collections.Generic;
using System.Linq;

namespace PlotDresser.Core
{
    /// <summary>What kind of prefab a slot may use.</summary>
    public enum Role { Prop, Tree, Bush }

    public enum Pattern
    {
        /// <summary>One piece in the middle.</summary>
        Centre,
        /// <summary>Lined up in rows along the longest side.</summary>
        Rows,
        /// <summary>Evenly along the sides, facing inwards.</summary>
        Edge,
        /// <summary>At random places.</summary>
        Scatter
    }

    public sealed class Slot
    {
        public Role Role;
        public Pattern Pattern;
        /// <summary>A prefab matches when its name contains one of these. Empty: any prefab of the role.</summary>
        public string[] Words = Array.Empty<string>();
        /// <summary>Room taken by one piece: diameter in metres.</summary>
        public double Size = 1;
        /// <summary>Distance between pieces in metres (Rows, Edge) or pieces for each 100 square metres (Scatter).</summary>
        public double Amount = 1;
        /// <summary>Weeds: more of them on badly kept plots.</summary>
        public bool Wild;
    }

    public sealed class Theme
    {
        public string Name;
        /// <summary>Words for the ground surface, best first; empty for none.</summary>
        public string[] Surface = Array.Empty<string>();
        /// <summary>Words for the fence, best first; empty for none.</summary>
        public string[] Fence = Array.Empty<string>();
        public Slot[] Slots = Array.Empty<Slot>();
    }

    public static class Themes
    {
        private static string[] W(string words) => words.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);

        private static Slot S(Pattern pattern, Role role, string words, double size, double amount, bool wild = false)
            => new Slot { Pattern = pattern, Role = role, Words = W(words), Size = size, Amount = amount, Wild = wild };

        private static Slot Trees(double amount) => S(Pattern.Scatter, Role.Tree, "", 5, amount);
        private static Slot Bushes(double amount, bool wild = false) => S(Pattern.Scatter, Role.Bush, "", 2, amount, wild);
        private static Slot Prop(Pattern pattern, string words, double size, double amount) => S(pattern, Role.Prop, words, size, amount);

        private static Theme T(string name, string surface, string fence, params Slot[] slots)
            => new Theme { Name = name, Surface = W(surface), Fence = W(fence), Slots = slots };

        public static readonly IReadOnlyList<Theme> BuiltIn = new[]
        {
            T("Park", "Grass", "", Prop(Pattern.Centre, "Fountain|Statue|Gazebo", 8, 1), Prop(Pattern.Edge, "Bench", 2, 14),
                Prop(Pattern.Edge, "Trash|Waste", 1, 30), Trees(1.2), Bushes(1)),
            T("Plaza", "Tiles|Pavement", "", Prop(Pattern.Centre, "Fountain|Statue", 8, 1), Prop(Pattern.Rows, "Planter|Flower|Pot", 2, 9),
                Prop(Pattern.Edge, "Bench", 2, 8), Prop(Pattern.Edge, "Trash|Waste", 1, 24)),
            T("Backyard", "Grass", "Fence", Prop(Pattern.Centre, "Pool|Trampoline|Swing|Table", 4, 1), Prop(Pattern.Scatter, "Table|Chair|Grill|Barbe", 2, 0.8),
                Trees(0.6), Bushes(1.5)),
            T("Playground", "Sand|Grass", "Fence", Prop(Pattern.Rows, "Playground|Swing|Slide|Seesaw|Carousel|Sandbox", 5, 8),
                Prop(Pattern.Edge, "Bench", 2, 10), Trees(0.4)),
            T("Cemetery", "Grass", "Fence", Prop(Pattern.Rows, "Grave|Tomb|Cross", 1.2, 2.6), Trees(0.5), Bushes(0.4)),
            T("Woodland", "Forest|Grass", "", Trees(4), Bushes(2, true), Prop(Pattern.Scatter, "Rock|Stone|Log|Stump", 2, 0.5)),
            T("Vacant lot", "Sand|Grass", "Fence", Bushes(2, true), Prop(Pattern.Scatter, "Trash|Debris|Pallet|Barrel|Tire|Tyre", 1.5, 0.6), Trees(0.2)),
            T("Trash yard", "Landfill|Sand", "Fence", Prop(Pattern.Rows, "Container|Dumpster", 5, 9),
                Prop(Pattern.Scatter, "Trash|Garbage|Debris|Barrel|Tire|Tyre|Pallet", 1.5, 3), Bushes(0.5, true)),
            T("Industrial yard", "Concrete|Pavement", "Fence", Prop(Pattern.Rows, "Container|Crate|Pallet|Pipe", 5, 8),
                Prop(Pattern.Scatter, "Barrel|Pallet|Crate|Box", 1.5, 1), Prop(Pattern.Edge, "Lamp|Light", 1, 25)),
            T("Parking lot", "Concrete|Pavement", "", Prop(Pattern.Rows, "ParkingLot|Parking", 5, 6), Prop(Pattern.Edge, "Lamp|Light", 1, 20), Trees(0.2)),
            T("Bike parking", "Pavement|Tiles", "", Prop(Pattern.Rows, "BikeRack|BicycleRack|BikeParking|Bicycle|Bike", 2, 3), Prop(Pattern.Edge, "Lamp|Light", 1, 15)),
            T("Outdoor gym", "Sand|Tiles", "", Prop(Pattern.Rows, "Gym|Fitness|Exercise|Workout", 3, 5), Prop(Pattern.Edge, "Bench", 2, 9), Trees(0.4)),
            T("Skate park", "Concrete", "Fence", Prop(Pattern.Rows, "Skate|Ramp|HalfPipe|Rail", 6, 9), Prop(Pattern.Edge, "Bench", 2, 12)),
            T("Dog park", "Grass", "Fence", Prop(Pattern.Rows, "Dog|Agility|Hoop|Tunnel", 3, 9), Prop(Pattern.Edge, "Bench", 2, 10),
                Prop(Pattern.Edge, "Trash|Waste", 1, 18), Trees(0.6)),
            T("Basketball", "Concrete|Tiles", "Fence", Prop(Pattern.Centre, "BasketballCourt|BasketballField|Basketball", 16, 1), Prop(Pattern.Edge, "Bench", 2, 8)),
            T("Football", "Grass", "Fence", Prop(Pattern.Centre, "FootballField|SoccerField|Football|Soccer", 40, 1), Prop(Pattern.Edge, "Bench", 2, 10),
                Prop(Pattern.Edge, "Lamp|Light", 1, 30)),
        };

        /// <summary>Why a theme cannot be used, or null when it is fine.</summary>
        public static string Problem(Theme theme)
        {
            if (theme == null) return "empty file";
            if (string.IsNullOrWhiteSpace(theme.Name)) return "no Name";
            if (theme.Slots == null || theme.Slots.Length == 0) return "no Slots";
            if (theme.Slots.Any(s => s == null || !(s.Size > 0) || !(s.Amount > 0) || s.Words == null)) return "a slot without Size, Amount or Words";
            if (theme.Surface == null || theme.Fence == null) return "Surface and Fence must be lists";
            return null;
        }
    }
}
