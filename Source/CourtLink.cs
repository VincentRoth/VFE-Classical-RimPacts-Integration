using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using VFEC.Senators;

namespace VFEC_RimPactsIntegration
{
    // Level 2 of the plan: the senators of a Republic (5) and the court of its RimPacts faction (4 "patrons":
    // chancellor, marshal, steward, leader) are linked in both directions.
    //
    //  VFEC -> RimPacts : the number n of favored senators makes patrons "back you" (favor floor of 60),
    //                     in order: n>=1 chancellor, n>=2 marshal, n>=3 steward, n>=5 leader.
    //  RimPacts -> VFEC : the best patron that does NOT back you yet (the one you are courting) acts on the first
    //                     unfavored senator: favor >=40 re-opens bribing, >=60 lowers the bribe count by one
    //                     (each once per senator), >=80 wins the senator over (the patron spends 40 favor).
    //                     The court can only bring the senators up to 4: the 5th one, which makes the Republic
    //                     permanent, stays a VFEC deed (quest or bribe).
    public static class CourtLink
    {
        public static int TierBribeReopens => IntegrationSettingsMod.Settings?.tierReopen ?? 40;
        public static int TierBribeCheaper => IntegrationSettingsMod.Settings?.tierCheaper ?? 60;
        public static int TierRally => IntegrationSettingsMod.Settings?.tierRally ?? 80;
        public static int RallySpend => IntegrationSettingsMod.Settings?.rallySpend ?? 40;
        public static bool CourtRallyEnabled => IntegrationSettingsMod.Settings?.courtRallyEnabled ?? true;
        public const int FloorFavor = 60;
        public const int MaxCourtRallyFrom = 3; // the court rallies while at most 3 senators are favored

        // Patron p backs you once at least PatronThreshold[p] senators are favored.
        private static readonly int[] PatronThreshold = { 1, 2, 3, 5 };

        private static GameComponent_RimPactsIntegration State =>
            Current.Game?.GetComponent<GameComponent_RimPactsIntegration>();

        public static int PatronCount => PatronThreshold.Length;

        // Number of favored senators from which the patron backs you.
        public static int Threshold(int patron) => PatronThreshold[patron];

        // The patron being courted: the best one among those that do not back you yet (n = favored senators).
        public static bool TryGetCourtedPatron(Faction faction, int n, out int patron, out int favor)
        {
            patron = -1;
            favor = -1;
            for (int p = 0; p < PatronThreshold.Length; p++)
            {
                if (n >= PatronThreshold[p]) continue;
                if (RimPactsBridge.TryGetPatronFavor(faction, p, out int f) && f > favor)
                {
                    favor = f;
                    patron = p;
                }
            }
            return patron >= 0;
        }

        // --- VFEC -> RimPacts ------------------------------------------------------------------------------

        public static void SyncFloors(Faction faction)
        {
            var state = State;
            if (state == null || faction == null) return;
            int n = VfecBridge.FavoredCount(faction);
            for (int patron = 0; patron < PatronThreshold.Length; patron++)
            {
                if (!RimPactsBridge.TryGetPatronFavor(faction, patron, out int favor)) continue;
                if (n >= PatronThreshold[patron])
                {
                    if (favor < FloorFavor)
                    {
                        RimPactsBridge.SetPatronFavor(faction, patron, FloorFavor);
                        state.SetLifted(faction, patron, true);
                    }
                    else if (favor > FloorFavor)
                    {
                        state.SetLifted(faction, patron, false); // the favor is now earned, not ours to take back
                    }
                }
                else if (state.IsLifted(faction, patron))
                {
                    // A senator was lost: the patron stops backing you, but keeps the favor just below the bonus.
                    if (favor >= FloorFavor) RimPactsBridge.SetPatronFavor(faction, patron, FloorFavor - 1);
                    state.SetLifted(faction, patron, false);
                }
            }
        }

        // --- RimPacts -> VFEC ------------------------------------------------------------------------------

        public static void SyncTiers(Faction faction)
        {
            var state = State;
            if (state == null || faction == null || VfecBridge.IsRallied(faction)) return;
            List<SenatorInfo> infos = VfecBridge.Infos(faction);
            if (infos == null) return;

            int targetIndex = infos.FindIndex(i => !i.Favored && i.Pawn != null && !i.Pawn.Dead);
            if (targetIndex < 0) return;
            SenatorInfo target = infos[targetIndex];
            int n = infos.Count(i => i.Favored);

            // The patron being courted: the best one among those that do not back you yet.
            if (!TryGetCourtedPatron(faction, n, out int bestPatron, out int bestFavor)) return;

            var tier = state.TierFor(faction, targetIndex, target.Pawn.thingIDNumber);

            if (bestFavor >= TierBribeReopens && !tier.reopened)
            {
                tier.reopened = true;
                if (!target.CanBribe)
                {
                    target.CanBribe = true;
                    Messages.Message("VFECRP_Msg_BribeReopened".Translate(faction.Name, target.Pawn.Name.ToStringFull),
                        MessageTypeDefOf.PositiveEvent, false);
                }
            }

            if (bestFavor >= TierBribeCheaper && !tier.cheaper)
            {
                tier.cheaper = true;
                if (VfecBridge.NumBribes > 0)
                {
                    VfecBridge.NumBribes--;
                    Messages.Message("VFECRP_Msg_BribeCheaper".Translate(faction.Name),
                        MessageTypeDefOf.PositiveEvent, false);
                }
            }

            if (CourtRallyEnabled && bestFavor >= TierRally && n <= MaxCourtRallyFrom)
            {
                string name = target.Pawn.Name.ToStringFull;
                if (VfecBridge.TryRally(faction, target))
                {
                    RimPactsBridge.SetPatronFavor(faction, bestPatron, bestFavor - RallySpend);
                    Messages.Message("VFECRP_Msg_CourtRally".Translate(faction.Name, name),
                        MessageTypeDefOf.PositiveEvent, false);
                    SyncFloors(faction); // n has grown: more patrons now back you
                }
            }
        }

        public static void PollAll()
        {
            foreach (Faction faction in VfecBridge.SenatorFactions())
            {
                try
                {
                    SyncFloors(faction);
                    SyncTiers(faction);
                }
                catch (Exception e)
                {
                    Log.Warning("[VFEC RimPacts] Court link failed for " + faction.Name + ": " + e);
                }
            }
        }
    }
}
