using System;
using FlowStudio.WorldEvent;
using UnityEngine;

namespace PlantTimers.Tooltips;

[DisallowMultipleComponent]
public class HarvestTooltip : TooltipBase
{
    private Plant _plant;

    private TimeData TimeLeftToGrow
    {
        get
        {
            if (_plant.fullGrown)
            {
                return TimeData.zero;
            }

            var currentTime = TimeData.currentTime;
            var totalRemainingDays = 0.0f;

            var current = _plant.currentStage;
            var currentStageEndTime = current.endTime;

            if (currentStageEndTime.timeInDays > currentTime.timeInDays)
            {
                totalRemainingDays += currentStageEndTime.timeInDays - currentTime.timeInDays;
            }

            /*
             * A plant is harvestable from its Sparkle stage, or from its final stage if it has
             * no Sparkle stage. Fruit trees have no Sparkle stage.
             *
             * Do not count the Sparkle stage. Its duration would stay on the timer when the
             * plant becomes harvestable.
             */
            for (var i = _plant.stageNum + 1; i < _plant.growthStages.Length - 1; i++)
            {
                var futureStage = _plant.growthStages[i];
                if (futureStage.IsSparkle()) break;

                var stageDuration = futureStage.duration;

                if (current.enriched)
                {
                    stageDuration = new TimeData(
                        stageDuration.year / 2,
                        stageDuration.month / 2,
                        stageDuration.day / 2,
                        stageDuration.hour / 2
                    );
                }

                // The time that is left before this stage is also the offset of its start from now.
                var stageStartTime = new TimeData
                {
                    timeInDays = currentTime.timeInDays + totalRemainingDays
                };

                if (WillGrowFast(futureStage, stageStartTime))
                {
                    stageDuration.timeInDays *= futureStage.fastGrowthTimeMultiplier;
                }

                totalRemainingDays += stageDuration.timeInDays;
            }

            var timeLeft = new TimeData
            {
                timeInDays = totalRemainingDays
            };
            return timeLeft;
        }
    }

    /*
     * The game checks each stage separately. A stage grows fast only if the event overlaps it.
     *
     * The game records the start time of an event when the event ends. Thus, WorldEventWasActive
     * does not know about an event that is active now. This method does not predict the next event.
     */
    private static bool WillGrowFast(PlantStage stage, TimeData stageStartTime)
    {
        var worldEvent = stage.fastGrowthWorldEvent;

        if (WorldEventManager.EventPeriodActive(worldEvent))
        {
            var eventData = WorldEventManager.Instance.GetEventData(worldEvent);
            if (eventData != null && stageStartTime <= eventData.loadedData.lastTimeStarted + eventData.length)
            {
                return true;
            }
        }

        return WorldEventManager.WorldEventWasActive(worldEvent, stageStartTime, stageStartTime + stage.duration);
    }

    public void SetPlant(Plant plant)
    {
        _plant = plant;
    }

    private void Start()
    {
        LabelColour = PlantTimerPlugin.HarvestLabelColour;
        Canvas.transform.localPosition = new Vector3(0, _plant.zoneType == PlantZoneType.Lattice ? 2.8f : VerticalOffset, 0);
    }

    internal override bool ShouldBeVisible()
    {
        if (!_plant) return false;
        if (_plant.isDead) return false;
        if (_plant.farm is null) return false;
        if (_plant.farm.isDry) return false;
        return _plant.IsGrown() == false;
    }

    protected override string GetTooltip()
    {
        if (!_plant || _plant.isDead || _plant.IsGrown())
        {
            return null;
        }

        return FormatTimeForTooltip(TimeLeftToGrow);
    }

    private static string FormatTimeForTooltip(TimeData remainingTime)
    {
        var gameToRealTimeFactor = 1440f / TimeData.DayLengthInMinutes;
        var realWorldSeconds = remainingTime.timeInDays * 24 * 60 * 60 / gameToRealTimeFactor;

        var timeSpan = TimeSpan.FromSeconds(realWorldSeconds);
            
        if (timeSpan.Hours > 0)
            return $"{timeSpan.Hours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";

        // ReSharper disable once ConvertIfStatementToReturnStatement
        if (timeSpan.Minutes > 0)
            return $"{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";

        return $"{timeSpan.Seconds}s";
    }
}