package no.forse.deckster

import com.fasterxml.jackson.databind.*
import io.ktor.serialization.jackson.*
import io.ktor.server.application.*
import io.ktor.server.plugins.contentnegotiation.*
import io.ktor.server.plugins.defaultheaders.*
import io.ktor.server.request.receive
import io.ktor.server.response.*
import io.ktor.server.routing.*
import kotlinx.coroutines.awaitCancellation
import no.forse.deckster.chat.ChatMessage
import no.forse.deckster.chat.LoginUserInput
import no.forse.decksterlib.authentication.LoginModel
import no.forse.decksterlib.authentication.UserModel
import no.forse.decksterlib.model.core.GameInfo

fun Application.configureRouting() {
    routing {
        post("/test") {
            val input = call.receive<ChatMessage>()
            println("Got $input")
            call.respond(Test())
        }

        get("/chat/login/{gameId}/{user}") {
            val gameId = call.parameters["gameId"]!!
            val user = call.parameters["user"]!!
            ServerState.chatRooms.getGame(GameInfo(gameId)).login(LoginModel(
                username = user,
                password = "1234"
            ))
            call.respondText("OK")
        }

        get("/chat/creategame") {
            call.respond(
                ServerState.chatRooms.createGame()
            )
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

