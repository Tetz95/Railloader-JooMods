using System;
using System.Collections.Generic;
using System.Linq;
using StrangeCustoms.Tracks;
using Track;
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

    // The changed paths, lower case and in order: asked for every signal, block and module, against a few thousand paths.
    private string[]? _touched;

    public bool ElementModified(string key)
    {
        _touched ??= TouchedKeys.Keys.Select(s => s.ToLowerInvariant()).OrderBy(s => s, StringComparer.Ordinal).ToArray();
        key = key.ToLowerInvariant();
        int at = Array.BinarySearch(_touched, key, StringComparer.Ordinal);
        if (at >= 0) return true;
        // The first path after it: any path that starts with the key comes right there.
        at = ~at;
        return at < _touched.Length && _touched[at].StartsWith(key, StringComparison.Ordinal);
    }
    
    /// <summary>
    /// The switches of a control point, set by set. With one missing (a map update took it out) none of its routes can be
    /// checked: none ever counts as lined (see <see cref="Unlined"/>), so its signals stay at Stop.
    /// </summary>
    public List<List<TrackNode>> Switches(UnityEngine.Component controlPoint, string id, IEnumerable<List<string>>? switchSets)
    {
        var missing = (switchSets ?? []).SelectMany(s => s ?? []).Where(n => n == null || !NodesById.ContainsKey(n)).ToList();
        Unlined.Set(controlPoint, missing.Count > 0);
        if (missing.Count > 0)
            logger.Error($"{id}: switch {string.Join(", ", missing.Select(m => $"'{m}'"))} doesn't exist; its signals stay at Stop");
        return (switchSets ?? []).Select(s => (s ?? []).Where(n => n != null && NodesById.ContainsKey(n)).Select(n => NodesById[n]).ToList()).ToList();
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
