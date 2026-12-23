using System;
using System.Collections.Generic;
using System.Linq;
using BedsExpanded.Core;

namespace BedsExpanded.Adapters;

/// <summary>
/// The settings each bed runs on now, in the order of <see cref="BedRows.All"/>. A change replaces the whole
/// list, so a reader always sees one complete set and the table check sees a change by the list itself.
/// </summary>
internal static class CurrentSettings
{
    private static BedSettings[] _current = BedRows.All.Select(kind => kind.Defaults).ToArray();

    public static IReadOnlyList<BedSettings> Current => _current;

    public static BedSettings Of(BedKind kind) => _current[IndexOf(kind)];

    public static void Set(BedKind kind, BedSettings settings)
    {
        var next = (BedSettings[])_current.Clone();

        next[IndexOf(kind)] = settings;
        _current = next;
    }

    private static int IndexOf(BedKind kind)
    {
        for (var i = 0; i < BedRows.All.Count; i++)
            if (ReferenceEquals(BedRows.All[i], kind)) return i;

        throw new ArgumentException(kind.Name + " is not one of the mod's beds", nameof(kind));
    }
}
