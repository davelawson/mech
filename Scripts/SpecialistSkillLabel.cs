using Godot;

namespace Mech;

/// <summary>A single hover target on a specialist's Record tab.</summary>
internal partial class SpecialistSkillLabel : Label
{
    private readonly string _heading = "";

    public SpecialistSkillLabel() { }
    internal SpecialistSkillLabel(string skill, bool active)
    {
        _heading = active ? skill : $"{skill}  ·  Inactive";
        Text = $"• {Summary(skill)}";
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
        SystemsSkills.Restart => $"{skill} — Restart below {CombatRules.ColdStartHeat} heat.",
        SystemsSkills.Fusion => $"{skill} — Two observers reveal full details.",
        SystemsSkills.Braking => $"{skill} — Ready jets prevent a fall for {CombatRules.JumpBrakingHeat} heat.",
        SystemsSkills.Isolation => $"{skill} — Losing a limb stops excess damage.",
        _ => skill
    };

    internal static string Description(string skill) => skill switch
    {
        SystemsSkills.Cooling => $"Working heat sinks remove 10% more heat when the mech is cold. The bonus rises steadily to 20% at {CombatRules.HotHeat} heat and stays there as the mech gets hotter. The climate still affects how much heat the sinks can shed.",
        SystemsSkills.Restart => $"After a thermal shutdown, the mech restarts below {CombatRules.ColdStartHeat} heat instead of waiting until it drops below {CombatRules.WarmHeat}. It can move and fire sooner, but residual heat still slows it down and spoils its aim. Shutdown still occurs at {CombatRules.ShutdownHeat} heat.",
        SystemsSkills.Fusion => "When two friendly mechs each finish detecting the same enemy, you can inspect its armour, structure and equipment even at long range. If one observer loses contact, the remaining mech must be close enough to see those details on its own.",
        SystemsSkills.Braking => $"If a pilot fails a knockdown check on the ground, ready jump jets fire automatically to keep the mech upright. This adds {CombatRules.JumpBrakingHeat} heat and starts a {CombatRules.JumpRechargeSeconds}-second recharge. Until the jets recharge, the mech cannot jump or break another fall.",
        SystemsSkills.Isolation => "When a hit destroys an arm or leg, any excess damage from that hit stops at the limb. For example, if an arm has 2 structure left and takes 8 damage, the torso avoids the remaining 6. Later hits to the missing limb still transfer to the torso.",

        // Weapons
        "Laser Optics" => "Lasers would lose less damage as the distance to their target increases. This would let a mech stay farther from the enemy while still cutting through armour.",
        "Beam Stabilization" => "Both halves of a laser burn would strike the same location, even if the target moves. A burn that strips the last armour off an arm could then damage the structure underneath.",
        "LRM Specialist" => "Long-range missiles would reach farther and suffer a smaller accuracy penalty when firing indirectly. A support mech could stay behind cover while a lancemate spots targets for it.",
        "SRM Guidance" => "Short-range missiles would ignore the evasion bonus an enemy gains from janking. A fast target would still be hard to hit, even when it runs in a straight line.",
        "Ballistics Specialist" => "Autocannons would be ready to fire again sooner after each shot. That could give a gunner a second shot before a target slips behind cover.",
        "Walking Fire" => "Each consecutive miss with an autocannon would improve that gun’s accuracy against the same enemy. A hit or a change of target would reset the bonus.",
        "Fire for Effect" => "Friendly mechs firing LRMs at the same enemy would help each other correct their aim with successive volleys. Splitting their fire across several targets would give up that advantage.",
        "Capacitor Banks" => "An idle PPC would build up charge and deal extra damage on its next shot. A mech waiting in ambush could open with a stronger hit, but rapid follow-up shots would leave little time to charge.",
        "Electronic Warfare" => "A PPC hit would briefly stop the target from spotting for its allies. Hitting a scout could interrupt indirect fire from enemies relying on that scout for a target.",
        "Incendiary Compounds" => "A target would keep gaining heat briefly after a flamer stops hitting it. A mech already near its limit could shut down even after escaping the flames.",
        "Machine Gun Specialist" => "Machine guns would deal extra damage when they hit exposed internal structure. They would be most effective after heavier weapons have stripped away the armour.",
        "Ammo Discipline" => "You could reserve a mech’s last few volleys for priority targets. The crew would hold those rounds back when firing on lesser threats.",
        "Concentrated Fire" => "Follow-up hits would be more likely to land where the enemy’s armour has already been breached. This would give you a better chance of damaging internal components before opening another hole.",
        "Snap Shooting" => "A mech’s first shot at a newly identified enemy would ignore the penalty for the shooter’s movement. A running scout could take that shot without stopping, but later shots would face the usual penalty.",
        "Weapons Integration" => "A coordinated firing mode would stagger launches so shots with different travel times arrive together. The combined impact could force a knockdown check that widely spaced hits would miss.",

        // Maintenance
        "Battlefield Recovery" => "You could claim damaged equipment as salvage even when it needs work. Taking a rare part would save a market search, but you would still need to repair it before use.",
        "Wreck Reclamation" => "Some mechs with destroyed centre torsos would remain available as salvage. You could claim a rare chassis and rebuild it before putting it back into service.",
        "Cannibalization" => "The workshop could combine two identical destroyed components into one working spare. A pair of wrecked parts could get a mech back in service without a trip to market.",
        "Field Repairs" => "The crew could get a damaged system working for one deployment. The original damage would remain on the repair list when the mech returns.",
        "Parallel Maintenance" => "The crew could repair and refit the same mech at the same time. You could use the time spent rebuilding an arm to change the mech’s loadout.",
        "Assembly Line" => "Consecutive repair or refit jobs on the same chassis type would take less time. Grouping similar mechs together in the queue would get more work done before the next contract.",
        "Salvage Appraisal" => "Before battle, you could see which enemy mechs carry rare or valuable equipment. You could then decide which targets to disable with their valuable components intact.",
        "Component Recovery" => "Some equipment from a severed limb could be recovered after battle. Losing an arm might still leave you with its expensive components for the rebuild.",
        "Jury-Rigging" => "The crew could improvise a temporary substitute for a missing part. You could deploy sooner if you are willing to accept the substitute’s performance drawback.",
        "Mobile Workshop" => "During travel, the crew could handle limited maintenance outside the four regular repair bays. Smaller jobs could move ahead even when major repairs occupy every bay.",
        "Preventative Maintenance" => "The first critical hit to a fully serviced component would cause temporary damage. The component could still fail during the fight, but that damage would clear after battle.",
        "Parts Broker" => "You could leave a standing order for a missing component. The company would buy it automatically on visiting a market that stocks it, so you would need cash on hand.",
        "Salvage Bundling" => "One salvage pick could claim several identical small components. You could take a set of heat sinks or jump jets and save your remaining picks for larger items.",
        "Modular Refits" => "You could save a completed loadout as a refit package. Returning to that configuration would take less time after a temporary change for a particular mission.",
        "Scrapyard Engineer" => "The crew could strip scrap from wrecks that yield no usable salvage. You could spend the scrap on structural repairs to save C-bills.",

        // Medical
        "Trauma Surgery" => "A pilot could survive a cockpit critical that would otherwise kill them. Expect a long recovery before that pilot can return to the lance.",
        "Ejection Specialist" => "A pilot who ejects voluntarily before catastrophic damage could escape without injury. Leaving a doomed mech early could keep its pilot available for the next mission.",
        "Intensive Care" => "You could give one injured pilot priority treatment to bring them back sooner. Other injured pilots would recover more slowly while the team focuses on that patient.",
        "Rehabilitation" => "A pilot with several injuries could recover from them at the same time. Their total time away from duty would be shorter than the sum of the individual recovery times.",
        "Combat Medicine" => "A pilot’s first injury in a battle would add no stress. The injury would still need treatment, and further wounds could still push the pilot towards panic.",
        "Flight Surgeon" => "You could clear an injured pilot for duty before they fully recover. They would deploy with temporary skill penalties and risk making the injury worse.",
        "Psychological Conditioning" => "A panicked pilot who holds their nerve would immediately shed one level of stress. That breathing room could help them stay in the fight through the next setback.",
        "Crisis Intervention" => "Once per battle, you could order an immediate intervention to calm one pilot. Using it early would leave no second intervention if another pilot panics later.",
        "Buddy System" => "Pilots would recover from stress more readily near familiar lancemates. Keeping a shaken pilot close to old teammates could help them regain their composure.",
        "Survivor's Grit" => "A pilot who survives the destruction of their mech would earn a guaranteed success towards Grit advancement. That success would count towards development without guaranteeing a new skill level.",
        "Rescue Coordinator" => "Sending a friendly mech to an ejected pilot’s location during battle would shorten the pilot’s recovery. You would have to decide whether you can spare a mech from the fight.",
        "Convalescent Training" => "Injured pilots could attend classroom training while grounded. They could keep developing skills during recovery even though they cannot deploy.",
        "Medical Exchange" => "You could arrange treatment for injured company personnel by returning captured enemy pilots. You would give up the ransom in exchange for medical care.",
        "Second Chance" => "Once per quarter, you could pay for an emergency procedure otherwise unavailable to a critically injured pilot. Funding it for one patient would use up the option for the rest of that quarter.",

        // Negotiation
        "Read the Room" => "You could see exactly how much patience an employer has left and the odds of accepting your proposal. That would help you decide whether to ask for another salvage pick or take the current deal.",
        "Counteroffer" => "An employer who turns down your proposal might suggest terms they would accept. You could see what concessions would close the deal without having to guess.",
        "Last Word" => "You could submit one final proposal after the employer runs out of patience. It would be your last chance to soften a demand and save the deal.",
        "Cooling-Off Period" => "You could keep one negotiation open overnight without losing the offer. That would give you another day to check repairs or compare contracts before committing.",
        "Right of First Refusal" => "You could reserve a contract for several days so another company cannot take it. That would give you time to finish repairs before accepting the job.",
        "Advance Payment" => "You could negotiate to receive part of the contract fee up front and spend it on preparations. You would owe that money back if you abandon the contract.",
        "Salvage Futures" => "You could carry unused salvage picks into a future contract with the same employer. A poor haul today could leave you more picks when a valuable wreck turns up later.",
        "Salvage Buyout" => "After battle, you could pay C-bills for extra salvage picks without hurting your reputation. You could wait to see the haul before deciding whether the extra picks are worth buying.",
        "Recovery Rights" => "You could give up other contract benefits to secure salvage rights to a specific enemy chassis in advance. You would still need to leave that mech in salvageable condition.",
        "Damage Waiver" => "You could trade part of your fee for insurance that covers damage your mechs already have when they deploy. The trade would be worth considering if repairs are still pending on mission day.",
        "Intelligence Network" => "You could inspect the actual enemy force before accepting a contract. That would let you compare the opposition with your available lance before committing to the fight.",
        "Discretion" => "You could take a smaller fee to keep the opposing faction from learning who carried out the mission. This would let you protect a relationship you expect to need later.",
        "Goodwill Ambassador" => "You could release captured pilots to improve relations with their faction. You would give up the ransom in the hope of securing better opportunities with that faction.",
        "Back Channels" => "Factions that normally refuse to hire you might occasionally offer secret contracts. A poor relationship would still limit your choices, but it would no longer rule out every job.",
        "Retainer" => "Finishing a mission could lead to another job with the same employer on the terms you already negotiated. A favourable salvage deal could pay off across both missions.",
        "Performance Clauses" => "You could negotiate optional objectives for extra pay. For example, a bonus for bringing every mech home would give you a reason to pull a damaged mech out early.",
        "Extraction Clause" => "You could negotiate partial pay and a smaller failure penalty for withdrawing after making progress on the objective. This would make it less costly to cut your losses if the fight turns against you.",
        "Procurement Contracts" => "You could accept equipment or a chassis from the employer’s inventory in place of cash. This could secure something scarce locally while leaving less money for payroll.",

        // Training
        "Mentorship" => "A junior pilot could learn from a veteran’s successful skill checks when the pair deploy together. You could put a recruit alongside a veteran to give them practice on the same mission.",
        "Classroom Instruction" => "Reserve pilots could improve slowly without deploying, up to Regular proficiency. This would help prepare new hires for their first mission while experienced pilots take the field.",
        "Simulator Access" => "During travel, you could assign a reserve pilot a specific skill to practise. A long trip could help a promising gunner work on weak Piloting before their next deployment.",
        "Specialized Curriculum" => "You could choose a skill for each pilot to favour in their post-mission growth check. That skill would have a better chance of advancing, though the result would still depend on the roll.",
        "After-Action Review" => "You could select a significant event from the last battle for a training session. The pilots involved would get a chance to learn from that particular encounter.",
        "Learning from Failure" => "Missed shots, failed Piloting checks and broken nerve could all contribute to skill development. A struggling recruit could still gain experience on a bad day.",
        "Cross-Training" => "An advancement check that lands on a skill already at Legendary could go to another skill. An expert in one area could keep improving in areas where they still have room to grow.",
        "Chassis Familiarity" => "Repeated deployments in the same mech would build proficiency with its chassis. Keeping a pilot in a familiar design could be worth more than moving them into a new one.",
        "Lance Cohesion" => "Pilots who deploy together repeatedly would develop teamwork bonuses. Keeping that group together would preserve the benefits, giving you a reason to maintain a regular lineup.",
        "Talent Scout" => "You could identify promising recruits in nearby systems before travelling there. That would help you plan a hiring trip around the pilots you need.",
        "Headhunter" => "You could specify a combination of skills you need in a pilot. Suitable candidates would contact the company as they become available.",
        "Raw Potential" => "You could spot recruits who develop unusually quickly despite modest starting skills. A weaker candidate today might become a stronger long-term hire with enough deployments.",
        "Veteran Network" => "Major victories could attract experienced pilots who approach the company directly. A successful campaign could give you hiring options beyond the local listings.",
        "Cadet Program" => "You could hire inexpensive cadets and train them for future vacancies. They would need to finish training before they could fill a seat in a deployed lance.",
        "Field Promotion" => "An exceptional battlefield achievement could unlock a permanent ability for the pilot who earned it. The pilot would carry that benefit into future missions even after changing mechs.",
        "School of Hard Knocks" => "Every pilot who survives a defeat would get another chance to develop a skill. Withdrawing with your pilots alive could still help them prepare for the next fight.",

        // Logistics
        "Wholesale Agreements" => "Buying equipment in bulk would lower the cost per item. Stocking up on parts used by several mechs could save money if you can afford the larger purchase.",
        "Consignment Sales" => "You could leave equipment on a planet for sale and collect payment when a buyer appears. The company could move on, but the proceeds would be unavailable until the sale closes.",
        "Emergency Credit" => "You could borrow against the payout of a contract you have already accepted. That would give you cash for urgent repairs now and leave less of the fee to spend later.",
        "Speculator" => "You would get advance warning of upcoming market shortages. You could buy parts while they are still available or plan a detour to another supplier.",
        "Surplus Dealer" => "You could shop for used and damaged equipment in additional markets. When weighing a damaged part against a new one, you would need to account for repair costs and time.",
        "Warehouse Network" => "You could reserve equipment at a distant market for later collection. The stock would be waiting when you arrive, but you would still need to make the trip.",
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, "Unknown specialist skill.")
    };
}
