using Deckster.Core.Modules;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.Uno;

public class UnoGameModule : IGameModule
{
    public string Name => "Uno";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<UnoGameHost>();
        services.AddControllers().AddApplicationPart(typeof(UnoGameModule).Assembly);
    }
}
