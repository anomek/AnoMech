# Summoner (SMN)

- Main summon cycle: Bahamut at 70, Bahamut/Phoenix at 80–90, Solar/Bahamut/Solar/Phoenix at 100. Active and next phases are independent; the 15-second window grants the unlocked elemental Arcanum.
- Each elemental summon spends its own gem; Ifrit has two attunement casts, Titan/Garuda four, with a 30-second timer. Elemental favors unlock at 86. Crimson Strike Ready (4403) remains until used or the next summon.
- Energy Drain/Siphon refill two Aetherflow stacks, synchronized with status 304. Fester/Painflare/Necrotize spend one. Further Ruin unlocks at 62. Spell and elemental costs use the shared MP handler.
- Carbuncle starts summoned by default. Elemental and demi actors use the simulated world, including arrival attacks, auto attacks and Enkindle. Carbuncle returns after the summon window; Radiant Aegis uses the existing survival threshold and is gated by Carbuncle availability.
- Searing Light grants party status; Ruby's Glimmer unlocks at 96 and Refulgent Lux at 100. Phoenix applies Everlasting Flight; Rekindle triggers Undying Flame at expiry. Slipstream's windstorm uses the target position. Numeric damage/healing and HP-threshold Rekindle are not simulated.
- Job Settings seeds MP, Aetherflow, carbuncle, current/next demi, Arcanum, attunement, relevant buffs and cooldowns. Invalid synced or contradictory starting state is normalized.
- Native adjustments are limited to the active simulated phase: refuse unavailable pet/summon actions during lockout, suppress unavailable elemental highlights, route demi spell/Flow/Enkindle replacements, and populate the demi countdown HUD. Other native behavior is preserved; the HUD signature is client-version dependent. Stateful simulated actors are Local/Host only.
