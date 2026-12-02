using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimPacts;
using RimWorld;
using Verse;
using VFEC.Senators;

namespace VFEC_RimPactsIntegration
{
    // Level 1 of the plan: a rallied Republic becomes a real RimPacts ally (alliance + non-aggression + defense).
    // Patches are applied one by one; a missing anchor logs a warning and leaves the game untouched.
    [StaticConstructorOnStartup]
    public static class RimPactsIntegrationMod
    {
        public const string HarmonyId = "dibolic.vfec.rimpactsintegration";

        private static readonly Harmony Harm = new Harmony(HarmonyId);

        static RimPactsIntegrationMod()
        {
            TryPatch(AccessTools.Method(typeof(WorldComponent_Senators), "GainFavorOf", new[] { typeof(Pawn), typeof(Faction) }),
                prefix: nameof(GainFavorOf_Prefix), postfix: nameof(GainFavorOf_Postfix));
            TryPatch(AccessTools.Method(typeof(WorldComponent_RimPacts), "UnionTreatyLockReason", new[] { typeof(ActiveTreaty) }),
                postfix: nameof(TreatyLockReason_Postfix));
            TryPatch(AccessTools.Method(typeof(WorldComponent_RimPacts), "CanBreakAlliance", new[] { typeof(Faction) }),
                postfix: nameof(CanBreakAlliance_Postfix));
            Log.Message("[VFEC RimPacts] Loaded.");
        }

        private static void TryPatch(MethodBase original, string prefix = null, string postfix = null)
        {
            if (original == null)
            {
                Log.Warning("[VFEC RimPacts] Patch anchor not found (" + (prefix ?? postfix) + "): that part of the integration is disabled.");
                return;
            }
            try
            {
                Harm.Patch(original,
                    prefix: prefix == null ? null : new HarmonyMethod(typeof(RimPactsIntegrationMod), prefix),
                    postfix: postfix == null ? null : new HarmonyMethod(typeof(RimPactsIntegrationMod), postfix));
            }
            catch (Exception e)
            {
                Log.Warning("[VFEC RimPacts] Could not patch " + original.Name + ": " + e.Message);
            }
        }

        // --- Rallying: a senator was just won over ----------------------------------------------------------

        // Guard: VFEC has none, GainFavorOf run twice for the same senator would give the perk again and, if all
        // senators are favored, the +1000 goodwill, the final perk and the unification letter again. It can now
        // happen (court favor and a quest still running for the same senator): the second call is skipped, the
        // quest keeps its other rewards.
        public static bool GainFavorOf_Prefix(Pawn pawn, Faction faction, out bool __state)
        {
            __state = VfecBridge.IsRallied(faction);
            SenatorInfo info = VfecBridge.InfoFor(pawn, faction);
            if (info != null && info.Favored)
            {
                Log.Message("[VFEC RimPacts] Senator " + pawn.LabelShort + " is already favored: duplicate favor skipped.");
                return false;
            }
            return true;
        }

        public static void GainFavorOf_Postfix(Faction faction, bool __state)
        {
            try
            {
                // The last senator: the Republic becomes a real RimPacts ally.
                if (!__state && VfecBridge.IsRallied(faction))
                    RimPactsBridge.Provision(faction);
                // One more senator: the patrons that now back you.
                CourtLink.SyncFloors(faction);
            }
            catch (Exception e)
            {
                Log.Warning("[VFEC RimPacts] Could not sync " + faction?.Name + ": " + e);
            }
        }

        // --- The three pacts of a rallied Republic cannot be broken (VFEC forces the alliance anyway) ---------

        // UnionTreatyLockReason is RimPacts' own "this treaty is locked" hook: UI, BreakTreaty and the refused
        // aid call all go through it.
        public static void TreatyLockReason_Postfix(ActiveTreaty t, ref string __result)
        {
            if (__result == null && RimPactsBridge.IsLockedPact(t))
                __result = RimPactsBridge.LockedReason();
        }

        public static void CanBreakAlliance_Postfix(Faction f, ref AcceptanceReport __result)
        {
            if (__result.Accepted && VfecBridge.IsRallied(f))
                __result = RimPactsBridge.LockedReport();
        }
    }

    // Poll (every 2500 ticks, about 40 s): catch-up for saves made before the mod and for a RimPacts that was not
    // ready, then the court link (RimPacts actions raise favor at any moment, so it is polled).
    // Saved state: which favor floors are ours, and which bribe tiers were already granted per senator.
    public class GameComponent_RimPactsIntegration : GameComponent
    {
        public class TierRec
        {
            public int pawnId;
            public bool reopened;
            public bool cheaper;
        }

        private HashSet<string> lifted = new HashSet<string>();
        private Dictionary<string, TierRec> tiers = new Dictionary<string, TierRec>();

        public GameComponent_RimPactsIntegration(Game game) { }

        public bool IsLifted(Faction f, int patron) => lifted.Contains(f.loadID + ":" + patron);

        public void SetLifted(Faction f, int patron, bool value)
        {
            string key = f.loadID + ":" + patron;
            if (value) lifted.Add(key); else lifted.Remove(key);
        }

        // A new senator (the old one died before the Republic was rallied) starts again from zero.
        public TierRec TierFor(Faction f, int senatorIndex, int pawnId)
        {
            string key = f.loadID + ":" + senatorIndex;
            if (!tiers.TryGetValue(key, out TierRec rec) || rec.pawnId != pawnId)
                tiers[key] = rec = new TierRec { pawnId = pawnId };
            return rec;
        }

        public override void GameComponentTick()
        {
            if (Find.TickManager.TicksGame % 2500 != 100) return;
            try
            {
                foreach (Faction faction in VfecBridge.RalliedFactions())
                    RimPactsBridge.Provision(faction);
            }
            catch (Exception e)
            {
                Log.Warning("[VFEC RimPacts] Catch-up failed: " + e);
            }
            CourtLink.PollAll();
        }

        public override void ExposeData()
        {
            List<string> liftedList = Scribe.mode == LoadSaveMode.Saving ? lifted.ToList() : null;
            Scribe_Collections.Look(ref liftedList, "lifted", LookMode.Value);
            List<string> tierList = Scribe.mode == LoadSaveMode.Saving
                ? tiers.Select(kv => kv.Key + "|" + kv.Value.pawnId + "|" + (kv.Value.reopened ? 1 : 0) + "|" + (kv.Value.cheaper ? 1 : 0)).ToList()
                : null;
            Scribe_Collections.Look(ref tierList, "tiers", LookMode.Value);

            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            lifted = new HashSet<string>(liftedList ?? new List<string>());
            tiers = new Dictionary<string, TierRec>();
            foreach (string line in tierList ?? new List<string>())
            {
                string[] parts = line.Split('|');
                if (parts.Length == 4 && int.TryParse(parts[1], out int pawnId))
                    tiers[parts[0]] = new TierRec { pawnId = pawnId, reopened = parts[2] == "1", cheaper = parts[3] == "1" };
            }
        }
    }
}
