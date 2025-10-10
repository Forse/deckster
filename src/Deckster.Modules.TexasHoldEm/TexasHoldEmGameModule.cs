using Deckster.Core.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.TexasHoldEm;

public class TexasHoldEmGameModule : IGameModule
{
    public string Name => "TexasHoldEm";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<TexasHoldEmGameHost>();
        services.AddControllers().AddApplicationPart(typeof(TexasHoldEmGameModule).Assembly);
    }
}
