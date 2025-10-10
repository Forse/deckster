using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Core.Modules;

public interface IGameModule
{
    string Name { get; }
    void ConfigureServer(IServiceCollection services);
}