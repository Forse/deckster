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

    val threadPoolScope = CoroutineScope(Dispatchers.IO)
    lateinit var chatRooms: ChatRooms

    fun initialize() {
        chatRooms = ChatRooms(server)
    }
}