package no.forse.deckster

import com.fasterxml.jackson.databind.*
import io.ktor.http.HttpStatusCode
import io.ktor.serialization.jackson.*
import io.ktor.server.application.*
import io.ktor.server.plugins.contentnegotiation.*
import io.ktor.server.plugins.defaultheaders.*
import io.ktor.server.request.receive
import io.ktor.server.response.*
import io.ktor.server.routing.*
import io.ktor.util.reflect.TypeInfo
import kotlinx.coroutines.awaitCancellation
import no.forse.deckster.chat.ChatMessage
import no.forse.deckster.chat.LoginUserInput
import no.forse.decksterlib.authentication.LoginModel
import no.forse.decksterlib.authentication.UserModel
import no.forse.decksterlib.model.core.GameInfo

fun Application.configureRouting() {
    routing {
        post("/testpost") {
            val input = call.receive<ChatMessage>()
            println("Got $input")
            call.respond(Test())
        }

        get("/test") {
            println("OK")
            call.respond("OK")
        }


        get("/chat/creategame") {
            call.respond(
                ServerState.chatRooms.createGame()
            )
        }

        get("/chat/poll/{gameId}") {
            // Get 1 and only 1 chat msg from FIFO queue
            // Use game id where space is replaced by underscore
            val gameId = call.pathParameters["gameId"]!!.replace("_", " ")
            val msg = ServerState.chatRooms.getOldestExternalChat(gameId)
            if (msg != null) call.respond(msg)
            else call.respond(HttpStatusCode.NotModified)
        }

        post("/chat/login/user") {
            val input = call.receive<LoginUserInput>()
            call.respond(
                ServerState.chatRooms.loginUser(
                    GameInfo(input.gameId),
                    input.user,
                )
            )
        }

        post("/chat/say") {
            val input = call.receive<ChatMessage>()
            ServerState.chatRooms.say(input.fromUser, input.text)
            call.respondText("OK")
        }
    }
}


data class Test(
    val kake: String = "ost",
    val drikke: Int = 2
)


