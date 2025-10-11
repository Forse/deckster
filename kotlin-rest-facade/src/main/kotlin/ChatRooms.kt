package no.forse.deckster

import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.launch
import kotlinx.coroutines.runBlocking
import no.forse.deckster.robloxcloud.RobloxCloud
import no.forse.decksterlib.DecksterServer
import no.forse.decksterlib.authentication.LoginModel
import no.forse.decksterlib.chatroom.ChatRoomClient
import no.forse.decksterlib.model.chatroom.ChatNotification
import no.forse.decksterlib.model.core.GameInfo
import threadpoolScope

@JvmInline
value class UserName(val value: String)

/**
 * A holder for multiple chatrooms
 */
class ChatRooms(private val server: DecksterServer, private val robloxCloud: RobloxCloud) {
    // Clients indended for server admin commands or server-to-roblox dispatching
    // 1 per game
    val masterClients = mutableMapOf<GameInfo, ChatRoomClient>()

    // User clients
    // 1 per user (n per game)
    val users = mutableMapOf<UserName, ChatRoomClient>()

    fun getGameForUser(user: String): ChatRoomClient =
        users[UserName(user)] ?: throw IllegalStateException("User $user not found in game")


    suspend fun createGame(): GameInfo {
        // Create game amd server user
        val chatRoomClient = ChatRoomClient(server)

        chatRoomClient.login(LoginModel(
            username = "facade_server_user",
            password = "1234"
        ))

        val game = chatRoomClient.createGame()
        chatRoomClient.join(game.id)
        masterClients[game] = chatRoomClient
        robloxCloud.startForwardingChat(chatRoomClient.playerSaid!!, game.id)
        startStoringChatForPoll(game.id, chatRoomClient.playerSaid!!)
        startMappingNames()
        return game
    }

    private fun startMappingNames() {
    }

    val chatMsgBuffer = ArrayDeque<Pair<String, String>>()
    private fun startStoringChatForPoll(gameId: String, playerSaid: Flow<ChatNotification>) {
        threadpoolScope.launch {
            playerSaid.collect { chatNotif ->
                val formattedMsg = "${chatNotif.sender}: ${chatNotif.message}"
                chatMsgBuffer.add(gameId to formattedMsg)
                println("Got chat msg  from ${chatNotif.sender}. Putting in buffer that is now size " + chatMsgBuffer.size)
            }
        }
    }

    suspend fun loginUser(game: GameInfo, user: String) {
        println("Attempting login...")
        try {
            // We need a separate Client per user the way it's modelled now
            val chatClient = ChatRoomClient(server)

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

    fun getOldestExternalChat(gameId: String): String? {
        try {
            val elem = chatMsgBuffer.firstOrNull {
                it.first == gameId
            }
            if (elem != null) chatMsgBuffer.remove(elem)
            return elem?.second
        } catch (ex: NoSuchElementException) {
            return null
        }
    }
}