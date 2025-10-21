package no.forse.deckster

import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import no.forse.deckster.robloxcloud.RobloxCloud
import no.forse.decksterlib.DecksterServer

object ServerState {

    val server = DecksterServer(
        hostAddress = "127.0.0.1"
    )

    val threadPoolScope = CoroutineScope(Dispatchers.IO)
    lateinit var chatRooms: ChatRooms

    fun initialize() {
        chatRooms = ChatRooms(server, RobloxCloud())
    }
}