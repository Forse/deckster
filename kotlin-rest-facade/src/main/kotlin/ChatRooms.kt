package no.forse.deckster

import kotlinx.coroutines.runBlocking
import no.forse.decksterlib.DecksterServer
import no.forse.decksterlib.authentication.LoginModel
import no.forse.decksterlib.chatroom.ChatRoomClient
import no.forse.decksterlib.model.chatroom.ChatRoom
import no.forse.decksterlib.model.core.GameInfo

@JvmInline
value class UserName(val value: String)

/**
 * A holder for multiple chatrooms
 */
class ChatRooms(private val server: DecksterServer) {
    val chatClients = mutableMapOf<GameInfo, ChatRoomClient>()
    val users = mutableMapOf<UserName, ChatRoomClient>()

    fun getGameForUser(user: String): ChatRoomClient =
        users[UserName(user)] ?: throw IllegalStateException("User $user not found in game")

    fun getGame(gameId: GameInfo) = chatClients[gameId]
        ?: throw IllegalStateException("GameId ${gameId} not found")

    suspend fun createGame(): GameInfo {
        // Create game amd server user
        val chatRoomClient = ChatRoomClient(server)

        chatRoomClient.login(LoginModel(
            username = "facade_server_user",
            password = "1234"
        ))

        val game = chatRoomClient.createGame()
        chatClients[game] = chatRoomClient
        return game
    }

    suspend fun loginUser(game: GameInfo, user: String) {
        val chatClient = getGame(game)
        println("Attempting login...")
        try {
            chatClient.login(
                LoginModel(
                    username = user,
                    password = "1234"
                )
            )
            println("Created game: ${game.id}")
            chatClient.join(game.id)
            users[UserName(user)] = chatClient
            println("Logged in OK and joined game")
        } catch (ex: Exception) {
            println("Login to chat failed: $ex")
        }
    }

    fun logoutUser(user: String) {
        val game = getGameForUser(user)
        runBlocking {
            game.leaveGame()
        }
    }

    fun say(user: String, text: String) {
        val chatRoom = getGameForUser(user)
        runBlocking {
            chatRoom.chatAsync(text)
        }
    }
}