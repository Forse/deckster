package no.forse.deckster

import io.ktor.server.application.serverConfig
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import no.forse.decksterlib.DecksterServer
import no.forse.decksterlib.authentication.LoginModel
import no.forse.decksterlib.chatroom.ChatRoomClient
import kotlin.concurrent.thread

object ServerState {

    val server = DecksterServer(
        hostAddress = "127.0.0.1"
    )
    val chatClient = ChatRoomClient(server)

    val threadPoolScope = CoroutineScope(Dispatchers.IO)

    fun initialize() {
        threadPoolScope.launch {
            println("Attempting login...")
            try {
                chatClient.login(
                    LoginModel(
                        username = "DecksterRestServer",
                        password = "1234"
                    )
                )
                val game = chatClient.createGame()
                println("Created game: ${game.id}")
                chatClient.join(game.id)
                println("Logged in OK and joined game")
            } catch (ex: Exception) {
                println("Login to chat failed: $ex")
            }
        }
    }
}