using Deckster.CodeGenerator.CSharp;
using Deckster.CodeGenerator.Generators;
using Deckster.CodeGenerator.IO;
using Deckster.Core.Protocol;
using Deckster.Games;
using Deckster.Games.CodeGeneration;
using Deckster.Games.CodeGeneration.Meta;
using Deckster.Server;
using Deckster.Server.Configuration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;

namespace Deckster.CodeGenerator;

public class Program
{
    public static async Task<int> Main(string[] argz)
    {
        try
        {
            Console.WriteLine("Generating code!");
            var gitDirectory = GetGitPath();
            
            Console.WriteLine($"git path: {gitDirectory}");

            await GenerateOpenApiForEverythingAsync(gitDirectory);
            await GenerateOpenApiSchemaForMessagesAsync(gitDirectory);
            await GenerateClientsAsync(gitDirectory);
            
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 1;
        }
    }

    private static async Task GenerateOpenApiSchemaForMessagesAsync(DirectoryInfo gitDirectory)
    {
        var openapi = new OpenApiDocumentGenerator(typeof(DecksterMessage));
        gitDirectory.GetFile("generated", "deckster.opeanpi.json");
        await openapi.WriteAsJsonAsync(gitDirectory.GetFile("generated", "deckster.opeanpi.json"));
        await openapi.WriteAsYamlAsync(gitDirectory.GetFile("generated", "deckster.opeanpi.yaml"));
    }

    private static async Task GenerateOpenApiForEverythingAsync(DirectoryInfo gitDirectory)
    {
        using var server = new TestServer(new WebHostBuilder()
            .ConfigureServices(s => Startup.ConfigureServices(s, new DecksterConfig()))
            .Configure(Startup.Configure)
        );

        {
            var response = await server.CreateClient().GetAsync("/swagger/v1/swagger.json");
            var yaml = await response.Content.ReadAsStringAsync();

            await gitDirectory.GetFile("generated", "shebang.opeanpi.json")
                .WriteAllTextAsync(yaml);
        }

        {
            var response = await server.CreateClient().GetAsync("/swagger/v1/swagger.yaml");
            var yaml = await response.Content.ReadAsStringAsync();

            await gitDirectory.GetFile("generated", "shebang.opeanpi.yaml")
                .WriteAllTextAsync(yaml);
            
            await gitDirectory.GetFile("decksterapi.yml").WriteAllTextAsync(yaml);
        }
    }

