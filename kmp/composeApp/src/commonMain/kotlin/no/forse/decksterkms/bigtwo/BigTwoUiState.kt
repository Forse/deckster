package no.forse.decksterkms.bigtwo

import no.forse.decksterkms.crazyeight.GameState
import no.forse.decksterlib.model.bigtwo.OtherBigTwoPlayer
import no.forse.decksterlib.model.common.Card

data class BigTwoUiState(
    val playerHand: List<Card>,
    val topOfPile: List<Card>,
    val isYourTurn: Boolean,
    val gameState: GameState,
    val otherPlayers: List<OtherBigTwoPlayer> = emptyList(),
    val winnerName: String? = null,
    val error: String?,
    val selectedCards: Set<Card> = emptySet(),
) {
    val canPlayCards: Boolean
        get() = isYourTurn && selectedCards.isNotEmpty()
}
