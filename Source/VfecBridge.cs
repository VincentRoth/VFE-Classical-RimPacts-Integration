using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using VFEC.Senators;

namespace VFEC_RimPactsIntegration
{
    // Every access to VFE Classical types is here.
    internal static class VfecBridge
    {
        // A Republic is "rallied" once all its senators are favored (WorldComponent_Senators.Permanent).
        public static bool IsRallied(Faction faction)
        {
            var instance = WorldComponent_Senators.Instance;
            return faction != null
                && instance != null
                && instance.Permanent.TryGetValue(faction, out bool permanent)
                && permanent;
        }

        public static IEnumerable<Faction> RalliedFactions()
        {
            var instance = WorldComponent_Senators.Instance;
            if (instance == null) return Enumerable.Empty<Faction>();
            return instance.Permanent.Where(kv => kv.Value && kv.Key != null && !kv.Key.defeated).Select(kv => kv.Key).ToList();
        }

        public static IEnumerable<Faction> SenatorFactions() =>
            Find.FactionManager == null
                ? Enumerable.Empty<Faction>()
                : Find.FactionManager.AllFactionsVisible.Where(f => f.ShouldHaveSenators()).ToList();

        // The senators of a faction, in VFEC order (null when the faction has none).
        public static List<SenatorInfo> Infos(Faction faction)
        {
            var instance = WorldComponent_Senators.Instance;
            if (instance == null || faction == null) return null;
            instance.CheckInit();
            return instance.SenatorInfo.TryGetValue(faction, out var list) ? list : null;
        }

        public static SenatorInfo InfoFor(Pawn pawn, Faction faction) =>
            pawn == null ? null : Infos(faction)?.Find(i => i.Pawn == pawn);

        public static int FavoredCount(Faction faction) => Infos(faction)?.Count(i => i.Favored) ?? 0;

        // Global counter of bribes: the bribe price grows with it.
        public static int NumBribes
        {
            get => WorldComponent_Senators.Instance?.NumBribes ?? 0;
            set { if (WorldComponent_Senators.Instance != null) WorldComponent_Senators.Instance.NumBribes = value; }
        }

        // Same entry point as the VFEC senator quests (QuestPart_GainFavor). GainFavorOf drops the senator on a
        // random player home map, so nothing is done without one.
        public static bool TryRally(Faction faction, SenatorInfo info)
        {
            var instance = WorldComponent_Senators.Instance;
            if (instance == null || info?.Pawn == null || info.Pawn.Dead || info.Favored) return false;
            if (!Find.Maps.Any(m => m.IsPlayerHome && !m.Tile.LayerDef.isSpace)) return false;
            instance.GainFavorOf(info.Pawn, faction);
            return true;
        }
    }
}
