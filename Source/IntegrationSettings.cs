using UnityEngine;
using Verse;

namespace VFEC_RimPactsIntegration
{
    // Saved mod options (Options > Mod settings). The 4-senator limit and the floor favor stay fixed on purpose.
    public class IntegrationSettings : ModSettings
    {
        public int tierReopen = 40;
        public int tierCheaper = 60;
        public int tierRally = 80;
        public bool courtRallyEnabled = true;
        public int rallySpend = 40;
        public int ralliedTrust = 60;

        public void Reset()
        {
            tierReopen = 40; tierCheaper = 60; tierRally = 80;
            courtRallyEnabled = true; rallySpend = 40; ralliedTrust = 60;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref tierReopen, "tierReopen", 40);
            Scribe_Values.Look(ref tierCheaper, "tierCheaper", 60);
            Scribe_Values.Look(ref tierRally, "tierRally", 80);
            Scribe_Values.Look(ref courtRallyEnabled, "courtRallyEnabled", true);
            Scribe_Values.Look(ref rallySpend, "rallySpend", 40);
            Scribe_Values.Look(ref ralliedTrust, "ralliedTrust", 60);
        }
    }

    public class IntegrationSettingsMod : Mod
    {
        public static IntegrationSettings Settings;

        public IntegrationSettingsMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<IntegrationSettings>();
        }

        public override string SettingsCategory() => "VFECRP_Settings_Title".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var s = Settings;
            var list = new Listing_Standard();
            list.Begin(inRect);

            list.CheckboxLabeled("VFECRP_Settings_CourtRally".Translate(), ref s.courtRallyEnabled, "VFECRP_Settings_CourtRallyTip".Translate());
            list.Gap(6f);

            Slider(list, "VFECRP_Settings_TierReopen", ref s.tierReopen, 1, 100);
            Slider(list, "VFECRP_Settings_TierCheaper", ref s.tierCheaper, 1, 100);
            Slider(list, "VFECRP_Settings_TierRally", ref s.tierRally, 1, 100);
            // Keep the tiers ordered: reopen <= cheaper <= rally.
            if (s.tierCheaper < s.tierReopen) s.tierCheaper = s.tierReopen;
            if (s.tierRally < s.tierCheaper) s.tierRally = s.tierCheaper;

            list.Gap(6f);
            Slider(list, "VFECRP_Settings_Spend", ref s.rallySpend, 0, 100, "VFECRP_Settings_SpendTip");
            Slider(list, "VFECRP_Settings_Trust", ref s.ralliedTrust, 0, 100, "VFECRP_Settings_TrustTip");

            list.Gap(10f);
            if (list.ButtonText("VFECRP_Settings_Reset".Translate())) s.Reset();
            list.Gap(6f);
            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            list.Label("VFECRP_Settings_Note".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            list.End();
        }

        private static void Slider(Listing_Standard list, string key, ref int value, int min, int max, string tipKey = null)
        {
            Rect row = list.GetRect(28f);
            if (tipKey != null) TooltipHandler.TipRegion(row, tipKey.Translate());
            Widgets.Label(row.LeftPart(0.55f), key.Translate(value));
            value = Mathf.RoundToInt(Widgets.HorizontalSlider(row.RightPart(0.43f), value, min, max));
            list.Gap(2f);
        }
    }
}
