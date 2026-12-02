using RimPacts;
using RimWorld;
using Verse;

namespace VFEC_RimPactsIntegration
{
    // Every access to RimPacts types is here.
    public static class RimPactsBridge
    {
        // Trust given to a Republic when it is provisioned (raised once, never held fixed afterwards).
        public static int RalliedTrust => IntegrationSettingsMod.Settings?.ralliedTrust ?? 60;

        public const string TrustReasonKey = "VFECRP_TrustReason_Rallied";
        public const string LockedKey = "VFECRP_TreatyLocked";

        private static WorldComponent_RimPacts Comp => WorldComponent_RimPacts.Instance;

        private static readonly System.Collections.Generic.HashSet<int> warned = new System.Collections.Generic.HashSet<int>();

        // The three treaties of a rallied Republic: alliance, non-aggression, defense (no commerce, no passage).
        private static bool IsPactDef(TreatyDef def) =>
            def != null
            && (def == RptTreatyDefOf.Rpt_Treaty_Alliance
                || def == RptTreatyDefOf.Rpt_Treaty_NonAggression
                || def == RptTreatyDefOf.Rpt_Treaty_Defense);

        public static bool IsLockedPact(ActiveTreaty treaty) =>
            treaty != null && IsPactDef(treaty.def) && VfecBridge.IsRallied(treaty.faction);

        // Idempotent: signs what is missing, makes the three pacts permanent, raises trust once when something
        // was missing. Safe to call every few seconds and on a save made before this mod.
        public static void Provision(Faction faction)
        {
            var comp = Comp;
            if (comp == null || faction == null || faction.defeated || !VfecBridge.IsRallied(faction)) return;
            if (!RptFactionUtility.IsDiplomacyListed(faction))
            {
                if (warned.Add(faction.loadID))
                    Log.Warning("[VFEC RimPacts] " + faction.Name + " is not listed in RimPacts diplomacy (blacklisted or hidden): no pacts signed.");
                return;
            }

            bool created = false;

            if (!comp.IsDeclaredAlly(faction))
            {
                // Signs the alliance and a permanent non-aggression pact, sends RimPacts' own alliance letter.
                comp.FormAllianceByTreaty(faction);
                created = true;
            }
            created |= EnsurePermanent(comp, faction, RptTreatyDefOf.Rpt_Treaty_NonAggression);
            created |= EnsurePermanent(comp, faction, RptTreatyDefOf.Rpt_Treaty_Defense);

            if (created)
            {
                RaiseTrustOnce(comp, faction);
                Log.Message("[VFEC RimPacts] " + faction.Name + " provisioned: alliance, non-aggression and defense pacts.");
            }
        }

        // Returns true when the treaty had to be signed (an existing one is only made permanent).
        private static bool EnsurePermanent(WorldComponent_RimPacts comp, Faction faction, TreatyDef def)
        {
            bool signed = false;
            ActiveTreaty treaty = comp.GetTreaty(faction, def);
            if (treaty == null)
            {
                treaty = comp.SignTreaty(faction, def, silent: true);
                signed = treaty != null;
            }
            if (treaty != null)
            {
                treaty.expireTick = -1;
                treaty.autoRenew = false;
                treaty.warnedExpiry = false;
                treaty.warnedExpiryFinal = false;
            }
            return signed;
        }

        // Written directly (as RimPacts does for its own union): OffsetTrust would be multiplied by court bonuses.
        private static void RaiseTrustOnce(WorldComponent_RimPacts comp, Faction faction)
        {
            TrustRecord record = comp.GetRecord(faction);
            if (record == null || record.trust >= RalliedTrust) return;
            int before = record.trust;
            record.trust = RalliedTrust;
            record.AddLog(RalliedTrust - before, TrustReasonKey);
        }

        // --- Read-only helpers for the Lectern tab ----------------------------------------------------------

        public static bool IsListed(Faction faction) => Comp != null && RptFactionUtility.IsDiplomacyListed(faction);

        public static bool IsAlly(Faction faction) => Comp != null && Comp.IsDeclaredAlly(faction);

        // 0 non-aggression, 1 defense
        public static bool HasPact(Faction faction, int which) =>
            Comp != null && Comp.HasTreaty(faction, which == 0 ? RptTreatyDefOf.Rpt_Treaty_NonAggression : RptTreatyDefOf.Rpt_Treaty_Defense);

        public static int Trust(Faction faction) => Comp?.GetTrust(faction) ?? 0;

        // --- Court: the "patrons" of a Republic (0 chancellor, 1 marshal, 2 steward, 3 leader) ---------------

        public static bool TryGetPatronFavor(Faction faction, int patron, out int favor)
        {
            favor = 0;
            var comp = Comp;
            if (comp == null || faction == null || !RptFactionUtility.IsDiplomacyListed(faction)) return false;
            CourtRecord court = comp.GetCourt(faction);
            if (court == null) return false;
            if (patron == 3) { favor = court.leaderFavor; return true; }
            CourtMember member = court.members?.Find(m => m != null && m.role == patron);
            if (member == null) return false;
            favor = member.favor;
            return true;
        }

        public static void SetPatronFavor(Faction faction, int patron, int favor)
        {
            var comp = Comp;
            if (comp == null || faction == null) return;
            CourtRecord court = comp.GetCourt(faction);
            if (court == null) return;
            favor = favor < 0 ? 0 : (favor > 100 ? 100 : favor);
            if (patron == 3) { court.leaderFavor = favor; return; }
            CourtMember member = court.members?.Find(m => m != null && m.role == patron);
            if (member != null) member.favor = favor;
        }

        public static AcceptanceReport LockedReport() =>
            new AcceptanceReport(LockedReason());

        public static string LockedReason() => LockedKey.Translate().ToString();

    }
}
