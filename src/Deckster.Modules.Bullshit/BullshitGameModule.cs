using Deckster.Core.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.Bullshit;

public class BullshitGameModule : IGameModule
{
    public string Name => "Bullshit";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<BullshitGameHost>();
        services.AddControllers().AddApplicationPart(typeof(BullshitGameModule).Assembly);
    }
}
