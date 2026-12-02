# VFE Classical – RimPacts Integration

Makes the Republics of Vanilla Factions Expanded - Classical real allies in RimPacts - Diplomacy Overhaul.

## Why
When you win over all the senators of a Republic, VFE Classical forces its goodwill to 100, its relation to Ally and locks it (Harmony postfixes on `Faction`). Nothing is stored: RimPacts only sees a declared ally when an alliance *treaty* exists, so the Republic gets no reinforcements, no call to arms and no place in the World War bloc.

## What it does (level 1)
- When the last senator of a Republic is won over, signs in RimPacts: **alliance + non-aggression + defense**, with no expiry and no auto-renew. No trade agreement, no right of passage.
- Raises the Republic's trust to 60 **once** (only if it is lower), then leaves it to RimPacts.
- The three pacts cannot be broken (RimPacts' own lock hooks, with a message), since VFE Classical keeps the alliance forced anyway.
- Catches up saves made before the mod: a Republic already rallied is provisioned within a minute of loading. Nothing is saved by this mod.
- If a patch anchor is not found (game or mod update), it logs `[VFEC RimPacts]` and leaves the game untouched.

## Requirements
- RimWorld 1.6
- Harmony, Vanilla Factions Expanded - Classical, RimPacts - Diplomacy Overhaul

## Layout
```
About/ LoadFolders.xml Languages/English/Keyed/
1.6/Assemblies/                 compiled DLL
Source/                         VFEC_RimPactsIntegration.csproj (net472), 3 files
PLAN.md                         design plan (French), levels 1 and 2
```
Build: `dotnet build -c Release` in `Source\` (output goes to `1.6\Assemblies\`).
