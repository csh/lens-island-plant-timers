using UnityEngine;

namespace PlantTimers;

public static class FarmingExtensions
{
    public static bool IsGrown(this Plant plant)
    {
        if (!plant)
            return false;

        if (plant.fullGrown)
            return true;

        // Use growthStages, not currentStage, which gives a death stage for a dead plant.
        var stages = plant.growthStages;
        return plant.stageNum < stages.Length && stages[plant.stageNum].IsSparkle();
    }

    public static bool IsSparkle(this PlantStage stage)
    {
        return stage != null && stage.obj && stage.obj.name.Contains("Sparkle");
    }

    public static bool HasGrowingPlants(this FarmPlot plot)
    {
        if (plot?.plantZones == null)
            return false;

        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var zone in plot.plantZones)
        {
            var plant = zone?.plant;
            if (plant != null && !plant.isDead && !plant.IsGrown())
                return true;
        }
        return false;
    }
}