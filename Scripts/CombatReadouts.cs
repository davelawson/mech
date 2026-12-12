namespace Mech;

/// <summary>What a mech could fire at a target now: its best weapon's chance, how many of its working weapons have a shot, or why none has.</summary>
public sealed record ShotPreview(CombatUnit Shooter, CombatUnit Target, float Distance, CombatWeapon? Best, double Chance, int Bearing, int Working, string? Obstacle)
{
    /// <summary>"PPC 62% · 3 of 5 weapons", or why there is no shot.</summary>
    public string Text => Best is null ? Obstacle ?? "No shot"
        : $"{Best.Spec.Name} {CombatRules.ChanceText(Chance)} · {Bearing} of {Working} {(Working == 1 ? "weapon" : "weapons")}";
}

/// <summary>A mech's condition in single figures, for bars and cards. Losses are measured against the stock loadout, so damage carried into the battle counts.</summary>
public sealed partial class CombatUnit
{
    /// <summary>Armour left, front and rear, over the stock armour.</summary>
    public float ArmorFraction => Share(Locations.Values.Sum(part => part.Armor + part.RearArmor), Spec.Locations.Sum(part => part.Armor + part.RearArmor));
    /// <summary>Internal structure left over the stock structure.</summary>
    public float StructureFraction => Share(Locations.Values.Sum(part => part.Structure), Spec.Locations.Sum(part => part.Structure));
    /// <summary>Armour and structure left together: the length of a condition bar.</summary>
    public float ConditionFraction => Share(Locations.Values.Sum(part => part.Armor + part.RearArmor + part.Structure),
        Spec.Locations.Sum(part => part.Armor + part.RearArmor + part.Structure));
    /// <summary>The worse of the head's and the center torso's front armour and structure left, which a condition bar is coloured by:
    /// losing either ends the mech's fight. A vehicle's is its worst hull location, since losing any ends its fight.</summary>
    public float VitalFraction => (Spec.IsVehicle ? Locations.Keys.Where(location => location != MechLocation.Turret).ToArray()
        : [MechLocation.Head, MechLocation.CenterTorso]).Min(location =>
    {
        var spec = Spec.Locations.Single(part => part.Location == location); var part = Locations[location];
        return part.Structure <= 0 ? 0 : Share(part.Armor + part.Structure, spec.Armor + spec.Structure);
    });
    private static float Share(int left, int stock) => stock <= 0 ? 0 : Math.Clamp((float)left / stock, 0, 1);
}

public sealed partial class CombatSimulation
{
    /// <summary>What a mech is doing, in a few words: its order, how far it has to go and how many orders wait behind it.</summary>
    public string OrderText(CombatUnit unit)
    {
        // A mech aboard its DropShip counts down to its release, then is dropping until it touches down.
        if (unit.Inbound && Carrier(unit) is var (run, index))
            return Elapsed + 1e-6 >= run.ReleaseAt(index) ? "Dropping" : $"Drops in {Math.Ceiling(run.ReleaseAt(index) - Elapsed - 1e-6):0} s";
        if (unit.Defeated) return unit.Status.ToString();
        if (AwaitingDrop(unit)) return "Waiting to drop";
        var order = unit.Airborne ? "Jumping" : unit.Order switch
        {
            CombatOrder.Move => $"Move · {unit.Position.DistanceTo(unit.Destination):0} m",
            CombatOrder.Follow when unit.FollowTarget is { } leader => $"Follow {Unit(leader).Warrior.Callsign}",
            _ when unit.MaintainRange && unit.PriorityTarget is not null => $"Keep {unit.PreferredDistance:0} m",
            _ => "Hold position"
        };
        return order + (unit.QueuedOrders.Count > 0 ? $" · +{unit.QueuedOrders.Count} queued" : "");
    }
    /// <summary>What a mech is shooting at: its priority target, its current target, or that it holds fire.</summary>
    public string TargetText(CombatUnit unit) => unit.Defeated || AwaitingDrop(unit) ? ""
        : unit.PriorityTarget is { } priority ? $"Priority: {Unit(priority).Spec.Chassis}"
        : unit.Firing == FiringMode.HoldFire ? "Hold fire"
        : unit.CurrentTarget is { } target ? $"Target: {Unit(target).Spec.Chassis}" : "No target";

    /// <summary>The best shot a mech has at a target with its working, switched-on weapons, whatever their cooldowns, heat or orders.</summary>
    public ShotPreview PreviewShot(CombatUnit unit, CombatUnit target)
    {
        var distance = unit.Position.DistanceTo(target.Position);
        ShotPreview None(string reason, int working = 0) => new(unit, target, distance, null, 0, 0, working, reason);
        if (unit.Shutdown && !unit.Defeated) return None("Thermal shutdown");
        if (!unit.Active) return None(unit.Status.ToString());
        if (unit.Prone) return None("Prone");
        var working = unit.Weapons.Where(weapon => weapon.Enabled && unit.WeaponUsable(weapon)).ToArray();
        if (working.Length == 0) return None("No working weapons");
        CombatWeapon? best = null; var chance = 0d; var bearing = 0;
        foreach (var weapon in working)
        {
            if (ToHit(unit, target, weapon) is not { Chance: > 0 } shot) continue;
            bearing++;
            if (best is not null && (shot.Chance < chance || shot.Chance == chance && weapon.Damage <= best.Damage)) continue;
            best = weapon; chance = shot.Chance;
        }
        if (best is not null) return new(unit, target, distance, best, chance, bearing, working.Length, null);
        // The obstacle nearest to being overcome speaks for the whole mech.
        var obstacles = working.Select(weapon => ShotObstacle(unit, target, weapon)).ToHashSet();
        return None(new[] { "Turning to target", "Outside firing arc", "Line of fire blocked", "Out of range" }.FirstOrDefault(obstacles.Contains) ?? "Cannot hit", working.Length);
    }
}
