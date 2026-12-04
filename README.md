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
- RimWorld 1.6 or 1.7
- Harmony, Vanilla Factions Expanded - Classical, RimPacts - Diplomacy Overhaul

## Layout
```
About/ LoadFolders.xml Languages/English/Keyed/
1.6/Assemblies/ 1.7/Assemblies/ compiled DLL per game version
Lectern/1.6/ Lectern/1.7/       optional Lectern tab (DLL and its PanelDef) per game version
Source/                         VFEC_RimPactsIntegration.csproj (net472, 1.6) and Source/Lectern (optional tab)
Source/1.7/ Source/Lectern/1.7/ the same sources built for 1.7 (net10.0)
PLAN.md                         design plan (French), levels 1 and 2
New-Preview.ps1                 regenerates About/Preview.png (VFEC hero art + RimPacts preview)
```
Build the core first, then the tab (it references the core DLL). The tab also needs the Republic Lectern DLL of the same version (sibling folder `VFEClassical_RepublicLectern`).
- 1.7: `dotnet build -c Release Source\1.7`, then `dotnet build -c Release Source\Lectern\1.7`.
- 1.6: `dotnet build -c Release Source`, then `dotnet build -c Release Source\Lectern` (needs the 1.6 game assemblies in `RimWorldWin64_Data\Managed`, gone since the game moved to 1.7).

## Level 2: senators and the court (both ways)
Each Republic has 5 senators and, in RimPacts, a court of 4 "patrons": chancellor, marshal, trade minister and leader.
- **VFE Classical → RimPacts**: the more senators you win, the more patrons back you (favor raised to 60, the threshold of RimPacts' court bonuses): 1 senator = chancellor, 2 = marshal, 3 = trade minister, 5 = leader. A lost senator (before the Republic is rallied) takes the backing away again, without erasing the favor.
- **RimPacts → VFE Classical**: the patron you are courting (the best among those that do not back you yet) acts on the first senator you have not won. At favor 40, bribing that senator is possible again if a refusal had closed it; at 60, the bribe count goes down by one (price one step lower), once per senator; at 80, the senator is won over and the patron spends 40 favor. The court can bring you up to 4 senators; the 5th, which makes the Republic permanent, stays a VFE Classical deed (quest or bribe).
- A duplicate favor for a senator already won (for example a quest still running) is skipped; the quest keeps its other rewards and is never closed.

## Lectern tab (optional)
With the Republic Lectern mod active, a **Diplomacy** tab is added to the lectern window (read-only): for each Republic, its RimPacts pacts and trust, the 4 patrons of its court (favor bar, who backs you, who is being courted), the 5 senators (won or not, bribe possible, next senator for the court) and what the courted patron can do next. It lives in its own DLL (`Lectern/<version>/Assemblies/`, project `Source/Lectern`), loaded only when the Lectern mod is active, so this mod works without it.

## Options
Options > Mod settings > VFE Classical x RimPacts: the three favor thresholds (bribery reopens 40 / cheaper bribe 60 / senator won over 80, kept in order), a switch to turn court rallying off, the favor a patron spends per rally (default 40, 0 = no cooldown) and the starting trust of a rallied republic (default 60, raised once). The 4-senator limit of the court and the favor floor of 60 are fixed. Changes apply immediately, without a restart.
