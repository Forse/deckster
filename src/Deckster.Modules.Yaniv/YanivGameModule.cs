using Deckster.Core.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.Yaniv;

public class YanivGameModule : IGameModule
{
    public string Name => "Yaniv";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<YanivGameHost>();
        services.AddControllers().AddApplicationPart(typeof(YanivGameModule).Assembly);
    }
}
