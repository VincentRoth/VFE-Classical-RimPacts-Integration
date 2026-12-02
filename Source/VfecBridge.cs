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
    }
}
