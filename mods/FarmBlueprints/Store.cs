using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using StardewModdingAPI;

namespace FarmBlueprints;

/// <summary>Blueprints are small JSON files in the mod's own folder, the same on a computer and a phone.</summary>
internal class Store
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;

    public Store(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    private string Folder => Path.Combine(this.helper.DirectoryPath, "blueprints");

    public List<Blueprint> All()
    {
        var list = new List<Blueprint>();
        if (!Directory.Exists(this.Folder))
            return list;
        foreach (string path in Directory.GetFiles(this.Folder, "*.json").OrderBy(Path.GetFileName))
        {
            try
            {
                string relative = "blueprints/" + Path.GetFileName(path);
                Blueprint? plan = this.helper.Data.ReadJsonFile<Blueprint>(relative);
                if (plan == null)
                    continue;
                plan.File = relative;
                list.Add(plan);
            }
            catch (Exception ex)
            {
                this.monitor.Log($"Couldn't read {Path.GetFileName(path)}: {ex.Message}", LogLevel.Warn);
            }
        }
        return list.OrderByDescending(p => p.Made).ThenBy(p => p.Name).ToList();
    }

    public void Save(Blueprint plan)
    {
        Directory.CreateDirectory(this.Folder);
        if (plan.File.Length == 0)
        {
            string slug = Regex.Replace(plan.Name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            if (slug.Length == 0)
                slug = "blueprint";
            string name = slug;
            for (int n = 2; File.Exists(Path.Combine(this.Folder, name + ".json")); n++)
                name = slug + "-" + n;
            plan.File = "blueprints/" + name + ".json";
        }
        this.helper.Data.WriteJsonFile(plan.File, plan);
    }

    public void Delete(Blueprint plan)
    {
        string path = Path.Combine(this.helper.DirectoryPath, plan.File);
        if (plan.File.Length > 0 && File.Exists(path))
            File.Delete(path);
    }
}
