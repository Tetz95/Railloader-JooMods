using System.Collections.Generic;
using System.Linq;
using StrangeCustoms.Tracks;
using Track.Signals;

namespace SignalsEverywhere.Signals;

public class CTCPatchingContext(Serilog.ILogger logger, IReadOnlyDictionary<string, string> changedEntries)
    : PatchingContext(logger, changedEntries)
{
    public Dictionary<string, CTCIntermediate> Intermediates { get; set; } = new();
    public Dictionary<string, CTCInterlocking> Interlockings { get; set; } = new();
    public Dictionary<string, CTCCrossover> Crossovers { get; set; } = new();
    
    public Dictionary<string, CTCPredicateSignal> PredicateSignals { get; set; } = new();
    public Dictionary<string, CTCAutoSignal> AutoSignals { get; set; } = new();
    public Dictionary<string, CTCBlock> Blocks { get; set; } = new();

    public bool ElementModified(string key)
    {
        return TouchedKeys.Keys.Any(s => s.ToLower().StartsWith(key.ToLower()));
    }
    
    /// <summary>
    /// Whether every switch of a control point exists. With one missing (a map update took it out) none of its routes can
    /// be checked: it gets no routes, so its signals stay at Stop, instead of a first route that always counts as lined.
    /// </summary>
    public bool HasSwitches(string id, IEnumerable<List<string>>? switchSets)
    {
        var missing = (switchSets ?? []).SelectMany(s => s ?? []).Where(n => n == null || !NodesById.ContainsKey(n)).ToList();
        if (missing.Count == 0) return true;
        logger.Error($"{id}: switch {string.Join(", ", missing.Select(m => $"'{m}'"))} doesn't exist; its signals stay at Stop");
        return false;
    }

    public CTCSignal? GetSignal(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (AutoSignals.TryGetValue(id, out var autoSignal))
            return autoSignal;
        if (PredicateSignals.TryGetValue(id, out var predicateSignal)) 
            return predicateSignal;
        logger.Warning($"Signal with ID '{id}' not found in patching context.");
        return null;
    }

    public List<CTCBlock> GetBlocks(List<string> ids) 
    {
        List<CTCBlock> blocks = new();
        if (ids == null) return blocks;
        foreach (var id in ids)
        {
            if (Blocks.TryGetValue(id, out var block))
                blocks.Add(block);
            else
                logger.Warning($"Block with ID '{id}' not found in patching context.");
        }
        return blocks;
    }
}
