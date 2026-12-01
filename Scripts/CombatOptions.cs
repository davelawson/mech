using Godot;

namespace Mech;

/// <summary>Per-machine battle options, kept outside saves beside the audio levels. All start off.</summary>
public sealed class CombatOptions
{
    private const string Section = "combat";
    public bool PauseOnContact { get; set; }
    public bool PauseOnCrippled { get; set; }
    public bool PauseOnPanic { get; set; }

    /// <summary>Whether an alert pauses the battle: the first contact of the battle, one of the player's mechs losing its first location
    /// or its fight, or one of their pilots panicking.</summary>
    public bool Pauses(AlertKind kind) => kind switch
    {
        AlertKind.Contact => PauseOnContact, AlertKind.Crippled or AlertKind.MechLost => PauseOnCrippled, AlertKind.Panicked => PauseOnPanic, _ => false
    };

    public static CombatOptions Load(string path)
    {
        var options = new CombatOptions();
        var file = new ConfigFile();
        if (file.Load(path) != Error.Ok) return options;
        bool Flag(string key) => file.GetValue(Section, key, false).AsBool();
        options.PauseOnContact = Flag("pause_on_contact"); options.PauseOnCrippled = Flag("pause_on_crippled"); options.PauseOnPanic = Flag("pause_on_panic");
        return options;
    }

    public Error Save(string path)
    {
        var file = new ConfigFile();
        // The other sections of the file are kept.
        file.Load(path);
        file.SetValue(Section, "pause_on_contact", PauseOnContact); file.SetValue(Section, "pause_on_crippled", PauseOnCrippled);
        file.SetValue(Section, "pause_on_panic", PauseOnPanic);
        return file.Save(path);
    }
}
