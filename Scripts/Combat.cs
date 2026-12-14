using System.Text.Json.Serialization;
using Godot;

namespace Mech;

public enum CombatSide { Friendly, Enemy }
/// <summary>A simulated deployment's opposition: a mirror of the force, a fresh draft matched to it, or a patrol or Take and Hold rolled
/// from reputation.</summary>
public enum SimulationOpponent { Mirror, Randomized, Patrol, TakeAndHold }
public enum CombatOrder { Hold, Move, Attack, Follow }
public enum MovementMode { Walk, Run }
/// <summary>How a mech is moving, read from its actual speed: above the unheated walking speed it runs.</summary>
public enum Gait { Stopped, Walking, Running, Reverse }
public enum FiringMode { FireAtWill, HoldFire }
public enum CombatOutcome { Ongoing, Victory, Defeat, Draw, Ended }
/// <summary>Inbound is a reinforcement, or a company mech aboard its DropShip, that has not yet arrived: off the field, out of the fight,
/// and never seen.</summary>
public enum CombatStatus { Active, Shutdown, Disabled, Destroyed, Extracted, Surrendered, Fled, Inbound }
public enum ContactLevel { Lost, Identified, Detailed }

/// <summary>A deployed mech's condition after a mission battle, keyed by its owned id. Armor lost is front plus rear. InjuryDays is the
/// MechWarrior's recovery time from the battle's injuries, 0 when unhurt. SkillGains are the skills whose gain checks succeeded.
/// The rest is for the MechWarrior's service history: their kills, how they died, whether they ejected (AutoEjected as the center
/// torso was destroyed), whether the mech was destroyed, and what caused their other injuries.</summary>
public sealed record DeployedMechReport(string MechId, LocationCondition[] Locations, EquipmentCondition[] Equipment, bool WarriorKilled, int ArmorLost,
    int Kills = 0, int InjuryDays = 0, WarriorSkill[]? SkillGains = null)
{
    /// <summary>When the MechWarrior, first into a Take and Hold's objective, held it until it was taken.</summary>
    public double? LedAdvanceAt { get; init; }
    public BattleKill[] KillLog { get; init; } = [];
    public BattleDeath? Death { get; init; }
    public bool Ejected { get; init; }
    public bool AutoEjected { get; init; }
    public bool MechDestroyed { get; init; }
    public string[] RecoveredParts { get; init; } = [];
    public InjuryCause[] InjuryCauses { get; init; } = [];
}
/// <summary>An enemy mech's condition when a mission battle ends, keyed by its battlefield id; salvage is drawn from it.</summary>
public sealed record EnemyWreckReport(string UnitId, string MechId, CombatStatus Status, LocationCondition[] Locations, EquipmentCondition[] Equipment);
/// <summary>A salvage pick: one item from an enemy mech, or the whole mech when ItemId is null.</summary>
public sealed record SalvageClaim(string UnitId, string? ItemId);
/// <summary>What a mission battle reports to the campaign. Enemy MechWarriors spared are those whose head survived. Enemies are the
/// opposition as it ended; Salvage is what the player chose from them. EnemyHoldsField is set when the opposition still had a mech
/// fighting as the battle ended, as when a patrol extracts past it: there is then nothing to salvage.</summary>
public sealed record MissionReport(MissionOutcome Outcome, DeployedMechReport[] Mechs, int EnemyWarriorsSpared)
{
    public EnemyWreckReport[] Enemies { get; init; } = [];
    public bool EnemyHoldsField { get; init; }
    public SalvageClaim[] Salvage { get; init; } = [];
}

/// <summary>Authored tactical values. Distances are metres, time is seconds.</summary>
public static partial class CombatRules
{
    public const float ArenaHalfSize = 2880;
    public const float DeploymentDepth = ArenaHalfSize * 2 / 3;
    public const float DeploymentSpacing = 240;
    /// <summary>At most this many mechs share a deployment row; further rows form this far behind it, away from the enemy.</summary>
    public const int DeploymentRowSize = 8;
    public const float DeploymentRowSpacing = 120;
    /// <summary>Where the i-th of count mechs stands: its row, and its sideways offset with each row centred.</summary>
    public static (int Row, float Offset) DeploymentSlot(int i, int count)
    {
        var row = i / DeploymentRowSize; var inRow = Math.Min(DeploymentRowSize, count - row * DeploymentRowSize);
        return (row, (i % DeploymentRowSize - (inRow - 1) / 2f) * DeploymentSpacing);
    }
    /// <summary>Metres per stock catalog range point.</summary>
    public const float WeaponRangeScale = 90;
    /// <summary>Longer-ranged weapons reach proportionally less than stock: the range reduction grows linearly with the stock maximum
    /// range from none at the machine gun's 3 points to <see cref="MaximumRangeReduction"/> at the LRM's 21 and stays there beyond.
    /// A weapon's minimum range shrinks by the same share as its maximum.</summary>
    public const int RangeReductionStart = 3, RangeReductionFull = 21;
    public const double MaximumRangeReduction = .4;
    public static double RangeReduction(int maximum) => MaximumRangeReduction
        * Math.Clamp((maximum - RangeReductionStart) / (double)(RangeReductionFull - RangeReductionStart), 0, 1);
    /// <summary>A catalog maximum range in combat metres after <see cref="RangeReduction"/>, to the nearest metre.</summary>
    public static float MaximumRangeMetres(int maximum) => (float)Math.Round(maximum * WeaponRangeScale * (1 - RangeReduction(maximum)));
    /// <summary>A catalog minimum range in combat metres, reduced by its weapon's <see cref="RangeReduction"/>, to the nearest metre.</summary>
    public static float MinimumRangeMetres(int minimum, int maximum) => (float)Math.Round(minimum * WeaponRangeScale * (1 - RangeReduction(maximum)));
    /// <summary>The AC/2's stock maximum range, the longest in the catalog.</summary>
    public const int LongestStockRange = 24;
    public const float MinimumPreferredDistance = 1.5f * WeaponRangeScale;
    /// <summary>The longest weapon reach (1296 m): standing off further gains nothing.</summary>
    public static readonly float MaximumPreferredDistance = MaximumRangeMetres(LongestStockRange);
    /// <summary>The Maintain Range slider's step; loadout defaults round to it too.</summary>
    public const float PreferredDistanceStep = 100;
    /// <summary>The slider's ends: the preferred-distance limits rounded inward to whole steps (200 m and 1200 m).</summary>
    public static float LowestPreferredStep => MathF.Ceiling(MinimumPreferredDistance / PreferredDistanceStep) * PreferredDistanceStep;
    public static float HighestPreferredStep => MathF.Floor(MaximumPreferredDistance / PreferredDistanceStep) * PreferredDistanceStep;
    /// <summary>The nearest slider step to <paramref name="distance"/>.</summary>
    public static float RoundPreferredDistance(float distance) =>
        Math.Clamp(MathF.Round(distance / PreferredDistanceStep, MidpointRounding.AwayFromZero) * PreferredDistanceStep, LowestPreferredStep, HighestPreferredStep);
    public const float NoviceDetectionRadius = 1500;
    public static float DetectionRadius(int sensors, int targetTonnage) => NoviceDetectionRadius
        * (1 + (WarriorSkills.Novice - Math.Clamp(sensors, WarriorSkills.Expert, WarriorSkills.Untrained + MaxStressPenalty))
            / (float)(WarriorSkills.Novice - WarriorSkills.Expert))
        * (.5f + (Math.Clamp(targetTonnage, 20, 100) - 20) / 160f);
    public static float DetectionRadius(CombatUnit observer, CombatUnit target) =>
        DetectionRadius(observer.Sensors, target.Spec.Tonnage) * observer.SensorRangeMultiplier;
    /// <summary>World metres per authored model unit: every chassis stands 7.8–14 metres tall (Locust to Atlas).</summary>
    public const float MetresPerModelUnit = 3.5f;
    /// <summary>Body-tied sizes (effects, markers, props) were authored when a model unit was 15 metres; they scale by this.</summary>
    public const float BodyScale = MetresPerModelUnit / 15;
    /// <summary>A mech's occupied radius: 0.65 model units.</summary>
    public const float UnitRadius = .65f * MetresPerModelUnit;
    /// <summary>How far a mech's body reaches along the ground when it falls or lies as a wreck: 3 model units.</summary>
    public const float BodyLength = 3 * MetresPerModelUnit;
    /// <summary>A mech walking into a tree loses this many tons' share of its speed: all of it at 30 tons or less, 30% at 100 tons.</summary>
    public const float TreeImpactTons = 30;
    public const float FollowDistance = 90;
    /// <summary>Metres per second per stock movement point: exactly 10 km/h.</summary>
    public const float MovementScale = 25f / 9;
    public const float KmhPerMetrePerSecond = 3.6f;
    /// <summary>The slowest desired speed a player can set: 10 km/h, so a Move order always gets a mech going.</summary>
    public const float MinimumDesiredSpeed = 10 / KmhPerMetrePerSecond;
    /// <summary>The speed gauge's full scale: 150 km/h, as fast as any mech runs.</summary>
    public const float SpeedGaugeMaximum = 150 / KmhPerMetrePerSecond;
    public const int AimModifier = 3;
    public const double StepSeconds = .05;
    /// <summary>Running speed as a multiple of walking speed. The catalog's running MP, rounded up, are not used.</summary>
    public const float RunMultiplier = 1.5f;
    /// <summary>Walking MP at the mech's actual mass: its engine rating (stock walk × rated tonnage) over that mass, with each ton over
    /// the rating counted twice. A mech more than 20% under its rating gets no faster than one at 20%.</summary>
    public static float WalkPoints(MechSpec spec) => spec.ExtraTons == 0 ? spec.Walk
        : spec.Walk * spec.Tonnage / (spec.ExtraTons > 0 ? spec.Tonnage + 2 * spec.ExtraTons
            : Math.Max(spec.Tonnage + spec.ExtraTons, EquipmentRules.LightestFasterTons(spec.Tonnage)));
    public static float RunPoints(MechSpec spec) => WalkPoints(spec) * RunMultiplier;
    // Shared by combat, hangar previews and future chassis; catalog MP remain stock.
    public static float MovementSpeed(MechSpec spec, MovementMode mode) =>
        (mode == MovementMode.Run ? RunPoints(spec) : WalkPoints(spec)) * MovementScale;
    public static int KilometresPerHour(float movementPoints) => Mathf.RoundToInt(movementPoints * MovementScale * 3.6f);
    public static int JumpMetres(int jumpPoints) => Mathf.RoundToInt(jumpPoints * JumpMetresPerMp);
    /// <summary>Walk and run in km/h and jump range in metres, the jump left out without jump jets. Screens never show MP.</summary>
    public static string MovementSummary(MechSpec spec, string separator = "  ·  ") => string.Join(separator,
        new[] { $"Walk {KilometresPerHour(WalkPoints(spec))} km/h", $"Run {KilometresPerHour(RunPoints(spec))} km/h" }
            .Concat(spec.Jump > 0 ? [$"Jump {JumpMetres(spec.Jump)} m"] : Array.Empty<string>()));
    /// <summary>The short form for small cards: "40/60 km/h · J 120 m".</summary>
    public static string CompactMovement(MechSpec spec) =>
        $"{KilometresPerHour(WalkPoints(spec))}/{KilometresPerHour(RunPoints(spec))} km/h" + (spec.Jump > 0 ? $" · J {JumpMetres(spec.Jump)} m" : "");
    public static float Cooldown(WeaponSpec weapon, bool ballistics = false) =>
        WeaponDefinitions.Of(weapon.Kind).Cooldown * (ballistics && IsAutocannon(weapon.Kind) ? .8f : 1f);
    public static int Damage(WeaponSpec weapon) => weapon.DamageProfile.PacketDamage;
    /// <summary>Armor, structure and damage count tenths of a stock point, so every value stays whole.</summary>
    public const int DamageScale = 10;
    /// <summary>Time from the first defeat to the decided outcome, letting in-flight effects conclude.</summary>
    public const double WindDownSeconds = 3;
    public const double LaserBurnSeconds = 1;
    public const double LaserSecondHalfDelay = LaserBurnSeconds / 2;
    public static bool IsLaser(WeaponKind kind) => WeaponDefinitions.Of(kind).Family == WeaponFamily.Laser;
    public static bool IsAutocannon(WeaponKind kind) => WeaponDefinitions.Of(kind).Family == WeaponFamily.Autocannon;
    /// <summary>Autocannon shells fly straight at one speed for every caliber: one second at 1800 metres.</summary>
    public const float ShellSpeed = 1800;
    public static double ShellFlightSeconds(float distance) => distance / ShellSpeed;
    public static bool IsMachineGun(WeaponKind kind) => WeaponDefinitions.Of(kind).Family == WeaponFamily.MachineGun;
    /// <summary>A machine gun's discharge is a one-second burst of tracers; its damage lands with the first round.</summary>
    public const double MachineGunBurstSeconds = 1;
    public const float BulletSpeed = 3600;
    public static double BulletFlightSeconds(float distance) => distance / BulletSpeed;
    public static bool IsLrm(WeaponKind kind) => WeaponDefinitions.Of(kind).Family == WeaponFamily.Lrm;
    public static bool IsSrm(WeaponKind kind) => WeaponDefinitions.Of(kind).Family == WeaponFamily.Srm;
    /// <summary>LRM and SRM racks fire salvos whose missiles roll separately.</summary>
    public static bool FiresSalvo(WeaponKind kind) => WeaponDefinitions.Of(kind).FiresSalvo;
    /// <summary>LRM salvos fly slower than shells so the swarm reads: about 2.16 seconds at the 1134 m maximum range.</summary>
    public const float MissileSpeed = 525;
    public static double MissileFlightSeconds(float distance) => distance / MissileSpeed;
    /// <summary>SRMs leave the rack at this speed and accelerate steadily.</summary>
    public const double SrmLaunchSpeed = 168;
    // Calibrated so an SRM still reaches its 702 m maximum range in 702 / MissileSpeed seconds.
    private static readonly double SrmCalibrationRange = MaximumRangeMetres(9);
    private static readonly double SrmCalibrationSeconds = SrmCalibrationRange / MissileSpeed;
    public static readonly double SrmAcceleration = 2 * (SrmCalibrationRange - SrmLaunchSpeed * SrmCalibrationSeconds)
        / (SrmCalibrationSeconds * SrmCalibrationSeconds);
    public static double SrmFlightSeconds(float distance) =>
        (-SrmLaunchSpeed + Math.Sqrt(SrmLaunchSpeed * SrmLaunchSpeed + 2 * SrmAcceleration * distance)) / SrmAcceleration;
    public static bool IsPpc(WeaponKind kind) => WeaponDefinitions.Of(kind).Family == WeaponFamily.Ppc;
    /// <summary>A PPC bolt reaches a target at its maximum range in this time, inside its beam's half second;
    /// that fixes its speed, so nearer targets are struck sooner.</summary>
    public const double PpcMaximumRangeSeconds = .4;
    public static float PpcSpeed(WeaponSpec weapon) => MaximumRangeMetres(weapon.Maximum) / (float)PpcMaximumRangeSeconds;
    public static double PpcFlightSeconds(float distance, WeaponSpec weapon) => distance / PpcSpeed(weapon);
    /// <summary>A PPC hit also deals half its damage, rounded down, shared at random among the adjacent locations except the head.</summary>
    public static int PpcSplash(int damage) => damage / 2;
    /// <summary>Splash is rolled one stock point at a time; any remainder is rolled last.</summary>
    public const int SplashChunk = DamageScale;
    public static IEnumerable<MechLocation> PpcSplashLocations(MechLocation location) =>
        AdjacentLocations(location).Where(item => item != MechLocation.Head);
    /// <summary>A PPC hit's electro-interference adds this to the target's own attacks; a new hit restarts the timer.</summary>
    public const int InterferenceModifier = 2;
    public const double InterferenceSeconds = 5;
    /// <summary>Target-number penalty for an LRM salvo guided by a spotter's sight.</summary>
    public const int IndirectFireModifier = 1;
    /// <summary>A laser's damage falls evenly from full at no distance to this share at its maximum range.</summary>
    public const double LaserDamageAtMaximumRange = .5;
    /// <summary>A laser's damage at <paramref name="distance"/>, rounded to whole tenths of a stock point, halves away from zero.</summary>
    public static int LaserRangeDamage(int damage, float distance, float maximumRange, bool optics = false) => (int)Math.Round(
        damage * (1 - (1 - LaserDamageAtMaximumRange) * (optics ? .5 : 1) * Math.Clamp(distance / maximumRange, 0, 1)), MidpointRounding.AwayFromZero);
    /// <summary>The first half of a laser burn rounds up.</summary>
    public static int LaserFirstHalf(int damage) => (damage + 1) / 2;
    // 2d6 hit-location weights in 36ths; they also weight a laser's sweep into an adjacent location.
    public static int LocationWeight(MechLocation location) => location switch
    {
        MechLocation.CenterTorso => 7, MechLocation.LeftLeg or MechLocation.RightLeg => 4, MechLocation.Head => 1, _ => 5
    };
    public static IReadOnlyList<MechLocation> AdjacentLocations(MechLocation location) => location switch
    {
        MechLocation.Head => [MechLocation.CenterTorso],
        MechLocation.CenterTorso => [MechLocation.Head, MechLocation.LeftTorso, MechLocation.RightTorso, MechLocation.LeftLeg, MechLocation.RightLeg],
        MechLocation.LeftTorso => [MechLocation.CenterTorso, MechLocation.LeftArm, MechLocation.LeftLeg],
        MechLocation.RightTorso => [MechLocation.CenterTorso, MechLocation.RightArm, MechLocation.RightLeg],
        MechLocation.LeftArm => [MechLocation.LeftTorso],
        MechLocation.RightArm => [MechLocation.RightTorso],
        MechLocation.LeftLeg => [MechLocation.CenterTorso, MechLocation.LeftTorso],
        MechLocation.RightLeg => [MechLocation.CenterTorso, MechLocation.RightTorso],
        _ => VehicleAdjacent(location)
    };
    public static Vector2 Clamp(Vector2 point) => point.Clamp(
        Vector2.One * (-ArenaHalfSize + UnitRadius), Vector2.One * (ArenaHalfSize - UnitRadius));
}

