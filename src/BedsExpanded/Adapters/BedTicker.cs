using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;
using UnityEngine;

namespace BedsExpanded.Adapters;

/// <summary>Hands each frame to the table check. Each distinct failure is logged once and never rethrown into the game.</summary>
public sealed class BedTicker : MonoBehaviour
{
    private const int MaxReportedFailures = 10;

    internal static Action<double> Check = _ => { };
    internal static Action<string> Log = _ => { };
    private static readonly HashSet<string> ReportedFailures = new();

    public BedTicker(IntPtr pointer) : base(pointer)
    {
    }

    private void Update()
    {
        try
        {
            Check(Clock.Now);
        }
        catch (Exception ex)
        {
            if (ReportedFailures.Count < MaxReportedFailures && ReportedFailures.Add(ex.GetType().FullName + ": " + ex.Message)) Log("update failed (each distinct failure reported once): " + ex);
        }
    }
}
