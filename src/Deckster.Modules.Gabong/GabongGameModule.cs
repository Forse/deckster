using Deckster.Core.Modules;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.Gabong;

public class GabongGameModule : IGameModule
{
    public string Name => "Gabong";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<GabongGameHost>();
        services.AddControllers().AddApplicationPart(typeof(GabongGameModule).Assembly);
    }
}
