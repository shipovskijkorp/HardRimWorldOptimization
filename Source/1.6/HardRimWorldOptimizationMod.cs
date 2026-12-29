using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace MyRimWorldMod
{
    public class HardRimWorldOptimizationMod : Mod
    {
        public static OptimizationSettings Settings;

        // Scroll position for settings window
        private Vector2 scrollPosition;

        public HardRimWorldOptimizationMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<OptimizationSettings>();

            var harmony = new Harmony("myrimworldmod.hardrimworldoptimization");
            // Register modules independently. Harmony 3 validates patch signatures
            // more strictly; one unavailable target must not disable the other modules.
            Type[] patches =
            {
                typeof(Patch_Pawn_Tick_WildAnimalThrottle),
                typeof(Patch_Pawn_Tick_PrisonerThrottle),
                typeof(Patch_Plant_TickLong_Optimization),
                typeof(Patch_Building_TurretGun_TryFindNewTarget_IdleThrottle)
            };
            int applied = 0;
            foreach (Type patch in patches)
            {
                try
                {
                    harmony.CreateClassProcessor(patch).Patch();
                    applied++;
                }
                catch (Exception e)
                {
                    Log.Error($"[HardRimWorldOptimization] Could not install {patch.Name}; other modules remain available: {e}");
                }
            }

            Log.Message($"[HardRimWorldOptimization] Harmony patch classes applied: {applied}/{patches.Length}.");
        }

        public override string SettingsCategory() => "Hard RimWorld Optimization";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            // A large enough view height so everything fits; scrollview will handle the rest.
            // If you add more sections later, feel free to increase this number.
            float viewHeight = 1200f;

            // Make the inner view a bit narrower so content doesn't hide behind the scrollbar.
            Rect viewRect = new Rect(0f, 0f, inRect.width - 16f, viewHeight);

            Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);

            var list = new Listing_Standard();
            list.Begin(viewRect);

            // =========================
            // Wildlife Optimization
            // =========================
            SectionHeader(list, "Wildlife Optimization");

            list.CheckboxLabeled(
                "Throttle factionless neutral animals (major TPS saver)",
                ref Settings.throttleWildAnimals);

            using (new GuiEnabledScope(Settings.throttleWildAnimals))
            {
                list.Gap(4f);

                LabelTicksSeconds(list, "Throttle interval", Settings.throttleIntervalTicks);
                Settings.throttleIntervalTicks = (int)list.Slider(Settings.throttleIntervalTicks, 60, 300);

                list.GapLine();

                list.CheckboxLabeled("Exclude predators (do not throttle predators)", ref Settings.excludePredators);
                list.Gap(2f);

                list.CheckboxLabeled("Exclude animals near colonists (keep local wildlife active)", ref Settings.excludeNearColonists);

                using (new GuiEnabledScope(Settings.excludeNearColonists))
                {
                    list.Label($"Near-colonist radius: {Settings.excludeNearColonistsRadius} cells");
                    Settings.excludeNearColonistsRadius = (int)list.Slider(Settings.excludeNearColonistsRadius, 0, 80);
                }

                list.Gap(4f);
                TipText(list, "Recommended interval: 120–300 ticks (2–5 sec). Higher values are intentionally capped for Pawn.Tick safety.");
            }

            list.GapLine();

            // =========================
            // Plant Optimization
            // =========================
            SectionHeader(list, "Plant Optimization");

            list.CheckboxLabeled(
                "Optimize plant ticking (reduces overhead on big farms/forests)",
                ref Settings.optimizePlants);

            using (new GuiEnabledScope(Settings.optimizePlants))
            {
                list.Gap(4f);

                LabelTicksSeconds(list, "Fully-grown tick interval", Settings.plantFullyGrownIntervalTicks);
                Settings.plantFullyGrownIntervalTicks = (int)list.Slider(Settings.plantFullyGrownIntervalTicks, GenTicks.TickLongInterval, 12000);

                list.Gap(4f);
                list.Label($"Home Area growing slowdown: ×{Settings.plantHomeAreaGrowingMultiplier:0.0} (advanced)");
                Settings.plantHomeAreaGrowingMultiplier = list.Slider(Settings.plantHomeAreaGrowingMultiplier, 1.0f, 4.0f);

                list.Gap(4f);
                list.Label($"Wild growing slowdown: ×{Settings.plantWildGrowingMultiplier:0.0} (advanced)");
                Settings.plantWildGrowingMultiplier = list.Slider(Settings.plantWildGrowingMultiplier, 1.0f, 8.0f);

                list.Gap(4f);
                TipText(list, "Safe savings come mostly from fully-grown plants. Growing slowdown is compensated but may batch work, so keep it at ×1.0 unless testing.");
            }

            list.GapLine();

            // =========================
            // Turret Optimization
            // =========================
            SectionHeader(list, "Turret Optimization");

            list.CheckboxLabeled(
                "Optimize player turrets (reduce target scans when no threats)",
                ref Settings.optimizePlayerTurrets);

            using (new GuiEnabledScope(Settings.optimizePlayerTurrets))
            {
                list.Gap(4f);

                LabelTicksSeconds(list, "Idle scan interval", Settings.turretIdleScanIntervalTicks);
                Settings.turretIdleScanIntervalTicks = (int)list.Slider(Settings.turretIdleScanIntervalTicks, 60, 2000);

                list.Gap(4f);

                LabelTicksSeconds(list, "Danger refresh interval", Settings.turretDangerRefreshIntervalTicks);
                Settings.turretDangerRefreshIntervalTicks = (int)list.Slider(Settings.turretDangerRefreshIntervalTicks, 60, 600);

                list.Gap(4f);
                list.CheckboxLabeled("Verbose turret logging", ref Settings.turretVerboseLogging);
            }

            list.GapLine();

            // =========================
            // Prisoner Optimization
            // =========================
            SectionHeader(list, "Prisoner Optimization");

            list.CheckboxLabeled(
                "Throttle prisoners when idle (huge TPS saver for prison-heavy colonies)",
                ref Settings.throttlePrisoners);

            using (new GuiEnabledScope(Settings.throttlePrisoners))
            {
                list.Gap(4f);

                LabelTicksSeconds(list, "Prisoner throttle interval", Settings.prisonerThrottleIntervalTicks);
                Settings.prisonerThrottleIntervalTicks = (int)list.Slider(Settings.prisonerThrottleIntervalTicks, 15, 600);

                list.Gap(4f);

                list.CheckboxLabeled(
                    "Exclude prisoners near colonists (keep interactions responsive)",
                    ref Settings.prisonersExcludeNearColonists);

                using (new GuiEnabledScope(Settings.prisonersExcludeNearColonists))
                {
                    list.Label($"Near-colonist radius: {Settings.prisonersNearColonistRadius} cells");
                    Settings.prisonersNearColonistRadius = (int)list.Slider(Settings.prisonersNearColonistRadius, 5, 80);
                }

                list.Gap(4f);
                list.CheckboxLabeled("Verbose prisoner logging", ref Settings.prisonerVerboseLogging);

                list.Gap(4f);
                TipText(list, "Tip: start with 120–250 ticks (2–4 sec). Increase if your prison is isolated.");
            }

            list.GapLine();

            // reset GUI just in case
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            list.End();
            Widgets.EndScrollView();

            // Write after layout end
            Settings.Write();
        }

        private static void SectionHeader(Listing_Standard list, string title)
        {
            Text.Font = GameFont.Medium;
            list.Label(title);
            Text.Font = GameFont.Small;
            list.Gap(6f);
        }

        private static void LabelTicksSeconds(Listing_Standard list, string label, int ticks)
        {
            list.Label($"{label}: {ticks} ticks (~{ticks / 60f:0.0}s)");
        }

        private static void TipText(Listing_Standard list, string text)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            list.Label(text);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private readonly struct GuiEnabledScope : System.IDisposable
        {
            private readonly bool old;

            public GuiEnabledScope(bool enabled)
            {
                old = GUI.enabled;
                GUI.enabled = enabled;
            }

            public void Dispose()
            {
                GUI.enabled = old;
            }
        }
    }
}
