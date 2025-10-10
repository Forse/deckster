using Deckster.Core.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.CrazyEights;

public class CrazyEightsGameModule : IGameModule
{
    public string Name => "CrazyEights";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<CrazyEightsGameHost>();
        services.AddControllers().AddApplicationPart(typeof(CrazyEightsGameModule).Assembly);
    }
}
