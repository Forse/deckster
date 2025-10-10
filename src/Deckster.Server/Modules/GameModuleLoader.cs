using System.Reflection;
using System.Runtime.Loader;
using Deckster.Core.Modules;
using Microsoft.Extensions.Logging;

namespace Deckster.Server.Modules;

public static class GameModuleLoader
{
    public static IReadOnlyList<IGameModule> LoadModules(IEnumerable<string> moduleEntries, ILogger logger)
    {
        var modules = new List<IGameModule>();

        foreach (var rawEntry in moduleEntries)
        {
            var entry = rawEntry?.Trim();
            if (string.IsNullOrEmpty(entry))
            {
                continue;
            }

            try
            {
                var assembly = LoadAssembly(entry);
                modules.AddRange(CreateModules(assembly));
                logger.LogInformation("Loaded game module assembly {assembly}", assembly.FullName);
            }
            catch (Exception e)
            {
                logger.LogError(e, "Failed to load game module entry {entry}", entry);
            }
        }

        return modules;
    }

    private static Assembly LoadAssembly(string entry)
    {
        if (entry.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || entry.Contains(Path.DirectorySeparatorChar))
        {
            var fullPath = Path.IsPathRooted(entry)
                ? entry
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, entry));

            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"Could not find module assembly at '{fullPath}'", fullPath);
            }

            return AssemblyLoadContext.Default.LoadFromAssemblyPath(fullPath);
        }

        return Assembly.Load(entry);
    }

    private static IEnumerable<IGameModule> CreateModules(Assembly assembly)
    {
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || !typeof(IGameModule).IsAssignableFrom(type))
            {
                continue;
            }

            if (Activator.CreateInstance(type) is IGameModule module)
            {
                yield return module;
            }
        }
    }
}