public sealed class CombatLocation
{
    public MechLocation Location { get; }
    public int Armor { get; internal set; }
    public int RearArmor { get; internal set; }
    public int Structure { get; internal set; }
    public int InitialArmor { get; }
    public int InitialRearArmor { get; }
    public int InitialStructure { get; }
    internal CombatLocation(LocationCondition source)
    {
        Location = source.Location; Armor = InitialArmor = source.Armor;
        Structure = InitialStructure = source.Structure; RearArmor = InitialRearArmor = source.RearArmor;
    }
}

public sealed class CombatWeapon
{
    public WeaponSpec Spec { get; }
    public float MinimumRange => CombatRules.MinimumRangeMetres(Spec.Minimum, Spec.Maximum);
    public float MaximumRange => CombatRules.MaximumRangeMetres(Spec.Maximum) * (_longRange ? 1.1f : 1f);
    public float Cooldown => CombatRules.Cooldown(Spec, _ballistics);
    internal int IndirectPenalty => _longRange ? 0 : CombatRules.IndirectFireModifier;
    private readonly bool _longRange, _ballistics, _optics;
    internal double FullyChargedSeconds { get; set; }
    internal void AdvanceCooldown(double seconds, bool capacitor)
    {
        if (capacitor && CombatRules.IsPpc(Spec.Kind))
            FullyChargedSeconds += Math.Max(0, seconds - Remaining);
        Remaining = Math.Max(0, Remaining - seconds);
    }
    internal string? MissTarget { get; set; }
    internal int Misses { get; set; }
    /// <summary>Where a mech likes to fight with this weapon: a third of its reach, outside its minimum range.</summary>
    public float PreferredRange => Math.Max(MinimumRange, MaximumRange / 3);
    public bool Enabled { get; set; } = true;
    public double Remaining { get; internal set; }
    public int Damage
    {
        get
        {
            var damage = CombatRules.Damage(Spec);
            return FullyChargedSeconds + 1e-9 >= 5 ? damage + damage / 4 : damage;
        }
    }
    /// <summary>The damage a hit deals at <paramref name="distance"/>: a laser's falls off with range, every other weapon's is
    /// <see cref="Damage"/>.</summary>
    public int DamageAt(float distance) => CombatRules.IsLaser(Spec.Kind) ? CombatRules.LaserRangeDamage(Damage, distance, MaximumRange, _optics) : Damage;
    /// <summary>This weapon's record over the battle, for the post-battle summary.</summary>
    public WeaponTally Tally { get; internal set; } = new();
    internal CombatWeapon(WeaponSpec spec, Specialty benefits = default)
    {
        Spec = spec;
        _longRange = benefits.HasFlag(Specialty.Lrm) && CombatRules.IsLrm(spec.Kind);
        _ballistics = benefits.HasFlag(Specialty.Ballistics);
        _optics = benefits.HasFlag(Specialty.LaserOptics);
    }
}

