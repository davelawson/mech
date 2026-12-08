using Godot;

namespace Mech;

/// <summary>The shape of one part of a building, in the building's frame: X along the street it fronts, Z away from it, Y up.
/// <see cref="BuildingPart.Base"/> is the middle of the part's bottom and <see cref="BuildingPart.Size"/> its full extents.</summary>
public enum PartShape : byte
{
    Box,
    /// <summary>A pitched roof: the ridge runs along X at Z = 0, Size.Y above the eaves.</summary>
    Gable,
    /// <summary>A single-pitch roof: low at the front (−Z), Size.Y higher at the back.</summary>
    Shed,
    /// <summary>A hipped roof: four slopes up to a ridge along X, or to a point when square.</summary>
    Hip,
    /// <summary>Upright, its top radius the bottom's times <see cref="BuildingPart.Taper"/> (0 for a cone).</summary>
    Cylinder,
    /// <summary>Half an ellipsoid on its flat side.</summary>
    Dome,
    Sphere,
    /// <summary>Half a cylinder lying along X on its flat side, like a Quonset hut.</summary>
    Vault,
    /// <summary>A cylinder lying along X.</summary>
    Tube,
}

/// <summary>What a part is finished in. The battlefield view picks the colours, varying walls, roofs and accents by biome and building.</summary>
public enum Paint : byte { Wall, Accent, Roof, Trim, Stone, Wood, Concrete, Metal, Steel, Dark, Glass, Light, Red, White, Thatch, Turf, Rust, Panel }

/// <summary>One visual part of a building design, turned by <paramref name="Yaw"/> radians about its base (X toward Z).</summary>
public readonly record struct BuildingPart(PartShape Shape, Vector3 Base, Vector3 Size, Paint Paint, float Yaw = 0, float Taper = 1);

/// <summary>One solid prism of a building design: a box turned by <paramref name="Yaw"/>, or an upright cylinder of radius HalfSize.X,
/// rising <paramref name="Height"/> above the building's floor. A raised block, such as a canopy or a tank on legs, starts
/// <paramref name="Base"/> above the floor, so sight and fire pass beneath it; mechs still cannot walk under one.</summary>
public readonly record struct BuildingBlock(Vector2 Offset, Vector2 HalfSize, float Yaw, bool Round, float Height, float Base = 0);

/// <summary>Where in a settlement a design tends to stand: sheds and huts on the edges, landmarks and tall buildings in a town's core.</summary>
public enum BuildingTier { Outskirts, Common, Core }

/// <summary>A premade building: the parts the battlefield view draws and the solid blocks the simulation tests. Every part lies within
/// a metre of a block, and no part rises above the block it stands on, so what is drawn is what blocks movement, sight and fire.
/// Sizes are in metres, at the scale of the 8–14 m mechs. The frame is centred on the blocks' bounding box.</summary>
public sealed class BuildingDesign
{
    public required string Name { get; init; }
    public required int Index { get; init; }
    public required IReadOnlyList<Biome> Biomes { get; init; }
    public required BuildingTier Tier { get; init; }
    /// <summary>A landmark, such as a chapel or lighthouse, stands at most once in a settlement.</summary>
    public required bool Unique { get; init; }
    public required IReadOnlyList<BuildingPart> Parts { get; init; }
    public required IReadOnlyList<BuildingBlock> Blocks { get; init; }
    /// <summary>Half the blocks' bounding box: X along the street, Y (ground Z) away from it.</summary>
    public required Vector2 HalfSize { get; init; }
    /// <summary>The tallest block above the floor.</summary>
    public required float Height { get; init; }
    /// <summary>The farthest any block reaches from the centre.</summary>
    public required float Reach { get; init; }
    public override string ToString() => Name;

    /// <summary>A plain box, for hand-built terrain.</summary>
    public static BuildingDesign Box(Vector2 halfSize, float height) =>
        new Builder("Box", BuildingTier.Common, false, []).Box(0, 0, 0, halfSize.X * 2, height, halfSize.Y * 2, Paint.Concrete, true).Build(-1);
    /// <summary>A plain upright cylinder, for hand-built terrain.</summary>
    public static BuildingDesign Cylinder(float radius, float height) =>
        new Builder("Cylinder", BuildingTier.Common, false, []).Cyl(0, 0, 0, radius, height, Paint.Concrete, true).Build(-1);

    internal sealed class Builder(string name, BuildingTier tier, bool unique, Biome[] biomes)
    {
        private readonly List<(BuildingPart Part, bool Solid)> _parts = [];
        private readonly List<BuildingBlock> _blocks = [];

        public Builder Add(PartShape shape, float x, float y, float z, float sx, float sy, float sz, Paint paint, bool solid = false, float yaw = 0, float taper = 1)
        {
            _parts.Add((new(shape, new(x, y, z), new(sx, sy, sz), paint, yaw, taper), solid));
            return this;
        }
        public Builder Box(float x, float y, float z, float sx, float sy, float sz, Paint paint, bool solid = false, float yaw = 0) =>
            Add(PartShape.Box, x, y, z, sx, sy, sz, paint, solid, yaw);
        /// <summary>Walls standing on the floor, solid.</summary>
        public Builder Walls(float x, float z, float sx, float sy, float sz, Paint paint = Paint.Wall, float yaw = 0) => Box(x, 0, z, sx, sy, sz, paint, true, yaw);
        public Builder Roof(PartShape shape, float x, float y, float z, float sx, float rise, float sz, Paint paint = Paint.Roof, float yaw = 0) =>
            Add(shape, x, y, z, sx, rise, sz, paint, false, yaw);
        public Builder Cyl(float x, float y, float z, float radius, float height, Paint paint, bool solid = false, float taper = 1) =>
            Add(PartShape.Cylinder, x, y, z, radius * 2, height, radius * 2, paint, solid, 0, taper);
        public Builder Dome(float x, float y, float z, float radius, float height, Paint paint, bool solid = false) =>
            Add(PartShape.Dome, x, y, z, radius * 2, height, radius * 2, paint, solid);
        public Builder Ball(float x, float y, float z, float diameter, Paint paint, bool solid = false) =>
            Add(PartShape.Sphere, x, y, z, diameter, diameter, diameter, paint, solid);
        public Builder Tube(float x, float y, float z, float length, float diameter, Paint paint, bool solid = false, float yaw = 0) =>
            Add(PartShape.Tube, x, y, z, length, diameter, diameter, paint, solid, yaw);
        /// <summary>An invisible solid box, for parts too thin or open to block on their own.</summary>
        public Builder Block(float x, float z, float sx, float sy, float sz)
        {
            _blocks.Add(new(new(x, z), new(sx / 2, sz / 2), 0, false, sy));
            return this;
        }
        /// <summary>Window bands wrapping a box of walls at these heights.</summary>
        public Builder Bands(float x, float z, float sx, float sz, float height, params float[] ys)
        {
            foreach (var y in ys) Box(x, y, z, sx + .12f, height, sz + .12f, Paint.Glass);
            return this;
        }
        /// <summary>A door or window on a front face at <paramref name="z"/>, standing slightly proud of it.</summary>
        public Builder Door(float x, float z, float width, float height, Paint paint = Paint.Dark, float y = 0) => Box(x, y, z - .05f, width, height, .14f, paint);
        public Builder Window(float x, float y, float z, float width, float height) => Box(x, y, z - .04f, width, height, .1f, Paint.Glass);
        public Builder Chimney(float x, float z, float top, Paint paint = Paint.Stone) => Box(x, 0, z, .9f, top, .9f, paint, true);

