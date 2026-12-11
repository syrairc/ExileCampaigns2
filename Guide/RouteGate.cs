using System;
using System.Collections.Generic;
using System.Linq;

namespace ExileCampaigns.Guide;

public static class RouteGate
{
    public const string BackupStem = "route.pre-1.0.bak";

    public static bool IsStale(RouteDocument doc) =>
        doc.Steps.Count == 0 || doc.Version < RouteDocument.CurrentVersion || doc.Steps.Any(s => s.Act == 9);

    public static string BackupFileName(Func<string, bool> exists)
    {
        var name = BackupStem + ".json";
        for (int n = 2; exists(name); n++) name = $"{BackupStem}.{n}.json";
        return name;
    }
}

public static class ProgressSeek
{
    public static int Resolve(IReadOnlyList<FlatStep> steps, string? savedId, int savedIndex, int savedAct)
    {
        if (steps.Count == 0) return 0;
        if (string.IsNullOrEmpty(savedId)) return Math.Clamp(savedIndex, 0, steps.Count - 1);
        for (int i = 0; i < steps.Count; i++)
            if (steps[i].Model?.Id == savedId) return i;
        if (savedAct > 0)
            for (int i = 0; i < steps.Count; i++)
                if (steps[i].Model != null && steps[i].Act == savedAct) return i;
        return 0;
    }
}
