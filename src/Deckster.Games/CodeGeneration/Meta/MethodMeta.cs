namespace Deckster.Games.CodeGeneration.Meta;

public class MethodMeta
{
    public required string Name { get; init; }
    public required List<ParameterMeta> Parameters { get; init; }
    public required MessageMeta ReturnType { get; init; }
}