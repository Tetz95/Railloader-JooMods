using System;
using System.Collections.Generic;
using Track.Signals;
using UnityEngine;

namespace SignalsEverywhere.Signals;

public class CTCPredicateSignalCrossoverExtension : MonoBehaviour
{
    [Serializable]
    public class CrossoverPredicate
    {
        public CTCPredicateSignal.Predicate original;
        public string? crossoverGroupId;
    }

    [Serializable]
    public class HeadCrossoverPredicates
    {
        public List<CrossoverPredicate> predicates = new();
    }

    private static readonly Serilog.ILogger logger = Serilog.Log.ForContext<CTCPredicateSignalCrossoverExtension>();

    public List<HeadCrossoverPredicates> heads = new();

    private bool _reported;

    // A condition that can't be checked counts as not met: the signal shows Stop instead of a proceed aspect nothing
    // stands behind. Reported once per signal.
    private bool Missing(CTCPredicateSignal signal, string what)
    {
        if (!_reported)
        {
            _reported = true;
            logger.Error($"Signal {signal.id}: {what}; it stays at Stop");
        }
        return false;
    }

    public bool IsSatisfied(CTCPredicateSignal signal, int headIndex)
    {
        if (heads == null || headIndex < 0 || headIndex >= heads.Count)
            return Missing(signal, $"no conditions for head {headIndex}");
        
        var head = heads[headIndex];
        if (head == null || head.predicates == null)
            return Missing(signal, $"no conditions for head {headIndex}");

        CTCCrossover co = signal.GetComponentInParent<CTCCrossover>();
        if (co == null)
            return Missing(signal, "its crossover is missing");
        
        var storage = co.GetComponentInParent<SignalStorage>();
        if (storage == null)
            return Missing(signal, "no signal storage above its crossover");
        
        foreach (var predicate in head.predicates)
        {
            if (!IsSatisfied(storage, co, signal, predicate))
                return false;
        }
        return true;
    }

    private bool MatchSwitchSetting(CTCPredicateSignal signal, CTCPredicateSignal.Predicate predicate)
    {
        if (predicate.switchNode == null)
            return Missing(signal, "a condition's switch is missing");
        return (predicate.switchNode.isThrown ? SwitchSetting.Reversed : SwitchSetting.Normal) ==
               predicate.switchSetting;
    }

    private bool IsSatisfied(SignalStorage storage, CTCCrossover co, CTCPredicateSignal signal, CrossoverPredicate predicate)
    {
        if (predicate == null || predicate.original == null)
            return Missing(signal, "a condition is empty");

        switch (predicate.original.type)
        {
            case CTCPredicateSignal.PredicateType.Switch:
                return MatchSwitchSetting(signal, predicate.original);
            case CTCPredicateSignal.PredicateType.Block:
                return predicate.original.blocks == null || predicate.original.blocks.TrueForAll(b => b != null && !b.IsOccupied);
            case CTCPredicateSignal.PredicateType.InterlockingTrafficDirection:
            {
                if (storage.SystemMode == SystemMode.ABS || predicate.crossoverGroupId == null) return true;
                var currentDirection = storage.GetCrossoverGroupDirection(predicate.crossoverGroupId);
                var expectedDirection = CTCCrossover.AsFilter(predicate.original.direction);
                return currentDirection == expectedDirection;
            }
            case CTCPredicateSignal.PredicateType.InterlockingTrafficDirectionIsNot:
            {
                if (storage.SystemMode == SystemMode.ABS || predicate.crossoverGroupId == null) return true;
                var currentDirection = storage.GetCrossoverGroupDirection(predicate.crossoverGroupId);
                var expectedDirection = CTCCrossover.AsFilter(predicate.original.direction);
                if (predicate.original.switchNode != null && !MatchSwitchSetting(signal, predicate.original)) return false;
                return currentDirection != expectedDirection;
            }
            case CTCPredicateSignal.PredicateType.AlwaysFalse:
                return false;
            default:
                return true;
        }
    }
}
