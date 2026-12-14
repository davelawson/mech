# Personnel

Presentation contract.

## Roster and initial draft interface

The office rolodex opens PERSONNEL over the office, showing one card with previous/next controls and a name index. The sections are Active pilots, In memoriam, Pilots for hire, Specialists and Specialists for hire. The tooltip shows how many specialist posts are filled. The desk count includes all healthy warriors, assigned or not, and updates after recovery. Injured pilots retain assignments; the deceased are unassigned and retained in memoriam.

**Specialists** lists occupied posts. **Specialists for hire** lists local candidates in orbit. The card heading shows the name above the [specialist grade](../campaign/personnel.md#company-officers). The record shows the portrait, post, quarterly pay and expertise list. Hover over a skill on either card to see how it works and when it helps. Systems cards also summarize each effect inline. Each unimplemented skill is marked Inactive on its row and tooltip, even on a card with working skills. Specialist cards omit pilot skills, voice controls and History. **Recruit** shows the upfront cost with the breakdown in its tooltip. An unavailable hire explains why, naming the incumbent for an occupied post. **Dismiss** asks for confirmation before vacating the post.

MechWarrior cards show name/callsign, Record and [History](../campaign/personnel.md#service-history) tabs (recruits have only Record). Record contains portrait, four skills, [voice](#voices), health/recovery date, assigned mech or Unassigned, Deployments, Kills and quarterly salary. Every settled mission counts as a deployment; a hit disabling/destroying an enemy counts as a kill. Both counts persist on memorial cards.

## Voices

Every MechWarrior has a voice, which they will speak in when they report in battle. The voices are 10 women's (Alloy, Aoede, Bella, Heart, Jessica, Kore, Nova, River, Sarah and Sky) and 8 men's (Adam, Echo, Eric, Fenrir, Liam, Michael, Onyx and Puck), rendered offline (see [Voice tools](../assets/voice-tools.md#voice-tools)). A generated MechWarrior is given one of their gender at random. Draft candidates and recruits keep the voice they were generated with, and enemy pilots have one too.

The rolodex Record tab shows the voice beside the skill bars: a **Voice** list, **Play**, **Apply** and **Reset**.

- The list names each voice (*Kore*, not `af_kore`), and holds only the voices that suit the MechWarrior's gender: a woman's card lists the 10 women's voices, a man's the 8 men's. The game never names a gender to the player; the list just holds those voices.

- Choosing a voice from the list, or pressing **Play**, plays that voice saying *Reporting for duty, sir!*. A new clip cuts off the one before.

- Choosing does not change the MechWarrior. **Apply** keeps the chosen voice and saves it with the campaign; **Reset** goes back to the MechWarrior's own. Both are disabled until the chosen voice differs. A voice chosen but not applied is dropped when the card is turned.

- Only an active MechWarrior's voice can change. A card for hire or in memoriam can play the voice, but its list is disabled and it has no Apply or Reset; the list's tooltip says why for a recruit. In co-op, a MechWarrior piloting a mech in another player's lance is that player's to change.

## Service history

Each company pilot retains dated career events, including in memoriam; dismissal removes the record. Only the rolodex History tab shows it, newest first, date plus one sentence, scrollable without filters/icons. Retain tab while flipping active/memorial cards; recruits have Record only.