/// <summary>A private copy of deployed condition. No reference to an owned mech or campaign is retained.</summary>
public sealed partial class CombatUnit
{
    public string Id { get; }
    public MechSpec Spec { get; }
    public WarriorSpec Warrior { get; }
    public CombatSide Side { get; }
    /// <summary>The lance a friendly mech deployed from, which is the player slot that commands it; null for enemies.</summary>
    public int? Lance { get; }
    /// <summary>A patrol's enemy group, which wakes and hunts together; null outside patrols and for friendlies.</summary>
    public int? Group { get; }
    /// <summary>A Take and Hold enemy's wave: 0 for the garrison, then each reinforcement wave; null otherwise.</summary>
    public int? Wave { get; init; }
    /// <summary>A reinforcement, or a company mech aboard its DropShip or coming down from it, that has not yet arrived on the battlefield.</summary>
    public bool Inbound { get; internal set; }
    /// <summary>Where the mech deployed, which a patrol group returns to after a fruitless search.</summary>
    internal Vector2 Post { get; set; }
    public IReadOnlyDictionary<MechLocation, CombatLocation> Locations { get; }
    public IReadOnlyList<CombatWeapon> Weapons { get; }
    public IReadOnlyDictionary<string, ComponentCondition> Equipment { get; }
    public IReadOnlyList<AmmoCondition> Ammo { get; }
    private readonly AmmoCondition[] _ammo;
    public Vector2 Position { get; internal set; }
    public Vector2 Destination { get; internal set; }
    internal IReadOnlyList<Vector2> Route { get; set; } = Array.Empty<Vector2>();
    internal int RouteIndex { get; set; }
    internal float BlockedSeconds { get; set; }
    internal Vector2 RouteGoal { get; set; } = new(float.NaN, float.NaN);
    internal Vector2 FiringPosition { get; set; }
    internal double NextFiringSearch { get; set; }
    public Vector2 Facing { get; internal set; }
    public bool Moving { get; internal set; }
    /// <summary>Signed travel along Facing: negative means reversing.</summary>
    public float CurrentSpeed { get; internal set; }
    public float AngularVelocity { get; internal set; }
    public CombatOrder Order { get; internal set; }
    public string? AttackTarget { get; internal set; }
    public string? FollowTarget { get; internal set; }
    public string? PriorityTarget { get; internal set; }
    public string? CurrentTarget { get; internal set; }
    /// <summary>The top speed the player asks for, in metres per second. The mech travels at the lower of this and its current
    /// running speed, or walking speed in reverse.</summary>
    public float DesiredSpeed { get; set; }
    /// <summary>Walk or Run as a preset of <see cref="DesiredSpeed"/>: setting it picks the current walking or running speed, and
    /// it reads Run while the desired speed is above the unheated walking speed.</summary>
    public MovementMode Movement
    {
        get => DesiredSpeed > UnheatedWalkingSpeed + .001f ? MovementMode.Run : MovementMode.Walk;
        set => DesiredSpeed = Math.Max(CombatRules.MinimumDesiredSpeed, value == MovementMode.Run ? CurrentRunningSpeed : CurrentWalkingSpeed);
    }
    public FiringMode Firing { get; set; }
    public float PreferredDistance { get; set; }
    /// <summary>A friendly mech with no Move or Follow order keeps <see cref="PreferredDistance"/> from its priority target.</summary>
    public bool MaintainRange { get; set; }
    public int ShotsFired { get; internal set; }
    public int Hits { get; internal set; }
    public int DamageDealt { get; internal set; }
    /// <summary>Enemies this unit's hits left disabled or destroyed.</summary>
    public int Kills { get; internal set; }
    /// <summary>The pilot's banked skill gain checks as the battle began; none outside missions.</summary>
    public SkillProgress Progress { get; init; } = SkillProgress.None;
    internal SystemsSkills Systems { get; init; }
    internal Specialty Benefits { get; }
    internal bool Has(Specialty skill) => (Benefits & skill) != 0;
    internal string? SnapTarget { get; set; }
    internal string? LastLrmTarget { get; set; }
    internal IReadOnlyList<CombatUnit> FireTeam { get; set; } = [];
    internal double Afterburn { get; set; }
    internal bool EmpBlast { get; set; }
    internal bool FamiliarLance { get; init; }
    internal bool TraumaSave { get; set; }
    internal bool SafeEjection { get; set; }
    internal bool RerollArmoredHit(MechLocation location, Vector2 from)
    {
        var rear = RearHitFrom(from);
        int Armor(CombatLocation part) => rear && CombatRules.IsTorso(part.Location) ? part.RearArmor : part.Armor;
        var hit = Locations[location];
        return hit.Structure > 0 && Armor(hit) > 0 && Locations.Values.Any(part => part.Structure > 0 && Armor(part) == 0);
    }
    /// <summary>How the pilot used their skills this battle, for the skill gain checks after it.</summary>
    public SkillUse Use { get; internal set; } = SkillUse.None;
    /// <summary>Where the unit stood when movement was last counted toward Piloting use.</summary>
    internal Vector2? CountedPosition { get; set; }
    /// <summary>Seconds of electro-interference left from the last PPC hit.</summary>
    public double InterferenceRemaining { get; internal set; }
    public int InterferenceAimModifier => InterferenceRemaining > 0 ? CombatRules.InterferenceModifier : 0;
    internal CombatUnit(string id, MechSpec spec, WarriorSpec warrior, CombatSide side,
        IEnumerable<LocationCondition> locations, IEnumerable<EquipmentCondition> equipment,
        IEnumerable<AmmoCondition> ammo, Vector2 position, int? lance = null, int? group = null, Specialty benefits = default)
    {
        Id = id; Spec = spec; Warrior = warrior; Side = side; Position = Destination = Post = position; Lance = side == CombatSide.Friendly ? lance ?? 0 : null;
        Group = side == CombatSide.Enemy ? group : null;
        Facing = side == CombatSide.Friendly ? Vector2.Up : Vector2.Down;
        Locations = locations.ToDictionary(item => item.Location, item => new CombatLocation(item));
        var items = equipment.ToArray();
        Equipment = _equipment = items.ToDictionary(item => item.Id, item => item.Condition);
        _hits = items.ToDictionary(item => item.Id, item => Repairs.Hits(spec, item));
        _layout = CriticalLayout.For(spec);
        _ammo = ammo.ToArray(); Ammo = Array.AsReadOnly(_ammo);
        Benefits = benefits;
        Weapons = Array.AsReadOnly(spec.Weapons.Select(item => new CombatWeapon(item, benefits)).ToArray());
        DesiredSpeed = Math.Max(CombatRules.MinimumDesiredSpeed, CombatRules.MovementSpeed(spec, MovementMode.Walk));
        // A damage-weighted preference keeps mixed loadouts relevant.
        var usable = Weapons.Where(WeaponUsable).ToArray();
        PreferredDistance = CombatRules.RoundPreferredDistance(usable.Length == 0 ? 3 * CombatRules.WeaponRangeScale : Math.Clamp(
            usable.Sum(item => item.PreferredRange * item.Damage) / usable.Sum(item => item.Damage),
            CombatRules.WeaponRangeScale, 15 * CombatRules.WeaponRangeScale));
    }
    /// <summary>A location the unit has, still standing. A location of the other kind of unit (a vehicle's head, a mech's turret) counts
    /// as intact, so mech-only rules leave vehicles alone and the reverse.</summary>
    public bool Intact(MechLocation location) => !Locations.TryGetValue(location, out var part) || part.Structure > 0;
    /// <summary>The ground this unit may cross: a BattleMech walks, a vehicle goes by its motive type.</summary>
    public Mobility Mobility => Spec.Vehicle?.Motive switch
    {
        null => Mobility.Legged, VehicleMotive.Hover => Mobility.Hover, _ => Mobility.Ground
    };
    /// <summary>Physically able to fire: the weapon and at least one compatible bin survive, whether or not it holds shots.</summary>
    public bool WeaponIntact(CombatWeapon weapon) => Intact(weapon.Spec.Location)
        && Equipment[weapon.Spec.Id] != ComponentCondition.Destroyed
        && (weapon.Spec.AmmoKind is not { } kind || AmmoBins(kind).Any());
    public bool WeaponUsable(CombatWeapon weapon) => WeaponIntact(weapon)
        && (weapon.Spec.AmmoKind is not { } kind || AmmoRemaining(kind) > 0);
    /// <summary>Intact compatible bins form one pool per ammunition kind.</summary>
    private IEnumerable<AmmoSpec> AmmoBins(AmmoKind kind) => Spec.Ammo.Where(bin => bin.AmmoKind == kind
        && Intact(bin.Location) && Equipment[bin.Id] != ComponentCondition.Destroyed);
    public int Shots(string binId) => _ammo.Single(item => item.Id == binId).Shots;
    public int AmmoRemaining(AmmoKind kind) => AmmoBins(kind).Sum(bin => Shots(bin.Id));
    /// <summary>Spends one shot from the intact bin with the fewest remaining, breaking ties in catalog order.</summary>
    internal bool ConsumeAmmo(AmmoKind kind)
    {
        var bin = AmmoBins(kind).Where(item => Shots(item.Id) > 0).OrderBy(item => Shots(item.Id)).FirstOrDefault();
        if (bin is null) return false;
        var index = Array.FindIndex(_ammo, item => item.Id == bin.Id);
        _ammo[index] = _ammo[index] with { Shots = _ammo[index].Shots - 1 };
        return true;
    }
    // Running out of ammunition withholds fire but, like a weapon toggle, is not physical weapon loss.
    /// <summary>Left the battlefield through a patrol's extraction zone: out of the fight, but neither disabled nor destroyed.</summary>
    public bool Extracted { get; internal set; }
    /// <summary>Only a lost center torso destroys a mech. A lost head, both legs lost, a struck cockpit or an ejected pilot disable
    /// it; losing every weapon does not. A vehicle is destroyed with any hull location or by a catastrophic critical, and disabled
    /// when its crew is killed or bails out.</summary>
    public CombatStatus Status => Inbound ? CombatStatus.Inbound : Extracted ? CombatStatus.Extracted : Fled ? CombatStatus.Fled : Surrendered ? CombatStatus.Surrendered
        : Spec.IsVehicle ? VehicleStatus
        : !Intact(MechLocation.CenterTorso) ? CombatStatus.Destroyed
        : !Intact(MechLocation.Head) || (!Intact(MechLocation.LeftLeg) && !Intact(MechLocation.RightLeg)) || CockpitHit || Ejected
            ? CombatStatus.Disabled : Shutdown ? CombatStatus.Shutdown : CombatStatus.Active;
    public bool Active => Status == CombatStatus.Active;
    /// <summary>The MechWarrior dies when the head is destroyed or a critical hit strikes the cockpit, unless they ejected first.
    /// A destroyed center torso always ejects the pilot before any overkill reaches the head.</summary>
    public bool WarriorKilled => !Ejected && (Spec.IsVehicle ? CrewKilled : !Intact(MechLocation.Head) || CockpitHit && !TraumaSave);
    public bool Defeated => IsDefeated(Status);
    /// <summary>Out of the fight. An extracted mech counts too: nothing can target, follow or order it any longer; so does an inbound
    /// reinforcement until it arrives.</summary>
    internal static bool IsDefeated(CombatStatus status) => status is CombatStatus.Disabled or CombatStatus.Destroyed or CombatStatus.Extracted
        or CombatStatus.Surrendered or CombatStatus.Fled or CombatStatus.Inbound;
    /// <summary>Occupies ground: wrecks, mechs that left the battle and reinforcements yet to arrive do not.</summary>
    public bool Solid => Status is not (CombatStatus.Destroyed or CombatStatus.Extracted or CombatStatus.Fled or CombatStatus.Inbound);
    /// <summary>Not on the battlefield: extracted, fled, or not yet arrived.</summary>
    public bool OffField => Extracted || Fled || Inbound;
    private float LegMobility => Defeated ? 0 : (!Intact(MechLocation.LeftLeg) || !Intact(MechLocation.RightLeg)) ? .5f : 1;
    public float UnheatedWalkingSpeed => CombatRules.MovementSpeed(Spec, MovementMode.Walk) * LegMobility * CriticalSpeedMultiplier;
    public float UnheatedRunningSpeed => CombatRules.MovementSpeed(Spec, MovementMode.Run) * LegMobility * CriticalSpeedMultiplier;
    public float WalkingSpeed => Active && !Prone ? UnheatedWalkingSpeed * HeatSpeedMultiplier : 0;
    public float RunningSpeed => Active && !Prone ? UnheatedRunningSpeed * HeatSpeedMultiplier : 0;
    /// <summary>Walking and running speeds with heat but not shutdown or a fall: the gauge's notches and the Walk/Run presets.</summary>
    public float CurrentWalkingSpeed => UnheatedWalkingSpeed * HeatSpeedMultiplier;
    public float CurrentRunningSpeed => UnheatedRunningSpeed * HeatSpeedMultiplier;
    /// <summary>The forward speed limit: the desired speed, capped by the running speed.</summary>
    public float Speed => Math.Min(DesiredSpeed, RunningSpeed);
    public Gait Gait => CurrentSpeed < -.03f ? Gait.Reverse : CurrentSpeed > UnheatedWalkingSpeed + .00001f ? Gait.Running
        : Moving || Math.Abs(CurrentSpeed) > .03f ? Gait.Walking : Gait.Stopped;
    // Nine / walk seconds to full run, half that to stop, at the walk for the mech's actual mass.
    public float Acceleration => UnheatedRunningSpeed * CombatRules.WalkPoints(Spec) / 9f;
    public float Braking => Acceleration * 2;
    public float TurnRate => Immobilized ? 0 : Mathf.DegToRad(15 * CombatRules.WalkPoints(Spec)) * GyroMultiplier;
    public int ArmorLost => Locations.Values.Sum(item => item.InitialArmor - item.Armor + item.InitialRearArmor - item.RearArmor);
    public int StructureLost => Locations.Values.Sum(item => item.InitialStructure - item.Structure);
    /// <summary>Armour and structure removed by damage itself, so a shot's credited damage leaves out an arm lost with its torso.</summary>
    internal int AbsorbedArmor { get; set; }
    internal int AbsorbedStructure { get; set; }

    public void ApplyDamage(MechLocation location, int damage, Vector2? attackFrom = null) =>
        ResolveDamage(location, damage, attackFrom, internalHit: false);

    /// <summary>An explosion bypasses armour only in its original location. Excess damage follows the same rules as any other hit.</summary>
    internal void ApplyInternalDamage(MechLocation location, int damage) => ResolveDamage(location, damage, null, internalHit: true);

    /// <summary>Explosive Rounds double only the portion spent on structure. Unspent damage transfers at normal strength.
    /// Returns the bonus actually absorbed so the impact log and shooter receive the same credit.</summary>
    internal int ResolveDamage(MechLocation location, int damage, Vector2? attackFrom, bool internalHit, bool explosive = false)
    {
        if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
        var bonus = 0;
        if (Spec.IsVehicle)
        {
            if (explosive && Locations.TryGetValue(location, out var hull)) bonus = Math.Min(Math.Max(0, damage - hull.Armor), hull.Structure / 2);
            ApplyVehicleDamage(location, damage + bonus);
            return bonus;
        }
        while (damage > 0)
        {
            var part = Locations[location];
            if (part.Structure > 0)
            {
                var rear = attackFrom is { } from && CombatRules.IsTorso(location) && RearHitFrom(from);
                var armor = internalHit ? 0 : Math.Min(damage, rear ? part.RearArmor : part.Armor);
                if (rear) part.RearArmor -= armor; else part.Armor -= armor;
                damage -= armor;
                if (explosive)
                {
                    var extra = Math.Min(damage, part.Structure / 2);
                    damage += extra; bonus += extra;
                }
                var structure = Math.Min(damage, part.Structure); part.Structure -= structure; damage -= structure;
                AbsorbedArmor += armor; AbsorbedStructure += structure;
                if (part.Structure == 0)
                {
                    // Isolate only the hit that broke the limb. Later hits on the missing limb still transfer.
                    if (Systems.DamageIsolation && location is MechLocation.LeftArm or MechLocation.RightArm or MechLocation.LeftLeg or MechLocation.RightLeg) return bonus;
                    if (location == MechLocation.CenterTorso) AutoEject();
                    if (location == MechLocation.LeftTorso) DestroyAttachedArm(MechLocation.LeftArm);
                    if (location == MechLocation.RightTorso) DestroyAttachedArm(MechLocation.RightArm);
                }
            }
            var next = location switch
            {
                MechLocation.LeftArm => MechLocation.LeftTorso,
                MechLocation.RightArm => MechLocation.RightTorso,
                MechLocation.LeftTorso or MechLocation.RightTorso or MechLocation.LeftLeg or MechLocation.RightLeg => MechLocation.CenterTorso,
                // Overkill on the center torso carries up into the cockpit.
                MechLocation.CenterTorso => MechLocation.Head,
                _ => (MechLocation?)null
            };
            if (next is null) break;
            location = next.Value;
            internalHit = false;
        }
        return bonus;
    }
    /// <summary>A destroyed center torso throws the pilot clear before any overkill reaches the head.</summary>
    internal void AutoEject() { if (!Ejected && Intact(MechLocation.Head) && !CockpitHit && !CrewKilled) { Ejected = true; AutoEjected = true; Injuries++; } }
    /// <summary>The pilot ejected because the center torso was destroyed, or a vehicle's crew bailed out as it was destroyed.</summary>
    public bool AutoEjected { get; private set; }
    /// <summary>The enemies this MechWarrior's hits took out of the fight, or whose MechWarriors they killed, in order.</summary>
    internal List<BattleKill> KillLog { get; } = [];
    /// <summary>How this MechWarrior died, once they have.</summary>
    internal BattleDeath? Death { get; set; }
    private void DestroyAttachedArm(MechLocation location)
    { Locations[location].Armor = 0; Locations[location].Structure = 0; }
}

public sealed class CombatContact
{
    public string UnitId { get; }
    public ContactLevel Level { get; internal set; }
    public bool Detected => Level != ContactLevel.Lost;
    public bool DetailsVisible => Level == ContactLevel.Detailed;
    public Vector2 LastKnownPosition { get; internal set; }
    public double LastSeenAt { get; internal set; }
    /// <summary>The mech that first detected this one: of those that did at that moment, the closest. Null for a contact from a save or
    /// state made before it was recorded.</summary>
    public string? SpottedBy { get; internal set; }
    internal CombatContact(string id) { UnitId = id; }
}

/// <summary>Part of a PPC hit's splash, rolled to one adjacent location.</summary>
public sealed record CombatSplash(MechLocation Location, int Damage);

/// <summary>One missile of an LRM salvo: its own hit roll and, rolled either way, its own location.</summary>
public sealed record CombatMissile(bool Hit, double Roll, MechLocation Location);

