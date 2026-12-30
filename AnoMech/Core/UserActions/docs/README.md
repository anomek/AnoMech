# UserActions coverage - overview

`UserActions` resolves client-observable rotation and practice mechanics: job gauges,
resource spend/gain, combo progression, statuses, cooldowns, cast times and action
availability. Damage and healing potency simulation is not a goal. Mitigation and
barriers participate in the existing survival-threshold checks, not a numerical HP engine.

## Architecture

- `JobActions.cs` remains the data-driven table for scalar costs, procs, status grants,
  clears and combo conditions. Level-dependent limits and traits are applied at the synced level.
- `IUserActionHandler` implementations keep the state that needs a lifecycle: packed gauges,
  channels, summon actors and timed transitions. Shared mana, timed gauges, recasts, haste,
  targeting and shield helpers avoid repeating the same mechanics in each job.
- `CombatStartingRules` and `CombatStartingState` define job- and level-specific named
  starting presets. Job Settings is available for the jobs below at levels 70, 80, 90 and 100.
  Native action adjustment is preferred; bounded handler overrides are used for actions
  that demonstrably fail against simulated state.

## Expanded job coverage

| Job | Implemented practice mechanics |
|---|---|
| WAR | Level-aware Beast and free spends; burst procs, defensive effects, Equilibrium regen, Shake It Off. |
| PLD | Oath, Divine Might/Requiescat consumption, Confiteor route, mitigation, Passage of Arms channel. |
| RPR | Soul/Shroud, Sacrifice, Enshroud and follow-up spends, Death's Design and Hellsgate. |
| MCH | Heat/Battery, proc and free-spend rules, Rook/Queen lifecycle and finishers, Flamethrower, mitigation. |
| VPR | Synced coil/tribute limits, basic and Reawaken progression, twin and tail windows. |
| BLM | Elemental stance, Enochian, Polyglot, Paradox, Astral Soul, MP, Ley Lines location/charges/haste. |
| WHM | Lilies, Blood Lily, MP, Presence of Mind, ground effects and manual/natural Lilybell detonation. |
| SGE | Gall/Sting, MP, Eukrasia, Kardia, owned shields, Pepsis and layered barriers; optional Unlimited Toxikon. |
| BRD | Songs, Repertoire, Soul Voice, Coda, Paeon haste, Ballad refunds, Barrage and Hawk's Eye consumption. |
| SCH | Flow, MP, Faerie Gauge, Eos/Seraph, pet orders and range, Union, Recitation, Soil and shields. |
| AST | Cards, MP, Lightspeed, Earthly Star, timed releases and Collective Unconscious. |
| SMN | MP, gems, attunement, elemental/demi actors and cycles, pet lockouts, native demi HUD and actions. |
| DNC | Dance sequence, proc priority, partner and Esprit, delayed party effects, Improvisation and finish barrier. |

## Boundaries and remaining work

- Numerical damage, healing, lifesteal, full Cover redirection and a general HP/absorption engine are out of scope.
  Addersting is generated from eligible owned shields spent by survival-threshold checks; this does not
  capture every kind of shield break. Unlimited Toxikon is opt-in and defaults off.
- Party-owned actors and timed effects are resolved in the existing authoritative world (Local/Host).
  Full peer-owned stateful effects and multiplayer visual parity are not established. No relay schema changes.
- Dancer passive-bot Esprit is an explicit approximation, not a measured retail generation rate.
  Existing native pet hotbar availability is required for Scholar Place/Heel: summon Eos in the actual game first.
- The small Army's Paeon GCD difference observed across sync levels was deferred.
  No additional BLM-specific tincture implementation or unsupported native highlight override is introduced.
- The other jobs (DRG, DRK, GNB, MNK, NIN, PCT, RDM, SAM) retain their existing coverage; this change is not an overhaul of them.
  Their per-job documents describe the earlier implementation and are not a new verification of every action.
- Older action-by-action tables for the expanded jobs are retained as a historical baseline, not current gap lists;
  this overview and the revised SMN/DNC notes supersede conflicting entries. Automated tests exercise headless
  mechanics and packets; native UI, movement, animations, and VFX require in-client validation.

## Earlier coverage outside this change

The following notes are retained from the pre-overhaul overview; these jobs were not
re-assessed in this change.

| Job | Previously recorded gaps |
|---|---|
| DRG | None listed. |
| GNB | Bloodfest temporary cartridge capacity of six not modeled. |
| PCT | Rainbow Bright not granted. |
| RDM | Unbalanced-mana coupling. |
| SAM | Channeled Meditate resource build; Hagakure Kenki. |
| DRK | Blood Weapon Blood generation; Dark Arts gauge flag. |
| MNK | Chakra from crits and party actions. |
| NIN | Spent mudra highlighting in Ten Chi Jin. |

The existing Red Mage Dualcast cast-time fallback and Ninja mudra sequence/action-id
fallback remain in place. The native gauge encodings for jobs outside this change have
not been revalidated.
