using System.Reflection;
using System.Runtime.Loader;
using Deckster.Core.Modules;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace Deckster.Server.Modules;

public static class GameModuleLoader
{
    public static IReadOnlyList<IGameModule> LoadModules(IEnumerable<string> moduleEntries, ILogger logger)
    {
        var modules = new List<IGameModule>();
        var loadedAssemblyPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var loadedAssemblyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var candidateHints = EnumerateHints(moduleEntries)
            .Concat(GetDefaultHints())
            .ToList();

        foreach (var candidate in ExpandHints(candidateHints))
        {
            try
            {
                var assembly = LoadAssembly(candidate, loadedAssemblyPaths, loadedAssemblyNames);
                if (assembly == null)
                {
                    continue;
                }

                var created = CreateModules(assembly).ToList();
                if (created.Count > 0)
                {
                    modules.AddRange(created);
                    logger.LogInformation("Loaded game module assembly {assembly}", assembly.FullName);
                }
            }
            catch (Exception e)
            {
                logger.LogError(e, "Failed to load game module entry {entry}", candidate);
            }
        }

        if (modules.Count == 0)
        {
            logger.LogInformation("No game modules discovered via configuration or default probing.");
        }

        return modules;
    }

    private static IEnumerable<string> EnumerateHints(IEnumerable<string> configured)
    {
        if (configured == null)
        {
            yield break;
        }

        foreach (var entry in configured)
        {
            if (string.IsNullOrWhiteSpace(entry))
            {
                continue;
            }

            yield return entry.Trim();
        }
    }

    private static IEnumerable<string> GetDefaultHints()
    {
        var hints = new List<string>();

        var env = Environment.GetEnvironmentVariable("DECKSTER_MODULE_PATHS");
        if (!string.IsNullOrWhiteSpace(env))
        {
            hints.AddRange(env.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        hints.Add("modules");

        var solutionRoot = TryFindSolutionRoot(AppContext.BaseDirectory);
        if (!string.IsNullOrEmpty(solutionRoot))
        {
            hints.AddRange(EnumerateModuleOutputDirectories(solutionRoot));
        }

        return hints;
    }

    private static IEnumerable<string> ExpandHints(IEnumerable<string> hints)
    {
        var yielded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var hint in hints)
        {
            var expanded = ExpandHint(hint);
            if (string.IsNullOrEmpty(expanded))
            {
                continue;
            }

            if (Directory.Exists(expanded))
            {
                foreach (var dll in Directory.EnumerateFiles(expanded, "*.dll", SearchOption.TopDirectoryOnly))
                {
                    var full = Path.GetFullPath(dll);
                    if (yielded.Add(full))
                    {
                        yield return full;
                    }
                }
            }
            else if (File.Exists(expanded))
            {
                var full = Path.GetFullPath(expanded);
                if (yielded.Add(full))
                {
                    yield return full;
                }
            }
            else if (yielded.Add(expanded))
            {
                yield return expanded;
            }
        }
    }

    private static string ExpandHint(string hint)
    {
        var expanded = Environment.ExpandEnvironmentVariables(hint).Trim();
        if (string.IsNullOrEmpty(expanded))
        {
            return string.Empty;
        }

        if (expanded.StartsWith("~"))
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            expanded = Path.Combine(home, expanded.TrimStart('~', Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }

        if (Path.IsPathRooted(expanded))
        {
            return expanded;
        }

        var combined = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, expanded));
        if (Directory.Exists(combined) || File.Exists(combined))
        {
            return combined;
        }

        return expanded;
    }

    private static Assembly? LoadAssembly(string candidate, ISet<string> loadedPaths, ISet<string> loadedNames)
    {
        if (File.Exists(candidate))
        {
            var full = Path.GetFullPath(candidate);
            if (!loadedPaths.Add(full))
            {
                return null;
            }

            return AssemblyLoadContext.Default.LoadFromAssemblyPath(full);
        }

        if (!loadedNames.Add(candidate))
        {
            return null;
        }

        return Assembly.Load(candidate);
    }

    private static string? TryFindSolutionRoot(string startPath)
    {
        try
        {
            var directory = new DirectoryInfo(startPath);
            while (directory != null)
            {
                if (directory.EnumerateFiles("*.sln", SearchOption.TopDirectoryOnly).Any())
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }
        }
        catch
        {
            // fall through and return null
        }

        return null;
    }

    private static IEnumerable<string> EnumerateModuleOutputDirectories(string solutionRoot)
    {
        foreach (var moduleDir in Directory.EnumerateDirectories(solutionRoot, "Deckster.Modules.*", SearchOption.TopDirectoryOnly))
        {
            foreach (var output in TryEnumerateModuleOutputs(moduleDir))
            {
                yield return output;
            }
        }
    }

    private static IEnumerable<string> TryEnumerateModuleOutputs(string moduleDir)
    {
        try
        {
            var binDir = Path.Combine(moduleDir, "bin");
            if (!Directory.Exists(binDir))
            {
                return Array.Empty<string>();
            }

            var latest = Directory.EnumerateDirectories(binDir)
                .SelectMany(configDir => Directory.EnumerateDirectories(configDir)
                    .Select(tfmdir => new DirectoryInfo(tfmdir)))
                .OrderByDescending(di => di.LastWriteTimeUtc)
                .FirstOrDefault();

            if (latest != null)
            {
                return new[] { latest.FullName };
            }
        }
        catch
        {
            // ignore directories we cannot read
        }

        return Array.Empty<string>();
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