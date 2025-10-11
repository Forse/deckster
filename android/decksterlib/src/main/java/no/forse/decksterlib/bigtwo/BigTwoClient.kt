package no.forse.decksterlib.bigtwo

import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.launch
import no.forse.decksterlib.DecksterServer
import no.forse.decksterlib.game.GameClientBase
import no.forse.decksterlib.model.bigtwo.GameStartedNotification
import no.forse.decksterlib.model.bigtwo.ItsYourTurnNotification
import no.forse.decksterlib.model.bigtwo.PassRequest
import no.forse.decksterlib.model.bigtwo.PlayCardsRequest
import no.forse.decksterlib.model.bigtwo.PlayerViewOfGame
import no.forse.decksterlib.model.common.Card
import no.forse.decksterlib.model.common.EmptyResponse
import no.forse.decksterlib.model.protocol.DecksterNotification
import no.forse.decksterlib.protocol.dtoType
import threadpoolScope

/**
 * BigTwo game.
 * Spec:
 * http://localhost:13992/bigtwo/metadata
 * http://localhost:13992/swagger/index.html
 */
class BigTwoClient(decksterServer: DecksterServer) :
    GameClientBase(decksterServer, "bigtwo") {

    override suspend fun onNotificationArrived(notif: DecksterNotification) {
        println("BigTwoClient ${joinedGame?.userUuid} onMessageArrived: $notif")
    }

    var currentState: PlayerViewOfGame? = null
        private set

    var gameStarted = CompletableDeferred<PlayerViewOfGame>()
        private set

    val yourTurnFlow: MutableSharedFlow<PlayerViewOfGame> = MutableSharedFlow(replay = 0, extraBufferCapacity = 1)

    private fun onGameStarted(notif: GameStartedNotification) {
        // GameStarted doesn't include player view - wait for ItsYourTurn
        println("Game started: ${notif.gameId}")
    }

    val bigTwoNotifications: Flow<DecksterNotification>?
        get() = joinedGame?.notificationFlow

    override fun onGameLeft() {
        currentState = null
        gameStarted = CompletableDeferred()
    }

    override fun onGameJoined() {
        threadpoolScope.launch {
            bigTwoNotifications!!.collect { event ->
                println ("Big two notif received, type: ${event.type}")
                when (event) {
                    is GameStartedNotification -> onGameStarted(event)
                    is ItsYourTurnNotification -> onYourTurn(event)
                }
            }
        }
    }

    private fun onYourTurn(event: ItsYourTurnNotification) {
        threadpoolScope.launch {
            yourTurnFlow.emit(event.playerViewOfGame)
        }
    }

    suspend fun passTurn(): EmptyResponse {
        guardNotSpectateMode()
        val playerId = joinedGameOrThrow.userUuid
        val typedMessage = PassRequest(dtoType(PassRequest::class), playerId)
        return sendAndReceive<EmptyResponse>(typedMessage)
    }

    suspend fun putCards(cards: List<Card>): PlayerViewOfGame {
        guardNotSpectateMode()
        val playerId = joinedGameOrThrow.userUuid
        val typedMessage = PlayCardsRequest(dtoType(PlayCardsRequest::class), playerId, cards)
        return sendAndReceive<PlayerViewOfGame>(typedMessage).also {
            this.currentState = it
        }
    }
}