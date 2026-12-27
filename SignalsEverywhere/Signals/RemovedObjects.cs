using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Track.Signals;
using UnityEngine;

namespace SignalsEverywhere.Signals;

/// <summary>
/// A patch can take a module, signal or block out by setting it to null, or remove its entry altogether ($remove). An
/// entry that is gone is never looked at while building, so its object stayed in the game. Destroy those first: every
/// entry of the original data that is in no module of the patched data. One that turns up in another module was moved,
/// and is handled when that module is built.
/// </summary>
public static class RemovedObjects
{
    private static readonly Serilog.ILogger logger = Serilog.Log.ForContext(typeof(RemovedObjects));

    public static void Destroy(Transform root, JObject original, Dictionary<string, Dictionary<string, SerializedCTCModule>> patched)
    {
        var modules = patched.Values.Where(s => s != null).SelectMany(s => s).ToList();
        var moduleNames = new HashSet<string>(modules.Select(m => m.Key));
        var left = modules.Select(m => m.Value).Where(m => m != null).ToList();
        var auto = new HashSet<string>(left.SelectMany(m => m.AutoSignals?.Keys.AsEnumerable() ?? Enumerable.Empty<string>()));
        var predicate = new HashSet<string>(left.SelectMany(m => m.PredicateSignals?.Keys.AsEnumerable() ?? Enumerable.Empty<string>()));
        var blocks = new HashSet<string>(left.SelectMany(m => m.Blocks?.Keys.AsEnumerable() ?? Enumerable.Empty<string>()));

        foreach (var section in original.Properties())
        {
            var feature = root.Find(section.Name + " Module");
            if (feature == null || section.Value is not JObject originalModules)
                continue;
            foreach (var entry in originalModules.Properties())
            {
                var module = feature.Find(entry.Name);
                if (module == null || entry.Value is not JObject data)
                    continue;
                if (!moduleNames.Contains(entry.Name))
                {
                    if (Kept(data, "autoSignals", auto) || Kept(data, "predicateSignals", predicate) || Kept(data, "blocks", blocks))
                        continue;   // renamed or moved: its objects are still named elsewhere
                    logger.Information($"Module {section.Name}/{entry.Name} was removed by a patch");
                    Object.DestroyImmediate(module.gameObject);
                    continue;
                }

                var signals = Gone(data, "autoSignals", auto);
                foreach (var signal in module.GetComponentsInChildren<CTCAutoSignal>(true).Where(s => signals.Contains(s.id)).ToList())
                    Remove(signal.gameObject, "Auto signal", signal.id);
                signals = Gone(data, "predicateSignals", predicate);
                foreach (var signal in module.GetComponentsInChildren<CTCPredicateSignal>(true).Where(s => signals.Contains(s.id)).ToList())
                    Remove(signal.gameObject, "Predicate signal", signal.id);
                var gone = Gone(data, "blocks", blocks);
                foreach (var block in module.GetComponentsInChildren<CTCBlock>(true).Where(b => gone.Contains(b.id)).ToList())
                    Remove(block, "Block", block.id);
            }
        }
    }

    private static HashSet<string> Gone(JObject module, string kind, HashSet<string> left) =>
        new((module[kind] as JObject)?.Properties().Select(p => p.Name).Where(id => !left.Contains(id)) ?? Enumerable.Empty<string>());

    private static bool Kept(JObject module, string kind, HashSet<string> left) =>
        (module[kind] as JObject)?.Properties().Any(p => left.Contains(p.Name)) ?? false;

    private static void Remove(Object o, string kind, string id)
    {
        logger.Information($"{kind} {id} was removed by a patch");
        Object.DestroyImmediate(o);
    }
}
