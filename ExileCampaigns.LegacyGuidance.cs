using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using ExileCampaigns.Guide;
using ExileCampaigns.Tracking;
using Newtonsoft.Json.Linq;

namespace ExileCampaigns;

// poe2-only guidance fallback. about half the poe2 route still has no authored Paths[]/Indicators[], so when
// the explicit-children resolver comes back empty we infer a target from the step text plus these authored
// area maps. poe1 dropped this layer (its route is fully authored); keep it here until the poe2 route catches up.
public partial class ExileCampaigns
{
    private LegacyTargetResolver _legacyResolver = new();

    private string AreaTargetsPath => Path.Combine(DirectoryFullName, "Data", "poe2", "area-targets.json");
    private string AreaTransitionsPath => Path.Combine(DirectoryFullName, "Data", "poe2", "area-transitions.json");
    private string AreaObjectivesPath => Path.Combine(DirectoryFullName, "Data", "poe2", "area-objectives.json");

    private void LoadAreaTargets()
    {
        try
        {
            var map = LoadAreaTargetMap();
            var transitions = LoadAreaTransitionMap();
            var objectives = LoadAreaObjectiveMap();
            _legacyResolver = new LegacyTargetResolver(map, transitions, objectives);
            LogMessage($"ExileCampaigns -> area-targets: {map.Count} boss tiles, {transitions.Count} transition areas, {objectives.Count} objective areas.");
        }
        catch (Exception ex)
        {
            LogError($"ExileCampaigns -> area-targets map load failed: {ex.Message}");
            _legacyResolver = new LegacyTargetResolver();
        }
    }

    // last resort for the ground path: no explicit child resolved, so let the text+area-map layer try.
    private Vector2? LegacyPathTarget(RouteStep step, string? areaId)
    {
        try { return _legacyResolver.Resolve(GameController, LegacyView.ForStep(step), _clusterTarget, areaId); }
        catch { return null; }
    }

    // area-id -> single boss-arena tile pattern.
    private Dictionary<string, string> LoadAreaTargetMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(AreaTargetsPath))
        {
            LogMessage($"ExileCampaigns -> area-targets map not found at {AreaTargetsPath}; boss path fallback disabled.");
            return map;
        }
        var root = JObject.Parse(File.ReadAllText(AreaTargetsPath));
        foreach (var prop in root.Properties())
        {
            if (prop.Name.StartsWith("_")) continue;   // skip _comment metadata
            var pattern = (string?)prop.Value;
            if (!string.IsNullOrWhiteSpace(pattern)) map[prop.Name] = pattern!;
        }
        return map;
    }

    // source area-id -> [{destination match, transition tile}] for "Enter/Exit X" pre-load paths.
    private Dictionary<string, IReadOnlyList<(string Match, string Tile)>> LoadAreaTransitionMap()
    {
        var map = new Dictionary<string, IReadOnlyList<(string, string)>>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(AreaTransitionsPath))
        {
            LogMessage($"ExileCampaigns -> area-transitions map not found at {AreaTransitionsPath}; transition path fallback disabled.");
            return map;
        }
        var root = JObject.Parse(File.ReadAllText(AreaTransitionsPath));
        foreach (var prop in root.Properties())
        {
            if (prop.Name.StartsWith("_")) continue;
            if (prop.Value is not JArray arr) continue;
            var list = new List<(string, string)>();
            foreach (var e in arr)
            {
                var m = (string?)e["match"];
                var tile = (string?)e["tile"];
                if (!string.IsNullOrWhiteSpace(m) && !string.IsNullOrWhiteSpace(tile)) list.Add((m!, tile!));
            }
            if (list.Count > 0) map[prop.Name] = list;
        }
        return map;
    }

    // area-id -> [ObjectiveDef] from area-objectives.json (Radar room targets + optional progress flags).
    private Dictionary<string, IReadOnlyList<ObjectiveDef>> LoadAreaObjectiveMap()
    {
        var map = new Dictionary<string, IReadOnlyList<ObjectiveDef>>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(AreaObjectivesPath))
        {
            LogMessage($"ExileCampaigns -> area-objectives map not found at {AreaObjectivesPath}; objective path fallback disabled.");
            return map;
        }
        var root = JObject.Parse(File.ReadAllText(AreaObjectivesPath));
        foreach (var prop in root.Properties())
        {
            if (prop.Name.StartsWith("_")) continue;
            if (prop.Value is not JArray arr) continue;
            var list = new List<ObjectiveDef>();
            foreach (var e in arr)
            {
                var name = (string?)e["name"];
                if (string.IsNullOrWhiteSpace(name)) continue;

                var rooms = new List<string>();
                if (e["rooms"] is JArray ra)
                    foreach (var r in ra)
                    {
                        var s = (string?)r;
                        if (!string.IsNullOrWhiteSpace(s)) rooms.Add(s!);
                    }

                var flags = new List<string>();
                if (e["progressFlags"] is JArray fa)
                    foreach (var f in fa)
                    {
                        var s = (string?)f;
                        if (!string.IsNullOrWhiteSpace(s)) flags.Add(s!);
                    }

                list.Add(new ObjectiveDef(name!, rooms, flags, (string?)e["entityPath"]));
            }
            if (list.Count > 0) map[prop.Name] = list;
        }
        return map;
    }
}