        public BuildingDesign Build(int index)
        {
            var blocks = new List<BuildingBlock>(_blocks);
            foreach (var (part, solid) in _parts)
            {
                if (!solid) continue;
                var round = part.Shape is PartShape.Cylinder or PartShape.Dome or PartShape.Sphere;
                var half = round ? Vector2.One * Math.Max(part.Size.X, part.Size.Z) / 2 : new Vector2(part.Size.X, part.Size.Z) / 2;
                blocks.Add(new(new(part.Base.X, part.Base.Z), half, part.Yaw, round, part.Base.Y + part.Size.Y, part.Base.Y));
            }
            // Each part that is not a block itself raises the smallest block it stands on or in to its top: one reaching up to the part's
            // base, not a lower block it merely overhangs.
            foreach (var (part, solid) in _parts)
            {
                if (solid) continue;
                var at = new Vector2(part.Base.X, part.Base.Z);
                var owner = Enumerable.Range(0, blocks.Count).Where(i => Inside(blocks[i], at, .5f))
                    .OrderBy(i => blocks[i].Base <= part.Base.Y + .001f && blocks[i].Height >= part.Base.Y - .05f ? 0 : 1)
                    .ThenBy(i => blocks[i].HalfSize.X * blocks[i].HalfSize.Y).DefaultIfEmpty(-1).First();
                if (owner < 0) throw new InvalidOperationException($"{name}: a {part.Shape} at {at} stands on no block");
                blocks[owner] = blocks[owner] with { Height = Math.Max(blocks[owner].Height, part.Base.Y + part.Size.Y) };
            }
            var corners = blocks.SelectMany(Corners).ToArray();
            var min = corners.Aggregate((a, b) => a.Min(b)); var max = corners.Aggregate((a, b) => a.Max(b));
            var centre = (min + max) / 2;
            var parts = _parts.Select(item => item.Part with { Base = item.Part.Base - new Vector3(centre.X, 0, centre.Y) }).ToArray();
            var shifted = blocks.Select(block => block with { Offset = block.Offset - centre }).ToArray();
            return new()
            {
                Name = name, Index = index, Biomes = biomes, Tier = tier, Unique = unique, Parts = parts, Blocks = shifted,
                HalfSize = (max - min) / 2, Height = shifted.Max(block => block.Height),
                Reach = shifted.SelectMany(Corners).Max(corner => corner.Length()),
            };
        }
    }

    /// <summary>Whether a point in the design's frame lies within a block, grown by a margin.</summary>
    internal static bool Inside(BuildingBlock block, Vector2 point, float margin)
    {
        var offset = point - block.Offset;
        if (block.Round) return offset.Length() <= block.HalfSize.X + margin;
        var (cos, sin) = (MathF.Cos(block.Yaw), MathF.Sin(block.Yaw));
        var local = new Vector2(offset.X * cos + offset.Y * sin, -offset.X * sin + offset.Y * cos);
        return Math.Abs(local.X) <= block.HalfSize.X + margin && Math.Abs(local.Y) <= block.HalfSize.Y + margin;
    }
    /// <summary>A block's corners, or for a round block eight points around its rim.</summary>
    internal static IEnumerable<Vector2> Corners(BuildingBlock block)
    {
        if (block.Round)
            return Enumerable.Range(0, 8).Select(i => block.Offset + Vector2.FromAngle(i * MathF.Tau / 8) * block.HalfSize.X / MathF.Cos(MathF.PI / 8));
        var (cos, sin) = (MathF.Cos(block.Yaw), MathF.Sin(block.Yaw));
        return new[] { new Vector2(-1, -1), new(1, -1), new(1, 1), new(-1, 1) }.Select(sign => sign * block.HalfSize)
            .Select(local => block.Offset + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos));
    }
}

/// <summary>The 50 premade buildings settlements are built from; recorded in docs/combat-design.md.</summary>
public static class BuildingDesigns
{
    private const float Quarter = MathF.PI / 2;
    private const Biome Valley = Biome.Valley, Arctic = Biome.Arctic, Lunar = Biome.Lunar, Highlands = Biome.Highlands, Desert = Biome.Desert,
        Tropical = Biome.Tropical, Grassland = Biome.Grassland, Archipelago = Biome.Archipelago, Volcanic = Biome.Volcanic, Toxic = Biome.Toxic;
    private static BuildingDesign.Builder Design(string name, BuildingTier tier, params Biome[] biomes) => new(name, tier, false, biomes);
    private static BuildingDesign.Builder Landmark(string name, params Biome[] biomes) => new(name, BuildingTier.Core, true, biomes);

