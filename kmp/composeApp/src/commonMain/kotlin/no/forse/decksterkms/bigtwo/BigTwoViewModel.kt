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
import no.forse.decksterlib.bigtwo.BigTwoClient
import no.forse.decksterlib.model.bigtwo.AllOtherPlayersPassedNotification
import no.forse.decksterlib.model.bigtwo.GameEndedNotification
import no.forse.decksterlib.model.bigtwo.GameStartedNotification
import no.forse.decksterlib.model.bigtwo.PlayerIsDoneNotification
import no.forse.decksterlib.model.bigtwo.PlayerPassedNotification
import no.forse.decksterlib.model.bigtwo.PlayerPutCardsNotification
import no.forse.decksterlib.model.bigtwo.PlayerViewOfGame
import no.forse.decksterlib.model.common.Card
import no.forse.decksterlib.model.common.Suit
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
            topOfPile = emptyList(),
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

    private fun determineCardToPut(topOfPile: List<Card>, cards: List<Card>): Card? {
        // TODO: currently puts random card
        return cards.firstOrNull()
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
                    is PlayerPutCardsNotification -> _uiState.update {
                        it.copy(
                            topOfPile = event.cards,
                            selectedCards = emptySet(),
                            isYourTurn = false,
                        )
                    }
                    is PlayerPassedNotification -> _uiState.update {
                        it.copy(
                            isYourTurn = false,
                        )
                    }
                    is AllOtherPlayersPassedNotification -> _uiState.update {
                        it.copy(
                            topOfPile = emptyList(),
                        )
                    }
                    is PlayerIsDoneNotification -> {
                        // Player has finished all cards, update their card count
                        _uiState.update { state ->
                            val updatedPlayers = state.otherPlayers.map { player ->
                                if (player.playerId == event.playerId) {
                                    player.copy(numberOfCards = 0)
                                } else {
                                    player
                                }
                            }
                            state.copy(otherPlayers = updatedPlayers)
                        }
                    }
                    is GameEndedNotification -> _uiState.update {
                        it.copy(
                            gameState = GameState.ENDED,
                            winnerName = event.winnerName
                        )
                    }
                    is GameStartedNotification -> _uiState.update {
                        it.copy(
                            gameState = GameState.STARTED,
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
                topOfPile = playerView.topOfPile,
                otherPlayers = playerView.otherPlayers,
                error = null,
                isYourTurn = true,
                selectedCards = emptySet(),
            )
        }
        if (asbot) {
            yourTurnAsBot(playerView)
        }
    }

    private suspend fun yourTurnAsBot(playerView: PlayerViewOfGame) {
        delay(1000)

        val cardToPut =
            determineCardToPut(playerView.cards, playerView.cards)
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
        if (asbot) return
        if (!_uiState.value.isYourTurn) {
            println("Attempted to play card while not your turn")
            return
        }

        // Toggle card selection
        _uiState.update { state ->
            val newSelection = if (card in state.selectedCards) {
                state.selectedCards - card
            } else {
                state.selectedCards + card
            }
            state.copy(selectedCards = newSelection, error = null)
        }
    }

    fun onPlaySelectedCards() {
        val cardsToPlay = _uiState.value.selectedCards.toList()
        if (cardsToPlay.isEmpty()) return

        tryUserAction {
            playCards(cardsToPlay)
        }
    }

    suspend fun playCards(cards: List<Card>) {
        println("Player putting cards: $cards")
        bigTwoClient.putCards(cards)
        _uiState.update { it.copy(isYourTurn = false, selectedCards = emptySet()) }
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
            return BigTwoViewModel(gameId, asBot, spectateMode, server) as T
        }
    }
}