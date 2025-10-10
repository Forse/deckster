using Deckster.Core.Modules;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Modules.ChatRoom;

public class ChatRoomGameModule : IGameModule
{
    public string Name => "ChatRoom";

    public void ConfigureServer(IServiceCollection services)
    {
        services.AddTransient<ChatRoomHost>();
        services.AddControllers().AddApplicationPart(typeof(ChatRoomGameModule).Assembly);
    }
}
