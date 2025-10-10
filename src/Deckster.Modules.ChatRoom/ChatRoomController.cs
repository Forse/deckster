using Deckster.Modules.ChatRoom;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Server.Controllers;

[Route("chatroom")]
public class ChatRoomController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<ChatRoomHost, Deckster.Games.ChatRoom.ChatRoom>(hostRegistry, repo);
