# Viper (VPR)

> The original action-by-action table and gap list below describe the pre-overhaul baseline. See the [current coverage overview](README.md) for implemented mechanics and remaining boundaries.

_✅ works · ⚠️ partial · ❌ not simulated · ➖ nothing to simulate (pure damage/heal/mitigation, or a native game button-swap)._

## Actions
| Action | ID | Status | Note |
|--------|----|:------:|------|
| Steel Fangs | 34606 | ✅ | Honed Reavers; clears Honed Steel |
| Hunter's Sting | 34608 | ✅ | Hunter's Instinct |
| Reaving Fangs | 34607 | ✅ | Honed Steel; clears Honed Reavers |
| Writhing Snap | 34632 | ➖ | Ranged filler |
| Swiftskin's Sting | 34609 | ✅ | Swiftscaled |
| Steel Maw | 34614 | ✅ | Honed Reavers (AoE) |
| Flanksting Strike | 34610 | ✅ | +10 SO; grants Hindstung, consumes Flankstung |
| Flanksbane Fang | 34611 | ✅ | +10 SO; grants Hindsbane, consumes Flanksbane |
| Hindsting Strike | 34612 | ✅ | +10 SO; grants Flanksbane, consumes Hindstung |
| Hindsbane Fang | 34613 | ✅ | +10 SO; grants Flankstung, consumes Hindsbane |
| Reaving Maw | 34615 | ✅ | Honed Steel (AoE) |
| Slither | 34646 | ➖ | Native gap-closer/charges |
| Hunter's Bite | 34616 | ✅ | Hunter's Instinct (AoE) |
| Swiftskin's Bite | 34617 | ✅ | Swiftscaled (AoE) |
| Jagged Maw | 34618 | ✅ | +10 SO; grants Grimskin's, consumes Grimhunter's |
| Bloodied Maw | 34619 | ✅ | +10 SO; grants Grimhunter's, consumes Grimskin's |
| Serpent's Tail | 35920 | ✅ | Swap → Death Rattle / Last Lash / Legacy, driven by SerpentComboState (handler), one press each |
| Death Rattle | 34634 | ➖ | Pure-damage oGCD; combo-state clear handled |
| Last Lash | 34635 | ➖ | Pure-damage AoE oGCD; combo-state clear handled |
| Vicewinder | 34620 | ✅ | +1 Rattling Coil; opens both coils once each; ends the coil venoms |
| Hunter's Coil | 34621 | ✅ | +5 SO; Hunter's Instinct; Hunter's Venom (ends Swiftskin's); two Bites follow; the second coil closes the window |
| Swiftskin's Coil | 34622 | ✅ | +5 SO; Swiftscaled; Swiftskin's Venom (ends Hunter's); two Bites follow; the second coil closes the window |
| Vicepit | 34623 | ✅ | +1 Rattling Coil (AoE); opens both dens once each |
| Hunter's Den | 34624 | ✅ | +5 SO; Hunter's Instinct; Fellhunter's Venom; two Threshes follow; the second den closes the window |
| Swiftskin's Den | 34625 | ✅ | +5 SO; Swiftscaled; Fellskin's Venom; two Threshes follow; the second den closes the window |
| Twinfang | 35921 | ✅ | Swap → Bite/Thresh, driven by DreadCombo (handler); Uncoiled route via Poised status |
| Twinblood | 35922 | ✅ | Swap → Bite/Thresh, driven by DreadCombo (handler) |
| Twinfang Bite | 34636 | ✅ | One of the coil's two Bites; first with Hunter's Venom hands over Swiftskin's Venom, otherwise ends both |
| Twinblood Bite | 34637 | ✅ | One of the coil's two Bites; first with Swiftskin's Venom hands over Hunter's Venom, otherwise ends both |
| Twinfang Thresh | 34638 | ✅ | One of the den's two Threshes; first with Fellhunter's Venom hands over Fellskin's Venom, otherwise ends both |
| Twinblood Thresh | 34639 | ✅ | One of the den's two Threshes; first with Fellskin's Venom hands over Fellhunter's Venom, otherwise ends both |
| Uncoiled Fury | 34633 | ✅ | Poised for Twinfang; −1 Rattling Coil (cost 87); two Uncoiled follow-ups |
| Serpent's Ire | 34647 | ✅ | +1 Rattling Coil; Ready to Reawaken |
| Reawaken | 34626 | ✅ | +5 Anguine Tribute; Reawakened; −50 SO, free under Ready to Reawaken; steps DreadCombo through the Generations |
| First Generation | 34627 | ✅ | Arms First Legacy (handler); −1 Anguine Tribute (cost 89) |
| Second Generation | 34628 | ✅ | Arms Second Legacy; −1 Anguine Tribute (cost 89) |
| Third Generation | 34629 | ✅ | Arms Third Legacy; −1 Anguine Tribute (cost 89) |
| Fourth Generation | 34630 | ✅ | Arms Fourth Legacy; −1 Anguine Tribute (cost 89) |
| Uncoiled Twinfang | 34644 | ✅ | First with Poised for Twinfang hands over Poised for Twinblood, otherwise ends both |
| Uncoiled Twinblood | 34645 | ✅ | First with Poised for Twinblood hands over Poised for Twinfang, otherwise ends both |
| Ouroboros | 34631 | ✅ | Expires Reawakened; −1 Anguine Tribute (cost 90) |
| First Legacy | 34640 | ➖ | Pure-damage oGCD; combo-state clear handled |
| Second Legacy | 34641 | ➖ | Pure-damage oGCD |
| Third Legacy | 34642 | ➖ | Pure-damage oGCD |
| Fourth Legacy | 34643 | ➖ | Pure-damage oGCD |

## Traits
All potency, native button-swaps, or gauge-max traits already reflected in gauge Max → no ⚠️/❌.

## Role actions
Second Wind, Leg Sweep, Bloodbath, Feint, Arm's Length, True North — all ➖.

## Not simulated
- **Last Lash press count unconfirmed.** Death Rattle and the Legacy finishers are one press each, as retail writes them; Last Lash is written the same way, unobserved.
