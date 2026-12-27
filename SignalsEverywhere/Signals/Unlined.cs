using System.Runtime.CompilerServices;
using UnityEngine;

namespace SignalsEverywhere.Signals;

/// <summary>
/// Interlockings and crossovers whose data names a switch that doesn't exist. Whether a route of theirs is lined can't be
/// told, so none ever is: their signals stay at Stop and they can't be coded, while their blocks and outlets keep
/// working for the signals next to them.
/// </summary>
internal static class Unlined
{
    private static readonly ConditionalWeakTable<Component, object> ControlPoints = new();

    internal static bool Is(Component controlPoint) => ControlPoints.TryGetValue(controlPoint, out _);

    internal static void Set(Component controlPoint, bool unlined)
    {
        ControlPoints.Remove(controlPoint);
        if (unlined)
            ControlPoints.Add(controlPoint, new object());
    }
}
