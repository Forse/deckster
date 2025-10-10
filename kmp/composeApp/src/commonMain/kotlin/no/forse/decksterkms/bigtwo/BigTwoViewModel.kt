package no.forse.decksterkms.bigtwo

import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.CreationExtras
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import no.forse.decksterkms.crazyeight.CrazyEightViewModel
import no.forse.decksterkms.crazyeight.GameState
import no.forse.decksterlib.DecksterServer
import no.forse.decksterlib.crazyeights.BigTwoClient
import no.forse.decksterlib.model.common.Card
import no.forse.decksterlib.model.common.Suit
import no.forse.decksterlib.model.crazyeights.GameEndedNotification
import no.forse.decksterlib.model.crazyeights.GameStartedNotification
import no.forse.decksterlib.model.crazyeights.PlayerPutCardNotification
import no.forse.decksterlib.model.crazyeights.PlayerPutEightNotification
import no.forse.decksterlib.model.crazyeights.PlayerViewOfGame
import threadpoolScope
import kotlin.reflect.KClass

class BigTwoViewModel(
    val gameId: String,
    val asbot: Boolean,
    val spectateMode: Boolean,
    server: DecksterServer,
) : ViewModel() {
    private val bigTwoClient = BigTwoClient(server)

    private val _uiState = MutableStateFlow(
        BigTwoUiState(
            playerHand = emptyList(),
            isYourTurn = false,
            gameState = GameState.WAITING,
            error = null
        )
    )
    val uiState: StateFlow<BigTwoUiState> = _uiState.asStateFlow()

    // 1. create game in browser add a bot
    // 2. join game in the compose app
    // 3. start game in browser

    private fun List<Card>.getSuit(suit: Suit) = this.firstOrNull { it.suit == suit }
    private fun List<Card>.getRank(rank: Int) = this.firstOrNull { it.rank == rank }
    private var lockCardPlay = false

    private fun determineCardToPut(topOfPile: Card, currentSuit: Suit, cards: List<Card>): Card? {
        return cards.getSuit(currentSuit) ?: cards.getRank(topOfPile.rank)
    }

    suspend fun initialize() {
        bigTwoClient.prepareLoggedInGamme(bigTwoClient.decksterServer.accessToken!!)
        if (spectateMode) {
            bigTwoClient.spectate(gameId)

        } else {
            bigTwoClient.join(gameId)
        }

        threadpoolScope.launch {
            bigTwoClient.bigTwoNotifications?.collect { event ->
                when (event) {
                    is PlayerPutCardNotification, is PlayerPutEightNotification -> _uiState.update {
                        it.copy(

                        )
                    }

                    is GameEndedNotification -> _uiState.update {
                        it.copy(
                            gameState = GameState.ENDED
                        )
                    }

                    is GameStartedNotification -> _uiState.update {
                        it.copy(
                            gameState = GameState.STARTED,
                            playerHand = event.playerViewOfGame.cards,
                        )
                    }
                }
            }
        }

        threadpoolScope.launch {
            bigTwoClient.yourTurnFlow.collect { playerView ->
                onYourTurn(playerView)
            }
        }
    }

    private suspend fun onYourTurn(playerView: PlayerViewOfGame) {
        _uiState.update {
            it.copy(
                playerHand = playerView.cards,
            )
        }
        if (asbot) {
            yourTurnAsBot(playerView)
        }
    }

    private suspend fun yourTurnAsBot(playerView: PlayerViewOfGame) {
        delay(1000)

        val cardToPut =
            determineCardToPut(playerView.topOfPile, playerView.currentSuit, playerView.cards)
        if (cardToPut != null) {

            println("XXX put card: $cardToPut")

            // TODO: support many cards
            bigTwoClient.putCards(listOf(cardToPut))
        } else {
                println("XXX will pass turn")
                bigTwoClient.passTurn()
        }

        // new state, while waiting for
        _uiState.update {
            it.copy(
                playerView.cards,
            )
        }
        delay(300) // Wait a bit in case the other player is a bot as well - things will happen fast
    }

    fun leave() {
        bigTwoClient.leaveGame()
    }

    fun onCardClicked(card: Card) {
        _uiState.update {
            it.copy(error = null)
        }

        if (asbot) return
        if (!_uiState.value.isYourTurn) {
            println("Attempted to play card while not your turn")
            return
        }

        if (!lockCardPlay) {
            lockCardPlay = true
            tryUserAction {
                // TODO: support many cards
                playCard(listOf(card))
                lockCardPlay = false
            }
        }
    }

    suspend fun playCard(card: List<Card>) {
        println("Player putting card: $card")
        bigTwoClient.putCards(card)
        // _uiState.update {  it.copy(currentSuit = card.suit) }
    }

    fun onPass() {
        tryUserAction {
            bigTwoClient.passTurn()
            _uiState.update { it.copy(isYourTurn = false) }
        }
    }

    private fun tryUserAction(action: suspend () -> Unit) {
        viewModelScope.launch {
            try {
                lockCardPlay = true
                action.invoke()
            } catch (ex: Exception) {
                _uiState.update {
                    it.copy(error = ex.message)
                }
            } finally {
                lockCardPlay = false
            }
        }
    }

    class Factory(
        private val gameId: String,
        private val asBot: Boolean,
        private val spectateMode: Boolean,
        private val server: DecksterServer
    ) : ViewModelProvider.Factory {
        override fun <T : ViewModel> create(modelClass: KClass<T>, extras: CreationExtras): T {
            return CrazyEightViewModel(gameId, asBot, spectateMode, server) as T
        }
    }
}