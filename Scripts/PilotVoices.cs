using System.Collections.Immutable;

namespace Mech;

/// <summary>A MechWarrior's gender, settled when they are generated: it picks their first name and their voice.</summary>
public enum WarriorGender { Man, Woman }

/// <summary>A voice a MechWarrior speaks in, one of the Kokoro voices that scripts/voice/generate-assets.py renders each line in.
/// The id is the Kokoro voice's name, whose first letter is its accent and second its gender (af_kore: American female).</summary>
public sealed record PilotVoice(string Id)
{
    public WarriorGender Gender => Id[1] == 'm' ? WarriorGender.Man : WarriorGender.Woman;
    /// <summary>The name a player sees: the id without its prefix, capitalised (af_kore → Kore).</summary>
    public string Name
    {
        get { var name = Id[(Id.IndexOf('_') + 1)..]; return name.Length == 0 ? Id : char.ToUpperInvariant(name[0]) + name[1..]; }
    }
    /// <summary>This voice speaking a line, at a stress level: calm or stressed.</summary>
    public string Clip(string line, string level = PilotVoices.Calm) => $"{PilotVoices.Root}{line}/{Id}_{level}.ogg";
}

/// <summary>The voices MechWarriors speak in, and the lines each is rendered speaking, in Assets/Audio/voice. See docs/audio.md.</summary>
public static class PilotVoices
{
    public const string Root = "res://Assets/Audio/voice/";
    public const string Calm = "calm", Stressed = "stressed";
    /// <summary>The line a MechWarrior speaks when their voice is previewed in the rolodex.</summary>
    public const string ReportingForDuty = "reporting-for-duty";
    /// <summary>A MechWarrior's answer to a Move, Follow or Jump order (On the way.) and to a priority target (Target acquired.).</summary>
    public const string MovementAck = "movement-ack", TargetAck = "target-ack";
    /// <summary>The contact call for a newly spotted enemy of this weight class, such as heavy-mech-spotted.</summary>
    public static string Spotted(MechWeightClass weight) => $"{weight.ToString().ToLowerInvariant()}-mech-spotted";
    /// <summary>Every rendered line, by its folder.</summary>
    public static readonly ImmutableArray<string> Lines = [ReportingForDuty, "light-mech-spotted", "medium-mech-spotted", "heavy-mech-spotted", "assault-mech-spotted",
        MovementAck, TargetAck, "panic", "suffered-crit", "suffered-component-loss", "suffered-ammo-explosion", "suffered-ejection", "ammo-exhausted",
        "shutdown", "suffered-death", "target-destroyed", "target-component-destroyed", "enemy-ammo-explosion", "target-ejected", "target-pilot-killed",
        "friendly-mech-destroyed", "enemy-fleeing", "friendly-capture-begun", "friendly-capture-complete", "enemy-capture-begun", "enemy-capture-complete",
        "enemy-surrender", "enemy-fled", "patrol-point-reached"];

    /// <summary>Every voice, women's then men's, each in alphabetical order. The list is fixed rather than read from the folder, which an
    /// exported game cannot list reliably.</summary>
    public static readonly ImmutableArray<PilotVoice> All = [.. new[]
    {
        "af_alloy", "af_aoede", "af_bella", "af_heart", "af_jessica", "af_kore", "af_nova", "af_river", "af_sarah", "af_sky",
        "am_adam", "am_echo", "am_eric", "am_fenrir", "am_liam", "am_michael", "am_onyx", "am_puck",
    }.Select(id => new PilotVoice(id))];

    public static PilotVoice? Find(string? id) => All.FirstOrDefault(item => item.Id == id);
    public static ImmutableArray<PilotVoice> For(WarriorGender gender) => [.. All.Where(item => item.Gender == gender)];
    /// <summary>A mech's MechWarrior saying a line in their voice, stressed once they are stressed or panicking; null if the voice is unknown.</summary>
    public static string? Clip(CombatUnit unit, string line) =>
        Find(unit.Warrior.Voice)?.Clip(line, unit.Stress >= StressLevel.Stressed ? Stressed : Calm);
    public static PilotVoice Pick(Random random, WarriorGender gender) { var voices = For(gender); return voices[random.Next(voices.Length)]; }
}