    public static IReadOnlyList<BuildingDesign> All { get; } = Create();
    private static readonly Dictionary<Biome, BuildingDesign[]> ByBiome =
        Enum.GetValues<Biome>().ToDictionary(biome => biome, biome => All.Where(design => design.Biomes.Contains(biome)).ToArray());
    /// <summary>The designs a biome's settlements are built from.</summary>
    public static IReadOnlyList<BuildingDesign> For(Biome biome) => ByBiome[biome];

    private static BuildingDesign[] Create()
    {
        const BuildingTier Outskirts = BuildingTier.Outskirts, Common = BuildingTier.Common, Core = BuildingTier.Core;
        var builders = new[]
        {
            // Farms, villages and towns of the temperate worlds.
            Design("Cottage", Common, Valley, Grassland, Highlands, Archipelago)
                .Walls(0, 0, 8, 3, 6.5f).Roof(PartShape.Gable, 0, 3, 0, 8.6f, 2.6f, 7.1f).Chimney(2.6f, .6f, 6.3f)
                .Door(-1.6f, -3.25f, 1.1f, 2.1f, Paint.Accent).Window(1.4f, 1, -3.25f, 1.6f, 1.1f).Window(-3.2f, 1, -3.25f, .9f, 1.1f),
            Design("Farmhouse", Common, Valley, Grassland)
                .Walls(0, 0, 10, 5.6f, 7.5f).Roof(PartShape.Gable, 0, 5.6f, 0, 10.6f, 3.2f, 8.1f).Bands(0, 0, 10, 7.5f, 1, 1.1f, 3.8f)
                .Walls(7.5f, 1.5f, 5, 3.2f, 6).Roof(PartShape.Gable, 7.5f, 3.2f, 1.5f, 6.6f, 2.2f, 5.6f, yaw: Quarter)
                .Box(0, 0, -4.55f, 6, .4f, 1.6f, Paint.Wood, true).Add(PartShape.Shed, 0, 2.7f, -4.55f, 6.4f, .45f, 1.7f, Paint.Roof, true)
                .Cyl(-2.8f, .4f, -5.2f, .15f, 2.3f, Paint.Trim, true).Cyl(2.8f, .4f, -5.2f, .15f, 2.3f, Paint.Trim, true)
                .Door(0, -3.75f, 1.2f, 2.2f, Paint.Accent).Chimney(-3.4f, 1.2f, 9.6f),
            Design("Townhouse", Common, Valley, Highlands, Archipelago)
                .Walls(0, 0, 7, 8.5f, 9).Roof(PartShape.Gable, 0, 8.5f, 0, 9.6f, 3, 7.6f, yaw: Quarter).Bands(0, 0, 7, 9, 1.1f, 1.3f, 4.1f, 6.9f)
                .Box(0, 8.2f, 0, 7.3f, .35f, 9.3f, Paint.Trim).Door(-2, -4.5f, 1.2f, 2.3f, Paint.Accent).Box(-2, 2.4f, -4.9f, 1.8f, .15f, .8f, Paint.Trim),
            Design("Terrace row", Common, Valley)
                .Walls(0, 0, 16, 6.2f, 8).Roof(PartShape.Hip, 0, 6.2f, 0, 16.6f, 2.6f, 8.6f).Bands(0, 0, 16, 8, 1, 1.2f, 4)
                .Box(-2.7f, 0, -4.05f, .3f, 6.2f, .3f, Paint.Trim).Box(2.7f, 0, -4.05f, .3f, 6.2f, .3f, Paint.Trim)
                .Door(-5.4f, -4, 1.1f, 2.2f, Paint.Accent).Door(0, -4, 1.1f, 2.2f, Paint.Accent).Door(5.4f, -4, 1.1f, 2.2f, Paint.Accent)
                .Chimney(-4.5f, .3f, 9.6f).Chimney(4.5f, .3f, 9.6f),
            Design("Gambrel barn", Common, Valley, Grassland)
                .Walls(0, 0, 12, 4.5f, 18, Paint.Red).Roof(PartShape.Gable, 0, 4.5f, 0, 18.6f, 4.8f, 12.6f, yaw: Quarter)
                .Door(0, -9, 4.2f, 4.2f, Paint.Dark).Box(0, 4.2f, -9.08f, 4.6f, .3f, .16f, Paint.Trim)
                .Box(0, 8.6f, 4, 1.6f, 1.4f, 1.6f, Paint.Trim, true).Roof(PartShape.Hip, 0, 10, 4, 2, .8f, 2),
            Design("Hay shed", Outskirts, Grassland, Valley, Tropical)
                .Box(0, 0, .5f, 12.5f, 2.6f, 6.5f, Paint.Thatch, true)
                .Cyl(-6.6f, 0, -3.6f, .15f, 4.6f, Paint.Wood, true).Cyl(6.6f, 0, -3.6f, .15f, 4.6f, Paint.Wood, true)
                .Cyl(-6.6f, 0, 3.6f, .15f, 5.6f, Paint.Wood, true).Cyl(6.6f, 0, 3.6f, .15f, 5.6f, Paint.Wood, true).Cyl(0, 0, -3.6f, .15f, 4.6f, Paint.Wood, true)
                .Add(PartShape.Shed, 0, 4.6f, 0, 14.6f, 1.1f, 8.6f, Paint.Rust, true),
            Design("Twin silos", Common, Grassland, Valley)
                .Cyl(-3.6f, 0, 1, 3, 11.5f, Paint.Steel, true).Dome(-3.6f, 11.5f, 1, 3, 1.6f, Paint.Metal)
                .Cyl(3.6f, 0, 1, 3, 10, Paint.Steel, true).Dome(3.6f, 10, 1, 3, 1.6f, Paint.Metal)
                .Box(0, 8.5f, 1, 2.8f, .9f, 1.1f, Paint.Rust, true).Walls(0, -3.8f, 4.5f, 3, 3, Paint.Wood).Roof(PartShape.Shed, 0, 3, -3.8f, 4.9f, .6f, 3.4f),
            Design("Grain bins", Outskirts, Grassland)
                .Cyl(-5.4f, 0, 0, 2.4f, 5.5f, Paint.Steel, true).Cyl(-5.4f, 5.5f, 0, 2.5f, 1.6f, Paint.Metal, taper: 0)
                .Cyl(0, 0, 0, 2.4f, 5.5f, Paint.Steel, true).Cyl(0, 5.5f, 0, 2.5f, 1.6f, Paint.Metal, taper: 0)
                .Cyl(5.4f, 0, 0, 2.4f, 5.5f, Paint.Steel, true).Cyl(5.4f, 5.5f, 0, 2.5f, 1.6f, Paint.Metal, taper: 0)
                .Cyl(0, 0, -3.2f, .35f, 9, Paint.Rust, true).Box(0, 8.4f, -2.6f, .5f, .5f, 1.8f, Paint.Rust),
            Design("Water tower", Outskirts, Valley, Grassland, Desert, Tropical)
                .Cyl(0, 7, 0, 2.6f, 4.5f, Paint.Steel, true).Cyl(0, 11.5f, 0, 2.7f, 1.4f, Paint.Metal, taper: 0)
                .Box(-1.6f, 0, -1.6f, .3f, 7, .3f, Paint.Metal, true).Box(1.6f, 0, -1.6f, .3f, 7, .3f, Paint.Metal, true)
                .Box(-1.6f, 0, 1.6f, .3f, 7, .3f, Paint.Metal, true).Box(1.6f, 0, 1.6f, .3f, 7, .3f, Paint.Metal, true)
                .Box(0, 3.4f, -1.6f, 3.2f, .2f, .2f, Paint.Metal).Box(0, 3.4f, 1.6f, 3.2f, .2f, .2f, Paint.Metal)
                .Box(0, 0, -2.65f, .45f, 11.5f, .1f, Paint.Dark),
            Landmark("Chapel", Valley, Highlands, Grassland)
                .Walls(0, 2.5f, 8, 6, 14, Paint.Stone).Roof(PartShape.Gable, 0, 6, 2.5f, 14.6f, 4, 8.6f, yaw: Quarter)
                .Walls(0, -5.5f, 4, 10, 4, Paint.Stone).Roof(PartShape.Hip, 0, 10, -5.5f, 4.4f, 4, 4.4f)
                .Door(0, -7.5f, 1.6f, 3, Paint.Wood).Window(0, 6.5f, -7.5f, 1, 1.8f)
                .Box(0, 2, 2.5f, 8.12f, 2.6f, 1, Paint.Glass).Box(0, 2, 6.5f, 8.12f, 2.6f, 1, Paint.Glass).Box(0, 2, -1.5f, 8.12f, 2.6f, 1, Paint.Glass),
            Design("General store", Common, Grassland, Valley, Desert, Tropical)
                .Walls(0, .5f, 12, 4.5f, 10).Roof(PartShape.Shed, 0, 4.5f, .5f, 12.2f, .8f, 10.2f)
                .Box(0, 0, -4.6f, 12.2f, 6.2f, .4f, Paint.Accent, true).Roof(PartShape.Shed, 0, 2.9f, -5.25f, 12, .35f, .9f, Paint.Accent)
                .Window(-3.2f, .8f, -4.8f, 3.4f, 1.8f).Window(3.2f, .8f, -4.8f, 3.4f, 1.8f).Door(0, -4.8f, 1.6f, 2.4f)
                .Box(0, 5, -4.85f, 6, 1, .1f, Paint.Trim),
            Design("Workshop", Common, Valley, Grassland, Arctic, Volcanic)
                .Walls(-2, 0, 14, 5.5f, 10).Roof(PartShape.Shed, -2, 5.5f, 0, 14.4f, 1.2f, 10.4f, Paint.Metal)
                .Door(-5.5f, -5, 4.5f, 4.2f, Paint.Steel).Door(.5f, -5, 4.5f, 4.2f, Paint.Steel)
                .Walls(7.5f, 1.5f, 5, 3.2f, 7, Paint.Accent).Box(7.5f, 3.2f, 1.5f, 5.2f, .3f, 7.2f, Paint.Trim)
                .Window(7.5f, 1, -2, 2.6f, 1.2f).Cyl(-6, 6.4f, 2, .45f, 1.5f, Paint.Metal, true),
            Design("Apartment block", Core, Valley, Archipelago, Tropical)
                .Walls(0, 0, 16, 12.2f, 11).Bands(0, 0, 16, 11, 1.2f, 1.5f, 4.5f, 7.5f, 10.5f)
                .Box(0, 12.2f, 0, 16.3f, .6f, 11.3f, Paint.Trim).Box(3.5f, 12.2f, 2, 4, 1.4f, 3, Paint.Concrete, true)
                .Roof(PartShape.Shed, 0, 2.8f, -6, 4.4f, .3f, 1, Paint.Accent).Door(0, -5.5f, 2, 2.6f, Paint.Glass)
                .Box(-5, 3.6f, -6, 3, .15f, 1, Paint.Concrete).Box(5, 6.6f, -6, 3, .15f, 1, Paint.Concrete).Box(-5, 9.6f, -6, 3, .15f, 1, Paint.Concrete),
            Design("Office tower", Core, Valley)
                .Walls(0, 0, 16, 4, 14, Paint.Concrete).Box(0, 0, 0, 16.12f, 3, 14.12f, Paint.Glass, true)
                .Box(0, 4, 0, 11, 9.2f, 11, Paint.Wall, true).Bands(0, 0, 11, 11, 1.8f, 4.6f, 7.4f, 10.2f)
                .Box(0, 13.2f, 0, 11.3f, .4f, 11.3f, Paint.Trim).Cyl(3, 13.2f, 3, .2f, .8f, Paint.Metal).Box(-2, 13.2f, -1, 3, .7f, 3, Paint.Metal),
            Design("Warehouse", Common, Valley, Archipelago, Volcanic, Desert, Tropical)
                .Walls(0, 0, 24, 7, 14, Paint.Accent).Roof(PartShape.Gable, 0, 7, 0, 24.4f, 1.4f, 14.4f, Paint.Metal)
                .Box(-4, 0, -7.5f, 12, 1.2f, 1, Paint.Concrete).Door(-7, -7, 3.8f, 4.5f, Paint.Steel).Door(-1, -7, 3.8f, 4.5f, Paint.Steel)
                .Door(8, -7, 1.1f, 2.2f).Window(8, 3.5f, -7, 4, 1).Cyl(-6, 8, 0, .5f, .4f, Paint.Steel).Cyl(6, 8, 0, .5f, .4f, Paint.Steel),
            Landmark("Town hall", Valley, Highlands)
                .Walls(0, 0, 18, 8, 12, Paint.Stone).Roof(PartShape.Hip, 0, 8, 0, 18.6f, 2.5f, 12.6f).Bands(0, 0, 18, 12, 1.6f, 1.4f, 4.8f)
                .Walls(0, -3.5f, 4, 11, 4, Paint.Stone).Roof(PartShape.Hip, 0, 11, -3.5f, 4.6f, 3, 4.6f)
                .Box(0, 8.8f, -5.55f, 1.6f, 1.6f, .1f, Paint.White).Door(0, -6, 2, 3.2f, Paint.Wood)
                .Cyl(-3, 0, -6.45f, .3f, 5.5f, Paint.White, true).Cyl(3, 0, -6.45f, .3f, 5.5f, Paint.White, true).Box(0, 5.5f, -6.4f, 7, .5f, 1.1f, Paint.White),
            Design("Fuel stop", Common, Valley, Grassland, Desert)
                .Walls(4, 1.5f, 6, 3.2f, 5).Box(4, 3.2f, 1.5f, 6.3f, .4f, 5.3f, Paint.Accent).Window(4, .9f, -1, 4, 1.5f)
                .Box(-4, 4.4f, 0, 10, .7f, 7, Paint.Accent, true).Box(-4, 4.4f, 0, 9.6f, .1f, 6.6f, Paint.Light)
                .Cyl(-8, 0, -2.5f, .2f, 4.4f, Paint.Trim, true).Cyl(0, 0, -2.5f, .2f, 4.4f, Paint.Trim, true)
                .Cyl(-8, 0, 2.5f, .2f, 4.4f, Paint.Trim, true).Cyl(0, 0, 2.5f, .2f, 4.4f, Paint.Trim, true)
                .Box(-6, 0, 0, .8f, 1.6f, .5f, Paint.Red, true).Box(-2, 0, 0, .8f, 1.6f, .5f, Paint.Red, true).Box(-4, 0, 0, 7, .2f, 1.4f, Paint.Concrete, true),
            // Highland stone.
            Design("Stone longhouse", Common, Highlands)
                .Walls(0, 0, 16, 3.4f, 7, Paint.Stone).Roof(PartShape.Gable, 0, 3.4f, 0, 16.6f, 3.6f, 7.6f)
                .Chimney(-7.5f, 0, 7.8f).Chimney(7.5f, 0, 7.8f).Door(-2, -3.5f, 1.1f, 2.1f, Paint.Wood)
                .Window(2, 1, -3.5f, 1, 1).Window(5, 1, -3.5f, 1, 1).Window(-5, 1, -3.5f, 1, 1),
            Landmark("Tower house", Highlands)
                .Walls(0, 0, 8, 10.5f, 8, Paint.Stone).Roof(PartShape.Hip, 0, 10.5f, 0, 8.6f, 3.2f, 8.6f)
                .Box(0, 10, 0, 8.3f, .5f, 8.3f, Paint.Trim).Window(0, 4, -4, .8f, 1.4f).Window(0, 7.4f, -4, .8f, 1.4f).Door(0, -4, 1.2f, 2.3f, Paint.Wood)
                .Walls(6.5f, 1, 5, 3.5f, 6, Paint.Stone).Roof(PartShape.Gable, 6.5f, 3.5f, 1, 6.6f, 2, 5.6f, yaw: Quarter),
            Design("Croft", Outskirts, Highlands)
                .Walls(0, 0, 9, 2.8f, 6, Paint.White).Roof(PartShape.Gable, 0, 2.8f, 0, 9.4f, 2.6f, 6.6f, Paint.Thatch)
                .Chimney(-4.1f, 0, 5.8f).Chimney(4.1f, 0, 5.8f).Door(0, -3, 1, 2, Paint.Accent).Window(-2.4f, 1, -3, .8f, .8f).Window(2.4f, 1, -3, .8f, .8f),
            Design("Relay station", Outskirts, Highlands, Arctic)
                .Walls(-2.5f, 0, 5, 3, 4, Paint.Concrete).Box(-2.5f, 3, 0, 5.2f, .3f, 4.2f, Paint.Dark).Door(-3.5f, -2, 1, 2.1f, Paint.Steel)
                .Cyl(3, 0, 0, .9f, 13.4f, Paint.Red, true, .3f).Box(3, 4, 0, 1.6f, .5f, 1.6f, Paint.White).Box(3, 8.5f, 0, 1.2f, .5f, 1.2f, Paint.White)
                .Ball(3, 10, -.7f, 1.2f, Paint.White).Ball(3, 13.3f, 0, .6f, Paint.Light),
            // Tropical and island villages.
            Design("Stilt house", Common, Tropical, Archipelago)
                .Box(0, 1.8f, 0, 8, 3.2f, 7, Paint.Wood, true).Box(0, 1.8f, 0, 8.6f, .25f, 7.6f, Paint.Wood).Roof(PartShape.Hip, 0, 5, 0, 9.4f, 3, 8.4f, Paint.Thatch)
                .Cyl(-3.8f, 0, -3.3f, .18f, 2, Paint.Wood, true).Cyl(3.8f, 0, -3.3f, .18f, 2, Paint.Wood, true).Cyl(-3.8f, 0, 3.3f, .18f, 2, Paint.Wood, true).Cyl(3.8f, 0, 3.3f, .18f, 2, Paint.Wood, true)
                .Box(-2, 0, -3.9f, 1.2f, 1.8f, .8f, Paint.Wood, true).Door(-2, -3.5f, 1, 2, Paint.Dark, 2).Window(1.8f, 3, -3.5f, 1.6f, 1),
            Design("Plantation shed", Common, Tropical)
                .Walls(0, 0, 18, 2.2f, 9, Paint.Wood).Box(0, 2.2f, 0, 17.6f, 2.6f, 8.6f, Paint.Dark)
                .Roof(PartShape.Gable, 0, 4.8f, 0, 18.6f, 2.2f, 9.6f, Paint.Rust)
                .Cyl(-8.8f, 2.2f, -4.3f, .2f, 2.6f, Paint.Wood).Cyl(0, 2.2f, -4.3f, .2f, 2.6f, Paint.Wood).Cyl(8.8f, 2.2f, -4.3f, .2f, 2.6f, Paint.Wood),
            Design("Thatched longhouse", Common, Tropical)
                .Box(0, 1, 0, 14, 2.6f, 6, Paint.Wood, true).Roof(PartShape.Gable, 0, 3.6f, 0, 15, 5, 7.2f, Paint.Thatch)
                .Cyl(-6, 0, -2.6f, .2f, 1, Paint.Wood, true).Cyl(6, 0, -2.6f, .2f, 1, Paint.Wood, true).Cyl(-6, 0, 2.6f, .2f, 1, Paint.Wood, true).Cyl(6, 0, 2.6f, .2f, 1, Paint.Wood, true)
                .Door(0, -3, 1.4f, 2, Paint.Dark, 1).Box(0, 0, -3.5f, 2.4f, 1, 1, Paint.Wood, true),
            Design("Fishing hut", Outskirts, Archipelago)
                .Walls(0, 0, 6, 2.8f, 5, Paint.Wood).Roof(PartShape.Gable, 0, 2.8f, 0, 6.6f, 2, 5.6f).Door(-1, -2.5f, 1, 2, Paint.Accent)
                .Box(4.1f, 0, -1.9f, .25f, 2.4f, .25f, Paint.Wood, true).Box(4.1f, 0, 1.9f, .25f, 2.4f, .25f, Paint.Wood, true)
                .Box(4.1f, 2.2f, 0, .2f, .2f, 4, Paint.Wood, true).Box(4.1f, .6f, 0, .1f, 1.6f, 3.8f, Paint.Dark, true)
                .Cyl(5.3f, 0, -1, .45f, 1, Paint.Rust, true).Cyl(5.3f, 0, .2f, .45f, 1, Paint.Accent, true),
            Design("Boat shed", Common, Archipelago)
                .Walls(0, 0, 9, 5, 14, Paint.Wood).Roof(PartShape.Gable, 0, 5, 0, 14.6f, 3, 9.6f, yaw: Quarter)
                .Door(0, -7, 6, 4.5f, Paint.Dark).Box(0, 4.6f, -7.08f, 6.4f, .3f, .16f, Paint.Trim).Window(-3.5f, 2.6f, -7, .8f, .8f),
            Landmark("Lighthouse", Archipelago)
                .Cyl(0, 0, 0, 2.6f, 11, Paint.White, true, .75f).Cyl(0, 3, 0, 2.43f, 2, Paint.Red, false, .95f).Cyl(0, 7.4f, 0, 2.2f, 2, Paint.Red, false, .95f)
                .Cyl(0, 11, 0, 2.3f, .3f, Paint.Metal).Cyl(0, 11.3f, 0, 1.3f, 1.6f, Paint.Light).Cyl(0, 12.9f, 0, 1.5f, 1.1f, Paint.Red, false, 0)
                .Walls(5.5f, 1.5f, 5, 3, 4.5f, Paint.White).Roof(PartShape.Gable, 5.5f, 3, 1.5f, 5.6f, 1.8f, 5.1f, Paint.Red).Door(5.5f, -.75f, 1, 2, Paint.Accent),
            Design("Fuel tanks", Common, Archipelago, Volcanic, Toxic, Arctic, Lunar)
                .Cyl(-2.5f, 0, 0, 4.5f, 7, Paint.Steel, true).Dome(-2.5f, 7, 0, 4.5f, 1, Paint.Metal)
                .Cyl(5.6f, 0, 1.4f, 3, 6, Paint.Steel, true).Dome(5.6f, 6, 1.4f, 3, .8f, Paint.Metal)
                .Cyl(-2.5f, 3.5f, 0, 4.56f, .4f, Paint.Red).Box(1.5f, .4f, -1.2f, 2, .5f, .5f, Paint.Metal, true)
                .Box(-2.5f, 0, -4.55f, .5f, 7.6f, .12f, Paint.Dark),
            // Desert.
            Design("Adobe house", Common, Desert)
                .Walls(0, 0, 9, 4, 8).Box(0, 3.8f, 0, 9.2f, .5f, 8.2f, Paint.Accent).Walls(2.2f, 2.2f, 4, 6.8f, 3.5f).Box(2.2f, 6.6f, 2.2f, 4.2f, .5f, 3.7f, Paint.Accent)
                .Door(-2.5f, -4, 1.1f, 2.2f, Paint.Accent).Window(1.5f, 1.2f, -4, 1, 1)
                .Box(-3, 3.2f, -4.2f, .25f, .25f, .7f, Paint.Wood).Box(-1, 3.2f, -4.2f, .25f, .25f, .7f, Paint.Wood).Box(1, 3.2f, -4.2f, .25f, .25f, .7f, Paint.Wood).Box(3, 3.2f, -4.2f, .25f, .25f, .7f, Paint.Wood),
            Design("Courtyard compound", Common, Desert)
                .Walls(0, 5, 16, 4.5f, 5).Walls(-6, -1.5f, 4, 4.5f, 8).Walls(6, -1.5f, 4, 4.5f, 8)
                .Walls(-5, -6, 6, 2.4f, .6f).Walls(5, -6, 6, 2.4f, .6f)
                .Box(0, 4.3f, 5, 16.2f, .5f, 5.2f, Paint.Accent).Box(-6, 4.3f, -1.5f, 4.2f, .5f, 8.2f, Paint.Accent).Box(6, 4.3f, -1.5f, 4.2f, .5f, 8.2f, Paint.Accent)
                .Door(0, 2.5f, 1.4f, 2.4f, Paint.Accent).Window(-6, 1.4f, -5.5f, 1, 1).Window(6, 1.4f, -5.5f, 1, 1),
            Design("Moisture dome", Common, Desert, Toxic)
                .Cyl(0, 0, 0, 6.2f, .8f, Paint.Concrete, true).Dome(0, .8f, 0, 6, 5.5f, Paint.Panel, true)
                .Cyl(2, 4.2f, 1.5f, .45f, 2.2f, Paint.Metal).Cyl(-2.2f, 4.2f, -1, .45f, 2, Paint.Metal)
                .Box(0, 0, -6.2f, 2, 2.2f, 1.4f, Paint.Concrete, true).Door(0, -6.9f, 1, 1.9f, Paint.Steel),
            Design("Cistern", Outskirts, Desert)
                .Cyl(0, 0, 0, 5, 4.5f, Paint.Wall, true).Dome(0, 4.5f, 0, 5, 1, Paint.Accent).Box(0, 4.3f, 0, .4f, .6f, 10.1f, Paint.Accent)
                .Walls(7, -1, 3, 2.6f, 3, Paint.Wall).Box(4.8f, 1.2f, -1, 2, .4f, .4f, Paint.Metal).Door(7, -2.5f, .9f, 1.9f, Paint.Wood),
            Landmark("Wind tower", Desert)
                .Walls(0, 1, 10, 4, 8).Box(0, 3.8f, 1, 10.2f, .5f, 8.2f, Paint.Accent).Door(2, -3, 1.2f, 2.2f, Paint.Accent)
                .Walls(-2.5f, -1, 3, 11, 3).Box(-2.5f, 9, -1, 3.12f, 1.4f, .7f, Paint.Dark).Box(-2.5f, 9, -1, .7f, 1.4f, 3.12f, Paint.Dark)
                .Box(-2.5f, 10.8f, -1, 3.3f, .5f, 3.3f, Paint.Accent),
            // Arctic outposts.
            Design("Prefab hut", Outskirts, Arctic)
                .Box(0, .6f, 0, 10, 3, 5.5f, Paint.Wall, true).Roof(PartShape.Shed, 0, 3.6f, 0, 10.2f, .4f, 5.7f, Paint.White)
                .Box(-3, 0, 0, .4f, .6f, 5.5f, Paint.Dark, true).Box(3, 0, 0, .4f, .6f, 5.5f, Paint.Dark, true)
                .Door(-3, -2.75f, 1, 2.1f, Paint.Steel, .6f).Window(1.5f, 1.8f, -2.75f, 2.2f, .9f).Cyl(3.5f, 3.6f, 1, .25f, 1.2f, Paint.Metal, true),
            Design("Quonset hut", Common, Arctic, Lunar)
                .Add(PartShape.Vault, 0, 0, 0, 14, 4.6f, 9.2f, Paint.Steel, true, Quarter)
                .Door(0, -7, 3.2f, 3.2f, Paint.Dark).Box(0, 0, -7.02f, 9, .5f, .1f, Paint.Concrete).Cyl(0, 4.4f, 3, .3f, .8f, Paint.Metal, true),
            Landmark("Research station", Arctic)
                .Box(0, 2.3f, 0, 14, 5.2f, 9, Paint.Wall, true).Box(0, 2.3f, 0, 14.4f, .3f, 9.4f, Paint.Dark).Bands(0, 0, 14, 9, .9f, 4.6f)
                .Box(-6, 0, -3.5f, .5f, 2.5f, .5f, Paint.Dark, true).Box(6, 0, -3.5f, .5f, 2.5f, .5f, Paint.Dark, true).Box(-6, 0, 3.5f, .5f, 2.5f, .5f, Paint.Dark, true).Box(6, 0, 3.5f, .5f, 2.5f, .5f, Paint.Dark, true)
                .Box(3, 0, -4.9f, 3, 2.5f, 1.2f, Paint.Metal, true).Dome(3, 7.5f, 1, 1.6f, 1.8f, Paint.White, true).Cyl(-5, 7.5f, 2, .2f, 5.5f, Paint.Metal, true)
                .Door(3, -4.5f, 1.1f, 2.1f, Paint.Steel, 2.5f),
            Design("Radome", Common, Arctic, Highlands)
                .Walls(0, 0, 8, 4, 8, Paint.Concrete).Ball(0, 3, 0, 9, Paint.White).Door(0, -4, 1.2f, 2.2f, Paint.Steel),
            Design("Supply depot", Common, Arctic, Volcanic)
                .Walls(0, 0, 18, 6.5f, 12).Roof(PartShape.Gable, 0, 6.5f, 0, 18.4f, 1.4f, 12.4f, Paint.White)
                .Door(-4.5f, -6, 5, 4.6f, Paint.Steel).Door(4.5f, -6, 5, 4.6f, Paint.Steel).Box(0, 5, -6.1f, 16, .5f, .12f, Paint.Accent),
            // Lunar and other airless or poisoned worlds.
            Design("Habitat dome", Common, Lunar, Toxic)
                .Cyl(0, 0, 0, 7.2f, 1, Paint.Steel, true).Dome(0, 1, 0, 7, 6.5f, Paint.Panel, true).Cyl(0, 7.3f, 0, 1.4f, .3f, Paint.Light)
                .Tube(0, 0, -8, 3, 2.6f, Paint.Steel, true, Quarter).Door(0, -9.5f, 1.4f, 2.1f, Paint.Dark),
            Design("Hab module", Common, Lunar, Toxic)
                .Tube(0, 1, 0, 14, 5, Paint.Panel, true).Box(-4.5f, 0, 0, 1, 1.4f, 4, Paint.Steel, true).Box(4.5f, 0, 0, 1, 1.4f, 4, Paint.Steel, true)
                .Box(0, 3.2f, 0, 10, .8f, 5.04f, Paint.Glass).Tube(-7, 1, 0, .4f, 5.3f, Paint.Steel).Tube(7, 1, 0, .4f, 5.3f, Paint.Steel)
                .Box(0, 5.8f, 0, 4, .4f, 1.6f, Paint.Accent),
            Landmark("Hub", Lunar)
                .Dome(0, 0, 0, 5, 6, Paint.Panel, true).Cyl(0, 6, 0, .8f, 1.2f, Paint.Metal)
                .Tube(MathF.Cos(-Quarter) * 7.5f, 0, MathF.Sin(-Quarter) * 7.5f, 8, 3.6f, Paint.Steel, true, -Quarter)
                .Tube(MathF.Cos(Quarter / 3) * 7.5f, 0, MathF.Sin(Quarter / 3) * 7.5f, 8, 3.6f, Paint.Steel, true, Quarter / 3)
                .Tube(MathF.Cos(Quarter * 7 / 3) * 7.5f, 0, MathF.Sin(Quarter * 7 / 3) * 7.5f, 8, 3.6f, Paint.Steel, true, Quarter * 7 / 3),
            Design("Solar array", Outskirts, Lunar, Desert)
                .Add(PartShape.Shed, 0, 1.6f, -2, 14, 2, 3.2f, Paint.Glass, true).Add(PartShape.Shed, 0, 1.6f, 2, 14, 2, 3.2f, Paint.Glass, true)
                .Box(-6, 0, -2, .25f, 1.6f, .25f, Paint.Metal, true).Box(6, 0, -2, .25f, 1.6f, .25f, Paint.Metal, true).Box(-6, 0, 2, .25f, 1.6f, .25f, Paint.Metal, true).Box(6, 0, 2, .25f, 1.6f, .25f, Paint.Metal, true)
                .Box(0, 0, 0, 1.2f, 1, 1, Paint.Steel, true),
            Landmark("Control tower", Lunar, Arctic)
                .Walls(0, 0, 6, 8.5f, 6, Paint.Concrete).Box(0, 8.5f, 0, 7, 3, 7, Paint.Glass).Box(0, 11.5f, 0, 7.4f, .5f, 7.4f, Paint.Steel)
                .Cyl(1.5f, 12, 1.5f, .15f, 1.6f, Paint.Metal).Ball(1.5f, 13.5f, 1.5f, .3f, Paint.Light)
                .Walls(6, 1, 6, 3.5f, 6, Paint.Concrete).Box(6, 3.5f, 1, 6.2f, .3f, 6.2f, Paint.Steel).Door(6, -2, 1.4f, 2.2f, Paint.Steel),
            // Volcanic geothermal plants.
            Landmark("Geothermal hall", Volcanic)
                .Walls(0, 0, 20, 8, 12, Paint.Concrete).Box(0, 8, 0, 20.3f, .5f, 12.3f, Paint.Dark).Box(0, 6, 0, 20.12f, .8f, 12.12f, Paint.Accent)
                .Tube(0, 1.6f, -6.5f, 18, 1, Paint.Rust).Tube(0, 3, -6.5f, 18, .7f, Paint.Metal)
                .Cyl(-6, 0, 3, 1.2f, 14, Paint.Concrete, true, .8f).Cyl(6, 0, 3, 1.2f, 13, Paint.Concrete, true, .8f).Door(0, -6, 4, 4.5f, Paint.Steel),
            Design("Cooling stack", Core, Volcanic)
                .Cyl(0, 0, 0, 7, 13, Paint.Concrete, true, .65f).Cyl(0, 12.4f, 0, 4.6f, .6f, Paint.Dark).Cyl(0, 0, 0, 7.05f, 1.6f, Paint.Dark, false, .97f),
            Design("Pump house", Outskirts, Volcanic, Toxic)
                .Walls(0, 0, 5, 4.5f, 5, Paint.Concrete).Roof(PartShape.Shed, 0, 4.5f, 0, 5.4f, .7f, 5.4f, Paint.Metal)
                .Tube(0, 1, 0, 6.6f, .7f, Paint.Rust).Box(2.9f, .8f, 0, .3f, 1, 1, Paint.Red).Door(-1, -2.5f, 1.1f, 2.1f, Paint.Steel),
            Design("Refinery column", Core, Volcanic, Toxic)
                .Cyl(0, 0, 0, 2, 14, Paint.Steel, true).Cyl(0, 4, 0, 2.6f, .2f, Paint.Metal).Cyl(0, 8, 0, 2.6f, .2f, Paint.Metal).Cyl(0, 12, 0, 2.6f, .2f, Paint.Metal)
                .Cyl(5, 0, 0, 2.5f, 6, Paint.Steel, true).Dome(5, 6, 0, 2.5f, .8f, Paint.Metal).Box(2.5f, 5, 0, 1.4f, .5f, .5f, Paint.Rust, true)
                .Box(0, 0, -2.05f, .4f, 14, .1f, Paint.Dark),
            Design("Sealed habitat", Common, Toxic)
                .Walls(0, 0, 14, 6.5f, 10, Paint.Panel).Add(PartShape.Vault, 0, 6.5f, 0, 14, 1.6f, 10.2f, Paint.Steel).Bands(0, 0, 14, 10, .8f, 3.4f)
                .Box(0, 0, -6.2f, 3, 3, 2.4f, Paint.Steel, true).Door(0, -7.4f, 1.4f, 2.2f, Paint.Dark).Box(0, 3, -6.2f, 3.2f, .3f, 2.6f, Paint.Accent)
                .Cyl(-4, 7.6f, 1, 1, 1.4f, Paint.Accent).Cyl(4, 7.6f, 1, 1, 1.4f, Paint.Accent),
            Design("Filtration tower", Core, Toxic)
                .Walls(0, 0, 6, 12, 6, Paint.Steel).Box(0, 2, 0, 6.12f, 1, 6.12f, Paint.Accent).Box(0, 8, 0, 6.12f, 2, 6.12f, Paint.Dark)
                .Cyl(0, 12, 0, 2.6f, 1.6f, Paint.Metal, false, .85f).Walls(0, 0, 8, 1.4f, 8, Paint.Concrete),
            Design("Bunker", Outskirts, Toxic, Arctic, Volcanic, Highlands, Lunar)
                .Walls(0, 0, 10, 2.6f, 10, Paint.Concrete).Roof(PartShape.Hip, 0, 2.6f, 0, 10, 1, 10, Paint.Concrete)
                .Box(0, 1.6f, 0, 10.12f, .35f, 10.12f, Paint.Dark).Door(0, -5, 1.6f, 1.6f, Paint.Steel).Cyl(2.5f, 3, 2.5f, .3f, .7f, Paint.Metal),
        };
        return builders.Select((builder, index) => builder.Build(index)).ToArray();
    }
}
