using System;
using System.Collections.Generic;

namespace ExileCampaigns.Guide;

// world-map waypoint slot -> area name, per act (slot index = the map node's order in the act's holder).
// pure + testable; the dev overlay (WaypointGuide) and the destination resolver both read this.
//
// EMPTY for poe2 - the slot order can only be read off the live world map, so it has to be authored
// in-game: open the map, turn on Dev & Diagnostics -> Show dev overlay, and every visible waypoint node
// gets its slot index drawn over it. Write those down per act and fill the arrays below. Until then
// ResolveSlot returns -1 and the destination ring simply doesn't draw (the act-tab glow still works).
public static class WaypointSlots
{
    public static readonly IReadOnlyDictionary<int, string[]> NamesByAct = new Dictionary<int, string[]>
    {
        // [1] = new[] { "Clearfell Encampment", ... },
    };

    public static int ResolveSlot(int act, string targetName)
    {
        if (string.IsNullOrEmpty(targetName) || !NamesByAct.TryGetValue(act, out var names))
            return -1;
        for (int i = 0; i < names.Length; i++)
            if (string.Equals(names[i], targetName, StringComparison.OrdinalIgnoreCase))
                return i;
        var t = NormalizeArea(targetName);
        for (int i = 0; i < names.Length; i++)
            if (NormalizeArea(names[i]) == t)
                return i;
        return -1;
    }

    // lowercase, trim, drop a trailing " Level <n>" so "The Crypt Level 1" == "The Crypt".
    public static string NormalizeArea(string name)
    {
        var s = (name ?? "").Trim();
        int idx = s.LastIndexOf(" Level ", StringComparison.OrdinalIgnoreCase);
        if (idx > 0 && int.TryParse(s[(idx + 7)..].Trim(), out _))
            s = s[..idx];
        return s.Trim().ToLowerInvariant();
    }
}
