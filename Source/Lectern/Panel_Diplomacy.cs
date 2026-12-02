using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using VFEC.Senators;
using VFEC_RepublicLectern;

namespace VFEC_RimPactsIntegration.LecternTab
{
    // "Diplomacy" tab of the Republic lectern: for each Republic, its RimPacts pacts and trust, the 4 patrons of
    // its court (favor, who backs you, who is being courted) and the state of its 5 senators.
    // Read-only: every action stays in the RimPacts Diplomacy tab and in the VFE Classical senators window.
    public class Panel_Diplomacy : LecternPanelWorker
    {
        private const float BlockHeight = 190f;
        private const float BlockGap = 10f;

        private static readonly Color Backing = new Color(0.45f, 0.75f, 0.45f);
        private static readonly Color Courted = new Color(0.95f, 0.8f, 0.3f);
        private static readonly Color Muted = new Color(0.6f, 0.6f, 0.6f);

        private Vector2 scroll;

        public override void DoPanel(Rect inRect)
        {
            List<Faction> factions = VfecBridge.SenatorFactions().ToList();
            if (factions.Count == 0)
            {
                Widgets.Label(inRect, "VFECRL.Senators.None".Translate());
                return;
            }

            float total = factions.Count * (BlockHeight + BlockGap);
            var view = new Rect(0f, 0f, inRect.width - 16f, total);
            Widgets.BeginScrollView(inRect, ref scroll, view);
            float y = 0f;
            foreach (Faction faction in factions)
            {
                DoRepublic(new Rect(0f, y, view.width, BlockHeight), faction);
                y += BlockHeight + BlockGap;
            }
            Widgets.EndScrollView();
        }

        private static void DoRepublic(Rect rect, Faction faction)
        {
            Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.04f));
            Widgets.DrawBox(rect);
            Rect inner = rect.ContractedBy(8f);
            float y = inner.y;

            // Header: icon, name, rallied state.
            if (faction.def.FactionIcon != null)
            {
                GUI.color = faction.Color;
                GUI.DrawTexture(new Rect(inner.x, y, 28f, 28f), faction.def.FactionIcon);
                GUI.color = Color.white;
            }
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x + 36f, y - 2f, 360f, 32f), faction.Name);
            Text.Font = GameFont.Small;

            List<SenatorInfo> infos = VfecBridge.Infos(faction) ?? new List<SenatorInfo>();
            int favored = infos.Count(i => i.Favored);
            bool rallied = VfecBridge.IsRallied(faction);
            string state = rallied
                ? "VFECRP_Tab_Rallied".Translate().ToString()
                : "VFECRL.Senators.Favored".Translate(favored, infos.Count).ToString();
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(inner.xMax - 360f, y + 2f, 360f, 26f), state);
            Text.Anchor = TextAnchor.UpperLeft;
            y += 34f;

            if (!RimPactsBridge.IsListed(faction))
            {
                GUI.color = Muted;
                Widgets.Label(new Rect(inner.x, y, inner.width, 26f), "VFECRP_Tab_NotListed".Translate());
                GUI.color = Color.white;
                return;
            }

            // Pacts and trust.
            string pacts = "VFECRP_Tab_Pacts".Translate(
                YesNo(RimPactsBridge.IsAlly(faction)),
                YesNo(RimPactsBridge.HasPact(faction, 0)),
                YesNo(RimPactsBridge.HasPact(faction, 1)),
                RimPactsBridge.Trust(faction)).ToString();
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f), pacts);
            y += 28f;

            // The 4 patrons of the court.
            float colWidth = inner.width / CourtLink.PatronCount;
            TryGetCourted(faction, favored, out int courtedPatron, out int courtedFavor);
            for (int patron = 0; patron < CourtLink.PatronCount; patron++)
                DoPatron(new Rect(inner.x + colWidth * patron, y, colWidth - 8f, 50f), faction, patron, favored, rallied, patron == courtedPatron);
            y += 56f;

            // The 5 senators.
            DoSenators(new Rect(inner.x, y, inner.width, 24f), infos);
            y += 28f;

            // What the courted patron can do next.
            if (!rallied && courtedPatron >= 0)
            {
                GUI.color = Courted;
                Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                    "VFECRP_Tab_Courted".Translate(PatronLabel(courtedPatron), courtedFavor,
                        CourtLink.TierBribeReopens, CourtLink.TierBribeCheaper, CourtLink.TierRally));
                GUI.color = Color.white;
            }
        }

        private static void DoPatron(Rect rect, Faction faction, int patron, int favoredCount, bool rallied, bool courted)
        {
            bool known = RimPactsBridge.TryGetPatronFavor(faction, patron, out int favor);
            bool backs = favoredCount >= CourtLink.Threshold(patron);

            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 22f), PatronLabel(patron));
            var bar = new Rect(rect.x, rect.y + 22f, rect.width, 14f);
            Widgets.FillableBar(bar, known ? favor / 100f : 0f);
            if (known)
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(bar, favor.ToString());
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
            }

            Text.Font = GameFont.Tiny;
            string tag;
            if (!known) { GUI.color = Muted; tag = "VFECRP_Tab_NoCourtier".Translate(); }
            else if (backs) { GUI.color = Backing; tag = "VFECRP_Tab_Backs".Translate(); }
            else if (courted && !rallied) { GUI.color = Courted; tag = "VFECRP_Tab_CourtedTag".Translate(); }
            else { GUI.color = Muted; tag = "VFECRP_Tab_Needs".Translate(CourtLink.Threshold(patron)); }
            Widgets.Label(new Rect(rect.x, rect.y + 37f, rect.width, 16f), tag);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            TooltipHandler.TipRegion(rect, "VFECRP_Tab_PatronTip".Translate(
                PatronLabel(patron), CourtLink.Threshold(patron), CourtLink.FloorFavor));
        }

        private static void DoSenators(Rect rect, List<SenatorInfo> infos)
        {
            Widgets.Label(new Rect(rect.x, rect.y, 110f, rect.height), "VFECRP_Tab_Senators".Translate());
            float x = rect.x + 110f;
            int target = infos.FindIndex(i => !i.Favored && i.Pawn != null && !i.Pawn.Dead);
            for (int i = 0; i < infos.Count; i++)
            {
                var box = new Rect(x, rect.y + 3f, 18f, 18f);
                SenatorInfo info = infos[i];
                Widgets.DrawBoxSolid(box, info.Favored ? Backing : new Color(0.25f, 0.25f, 0.25f));
                Widgets.DrawBox(box, i == target ? 2 : 1);
                string name = info.Pawn != null ? info.Pawn.Name.ToStringFull : "?";
                string tip = name + "\n" + (info.Favored
                    ? "VFECRP_Tab_SenatorFavored".Translate().ToString()
                    : "VFECRP_Tab_SenatorBribe".Translate(YesNo(info.CanBribe)).ToString());
                if (i == target) tip += "\n" + "VFECRP_Tab_SenatorTarget".Translate();
                TooltipHandler.TipRegion(box, tip);
                x += 24f;
            }
        }

        private static bool TryGetCourted(Faction faction, int favored, out int patron, out int favor) =>
            CourtLink.TryGetCourtedPatron(faction, favored, out patron, out favor);

        private static string PatronLabel(int patron) => ("VFECRP_Patron_" + patron).Translate().ToString();

        private static string YesNo(bool value) => (value ? "Yes" : "No").Translate().ToString();
    }
}