public sealed record CombatShot(string AttackerId, string TargetId, Vector2 From, Vector2 To,
    string Weapon, bool Hit, MechLocation Location, int Damage, int GeneratedHeat = 0, int TargetHeat = 0)
{
    public double Chance { get; init; }
    public double Roll { get; init; }
    public string Mount { get; init; } = "";
    public string WeaponId { get; init; } = "";
    public IReadOnlyList<CombatDamage> DamageApplied { get; init; } = [];
    public IReadOnlyList<string> SystemsLost { get; init; } = [];
    /// <summary>Critical hits and ammunition explosions the shot caused, in the order they happened.</summary>
    public IReadOnlyList<CombatCritical> Criticals { get; init; } = [];
    /// <summary>The Piloting check this shot's damage set off, if any.</summary>
    public CombatPilotingCheck? Piloting { get; init; }
    public CombatStatus? TargetStatus { get; init; }
    /// <summary>Shared by a laser discharge and its delayed burn continuation.</summary>
    public long Sequence { get; init; }
    /// <summary>A hit laser's adjacent location and damage, rolled at discharge and applied after half the burn.</summary>
    public MechLocation? SecondLocation { get; init; }
    public int SecondDamage { get; init; }
    /// <summary>True for the second half of a laser burn, logged separately from its discharge.</summary>
    public bool Burn { get; init; }
    /// <summary>A shell's or missile salvo's time from discharge to impact; its damage waits for the impact entry.</summary>
    public double FlightSeconds { get; init; }
    [JsonIgnore] public bool InFlight => FlightSeconds > 0 && !Impact;
    /// <summary>True when a hit shell or salvo lands, logged separately from its discharge.</summary>
    public bool Impact { get; init; }
    /// <summary>A shell or salvo that reached a destroyed target explodes on the wreck without damage.</summary>
    public bool Wreck { get; init; }
    /// <summary>An LRM salvo's missiles. Hit is true when any missile hits; Damage totals the hits.</summary>
    public IReadOnlyList<CombatMissile> Missiles { get; init; } = [];
    public int MissileDamage { get; init; }
    /// <summary>An LRM salvo fired without the shooter's own sight, guided by SpotterId.</summary>
    public bool Indirect { get; init; }
    public string? SpotterId { get; init; }
    /// <summary>A PPC hit's splash damage, one entry per chunk in the adjacent location it was rolled to, applied with the primary damage.</summary>
    public IReadOnlyList<CombatSplash> Splashes { get; init; } = [];
    [JsonIgnore] public int Splash => Splashes.Sum(item => item.Damage);
    [JsonIgnore] public int TotalDamage => Damage + Splash;
}

/// <summary>Deterministic fixed-step combat with shared detection and simultaneous weapon resolution.</summary>
public sealed partial class CombatSimulation
{
    public IReadOnlyList<CombatUnit> Units { get; }
    public BattlefieldTerrain Terrain { get; }
    /// <summary>Paused while any player holds a pause, or the game is waiting for a player to reconnect. Setting it holds or
    /// releases every player's pause at once, as single-player pausing does.</summary>
    public bool Paused
    {
        get => _pauseHolds.Count > 0 || _surrenderOffers.Count > 0 || Drop is not null;
        set { _pauseHolds.Clear(); if (value) _pauseHolds.UnionWith(Players); }
    }
    /// <summary>Simulation seconds per real second: 1 or 4. Each player picks a speed and the battle runs at the slowest pick, so
    /// 4x only while every player has picked it. Setting it picks that speed for every player at once, as single-player play does.</summary>
    public double TimeScale
    {
        get => Players.All(_fastPicks.Contains) ? FastTimeScale : 1;
        set
        {
            if (value is not (1 or FastTimeScale)) throw new ArgumentOutOfRangeException(nameof(value), "The battle runs at 1x or 4x.");
            _fastPicks.Clear(); if (value == FastTimeScale) _fastPicks.UnionWith(Players);
        }
    }
    /// <summary>The player slots that have picked 4x; the rest have picked 1x. A paused player keeps their pick underneath.</summary>
    public IReadOnlySet<int> FastPicks => _fastPicks;
    private readonly HashSet<int> _fastPicks = [];
    /// <summary>The speed a player slot has picked: 1 or 4.</summary>
    public double SpeedPick(int slot) => _fastPicks.Contains(slot) ? FastTimeScale : 1;
    /// <summary>The fast-forward speed.</summary>
    public const double FastTimeScale = 4;
    /// <summary>The player slots commanding friendly lances in this battle.</summary>
    public IReadOnlyList<int> Players { get; }
    /// <summary>The player slots whose pause toggle is on. Every toggle starts on.</summary>
    public IReadOnlySet<int> PauseHolds => _pauseHolds;
    private readonly HashSet<int> _pauseHolds = [];
    public double Elapsed { get; private set; }
    public CombatOutcome Outcome { get; private set; }
    /// <summary>Simulation time at which a wind-down started by a side's defeat decides the outcome.</summary>
    public double? WindDownEnds { get; private set; }
    public bool WindingDown => WindDownEnds is not null;
    /// <summary>Elapsed time including the unstepped remainder, for smooth effect timing.</summary>
    public double Clock => Elapsed + _accumulator;
    private readonly List<(CombatShot Discharge, double Due)> _burns = [];
    private readonly List<(CombatShot Discharge, double Due)> _projectiles = [];
    private long _sequence;
    public event Action<CombatShot>? ShotFired;
    private readonly List<CombatLogEntry> _history = [];
    public IReadOnlyList<CombatLogEntry> History { get; }
    private readonly Random _random;
    private readonly Dictionary<CombatSide, Dictionary<string, CombatContact>> _contacts = new()
    { [CombatSide.Friendly] = [], [CombatSide.Enemy] = [] };
    private double _accumulator;
    /// <summary>Route searches run so far in the current step.</summary>
    private int _routeSearches;
    internal bool EnemyAiEnabled { get; set; } = true;

    public static string? UnavailableReason(ForceRoster roster, OwnedMech mech)
    {
        var reasons = new List<string>(); var warrior = roster.Pilot(mech);
        if (mech.Lance is null) reasons.Add("In reserve");
        if (mech.Repair is { } repair) reasons.Add(repair.Refit ? repair.Started is null ? "Refit queued" : "Being refitted"
            : repair.Started is null ? "Repair queued" : "Under repair");
        if (!mech.Operational) reasons.Add("BattleMech not operational");
        if (warrior is null) reasons.Add("No assigned MechWarrior");
        else if (!warrior.Ready) reasons.Add(warrior.Status);
        return reasons.Count == 0 ? null : string.Join(" · ", reasons);
    }

    /// <summary>A simulated deployment. With <paramref name="dropPhase"/> the battle opens with its drop phase; without it every lance
    /// lands at once on its default site.</summary>
    public static CombatSimulation Deploy(ForceRoster roster, IEnumerable<string> selected, int? seed = null, int? terrainSeed = null,
        SimulationOpponent opponent = SimulationOpponent.Mirror, Biome biome = Biome.Valley, bool dropPhase = false) =>
        CreateDeployment(roster, selected, seed, terrainSeed, null, opponent, biome, dropPhase);
    /// <summary>A battle on given terrain and drop edge (south by default).</summary>
    internal static CombatSimulation DeployOnTerrain(ForceRoster roster, IEnumerable<string> selected, BattlefieldTerrain terrain, int seed = 41,
        SimulationOpponent opponent = SimulationOpponent.Mirror, bool dropPhase = false, ArenaEdge dropEdge = ArenaEdge.South) =>
        CreateDeployment(roster, selected, seed, null, terrain, opponent, Biome.Valley, dropPhase, dropEdge);
    private static CombatSimulation CreateDeployment(ForceRoster roster, IEnumerable<string> selected, int? seed, int? terrainSeed,
        BattlefieldTerrain? terrain, SimulationOpponent opponent, Biome biome, bool dropPhase, ArenaEdge terrainEdge = ArenaEdge.South)
    {
        if (!Enum.IsDefined(opponent) || opponent is SimulationOpponent.Patrol or SimulationOpponent.TakeAndHold) throw new ArgumentOutOfRangeException(nameof(opponent));
        var force = DeployedForce(roster, selected);
        var combatSeed = seed ?? Random.Shared.Next();
        var enemies = opponent == SimulationOpponent.Randomized ? DraftOpposition(force, new Random(combatSeed)) : null;
        var systems = SystemsSkills.From(roster); var benefits = roster.Benefits;
        var friendly = force.Select(source => Deployed(source, roster.Pilot(source)!.Spec, pristine: opponent == SimulationOpponent.Mirror)
            with { Systems = systems, Benefits = DeploymentBenefits(roster, source, benefits),
                FamiliarLance = source.Lance is not null && roster.Pilot(source)!.LastLance == source.Lance }).ToArray();
        var enemy = force.Select((source, i) => enemies is null ? Deployed(source, roster.Pilot(source)!.Spec, pristine: true)
            : Deployed(enemies[i].Mech, enemies[i].Pilot, pristine: true)).ToArray();
        if (terrain is not null) return Deploy(friendly, enemy, combatSeed, terrain, terrainEdge, dropPhase);
        var fieldSeed = terrainSeed ?? Random.Shared.Next(); var edge = DropZone.StandardEdge(fieldSeed);
        return Deploy(friendly, enemy, combatSeed, BattlefieldTerrain.Generate(fieldSeed, biome, dropEdge: edge), edge, dropPhase);
    }

    /// <summary>Fights a mission: the selected mechs as they stand against its opposition, stock and fully supplied,
    /// with pilots skilled by rank, on the biome of the mission's system.</summary>
    /// <summary>A simulated deployment chooses its biome; a mission's comes from its system.</summary>
    public static CombatSimulation DeployMission(ForceRoster roster, IEnumerable<string> selected, MissionOffer offer, int? seed = null, int? terrainSeed = null,
        Biome? biome = null, bool dropPhase = false) =>
        DeployMissionOnTerrain(roster, selected, offer, seed, terrainSeed, biome, dropPhase);

    internal static CombatSimulation DeployMissionOnTerrain(ForceRoster roster, IEnumerable<string> selected, MissionOffer offer,
        int? seed = null, int? terrainSeed = null, Biome? biome = null, bool dropPhase = false, BattlefieldTerrain? terrain = null)
    {
        var force = DeployedForce(roster, selected);
        var systems = SystemsSkills.From(roster); var benefits = roster.Benefits;
        var friendly = force.Select(source => Deployed(source, roster.Pilot(source)!.Spec, pristine: false)
            with { Progress = roster.Pilot(source)!.Progress, Systems = systems, Benefits = DeploymentBenefits(roster, source, benefits),
                FamiliarLance = source.Lance is not null && roster.Pilot(source)!.LastLance == source.Lance }).ToArray();
        var enemy = offer.Opposition.Select((item, i) => Stock(UnitCatalog.Spec(item.MechId), MissionTuning.EnemyPilot(item, i + 1))
            with { Group = item.Group, Wave = item.Wave }).ToArray();
        var world = biome ?? StarChart.Instance[offer.SystemId].Biome ?? Biome.Valley;
        var combatSeed = seed ?? Random.Shared.Next(); var fieldSeed = terrainSeed ?? Random.Shared.Next();
        if (offer.Kind == MissionKind.Patrol) return DeployPatrol(friendly, enemy, combatSeed, fieldSeed, world, offer.PatrolLocations, dropPhase, terrain);
        if (offer.Kind == MissionKind.TakeAndHold) return DeployTakeAndHold(friendly, enemy, combatSeed, fieldSeed, world, dropPhase, terrain);
        var edge = DropZone.StandardEdge(fieldSeed);
        return Deploy(friendly, enemy, combatSeed, terrain ?? BattlefieldTerrain.Generate(fieldSeed, world, dropEdge: edge), edge, dropPhase);
    }

    private static OwnedMech[] DeployedForce(ForceRoster roster, IEnumerable<string> selected)
    {
        var ids = selected.ToArray();
        if (ids.Length == 0 || ids.Distinct().Count() != ids.Length)
            throw new ArgumentException("Select one to four different BattleMechs.");
        var force = ids.Select(id =>
        {
            var source = roster.Mechs.SingleOrDefault(item => item.Id == id)
                ?? throw new ArgumentException("Unknown BattleMech.");
            if (UnavailableReason(roster, source) is { } reason) throw new ArgumentException(reason);
            return source;
        }).ToArray();
        // Each lance deploys from its own mechs, at most a lance's worth.
        if (force.GroupBy(item => item.Lance).Any(group => group.Count() > ForceRoster.LanceSize))
            throw new ArgumentException("Select one to four different BattleMechs.");
        return force;
    }

    /// <summary>A mech ready to deploy, keyed by its owned id; enemies are renumbered on deployment.</summary>
    /// <summary>Progress is the pilot's banked skill gain checks, carried only into missions, where skills can grow.</summary>
    private sealed record DeployedMech(string Id, MechSpec Spec, WarriorSpec Pilot, IEnumerable<LocationCondition> Locations,
        IEnumerable<EquipmentCondition> Equipment, IEnumerable<AmmoCondition> Ammo, int? Lance = null, int? Group = null, SkillProgress? Progress = null,
        int? Wave = null, SystemsSkills Systems = default, Specialty Benefits = default, bool FamiliarLance = false);

    private static Specialty DeploymentBenefits(ForceRoster roster, OwnedMech mech, Specialty benefits) =>
        roster.Pilot(mech)!.LastMech == mech.Id ? benefits : benefits & ~Specialty.Familiarity;

