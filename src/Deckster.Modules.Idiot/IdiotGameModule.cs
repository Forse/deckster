using Deckster.Core.Modules;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.Idiot;

public class IdiotGameModule : IGameModule
{
    public string Name => "Idiot";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<IdiotGameHost>();
        services.AddControllers().AddApplicationPart(typeof(IdiotGameModule).Assembly);
    }
}