    private static DirectoryInfo GetGitPath()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory != null && directory.GetDirectories(".git").Length == 0)
        {
            directory = directory.Parent;
        }

        return directory ?? throw new InvalidOperationException("Could not find .git path");
    }

    private static async Task GenerateClientsAsync(DirectoryInfo gitDirectory)
    {
        var baseType = typeof(GameObject);
        var types = baseType.Assembly.GetTypes()
            .Where(t => t is {IsClass: true, IsAbstract: false} && baseType.IsAssignableFrom(t))
            .ToArray();

        var kotlinDirectory = gitDirectory.GetCleanSubDirectory("generated", "kotlin");
        var godotDirectory = gitDirectory.GetCleanSubDirectory("generated", "godot");
        var typeScriptDirectory = gitDirectory.GetSubDirectory("generated", "typescript");
        if (!typeScriptDirectory.Exists)
        {
            typeScriptDirectory.Create();
        }

        // Collect types per game for TypeScript generation
        var gameTypesMap = new Dictionary<string, HashSet<Type>>();
        var gameClients = new List<(Type gameType, GameMeta gameMeta, CSharpGameMeta csharpMeta)>();

        foreach (var type in types)
        {
            if (CSharpGameMeta.TryGetFor(type, out var gameMeta))
            {
                await GenerateCsharpAsync(gitDirectory, type, gameMeta);

                var gameName = type.Name.Replace("Game", "");
                var gameTypes = new HashSet<Type>();

                // Collect types for this game
                foreach (var notification in gameMeta.Notifications)
                {
                    gameTypes.Add(notification.MessageType);
                }

                foreach (var method in gameMeta.Methods)
                {
                    gameTypes.Add(method.Request.ParameterType);
                    gameTypes.Add(method.ResponseType);
                }

                gameTypesMap[gameName] = gameTypes;

                if (GameMeta.TryGetFor(type, out var game))
                {
                    await GenerateKotlinAsync(kotlinDirectory, type, game);
                    await GenerateGodotAsync(godotDirectory, type, game);
                    gameClients.Add((type, game, gameMeta));
                }
            }
        }

        // Determine shared vs game-specific types
        var allTypes = new HashSet<Type>();
        foreach (var gameTypes in gameTypesMap.Values)
        {
            foreach (var type in gameTypes)
            {
                allTypes.Add(type);
            }
        }

        var sharedTypes = new HashSet<Type>();
        var gameSpecificTypes = new Dictionary<string, HashSet<Type>>();

        foreach (var type in allTypes)
        {
            var gamesUsingType = gameTypesMap.Where(kvp => kvp.Value.Contains(type)).Select(kvp => kvp.Key).ToList();

            if (gamesUsingType.Count > 1)
            {
                sharedTypes.Add(type);
            }
            else if (gamesUsingType.Count == 1)
            {
                var gameName = gamesUsingType[0];
                if (!gameSpecificTypes.ContainsKey(gameName))
                {
                    gameSpecificTypes[gameName] = new HashSet<Type>();
                }
                gameSpecificTypes[gameName].Add(type);
            }
        }

        // Generate shared TypeScript types
        var sharedTypeGenerator = new TypeScriptTypeGenerator();
        foreach (var type in sharedTypes)
        {
            sharedTypeGenerator.AddType(type);
        }
        sharedTypeGenerator.GenerateTypes();
        await sharedTypeGenerator.WriteToAsync(typeScriptDirectory.GetFile("types.ts"));

        // Generate game-specific TypeScript types and clients
        foreach (var (gameType, game, csharpMeta) in gameClients)
        {
            var gameName = gameType.Name.Replace("Game", "");
            var ns = gameType.Namespace?.Split('.').LastOrDefault()?.ToLowerInvariant() ?? throw new Exception($"OMG CANT HAZ NAEMSPAZE OF ITZ TAYP '{gameType.Name}'");

            // Generate game-specific types
            if (gameSpecificTypes.TryGetValue(gameName, out var specificTypes))
            {
                var gameTypeGenerator = new TypeScriptTypeGenerator();
                foreach (var type in specificTypes)
                {
                    gameTypeGenerator.AddType(type);
                }
                gameTypeGenerator.GenerateTypes();

                var gameTypeFile = typeScriptDirectory.GetFile(ns, "types.ts");
                await gameTypeGenerator.WriteToAsync(gameTypeFile);
            }

            // Generate client
            var gameSpecificTypeNames = gameSpecificTypes.ContainsKey(gameName)
                ? gameSpecificTypes[gameName].Select(t => t.Name).ToHashSet()
                : new HashSet<string>();
            await GenerateTypeScriptAsync(typeScriptDirectory, gameType, game, gameSpecificTypeNames);
        }
    }

    private static async Task GenerateCsharpAsync(DirectoryInfo gitDirectory, Type gameType, CSharpGameMeta game)
    {
        var ns = gameType.Namespace?.Split('.').LastOrDefault() ?? throw new Exception($"OMG CANT HAZ NAEMSPAZE OF ITZ TAYP '{gameType.Name}'");
        var csharp = new CsharpClientGenerator(game, $"Deckster.Client.Games.{ns}");
        
        var clientDirectory = gitDirectory.GetCleanSubDirectory("src", "Deckster.Client", "Games", game.Name);
        await csharp.WriteToAsync(clientDirectory.GetFile($"{game.Name}Client.g.cs"));
    }

    private static async Task GenerateKotlinAsync(DirectoryInfo kotlinDirectory, Type type, GameMeta game)
    {
        var ns = type.Namespace?.Split('.').LastOrDefault()?.ToLowerInvariant() ?? throw new Exception($"OMG CANT HAZ NAEMSPAZE OF ITZ TAYP '{type.Name}'");
        var file = kotlinDirectory.GetFile("no.forse.decksterlib",  ns, $"{game.Name}Client.kt");

        Console.WriteLine(file);
        var kotlin = new KotlinClientGenerator(game, $"no.forse.decksterlib.{ns}");
        await kotlin.WriteToAsync(file);
    }

    private static async Task GenerateTypeScriptAsync(DirectoryInfo typeScriptDirectory, Type type, GameMeta game, HashSet<string> gameSpecificTypeNames)
    {
        var ns = type.Namespace?.Split('.').LastOrDefault()?.ToLowerInvariant() ?? throw new Exception($"OMG CANT HAZ NAEMSPAZE OF ITZ TAYP '{type.Name}'");
        var file = typeScriptDirectory.GetFile(ns, $"{game.Name}Client.ts");

        Console.WriteLine(file);
        var typeScript = new TypeScriptClientGenerator(game, ns, gameSpecificTypeNames);
        await typeScript.WriteToAsync(file);
    }

    private static async Task GenerateGodotAsync(DirectoryInfo godotDirectory, Type type, GameMeta game)
    {
        var ns = type.Namespace?.Split('.').LastOrDefault()?.ToLowerInvariant() ?? throw new Exception($"OMG CANT HAZ NAEMSPAZE OF ITZ TAYP '{type.Name}'");
        var file = godotDirectory.GetFile(ns, $"{game.Name}Client.gd");

        Console.WriteLine(file);
        var godot = new GodotClientGenerator(game, $"{game.Name}Client");
        await godot.WriteToAsync(file);
    }
}
