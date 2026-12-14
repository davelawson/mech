# Contract negotiation

**Status:** confirmed December 1, 2026. How the phone presents it is in [Mission offers](campaign/missions.md#mission-offers). The numbers live in `NegotiationTuning`.

This document defines the rules of contract negotiation: what can be negotiated, how the employer answers, and how a negotiation ends. It leaves out implementation and presentation, except for what the player is allowed to know. Any change to the negotiation rules is recorded here.

## Overview

Every contract is accepted at the end of a **negotiation**. The offer's initial terms are the first **standing terms**. In each **negotiation round** the leader submits a **proposal**, a change to the standing terms, and the employer accepts or refuses it. Either way the result is the standing terms for the next round. Every round uses up some of the employer's **patience**.

A negotiation ends when the leader:

- **accepts** the standing terms, which is possible at any time, including before the first proposal; or
- **walks away**.

When the employer's patience is exhausted, only Last Word allows another proposal.

In co-op, only the leader negotiates. The other players can follow the negotiation but cannot act in it.

## Terms

A proposal can change three terms of an offer, up or down, in any combination:

| Term | Step | Lower bound | Upper bound |
| --- | --- | --- | --- |
| Payment | 10,000 C-bills | 0 | none |
| Insurance limit | 10,000 C-bills | 0 | none |
| Salvage picks | 1 pick | 0 | none |

A changed payment or insurance limit must be a multiple of 10,000 C-bills. Offers are posted in steps of 1,000 C-bills, so a term the proposal leaves unchanged keeps its posted value: an offer paying 292,000 can propose 290,000 or 300,000, or leave the payment at 292,000 while changing something else.

The location, opposition, expiry date (the deadline once accepted), contract kind, employer and opponent are fixed.

Salvage picks have no upper bound. A battle can leave fewer items on the field than the contract allows, and the picks left over go unused. The existing rule for taking up to 6 picks over the allotment, at a reputation cost (see [Salvage and insurance](campaign/settlement.md#salvage-and-insurance)), applies on top of the negotiated allotment.

### Value of a set of terms

Every set of terms has a **value** in C-bills, at the same rates that offer generation uses to split its budget:

> value = payment + insurance limit + 50,000 × salvage picks

The insurance limit is counted at face value, even though insurance pays only the cost of the damage, up to that limit.

## Quantities

All patience quantities are in percentage points.

| Symbol | Name | Definition |
| --- | --- | --- |
| P-I | Initial patience | 100 + the employer's reputation. Pirates, who hold no reputation, use 100. |
| P-0 | Standing value | The value of the standing terms at the start of the round. |
| P-P | Proposal value | The value of the proposal. |
| P-D | Demand | (P-P − P-0) ÷ the value of the offer's initial terms, as a percentage. |
| P-R | Round cost | 3 × the round number: 3 in the first round, 6 in the second, 9 in the third, and so on. |

P-I uses the exact reputation, which is stored in tenths: reputation +24.5 gives P-I 124.5. P-I is fixed when the first proposal is submitted. Reputation cannot change while a negotiation is open (see [Several offers](#several-offers)).

A Hated employer posts no offers, so the lowest P-I a negotiation can start with is 41, at reputation −59. The highest is 200, at +100.

P-D is always measured against the offer's **initial** value, not the standing value. A demand worth half the initial terms costs the same whether or not earlier proposals were accepted. The initial value is never 0, because offer generation always gives at least 40% of the budget to payment.

After *n* rounds, the round costs add up to 1.5 × *n* × (*n* + 1): 18 after three rounds and 45 after five.

## A negotiation round

1. **Proposal.** The leader submits a proposal that differs from the standing terms. A proposal can be submitted only while remaining patience is above 0.
2. **Review.** The employer reviews it:
   - If P-D ≤ 0, the proposal is a **concession** and is always accepted.
   - If P-D > 0, the proposal is refused with probability P-D ÷ the remaining patience at the start of the round (before this round's costs), capped at 100%. A demand at least as large as the remaining patience is always refused.
3. **Result.** If the proposal is accepted, it becomes the standing terms. If it is refused, the standing terms are unchanged. The employer never makes a counter-offer.
4. **Cost.** After the review, whatever the result, remaining patience falls by P-R plus P-D when P-D is positive. A concession costs only P-R and never gives patience back.

Patience can fall to 0 or below. It never recovers.

The refusal roll follows the saved campaign state, like offer generation. Reloading a save and submitting the same proposal gives the same answer.

A proposal that mixes gains and losses is judged only on its net value. For example, adding 100,000 C-bills of payment while giving up two salvage picks has a P-D of 0, so it is a concession.

## Exhaustion

When remaining patience is 0 or less after a round, the employer's patience is **exhausted**. Last Word permits one final proposal per offer. Concessions and even trades are certain at zero patience. Further demands fail. The leader either accepts the standing terms or walks away. The round that exhausts patience is still settled normally, so its proposal can still have been accepted.

## Walking away

When the leader walks away, the offer stays on the mission offer board but can no longer be accepted or negotiated. It leaves the board through the board's usual daily removals (taken by another company, or out of reach by its expiry date) and refill, like any other offer.

## Several offers

A negotiation is **open** from its first proposal until it is accepted or ended. An offer that has only been viewed has no open negotiation.

- **Pausing.** The leader can leave an open negotiation and return to it later the same day. Its standing terms, remaining patience and round number are kept with the offer and saved with the campaign.
- **The day ends.** A date change normally ends open negotiations. Cooling-Off Period protects the first eligible negotiation in board order for one night, including from daily removal. It must remain reachable and cannot be protected twice. This includes waiting, travel, deployment and anything else that moves the date. The leader is warned before the date changes.
- **Accepting one offer** ends every other open negotiation as if the leader had walked away. Offers with no open negotiation are not affected.
- **Several at once.** The leader can have any number of negotiations open at once, each with its own patience.
- **An active contract.** While the force holds a contract, the leader can neither negotiate nor accept another offer. The active contract must be abandoned first. Since negotiations can only be open while no contract is held, and reputation changes only when a mission is settled, reputation never changes during an open negotiation.

## Reputation

Negotiating never changes reputation. Large demands, refusals, exhausting the employer's patience and walking away all leave it unchanged.

## What the player knows

The player always knows the standing terms, the offer's initial terms, and the result of each review. Normally the panel describes patience, acceptance and cost in bands. Read the Room shows remaining patience and the acceptance percentage. Counteroffer may prefill a guaranteed trade after a refusal. The leader must still propose it. The campaign saves the suggestion, overnight protection used and Last Word use.

**Remaining patience**

| Remaining patience | Described as |
| --- | --- |
| 150 or more | Eager |
| 100 to under 150 | Accommodating |
| 60 to under 100 | Receptive |
| 30 to under 60 | Guarded |
| 10 to under 30 | Strained |
| over 0, under 10 | At the limit |
| 0 or less | Exhausted |

**Refusal chance**, described as how likely the proposal is to be accepted

| Refusal chance | Described as |
| --- | --- |
| 0% (a concession) | Certain |
| over 0% to 15% | Very likely |
| over 15% to 35% | Likely |
| over 35% to 60% | Uncertain |
| over 60% to 85% | Unlikely |
| over 85%, under 100% | Very unlikely |
| 100% | Will be refused |

**Patience cost** (P-R plus any positive P-D), as a share of the patience remaining before the round

| Share of remaining patience | Described as |
| --- | --- |
| under 10% | Negligible |
| 10% to under 25% | Minor |
| 25% to under 50% | Significant |
| 50% to under 75% | Heavy |
| 75% to under 100% | Severe |
| 100% or more | Exhausts patience |

Reputation is shown exactly elsewhere, so a player who knows these rules could work out the exact figures. The bands limit only what the negotiation itself reveals.

## Worked example

A Federated Suns offer pays 300,000 C-bills, with a 100,000 C-bill insurance limit and 4 salvage picks. Its initial value is 300,000 + 100,000 + 200,000 = **600,000**. The force's reputation with the Federated Suns is +20, so P-I is **120** (Accommodating).

| Round | Proposal | P-D | Refusal chance | Cost (P-R + P-D) | Result | Patience after |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Payment 360,000 (+60,000) | 10 | 10 ÷ 120 = 8.3% (Very likely) | 3 + 10 = 13 (Minor) | Accepted | 107 (Accommodating) |
| 2 | Salvage 6 (+100,000) | 16.7 | 16.7 ÷ 107 = 15.6% (Likely) | 6 + 16.7 = 22.7 (Minor) | Refused | 84.3 (Receptive) |
| 3 | Payment 400,000, insurance 60,000 (+40,000 − 40,000) | 0 | 0% (Certain) | 9 (Minor) | Accepted | 75.3 (Receptive) |

The leader then accepts the standing terms: 400,000 C-bills payment, a 60,000 C-bill insurance limit and 4 salvage picks. Any other open negotiations end as if the leader had walked away.