    private static DeployedMech Deployed(OwnedMech source, WarriorSpec pilot, bool pristine) => pristine
        ? Stock(source.Spec, pilot) with { Id = source.Id, Lance = source.Lance }
        : new(source.Id, source.Spec, pilot, source.Locations, source.Equipment, source.Ammo, source.Lance);

    private static DeployedMech Stock(MechSpec spec, WarriorSpec pilot) => new(spec.Id, spec, pilot,
        spec.Locations.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)),
        spec.Weapons.Select(item => item.Id).Concat(spec.Components.Select(item => item.Id)).Concat(spec.Ammo.Select(item => item.Id))
            .Select(id => new EquipmentCondition(id, ComponentCondition.Operational)),
        spec.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)));

    /// <summary>The company drops in the zone on <paramref name="edge"/> and the opposition in the zone opposite.</summary>
    private static CombatSimulation Deploy(IReadOnlyList<DeployedMech> friendly, IReadOnlyList<DeployedMech> enemy, int seed, BattlefieldTerrain terrain,
        ArenaEdge edge, bool dropPhase)
    {
        var units = new List<CombatUnit>();
        for (var i = 0; i < Math.Max(friendly.Count, enemy.Count); i++)
        {
            if (i < friendly.Count) units.Add(Unit(friendly[i], friendly[i].Id, CombatSide.Friendly));
            if (i < enemy.Count) units.Add(Unit(enemy[i], $"enemy-{i + 1}", CombatSide.Enemy));
        }
        var simulation = new CombatSimulation(units, seed, terrain);
        simulation.LandAll(DropZone.Standard(edge), DropZone.Standard(DropZone.Opposite(edge)), dropPhase);
        simulation.SettleVehicles(simulation.Units);
        return simulation;
        static CombatUnit Unit(DeployedMech mech, string id, CombatSide side) =>
            new(id, mech.Spec, mech.Pilot, side, mech.Locations, mech.Equipment, mech.Ammo, Vector2.Zero, mech.Lance, benefits: mech.Benefits) { Progress = mech.Progress ?? SkillProgress.None, Systems = mech.Systems, FamiliarLance = mech.FamiliarLance };
    }

    /// <summary>The battlefield facts of a fought mission. Only victory succeeds; defeat, a draw or withdrawing fails.</summary>
    public MissionReport MissionReport()
    {
        if (Outcome == CombatOutcome.Ongoing) throw new InvalidOperationException("The battle is still being fought.");
        return new(Outcome == CombatOutcome.Victory ? MissionOutcome.Success : MissionOutcome.Failure,
            Units.Where(unit => unit.Side == CombatSide.Friendly).Select(unit => new DeployedMechReport(unit.Id,
                unit.Locations.Values.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)).ToArray(),
                unit.ReportedEquipment(), unit.WarriorKilled, unit.ArmorLost, unit.Kills, InjuryDays(unit), SkillGains(unit))
                {
                    KillLog = [.. unit.KillLog], Death = unit.WarriorKilled ? unit.Death ?? new(Elapsed, null, null, null) : null, Ejected = unit.Ejected,
                    AutoEjected = unit.AutoEjected, MechDestroyed = !unit.Intact(MechLocation.CenterTorso), InjuryCauses = [.. unit.InjuryCauses],
                    LedAdvanceAt = unit.Use.LedAdvanceAt, RecoveredParts = unit.RecoveredItems()
                }).ToArray(),
            Units.Count(unit => unit.Side == CombatSide.Enemy && !unit.WarriorKilled && !unit.Inbound))
        {
            Enemies = Units.Where(unit => unit.Side == CombatSide.Enemy).Select(unit => new EnemyWreckReport(unit.Id, unit.Spec.Id, unit.Status,
                unit.Locations.Values.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)).ToArray(),
                unit.ReportedEquipment())).ToArray(),
            EnemyHoldsField = EnemyHoldsField
        };
    }
    /// <summary>Notes for the service histories what a resolved hit did: the kill it earned its shooter, and how a MechWarrior it
    /// killed died.</summary>
    private void RecordDeeds(CombatShot shot, CombatUnit target, bool kill, bool pilotKilled)
    {
        var attacker = Unit(shot.AttackerId);
        var enemy = attacker.Side != target.Side;
        var pilot = target.Spec.IsVehicle ? target.Status == CombatStatus.Destroyed ? KillManner.Destroyed : KillManner.Cockpit
            : target.Intact(MechLocation.Head) ? KillManner.Cockpit : KillManner.Head;
        if (kill)
            attacker.KillLog.Add(new(Elapsed, target.Spec.DisplayName, shot.Weapon,
                pilotKilled ? pilot : target.Status == CombatStatus.Destroyed ? KillManner.Destroyed : KillManner.Disabled));
        if (pilotKilled)
            target.Death = !enemy ? new(Elapsed, null, null, pilot) : new(Elapsed, attacker.Spec.DisplayName, shot.Weapon, pilot,
                _fatalExplosion is { } fatal ? target.Spec.Ammo.Single(item => item.Id == fatal.BinId).Name : null);
    }

    /// <summary>The opposition still has a mech fighting: not defeated and still armed.</summary>
    public bool EnemyHoldsField => Units.Any(unit => unit.Side == CombatSide.Enemy && unit.Fighting);

    private static (OwnedMech Mech, WarriorSpec Pilot)[] DraftOpposition(IReadOnlyList<OwnedMech> force, Random random)
    {
        var available = new List<(OwnedMech Mech, WarriorSpec Pilot)>();
        var enemies = new List<(OwnedMech Mech, WarriorSpec Pilot)>();
        foreach (var source in force)
        {
            var match = available.FindIndex(item => item.Mech.Spec.WeightClass == source.Spec.WeightClass);
            if (match < 0)
            {
                // Each legal draft contributes one mech/pilot pair per weight category.
                // Retain unused pairs; repeated categories draw from another fresh draft.
                var draft = InitialDraft.CreateRandom(random).Establish();
                available.AddRange(draft.Mechs.Select(mech => (mech, draft.Pilot(mech)!.Spec)));
                match = available.FindIndex(item => item.Mech.Spec.WeightClass == source.Spec.WeightClass);
            }
            enemies.Add(available[match]); available.RemoveAt(match);
        }
        return enemies.ToArray();
    }
    internal CombatSimulation(IEnumerable<CombatUnit> units, int seed, BattlefieldTerrain? terrain = null)
    {
        Units = Array.AsReadOnly(units.ToArray()); Terrain = terrain ?? BattlefieldTerrain.Flat;
        var climate = Terrain.Biome is { } biome ? Biomes.Spec(biome) : null;
        // Separate deterministic medical rolls keep the combat streams and co-op replicas in sync.
        var medical = new Random(unchecked(seed ^ 0x346ea24));
        foreach (var unit in Units)
        {
            unit.Climate = climate;
            unit.TraumaSave = medical.Next(2) == 0 && unit.Has(Specialty.Trauma);
            unit.SafeEjection = medical.Next(2) == 0 && unit.Has(Specialty.Ejection);
            if (unit.Has(Specialty.Salvos | Specialty.Cohesion)) unit.FireTeam = Units.Where(other => other != unit && other.Side == unit.Side).ToArray();
        }
        History = _history.AsReadOnly(); _random = new Random(seed); _seed = seed;
        // Critical hits draw from their own stream, so hit and location rolls stay as they were before criticals existed.
        _criticalRandom = new Random(unchecked(seed ^ CriticalSeedSalt));
        _pilotingRandom = new Random(unchecked(seed ^ PilotingSeedSalt));
        _stressRandom = new Random(unchecked(seed ^ StressSeedSalt)); StartNerveClocks(); RefreshDetection();
        AssignTacticalGroups();
        var players = Units.Where(item => item.Side == CombatSide.Friendly).Select(item => item.Lance!.Value).Distinct().Order().ToArray();
        Players = players.Length > 0 ? players : [Campaign.LeaderSlot];
        Paused = true;
    }
    public CombatUnit Unit(string id) => Units.Single(item => item.Id == id);
    public IReadOnlyDictionary<string, CombatContact> Contacts(CombatSide side) => _contacts[side];
    public bool Detected(CombatSide side, string id) => _contacts[side].TryGetValue(id, out var contact) && contact.Detected;

    public bool DetailsVisible(CombatSide side, string id) => _contacts[side].TryGetValue(id, out var contact) && contact.DetailsVisible;

    public void Move(IEnumerable<string> ids, Vector2 destination)
    {
        var group = ids.Distinct().Select(Unit).Where(item => !item.Defeated).ToArray();
        var goals = SeparateGoals(group, destination, unit => unit.Position);
        for (var i = 0; i < group.Length; i++)
        {
            group[i].Route = Array.Empty<Vector2>(); group[i].Destination = goals[i]; group[i].Order = CombatOrder.Move;
            group[i].AttackTarget = group[i].FollowTarget = null; group[i].QueuedOrders = []; group[i].ReverseTo = null;
        }
    }
    /// <summary>A spot for each unit around a destination, reachable from where <paramref name="start"/> puts it.</summary>
    private List<Vector2> SeparateGoals(CombatUnit[] group, Vector2 destination, Func<CombatUnit, Vector2> start)
    {
        var assigned = new List<Vector2>();
        for (var i = 0; i < group.Length; i++)
        {
            // Reserve separate destinations even when the clicked point is against a boundary.
            var from = start(group[i]);
            var offset = new Vector2((i % 2 - (group.Length > 1 ? .5f : 0)) * 36, i / 2 * 36);
            var goal = Terrain.ReachableDestination(from, destination + offset, group[i].Mobility);
            for (var attempt = 0; assigned.Any(point => point.DistanceTo(goal) < CombatRules.UnitRadius * 2.1f) && attempt < 100; attempt++)
                goal = Terrain.ReachableDestination(from, destination + Vector2.FromAngle(attempt * 2.4f) * (30 + attempt * 2.25f), group[i].Mobility);
            assigned.Add(goal);
        }
        return assigned;
    }
    public void Attack(IEnumerable<string> ids, string targetId)
    {
        var target = Unit(targetId);
        foreach (var unit in ids.Distinct().Select(Unit).Where(item => !item.Defeated && item.Side != target.Side && Detected(item.Side, targetId) && !target.Defeated))
        {
            if (unit.Has(Specialty.Snap) && (unit.AttackTarget ?? unit.PriorityTarget) != targetId) unit.SnapTarget = targetId;
            unit.Order = CombatOrder.Attack; unit.AttackTarget = targetId; unit.FollowTarget = null; unit.NextFiringSearch = 0; unit.AiMove = AiMovement.Range;
        }
    }
    public void Follow(IEnumerable<string> ids, string targetId)
    {
        var target = Unit(targetId);
        if (target.Defeated) return;
        foreach (var unit in ids.Distinct().Select(Unit).Where(item => !item.Defeated && item.Side == target.Side && item != target))
        {
            unit.Order = CombatOrder.Follow; unit.FollowTarget = targetId; unit.AttackTarget = null; unit.FollowQueued = false;
            unit.Route = Array.Empty<Vector2>(); unit.QueuedOrders = [];
        }
    }
    public void SetPriority(IEnumerable<string> ids, string? targetId)
    {
        foreach (var unit in ids.Distinct().Select(Unit).Where(item => !item.Defeated))
            if (targetId is null || (Unit(targetId).Side != unit.Side && Detected(unit.Side, targetId) && !Unit(targetId).Defeated))
            {
                // A new priority target gets a fresh firing-position search.
                if (unit.PriorityTarget != targetId)
                {
                    unit.NextFiringSearch = 0;
                    if (unit.Has(Specialty.Snap)) unit.SnapTarget = targetId;
                }
                unit.PriorityTarget = targetId;
            }
    }
    public void Hold(IEnumerable<string> ids)
    {
        foreach (var unit in ids.Distinct().Select(Unit).Where(item => !item.Defeated))
        {
            unit.Order = CombatOrder.Hold; unit.AttackTarget = unit.FollowTarget = null;
            unit.Destination = unit.Position; unit.Route = Array.Empty<Vector2>(); unit.QueuedOrders = [];
        }
    }
    /// <summary>Ends the battle early: a victory when <see cref="OnlyFleeingLeft"/>, otherwise decided for neither side.</summary>
    public void End()
    {
        if (Outcome != CombatOutcome.Ongoing) return;
        Outcome = OnlyFleeingLeft ? CombatOutcome.Victory : CombatOutcome.Ended;
        Paused = true; SettleFleeing();
    }
    public void Advance(double delta)
    {
        if (!double.IsFinite(delta) || delta < 0) throw new ArgumentOutOfRangeException(nameof(delta));
        if (Replica) { AdvanceReplica(delta); return; }
        if (Paused || Outcome != CombatOutcome.Ongoing) return;
        _accumulator += delta * TimeScale;
        while (_accumulator + 1e-9 >= CombatRules.StepSeconds && Outcome == CombatOutcome.Ongoing)
        { _accumulator -= CombatRules.StepSeconds; Step((float)CombatRules.StepSeconds); }
    }
    private void Step(float delta)
    {
        Elapsed += CombatRules.StepSeconds; _routeSearches = 0;
        TouchDown();
        RefreshDetection();
        if (Patrol is not null) UpdatePatrolAwareness();
        if (EnemyAiEnabled)
        {
            UpdateFleeing();
            JoinStragglers();
            if (TakeAndHold is not null) UpdateTakeAndHoldAi(); else if (Patrol is not null) UpdatePatrolAi(); else UpdateAi();
            UpdateTactics();
        }
        ForgetDefeated();
        StopInvalidFollows();
        foreach (var unit in Units) { unit.Moving = unit.TorsoTurning = false; unit.AngularVelocity = 0; }
        foreach (var unit in Units.Where(item => item.Airborne)) AdvanceJump(unit, delta);
        foreach (var unit in Units.Where(item => item.Active && !item.Airborne && !item.Prone)) MoveUnit(unit, delta);
        FellUnderfoot();
        SampleEvasiveness();
        foreach (var unit in Units.Where(item => !item.Defeated))
        {
            if (!unit.Airborne) unit.JumpRecharge = Math.Max(0, Math.Round(unit.JumpRecharge - CombatRules.StepSeconds, 9));
            if (unit.Afterburn > 0)
            {
                unit.AddHeat(Math.Min(unit.Afterburn, CombatRules.StepSeconds));
                unit.Afterburn = Math.Max(0, unit.Afterburn - CombatRules.StepSeconds);
            }
            unit.AdvanceHeat(CombatRules.StepSeconds);
            foreach (var weapon in unit.Weapons) weapon.AdvanceCooldown(CombatRules.StepSeconds, unit.Has(Specialty.Capacitor));
            unit.InterferenceRemaining = Math.Max(0, Math.Round(unit.InterferenceRemaining - CombatRules.StepSeconds, 9));
            unit.AdvanceStandUp(CombatRules.StepSeconds, Elapsed);
            unit.AdvanceVehicle(CombatRules.StepSeconds);
        }
        HighlightShutdowns();
        RefreshDetection();
        // Update every waist before selecting rear targets or taking a firing/damage snapshot.
        // A prone mech holds its waist where it fell.
        foreach (var unit in Units.Where(item => item.Active && !item.Prone))
        {
            var aim = SelectAimTarget(unit); unit.CurrentTarget = aim?.Id;
            UpdateTorso(unit, aim, delta);
        }
        var shots = new List<CombatShot>();
        // Due burns precede this exchange's discharges. A shooter destroyed since firing has already cancelled its burn.
        for (var i = 0; i < _burns.Count; i++)
        {
            var (discharge, due) = _burns[i];
            if (due > Elapsed + 1e-6) continue;
            _burns.RemoveAt(i--);
            var attacker = Unit(discharge.AttackerId); var target = Unit(discharge.TargetId);
            if (!target.Solid) continue;
            shots.Add(discharge with { From = attacker.Position, To = target.Position, Location = discharge.SecondLocation!.Value,
                Damage = discharge.SecondDamage, GeneratedHeat = 0, TargetHeat = 0, SecondLocation = null, SecondDamage = 0, Burn = true,
                DamageApplied = [], SystemsLost = [], TargetStatus = null });
            attacker.DamageDealt += discharge.SecondDamage;
        }
        // Shells and missile salvos always land, even after their shooter is destroyed. A wreck takes the explosion without damage.
        for (var i = 0; i < _projectiles.Count; i++)
        {
            var (discharge, due) = _projectiles[i];
            if (due > Elapsed + 1e-6) continue;
            _projectiles.RemoveAt(i--);
            var victim = Unit(discharge.TargetId);
            var wreck = !victim.Solid;
            var shooter = Unit(discharge.AttackerId);
            shots.Add(discharge with { To = victim.Position, Damage = wreck ? 0 : discharge.Damage, Splashes = wreck ? [] : discharge.Splashes, GeneratedHeat = 0,
                Impact = true, Wreck = wreck, DamageApplied = [], SystemsLost = [], TargetStatus = null });
            if (!wreck) shooter.DamageDealt += discharge.Damage + discharge.Splash;
        }
        foreach (var unit in Units.Where(item => item.Active && !WindingDown))
        {
            var mainTarget = unit.CurrentTarget is { } main ? Unit(main) : null;
            var rearTarget = SelectRearTarget(unit); unit.CurrentRearTarget = rearTarget?.Id;
            // Weapons are checked one at a time; each that fires adds its heat before the next is checked, and weapons that
            // generate no heat ignore the limit. The heat itself is applied after every discharge this step, so hit chances use the
            // starting heat.
            var volleyHeat = unit.Heat;
            foreach (var (weapon, target) in HeatOrderedCandidates(unit, mainTarget, rearTarget))
            {
                if (!CombatRules.HeatPermits(volleyHeat, unit.HeatLimit, weapon.Spec)) continue;
                // A shared bin emptied by an earlier weapon in this volley withholds the rest; they remain ready.
                var chance = TerrainHitChance(unit, target, weapon);
                // An earlier shot in this volley may have spent Snap Shot.
                if (chance <= 0 || SavingAmmo(unit, target, weapon)) continue;
                if (weapon.Spec.AmmoKind is { } ammo)
                {
                    if (unit.AmmoRemaining(ammo) == 0) continue;
                    if (!unit.Has(Specialty.Conservation) || _random.Next(2) != 0) unit.ConsumeAmmo(ammo);
                }
                volleyHeat += weapon.Spec.Heat;
                var spotter = IndirectSpotter(unit, target, weapon);
                var salvo = CombatRules.FiresSalvo(weapon.Spec.Kind);
                MechLocation AimLocation(bool landed)
                {
                    var first = RollLocation(target, unit.Position);
                    return landed && unit.Has(Specialty.ConcentratedFire) && target.RerollArmoredHit(first, unit.Position)
                        ? RollLocation(target, unit.Position) : first;
                }
                // Each missile rolls its own hit and location at the salvo's chance.
                CombatMissile[] missiles = salvo ? Enumerable.Range(0, weapon.Spec.DamageProfile.ProjectileCount)
                    .Select(_ => { var draw = HitRoll(); return new CombatMissile(draw < chance, draw, AimLocation(draw < chance)); }).ToArray() : [];
                var roll = salvo ? missiles.Min(missile => missile.Roll) : HitRoll();
                var hit = roll < chance;
                var location = salvo ? (missiles.FirstOrDefault(missile => missile.Hit) ?? missiles[0]).Location : AimLocation(hit);
                var laser = hit && CombatRules.IsLaser(weapon.Spec.Kind);
                var shell = CombatRules.IsAutocannon(weapon.Spec.Kind);
                var ppc = CombatRules.IsPpc(weapon.Spec.Kind);
                var bullets = CombatRules.IsMachineGun(weapon.Spec.Kind);
                // A burn only spreads to an adjacent location across a target in motion at the moment it is struck.
                var second = !laser ? (MechLocation?)null : unit.Has(Specialty.BeamStabilization) ? location : LaserSecondLocationOverride?.Invoke(location) ?? (target.InMotion ? RollAdjacentLocation(location, target) : location);
                var distance = unit.Position.DistanceTo(target.Position);
                var burn = laser ? weapon.DamageAt(distance) : 0;
                var damage = !hit ? 0 : laser ? CombatRules.LaserFirstHalf(burn)
                    : salvo ? missiles.Count(missile => missile.Hit) * weapon.Spec.DamageProfile.PerProjectile : weapon.Damage;
                if (unit.SnapTarget == target.Id) unit.SnapTarget = null;
                unit.LastLrmTarget = CombatRules.IsLrm(weapon.Spec.Kind) ? target.Id : null;
                if (shell && unit.Has(Specialty.WalkingFire))
                {
                    weapon.Misses = hit ? 0 : weapon.MissTarget == target.Id ? Math.Min(3, weapon.Misses + 1) : 1;
                    weapon.MissTarget = hit ? null : target.Id;
                }
                var shot = new CombatShot(unit.Id, target.Id, unit.Position, target.Position, weapon.Spec.Name, hit, location,
                    damage, weapon.Spec.Heat, hit ? CombatRules.FlamerHeat(weapon.Spec) : 0)
                {
                    Chance = chance, Roll = roll, WeaponId = weapon.Spec.Id, Mount = DraftCatalog.Abbreviation(weapon.Spec.Location) + (weapon.Spec.Rear ? " rear" : ""),
                    Sequence = ++_sequence, SecondLocation = second, SecondDamage = laser ? burn - damage : 0,
                    FlightSeconds = shell ? CombatRules.ShellFlightSeconds(distance) : bullets ? CombatRules.BulletFlightSeconds(distance) : ppc ? CombatRules.PpcFlightSeconds(distance, weapon.Spec) : CombatRules.IsSrm(weapon.Spec.Kind) ? CombatRules.SrmFlightSeconds(distance)
                        : salvo ? CombatRules.MissileFlightSeconds(distance) : 0,
                    Missiles = missiles, MissileDamage = salvo ? weapon.Spec.DamageProfile.PerProjectile : 0,
                    Indirect = spotter is not null, SpotterId = spotter?.Id, Splashes = ppc && hit ? RollSplash(location, CombatRules.PpcSplash(weapon.Damage), target) : []
                };
                shots.Add(shot); target.ShotAtSinceCheck = true; target.LastShotAt = Elapsed;
                if (Patrol is not null) HeardFire(unit, target, shot);
                if (laser) _burns.Add((shot, Elapsed + CombatRules.LaserSecondHalfDelay));
                if (shot.InFlight && hit) _projectiles.Add((shot, Elapsed + shot.FlightSeconds));
                weapon.FullyChargedSeconds = 0; weapon.Remaining = weapon.Cooldown; unit.ShotsFired++;
                weapon.Tally = weapon.Tally with { ShotsFired = weapon.Tally.ShotsFired + (salvo ? missiles.Length : 1),
                    Hits = weapon.Tally.Hits + (salvo ? missiles.Count(missile => missile.Hit) : hit ? 1 : 0) };
                if (hit) { unit.Hits++; if (!shot.InFlight) unit.DamageDealt += damage; }
            }
        }
        // All shooters and rolls are captured before any damage or casualty can invalidate a return shot.
        for (var i = 0; i < shots.Count; i++)
        {
            var shot = shots[i];
            if (!shot.Hit || shot.InFlight || shot.Wreck) continue;
            var target = Unit(shot.TargetId);
            var before = target.Locations.Values.ToDictionary(part => part.Location,
                part => (part.Armor, part.RearArmor, part.Structure));
            var status = target.Status; var ejected = target.Ejected; var killed = target.WarriorKilled;
            var whole = target.Whole;
            var (absorbedArmor, absorbedStructure) = (target.AbsorbedArmor, target.AbsorbedStructure);
            _explosionArmor = _explosionStructure = 0; _fatalExplosion = null;
            var criticals = new List<CombatCritical>();
            // Each missile that reaches structure rolls for critical hits on its own; any other shot rolls once per location.
            var attacker = Unit(shot.AttackerId);
            var weapon = attacker.Weapons.FirstOrDefault(item => item.Spec.Id == shot.WeaponId);
            if (shot.Missiles.Count == 0)
            {
                var explosive = attacker.Has(Specialty.ExplosiveRounds) && weapon is not null && CombatRules.IsMachineGun(weapon.Spec.Kind);
                var bonus = 0;
                Strike(target, () => bonus = target.ResolveDamage(shot.Location, shot.Damage, shot.From, internalHit: false, explosive), criticals);
                if (bonus > 0)
                {
                    shot = shot with { Damage = shot.Damage + bonus };
                    attacker.DamageDealt += bonus;
                }
            }
            else foreach (var missile in shot.Missiles.Where(item => item.Hit))
                Strike(target, () => target.ApplyDamage(missile.Location, shot.MissileDamage, shot.From), criticals);
            if (shot.Splash > 0)
            {
                Strike(target, () =>
                {
                    foreach (var splash in shot.Splashes.GroupBy(item => item.Location)) target.ApplyDamage(splash.Key, splash.Sum(item => item.Damage), shot.From);
                }, criticals);
                target.InterferenceRemaining = CombatRules.InterferenceSeconds;
                target.EmpBlast = attacker.Has(Specialty.EmpBlast);
            }
            if (shot.TargetHeat > 0 && Unit(shot.AttackerId).Has(Specialty.Incendiary)) target.Afterburn = 3;
            if (target.Spec.IsVehicle && target.AbsorbedArmor + target.AbsorbedStructure > absorbedArmor + absorbedStructure)
                VehicleHitEffects(target, shot, criticals);
            var damage = target.Locations.Values.Select(part => new CombatDamage(part.Location,
                before[part.Location].Armor - part.Armor, before[part.Location].RearArmor - part.RearArmor,
                before[part.Location].Structure - part.Structure, before[part.Location].Structure > 0 && part.Structure == 0))
                .Where(part => part.Armor + part.RearArmor + part.Structure > 0).ToArray();
            var destroyed = damage.Where(part => part.Destroyed).Select(part => part.Location).ToHashSet();
            var taken = damage.Sum(part => part.Armor + part.RearArmor + part.Structure);
            target.NerveDamage += taken;
            if (taken > 0)
            {
                target.LastHitAt = Elapsed; target.LastAttackFrom = shot.From; target.LastAttackerId = shot.AttackerId;
                target.RecentDamage.RemoveAll(item => Elapsed - item.Time > CombatRules.PullBackWindowSeconds + 1e-9); target.RecentDamage.Add((Elapsed, taken));
            }
            if (damage.Any(part => part.Location == MechLocation.Head)) target.HeadDamagedSinceCheck = true;
            if (!ejected && target.Ejected) NoteAutoEjections([target]);
            var systems = target.Spec.Weapons.Select(item => (item.Id, item.Name, item.Location))
                .Concat(target.Spec.Components.Select(item => (item.Id, item.Name, item.Location)))
                .Concat(target.Spec.Ammo.Select(item => (item.Id, item.Name, item.Location)))
                .Where(item => destroyed.Contains(item.Location) && target.Equipment[item.Id] != ComponentCondition.Destroyed)
                .Select(item => $"{DraftCatalog.Abbreviation(item.Location)} {item.Name}").ToArray();
            // Ammunition explosions count toward a knockdown whatever set them off; a weapon's own damage only if its kind counts.
            var knockdown = (CountsTowardKnockdown(shot) ? shot.Damage : 0) + criticals.Sum(item => item.Explosion);
            var piloting = target.Status == CombatStatus.Destroyed ? null : RecordKnockdownDamage(target, knockdown);
            // The hit that disables or destroys an enemy earns its shooter the kill.
            var kill = !CombatUnit.IsDefeated(status) && target.Defeated && Unit(shot.AttackerId).Side != target.Side;
            if (kill) Unit(shot.AttackerId).Kills++;
            RecordDeeds(shot, target, kill, !killed && target.WarriorKilled);
            if (weapon is not null)
                weapon.Tally = weapon.Tally with
                {
                    ArmorDealt = weapon.Tally.ArmorDealt + target.AbsorbedArmor - absorbedArmor - _explosionArmor,
                    InternalDealt = weapon.Tally.InternalDealt + target.AbsorbedStructure - absorbedStructure - _explosionStructure,
                    SystemsDamaged = weapon.Tally.SystemsDamaged + criticals.Count(item => item.Explosion == 0),
                    ComponentsDestroyed = weapon.Tally.ComponentsDestroyed + destroyed.Count, Kills = weapon.Tally.Kills + (kill ? 1 : 0)
                };
            HighlightShot(shot, target, criticals, destroyed, piloting, status, ejected, killed, whole);
            shots[i] = shot with { DamageApplied = Array.AsReadOnly(damage), SystemsLost = Array.AsReadOnly(systems), Criticals = criticals.AsReadOnly(), Piloting = piloting,
                TargetStatus = target.Status != status ? target.Status : null };
        }
        var heat = Units.ToDictionary(unit => unit.Id, _ => 0d);
        foreach (var shot in shots)
        { heat[shot.AttackerId] += shot.GeneratedHeat; heat[shot.TargetId] += shot.TargetHeat; }
        foreach (var unit in Units) unit.AddHeat(heat[unit.Id]);
        HighlightShutdowns();
        foreach (var shot in shots)
        {
            // Contacts still describe the pre-exchange observation; heat now includes the entire exchange.
            _history.Add(new CombatLogEntry(Elapsed, shot, LogUnit(Unit(shot.AttackerId)), LogUnit(Unit(shot.TargetId)),
                shot.SpotterId is { } spotter ? LogUnit(Unit(spotter)) : null));
            ShotFired?.Invoke(shot);
        }
        if (EnemyAiEnabled) OfferUnarmedSurrenders();
        AdvanceNerve();
        StopInvalidFollows();
        foreach (var unit in Units.Where(item => !item.Active))
        { unit.Moving = false; unit.CurrentSpeed = unit.AngularVelocity = 0; unit.CurrentTarget = unit.CurrentRearTarget = null; }
        // A burn lands in the step it comes due even if its shooter dies in that step; later destruction cuts it off.
        _burns.RemoveAll(burn => Unit(burn.Discharge.AttackerId).Status == CombatStatus.Destroyed);
        RefreshDetection();
        RecordSkillUse();
        if (_zones.Count > 0) AdvanceControlZones();
        if (Patrol is not null) UpdatePatrolObjectives();
        else if (TakeAndHold is not null) UpdateTakeAndHoldObjectives();
        else UpdateOutcome();
        ForgetDefeated();
        if (Outcome != CombatOutcome.Ongoing) SettleFleeing();
    }
    private void UpdateOutcome()
    {
        // A side with only unarmed or fleeing mechs left is beaten, but the battle goes on until the enemy's last fleeing mech is gone.
        // A company still coming down from its DropShips is not beaten.
        var friendly = CompanyArriving || Units.Any(item => item.Side == CombatSide.Friendly && item.Fighting);
        var enemy = Units.Any(item => item.Side == CombatSide.Enemy && item.Fighting);
        // The first defeat starts an irrevocable wind-down; effects already in flight may still turn it into a draw.
        if (WindDownEnds is null && (!friendly || !enemy && !EnemyLeaving)) WindDownEnds = Elapsed + CombatRules.WindDownSeconds;
        if (WindDownEnds is { } ends && Elapsed + 1e-6 >= ends)
        {
            Outcome = friendly ? CombatOutcome.Victory : enemy ? CombatOutcome.Defeat : CombatOutcome.Draw;
            Paused = true;
        }
    }
    private bool CountsTowardKnockdown(CombatShot shot) => Unit(shot.AttackerId).Weapons.FirstOrDefault(item => item.Spec.Id == shot.WeaponId)
        is { } weapon && CombatRules.CountsTowardKnockdown(weapon.Spec.Kind);
    private void StopInvalidFollows()
    {
        // A mech whose leader is lost goes on to its next queued order, if any.
        foreach (var unit in Units.Where(unit => !unit.Defeated && unit.Order == CombatOrder.Follow
            && (unit.FollowTarget is null || Unit(unit.FollowTarget).Defeated)))
            if (!StartNextOrder(unit)) Hold([unit.Id]);
    }
    /// <summary>A standard battle's lances engage every enemy their side detects. Out of contact each advances on the centre line in
    /// its anchor's lane, taken as the advance begins, its members side by side; a member still chasing a lost contact's last known
    /// position carries on.</summary>
    private void UpdateAi()
    {
        foreach (var group in _tacticalGroups)
        {
            var members = Units.Where(item => item.TacticalGroup == group.Index && item.Active && item.Fighting).ToArray();
            if (members.Length == 0) continue;
            var targets = Units.Where(item => item.Side != group.Side && !item.Defeated && Detected(group.Side, item.Id)).ToArray();
            if (targets.Length > 0) { group.Lane = null; foreach (var unit in members) Engage(unit, targets); continue; }
            // The lane is fixed as the advance begins, so the group's routes are planned once rather than as its anchor drifts.
            var anchor = Anchor(members);
            if (group.Lane is null)
            {
                group.Lane = new Vector2(anchor.Position.X * .1f, 0);
                var heading = group.Lane.Value - anchor.Position;
                group.Heading = heading.LengthSquared() > 1 ? heading.Normalized() : group.Side == CombatSide.Enemy ? Vector2.Down : Vector2.Up;
            }
            var lane = group.Lane.Value;
            for (var i = 0; i < members.Length; i++)
            {
                var unit = members[i];
                // A scout's place lies 600 m beyond the lane and fire support's 100 m short of it; their pace keeps them ahead of and
                // behind the anchor on the way, so every goal stays fixed and each route is planned once.
                var goal = lane + new Vector2((i - (members.Length - 1) / 2f) * CombatRules.AdvanceSpacing, 0) + group.Heading * (unit == anchor ? 0
                    : unit.AiRole == TacticalRole.Scout ? CombatRules.ScoutLead : unit.AiRole == TacticalRole.FireSupport ? -CombatRules.FireSupportTrail : 0);
                if (unit.Order != CombatOrder.Attack && unit.Position.DistanceTo(goal) > 6) { unit.Order = CombatOrder.Move; unit.Destination = goal; }
            }
        }
    }
    /// <summary>Where <paramref name="unit"/> goes to keep its preferred distance from a detected <paramref name="target"/>: along the
    /// line between them while in sight, or to a firing position when sight is blocked. Null when it already holds that range.</summary>
    private Vector2? RangeGoal(CombatUnit unit, CombatUnit target, out bool reverse)
    {
        reverse = false;
        var away = unit.Position - target.Position;
        if (away.Length() < .3f) away = unit.Side == CombatSide.Friendly ? Vector2.Down : Vector2.Up;
        if (!Sight(unit, target))
        {
            if (Elapsed >= unit.NextFiringSearch)
            {
                var range = unit.Weapons.Where(weapon => weapon.Enabled && unit.WeaponUsable(weapon))
                    .Select(weapon => weapon.MaximumRange).DefaultIfEmpty(unit.PreferredDistance).Max();
                unit.FiringPosition = Terrain.FiringPosition(unit.Position, target.Position, unit.PreferredDistance, range, unit.Mobility);
                unit.NextFiringSearch = Elapsed + 1;
            }
            return unit.FiringPosition;
        }
        if (Math.Abs(away.Length() - unit.PreferredDistance) <= 12) return null;
        reverse = away.Length() < unit.PreferredDistance;
        return Terrain.ReachableDestination(unit.Position, target.Position + away.Normalized() * unit.PreferredDistance, unit.Mobility);
    }
    private void MoveUnit(CombatUnit unit, float delta)
    {
        Vector2? goal = null;
        var reverse = false;
        AdvanceQueue(unit);
        // A Move order the tactics gave in reverse (a tank pulling back) keeps its front toward the enemy while it lasts.
        if (unit.Order == CombatOrder.Move) { goal = unit.Destination; reverse = unit.ReverseTo == unit.Destination; }
        else if (unit.Order == CombatOrder.Follow && unit.FollowTarget is { } leaderId)
        {
            var leader = Unit(leaderId);
            var away = unit.Position - leader.Position;
            var yielding = away.Length() < CombatRules.FollowDistance - 12;
            if (away.LengthSquared() < .9f) away = -leader.Facing;
            // Leave room when the leader turns back through the group, rather than pinning it between followers.
            if (yielding || away.Length() > CombatRules.FollowDistance + 6)
                foreach (var angle in new[] { 0f, .52f, -.52f, 1.05f, -1.05f, 1.57f, -1.57f, Mathf.Pi })
                {
                    var followGoal = Terrain.ReachableDestination(unit.Position,
                        leader.Position + away.Normalized().Rotated(angle) * CombatRules.FollowDistance, unit.Mobility);
                    if (Units.Any(other => other != unit && other.Solid
                        && other.Position.DistanceTo(followGoal) < CombatRules.UnitRadius * 2.1f)) continue;
                    goal = followGoal;
                    reverse = yielding && unit.Facing.Dot((followGoal - unit.Position).Normalized()) < -.5f;
                    break;
                }
        }
        else if (unit.Order == CombatOrder.Attack && unit.AttackTarget is { } id)
        {
            if (Detected(unit.Side, id))
            {
                var target = Unit(id);
                if (target.Defeated) { unit.Order = CombatOrder.Hold; unit.AttackTarget = null; }
                // The AI's tactics may steer an attack: keeping range toward the goal of their last decision, strafing toward a point,
                // or standing still to fire.
                else if (unit.AiMove == AiMovement.Point) { goal = unit.AiGoal; reverse = unit.AiReverse; }
                else if (unit.AiMove == AiMovement.Keep) { goal = unit.AiRangeGoal; reverse = unit.AiReverse; }
                else if (unit.AiMove == AiMovement.Range) goal = RangeGoal(unit, target, out reverse);
            }
            else if (_contacts[unit.Side].TryGetValue(id, out var contact)) goal = contact.LastKnownPosition;
            else { unit.Order = CombatOrder.Hold; unit.AttackTarget = null; }
        }
        // An idle player mech keeps its range from its priority target, or goes looking where that target was last seen.
        else if (unit.Order == CombatOrder.Hold && unit.Side == CombatSide.Friendly && unit.MaintainRange && unit.PriorityTarget is { } priority)
        {
            if (Detected(unit.Side, priority)) { if (!Unit(priority).Defeated) goal = RangeGoal(unit, Unit(priority), out reverse); }
            else if (_contacts[unit.Side].TryGetValue(priority, out var contact)) goal = contact.LastKnownPosition;
        }
        // End the order at its resolved destination, not at an intermediate waypoint.
        if (goal is { } desired && unit.Position.DistanceTo(desired) >= 6)
        {
            // A slightly stale route is kept while travelling, but its end is refreshed so a moving goal cannot strand the unit short of it.
            var finishing = unit.Route.Count > 0 && unit.Position.DistanceTo(unit.Route[^1]) < 16.5f && unit.RouteGoal != desired;
            // A new route is searched for at once, a route replanned at most every half second, and a search that found no way onward
            // retried at most once a second unless the goal has moved on; no more than a few searches run in a step, so stranded mechs
            // cannot slow the battle.
            var fresh = unit.Route.Count == 0 && (!unit.PathFailed || unit.RouteGoal.DistanceTo(desired) > 22.5f);
            if ((unit.Route.Count == 0 || !float.IsFinite(unit.RouteGoal.X) || unit.RouteGoal.DistanceTo(desired) > 22.5f || finishing)
                && (fresh || Elapsed + 1e-9 >= unit.NextPathAt) && _routeSearches < CombatRules.RouteSearchesPerStep)
            {
                unit.Route = Terrain.FindPath(unit.Position, desired, unit.Mobility); unit.RouteIndex = 0; unit.RouteGoal = desired; _routeSearches++;
                // A route that ends where the mech stands leads nowhere: the mech is stranded, or already as near the goal as it can get.
                unit.PathPlans++; unit.PathFailed = unit.Route.Count == 0 || unit.Route[^1].DistanceTo(unit.Position) < 6;
                unit.NextPathAt = Elapsed + (unit.PathFailed ? CombatRules.PathRetrySeconds : CombatRules.PathReplanSeconds);
            }
            // Corners are cut only where the way to the next waypoint is clear, so a mech never cuts round the end of a cliff and
            // presses against it for ever; on reaching a waypoint it always moves on.
            while (unit.RouteIndex < unit.Route.Count - 1 && unit.Position.DistanceTo(unit.Route[unit.RouteIndex]) < 16.5f
                && (unit.Position.DistanceTo(unit.Route[unit.RouteIndex]) < 6 || Terrain.CanTraverse(unit.Position, unit.Route[unit.RouteIndex + 1], unit.Mobility)))
                unit.RouteIndex++;
            if (AiJump(unit, desired)) return;
            if (unit.RouteIndex < unit.Route.Count) goal = unit.Route[unit.RouteIndex];
            else goal = null;
        }
        var remaining = goal is { } point ? point - unit.Position : Vector2.Zero;
        if (goal is not null && remaining.Length() < 6)
        {
            if (unit.Order == CombatOrder.Move || (unit.AttackTarget is { } lost && !Detected(unit.Side, lost)))
            { unit.Order = CombatOrder.Hold; unit.AttackTarget = null; }
            goal = null;
        }

        var desiredSpeed = 0f;
        if (goal is not null)
        {
            var direction = Steer(unit, remaining.Normalized());
            var heading = reverse ? -direction : direction;
            var error = Math.Abs(unit.Facing.AngleTo(heading));
            Turn(unit, heading, delta);
            // Brake into sharp turns. Broad moving turns retain forward travel, never lateral sliding.
            if (error < Mathf.DegToRad(60))
            {
                var limit = (reverse ? Math.Min(unit.DesiredSpeed, unit.WalkingSpeed) : unit.Speed) * Terrain.SpeedFactor(unit.Position, unit.Mobility);
                var arrivalSpeed = Mathf.Sqrt(2 * unit.Braking * Math.Max(0, remaining.Length() - 5.4f));
                desiredSpeed = Math.Min(limit * Mathf.Cos(error), arrivalSpeed) * (reverse ? -1 : 1);
            }
        }
        else if (Math.Abs(unit.CurrentSpeed) < .03f && SelectAimTarget(unit) is { } target)
            Turn(unit, (HullTarget(unit, target).Position - unit.Position).Normalized(), delta);

        // A reversal must first spend its momentum; it cannot cross zero in the same step.
        if (unit.CurrentSpeed * desiredSpeed < 0) desiredSpeed = 0;
        var rate = Math.Abs(desiredSpeed) > Math.Abs(unit.CurrentSpeed) ? unit.Acceleration : unit.Braking;
        var nextSpeed = Mathf.MoveToward(unit.CurrentSpeed, desiredSpeed, rate * delta);
        var travel = (unit.CurrentSpeed + nextSpeed) * .5f * delta;
        var candidate = unit.Position + unit.Facing * travel;
        if (Math.Abs(travel) > 1e-8f)
        {
            // A slow step can land in a sliver of steep footing narrower than the shortest step steering checks. When footing a
            // short step on is clear, the mech steps across the sliver rather than stopping against it for ever.
            var across = unit.Position + unit.Facing * Math.Sign(travel) * ShortSteps[0];
            if (Math.Abs(travel) < ShortSteps[0] && Blocked(unit, candidate) && CombatRules.Clamp(across).DistanceSquaredTo(across) < 1e-10f
                && Terrain.Passable(across, unit.Mobility) && !Blocked(unit, across))
                candidate = across;
            if (CombatRules.Clamp(candidate).DistanceSquaredTo(candidate) > 1e-10f || Blocked(unit, candidate))
            {
                nextSpeed = 0; // Contact with terrain, solid mechs or arena edges is a hard constraint.
                // A unit wedged against an obstacle replans from where it stands rather than pressing on forever.
                unit.BlockedSeconds += delta;
                if (unit.BlockedSeconds > 1.5f) { unit.Route = Array.Empty<Vector2>(); unit.BlockedSeconds = 0; }
            }
            else
            {
                var start = unit.Position;
                unit.Position = candidate; unit.Moving = true; unit.BlockedSeconds = 0;
                // Each tree the mech walks into falls and costs it speed.
                nextSpeed = FellInPath(unit, start, nextSpeed);
            }
        }
        unit.CurrentSpeed = nextSpeed;
    }
    private void Turn(CombatUnit unit, Vector2 heading, float delta)
    {
        if (heading.LengthSquared() < .001f) return;
        var fast = unit.UnheatedRunningSpeed > 0 ? Math.Clamp(Math.Abs(unit.CurrentSpeed) / unit.UnheatedRunningSpeed, 0, 1) : 0;
        var angle = Math.Clamp(unit.Facing.AngleTo(heading), -unit.TurnRate * (1 - .55f * fast) * delta,
            unit.TurnRate * (1 - .55f * fast) * delta);
        unit.Facing = unit.Facing.Rotated(angle).Normalized();
        unit.AngularVelocity = angle / delta;
    }
    private static readonly float[] ShortSteps = [.1f, .25f, .5f], EscapeSteps = [.1f, .25f, .5f, 1, 3];
    private Vector2 Steer(CombatUnit unit, Vector2 direction)
    {
        var stopping = unit.Braking > 0 ? unit.CurrentSpeed * unit.CurrentSpeed / (2 * unit.Braking) : 0;
        var lookAhead = Math.Clamp(stopping + 7.5f, 10.5f, 45);
        foreach (var angle in new[] { 0f, .52f, -.52f, 1.05f, -1.05f, 1.57f, -1.57f })
        {
            var steered = direction.Rotated(angle);
            var candidate = unit.Position + steered * lookAhead;
            // The first half metre is checked too, at the short steps a mech actually takes: a sliver of steep ground between the
            // look-ahead's samples must not wedge the mech.
            if (CombatRules.Clamp(candidate).DistanceSquaredTo(candidate) < 1e-10f && !Blocked(unit, candidate)
                && ShortSteps.All(step => !Blocked(unit, unit.Position + steered * step)))
                return steered;
        }
        // Wedged in a corner of steep ground that no direction clears at full look-ahead: slide along whatever opens within a
        // few metres, backing out if need be, rather than standing still.
        foreach (var angle in new[] { .52f, -.52f, 1.05f, -1.05f, 1.57f, -1.57f, 2.09f, -2.09f, 2.62f, -2.62f, 3.14f })
        {
            var steered = direction.Rotated(angle);
            if (EscapeSteps.All(step => !Blocked(unit, unit.Position + steered * step))) return steered;
        }
        return direction;
    }
    // A jumping mech occupies only its landing point.
    private bool Blocked(CombatUnit unit, Vector2 candidate) => !Terrain.CanTraverse(unit.Position, candidate, unit.Mobility) || Units.Any(other => other != unit && other.Solid
        && DistanceToSegment(other.Airborne ? other.JumpTo : other.Position, unit.Position, candidate) < CombatRules.UnitRadius * 2);
    private static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
    {
        var segment = to - from;
        var t = segment.LengthSquared() < 1e-10f ? 0 : Math.Clamp((point - from).Dot(segment) / segment.LengthSquared(), 0, 1);
        return point.DistanceTo(from + segment * t);
    }
    public CombatUnit? SelectTarget(CombatUnit unit)
    {
        if (Passive(unit)) return null;
        bool Engageable(CombatUnit target) => target.Side != unit.Side && !target.Defeated && Detected(unit.Side, target.Id)
            && Sight(unit, target)
            && unit.Weapons.Any(weapon => !weapon.Spec.Rear && weapon.Enabled && unit.WeaponUsable(weapon) && unit.Position.DistanceTo(target.Position) <= weapon.MaximumRange);
        if (unit.AttackTarget is { } attack && unit.Order == CombatOrder.Attack && Engageable(Unit(attack))) return Unit(attack);
        if (unit.Firing == FiringMode.HoldFire) return null;
        if (unit.PriorityTarget is { } priority && Engageable(Unit(priority))) return Unit(priority);
        if (unit.CurrentTarget is { } current && Engageable(Unit(current))) return Unit(current);
        return Units.Where(Engageable).OrderBy(item => item.Position.DistanceSquaredTo(unit.Position)).FirstOrDefault();
    }
    public double TerrainHitChance(CombatUnit attacker, CombatUnit target, CombatWeapon weapon) =>
        TerrainModifier(attacker, target, weapon) is { } terrain ? HitChance(attacker, target, weapon, terrain, GroundSpeedFactor(attacker)) : 0;
    /// <summary>Vegetation along the line of fire, or along a spotter's with the indirect-fire modifier; null with no line of fire.</summary>
    public double? TerrainModifier(CombatUnit attacker, CombatUnit target, CombatWeapon weapon) =>
        ShotTerrain(attacker, target, weapon) is { } terrain
            ? terrain.Vegetation + (terrain.Spotter is null ? 0 : weapon.IndirectPenalty) : null;
    /// <summary>The vegetation modifier along the line of fire, or along the spotter's line of an indirect shot; null with no line of fire.</summary>
    private (double Vegetation, CombatUnit? Spotter)? ShotTerrain(CombatUnit attacker, CombatUnit target, CombatWeapon weapon) =>
        Sight(attacker, target) ? (VegetationModifier(attacker.Position, target.Position), null)
            : IndirectSpotter(attacker, target, weapon) is { } spotter
                ? (VegetationModifier(spotter.Position, target.Position), spotter) : null;
    /// <summary>Every modifier added to the shot's target number above the MechWarrior's gunnery and the base aim modifier,
    /// terrain included. Without a line of fire the shot cannot be taken, so it counts as no allowance could cover it.</summary>
    public double TerrainPenalty(CombatUnit attacker, CombatUnit target, CombatWeapon weapon) =>
        TerrainModifier(attacker, target, weapon) is { } terrain
            ? PenaltyModifier(attacker, target, weapon, terrain, GroundSpeedFactor(attacker)) : double.PositiveInfinity;
    /// <summary>Clear sight, or an indirect LRM salvo guided by a spotter.</summary>
    public bool LineOfFire(CombatUnit unit, CombatUnit target, CombatWeapon weapon) =>
        Sight(unit, target) || IndirectSpotter(unit, target, weapon) is not null;
    /// <summary>
    /// LRMs fire indirectly only at an Attack or priority target the shooter cannot see itself,
    /// guided by an active friendly with its own clear sight: least vegetation to the target, then nearest.
    /// </summary>
    public CombatUnit? IndirectSpotter(CombatUnit unit, CombatUnit target, CombatWeapon weapon)
    {
        if (!CombatRules.IsLrm(weapon.Spec.Kind) || !(unit.Order == CombatOrder.Attack && unit.AttackTarget == target.Id
            || unit.PriorityTarget == target.Id) || Sight(unit, target)) return null;
        return Units.Where(item => item != unit && item.Side == unit.Side && item.Active && Sight(item, target))
            .OrderBy(item => VegetationModifier(item.Position, target.Position))
            .ThenBy(item => item.Position.DistanceSquaredTo(target.Position)).FirstOrDefault();
    }
    private MechLocation RollAdjacentLocation(MechLocation location, CombatUnit target)
    {
        var adjacent = CombatRules.AdjacentLocations(location).Where(target.Locations.ContainsKey).ToArray();
        var roll = _random.Next(adjacent.Sum(CombatRules.LocationWeight));
        foreach (var candidate in adjacent)
            if ((roll -= CombatRules.LocationWeight(candidate)) < 0) return candidate;
        throw new InvalidOperationException();
    }
    // Each splash chunk lands on an equally likely adjacent non-head location.
    private CombatSplash[] RollSplash(MechLocation location, int damage, CombatUnit target)
    {
        var adjacent = CombatRules.PpcSplashLocations(location).Where(target.Locations.ContainsKey).ToArray();
        return Enumerable.Range(0, (damage + CombatRules.SplashChunk - 1) / CombatRules.SplashChunk)
            .Select(i => new CombatSplash(adjacent[_random.Next(adjacent.Length)], Math.Min(CombatRules.SplashChunk, damage - i * CombatRules.SplashChunk))).ToArray();
    }
    // Test hooks leave the production random streams and distributions unchanged when unset.
    internal Func<double>? HitRollOverride { get; set; }
    internal Func<MechLocation>? HitLocationOverride { get; set; }
    internal Func<MechLocation, MechLocation>? LaserSecondLocationOverride { get; set; }
    private double HitRoll() => HitRollOverride?.Invoke() ?? _random.NextDouble();
    /// <summary>A hit's location on <paramref name="target"/>; a vehicle's follows the side a shot from <paramref name="from"/> strikes.</summary>
    private MechLocation RollLocation(CombatUnit target, Vector2 from) => HitLocationOverride?.Invoke()
        ?? (target.Spec.IsVehicle ? RollVehicleLocation(target, from) : RollMechLocation());
    private MechLocation RollMechLocation() => (_random.Next(1, 7) + _random.Next(1, 7)) switch
    {
        2 or 7 => MechLocation.CenterTorso, 3 or 4 => MechLocation.RightArm, 5 => MechLocation.RightLeg,
        6 => MechLocation.RightTorso, 8 => MechLocation.LeftTorso, 9 => MechLocation.LeftLeg,
        10 or 11 => MechLocation.LeftArm, _ => MechLocation.Head
    };
}
