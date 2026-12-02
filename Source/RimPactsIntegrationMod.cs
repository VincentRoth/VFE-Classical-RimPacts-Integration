using System;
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

        // --- Rallying: the last senator was just won over ---------------------------------------------------

        public static void GainFavorOf_Prefix(Faction faction, out bool __state)
        {
            __state = VfecBridge.IsRallied(faction);
        }

        public static void GainFavorOf_Postfix(Faction faction, bool __state)
        {
            try
            {
                if (!__state && VfecBridge.IsRallied(faction))
                    RimPactsBridge.Provision(faction);
            }
            catch (Exception e)
            {
                Log.Warning("[VFEC RimPacts] Could not provision " + faction?.Name + ": " + e);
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

    // Catch-up for saves made before the mod (a Republic already rallied) and for a RimPacts that was not ready
    // when the Republic was rallied. Cheap: a few lookups every 2500 ticks, and nothing is saved.
    public class GameComponent_RimPactsIntegration : GameComponent
    {
        public GameComponent_RimPactsIntegration(Game game) { }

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
        }
    }
}
