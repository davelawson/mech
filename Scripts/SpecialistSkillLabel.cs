using Godot;

namespace Mech;

/// <summary>A single hover target on a specialist's Record tab.</summary>
internal partial class SpecialistSkillLabel : Label
{
    private readonly string _heading = "";

    public SpecialistSkillLabel() { }
    internal SpecialistSkillLabel(string skill)
    {
        var active = Officer.Implemented(skill);
        _heading = active ? skill : $"{skill}  ·  Inactive";
        Text = $"• {(active ? Summary(skill) : _heading)}";
        TooltipText = Description(skill);
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MouseFilter = MouseFilterEnum.Pass;
        MouseDefaultCursorShape = CursorShape.Help;
        AddThemeFontSizeOverride("font_size", 16);
        AddThemeColorOverride("font_color", Ui.Text);
        MouseEntered += () => AddThemeColorOverride("font_color", Ui.Gold);
        MouseExited += () => AddThemeColorOverride("font_color", Ui.Text);
    }

    public override GodotObject? _MakeCustomTooltip(string forText)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Background, Ui.Line));
        var body = new VBoxContainer(); panel.AddChild(body);
        Ui.Label(body, _heading, 15, Ui.Gold);
        var description = RosterUi.Text(body, forText);
        description.CustomMinimumSize = new Vector2(360, 0);
        return panel;
    }

    private static string Summary(string skill) => skill switch
    {
        SystemsSkills.Cooling => $"{skill} — Sinks cool 10–20% faster as heat rises.",
        SystemsSkills.Restart => $"{skill} — Restart below {CombatRules.HotStartHeat} heat.",
        SystemsSkills.Fusion => $"{skill} — Two observers reveal full details.",
        SystemsSkills.Braking => $"{skill} — Ready jets prevent a fall for {CombatRules.JumpBrakingHeat} heat.",
        SystemsSkills.Isolation => $"{skill} — Losing a limb stops excess damage.",
        _ => skill
    };

    internal static string Description(string skill) => skill switch
    {
        SystemsSkills.Cooling => $"Heat sinks operate more efficiently, removing 10% more heat when the mech is cold and scaling up to 20% more at {CombatRules.HotHeat} heat.",
        SystemsSkills.Restart => $"After a heat shutdown, the mech restarts when heat falls below {CombatRules.HotStartHeat} instead of {CombatRules.WarmHeat}.",
        SystemsSkills.Fusion => "See an enemy unit’s details when two friendly units detect it.",
        SystemsSkills.Braking => "Jump jets can break a mech’s fall and help it regain its footing.",
        SystemsSkills.Isolation => "Overflow damage from a destroyed limb doesn’t transfer to the torso.",

        // Weapons
        "Laser Optics" => "Lasers lose half as much damage over distance. At maximum range they retain 75% damage.",
        "Beam Stabilization" => "Both halves of a laser burn hit the same location, even against moving targets.",
        "LRM Specialist" => "LRMs reach 10% farther and ignore the +1 indirect fire penalty. Spotters are still required.",
        "SRM Guidance" => "SRMs ignore janking. Target speed still affects accuracy.",
        "Ballistics Specialist" => "Autocannons take 20% less time to recharge between shots.",
        "Walking Fire" => "Each consecutive autocannon miss improves aim by 1, up to 3. Hitting or switching targets resets it.",
        "Fire for Effect" => "Gain +1 to hit with LRMs for each ally whose last attack was an LRM salvo against your target, up to +3.",
        "Capacitor Banks" => "After a PPC spends 5 seconds fully charged, its next attack deals 25% more damage. A miss spends the charge.",
        "EMP Blast" => "PPC interference halves the target’s sensor range for 5 seconds.",
        "Incendiary Compounds" => "Flamer hits add 1 heat per second for 3 seconds. Further hits refresh the duration.",
        "Explosive Rounds" => "Machine guns deal double damage to internal structure, including damage that gets through the last of a location’s armor.",
        "Ammo Conservation" => "Each ammo-consuming attack has a 50% chance to spend no ammo. A missile salvo counts as one attack.",
        "Concentrated Fire" => "If any surviving location has exposed structure on the side facing you, hits on armored locations reroll their location once. The second roll stands.",
        "Snap Shot" => "When you assign a new target, the next shot against it ignores shooter movement penalties. Switching back to a previous target grants the bonus again.",
        "Weapons Integration" => "A coordinated firing mode would stagger launches so shots with different travel times arrive together. The combined impact could force a knockdown check that widely spaced hits would miss.",

        // Maintenance
        "Battlefield Recovery" => "You could claim damaged equipment as salvage even when it needs work. Taking a rare part would save a market search, but you would still need to repair it before use.",
        "Wreck Reclamation" => "Claim a destroyed mech if its head and at least one side torso survive. Its first full repair costs an extra 10,000 C-bills per ton.",
        "Cannibalization" => "The workshop could combine two identical destroyed components into one working spare. A pair of wrecked parts could get a mech back in service without a trip to market.",
        "Field Repairs" => "The crew could get a damaged system working for one deployment. The original damage would remain on the repair list when the mech returns.",
        "Parallel Maintenance" => "The crew could repair and refit the same mech at the same time. You could use the time spent rebuilding an arm to change the mech’s loadout.",
        "Assembly Line" => "Consecutive repair or refit orders for the same chassis take 50% less time, rounded down to at least one day.",
        "Battlefield Appraisal" => "Hover over a salvage option to see its market value. Whole mechs show the price of a new mech of that model.",
        "Component Recovery" => "Recover the most valuable working item from each newly lost arm or leg into company storage.",
        "Jury-Rigging" => "The crew could improvise a temporary substitute for a missing part. You could deploy sooner if you are willing to accept the substitute’s performance drawback.",
        "Mobile Workshop" => "During travel, the crew could handle limited maintenance outside the four regular repair bays. Smaller jobs could move ahead even when major repairs occupy every bay.",
        "Preventative Maintenance" => "Each mech ignores the first critical hit to each location in every battle. Later critical hits to that location take effect normally.",
        "Parts Broker" => "You could leave a standing order for a missing component. The company would buy it automatically on visiting a market that stocks it, so you would need cash on hand.",
        "Salvage Bundling" => "One salvage pick claims up to three matching heat sinks or jump jets, even across wrecks.",
        "Modular Refits" => "You could save a completed loadout as a refit package. Returning to that configuration would take less time after a temporary change for a particular mission.",
        "Scrapyard Engineer" => "The crew could strip scrap from wrecks that yield no usable salvage. You could spend the scrap on structural repairs to save C-bills.",

        // Medical
        "Trauma Surgery" => "Pilots have a 50% chance of surviving a cockpit critical with a 40-day injury. Head loss remains fatal.",
        "Ejection Specialist" => "Ordered ejections have a 50% chance of avoiding injury. Automatic and panic ejections still cause injury.",
        "Intensive Care" => "You could give one injured pilot priority treatment to bring them back sooner. Other injured pilots would recover more slowly while the team focuses on that patient.",
        "Rehabilitation" => "Injuries heal concurrently. Only the longest recovery time counts.",
        "Combat Medicine" => "The first injury each battle adds no stress to nerve checks. Recovery time still applies.",
        "Flight Surgeon" => "You could clear an injured pilot for duty before they fully recover. They would deploy with temporary skill penalties and risk making the injury worse.",
        "Psychological Conditioning" => "Panicked pilots who hold their nerve against a break immediately drop to Stressed.",
        "Crisis Intervention" => "Once per battle, you could order an immediate intervention to calm one pilot. Using it early would leave no second intervention if another pilot panics later.",
        "Buddy System" => "Nerve checks improve by 1 within 200 metres of an active lancemate. Both pilots must be returning to this lance.",
        "Survivor's Grit" => "Surviving mech destruction guarantees one Grit success, subject to the usual skill and mission limits.",
        "Rescue Coordinator" => "Move an active friendly mech within 100 metres of an ejected pilot to halve recovery time.",
        "Convalescent Training" => "Injured pilots can attend Classroom Instruction if the training specialist provides it.",
        "Medical Exchange" => "You could arrange treatment for injured company personnel by returning captured enemy pilots. You would give up the ransom in exchange for medical care.",
        "Second Chance" => "Once per quarter, you could pay for an emergency procedure otherwise unavailable to a critically injured pilot. Funding it for one patient would use up the option for the rest of that quarter.",

        // Negotiation
        "Read the Room" => "See remaining patience and the chance of acceptance as you adjust a contract proposal.",
        "Counteroffer" => "After a refusal, the negotiator can suggest a guaranteed trade. Submit it to spend another round.",
        "Last Word" => "Make one last proposal after patience runs out. Only even trades and concessions can succeed.",
        "Cooling-Off Period" => "Keep the first reachable open negotiation overnight. Each offer can be protected once.",
        "Right of First Refusal" => "You could reserve a contract for several days so another company cannot take it. That would give you time to finish repairs before accepting the job.",
        "Advance Payment" => "You could negotiate to receive part of the contract fee up front and spend it on preparations. You would owe that money back if you abandon the contract.",
        "Salvage Futures" => "You could carry unused salvage picks into a future contract with the same employer. A poor haul today could leave you more picks when a valuable wreck turns up later.",
        "Salvage Buyout" => "After battle, you could pay C-bills for extra salvage picks without hurting your reputation. You could wait to see the haul before deciding whether the extra picks are worth buying.",
        "Recovery Rights" => "You could give up other contract benefits to secure salvage rights to a specific enemy chassis in advance. You would still need to leave that mech in salvageable condition.",
        "Damage Waiver" => "You could trade part of your fee for insurance that covers damage your mechs already have when they deploy. The trade would be worth considering if repairs are still pending on mission day.",
        "Intelligence Network" => "Hover over opposition groups in the mission briefing to see their exact unit composition.",
        "Discretion" => "You could take a smaller fee to keep the opposing faction from learning who carried out the mission. This would let you protect a relationship you expect to need later.",
        "Goodwill Ambassador" => "You could release captured pilots to improve relations with their faction. You would give up the ransom in the hope of securing better opportunities with that faction.",
        "Back Channels" => "One in four new offers can consider factions that normally refuse to hire you.",
        "Retainer" => "Finishing a mission could lead to another job with the same employer on the terms you already negotiated. A favourable salvage deal could pay off across both missions.",
        "Performance Clauses" => "You could negotiate optional objectives for extra pay. For example, a bonus for bringing every mech home would give you a reason to pull a damaged mech out early.",
        "Extraction Clause" => "You could negotiate partial pay and a smaller failure penalty for withdrawing after making progress on the objective. This would make it less costly to cut your losses if the fight turns against you.",
        "Procurement Contracts" => "You could accept equipment or a chassis from the employer’s inventory in place of cash. This could secure something scarce locally while leaving less money for payroll.",

        // Training
        "Mentorship" => "Junior pilots can share one skill success from their highest-ranking surviving lancemate of Sergeant rank or higher.",
        "Classroom Instruction" => "Every 30 days, healthy reserve pilots gain one success in their weakest skill below Regular.",
        "Simulator Access" => "During travel, you could assign a reserve pilot a specific skill to practise. A long trip could help a promising gunner work on weak Piloting before their next deployment.",
        "Specialized Curriculum" => "You could choose a skill for each pilot to favour in their post-mission growth check. That skill would have a better chance of advancing, though the result would still depend on the roll.",
        "After-Action Review" => "You could select a significant event from the last battle for a training session. The pilots involved would get a chance to learn from that particular encounter.",
        "Learning from Failure" => "Missing a shot, failing Piloting or breaking nerve grants an extra check per affected skill, once per mission.",
        "Cross-Training" => "Redirect checks on Legendary skills to skills that can still improve.",
        "Chassis Familiarity" => "Returning to the same mech improves Piloting by one level for this battle, up to Legendary.",
        "Lance Cohesion" => "Returning pilots gain one Sensors level, up to Legendary, while another returning lancemate remains active.",
        "Talent Scout" => "You could identify promising recruits in nearby systems before travelling there. That would help you plan a hiring trip around the pilots you need.",
        "Headhunter" => "You could specify a combination of skills you need in a pilot. Suitable candidates would contact the company as they become available.",
        "Raw Potential" => "You could spot recruits who develop unusually quickly despite modest starting skills. A weaker candidate today might become a stronger long-term hire with enough deployments.",
        "Veteran Network" => "Defeat a heavier force to attract a Sergeant if a local hiring slot is open.",
        "Cadet Program" => "You could hire inexpensive cadets and train them for future vacancies. They would need to finish training before they could fill a seat in a deployed lance.",
        "Field Promotion" => "An exceptional battlefield achievement could unlock a permanent ability for the pilot who earned it. The pilot would carry that benefit into future missions even after changing mechs.",
        "School of Hard Knocks" => "Pilots who survive a failed mission get a second skill lottery draw.",

        // Logistics
        "Wholesale Agreements" => "Buy two or more identical items in one order or refit for 10% off those items.",
        "Consignment Sales" => "You could leave equipment on a planet for sale and collect payment when a buyer appears. The company could move on, but the proceeds would be unavailable until the sale closes.",
        "Emergency Credit" => "You could borrow against the payout of a contract you have already accepted. That would give you cash for urgent repairs now and leave less of the fee to spend later.",
        "Speculator" => "Gold market rows flag expected sellouts tomorrow, assuming no further purchases today.",
        "Surplus Dealer" => "You could shop for used and damaged equipment in additional markets. When weighing a damaged part against a new one, you would need to account for repair costs and time.",
        "Warehouse Network" => "You could reserve equipment at a distant market for later collection. The stock would be waiting when you arrive, but you would still need to make the trip.",
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, "Unknown specialist skill.")
    };
}
