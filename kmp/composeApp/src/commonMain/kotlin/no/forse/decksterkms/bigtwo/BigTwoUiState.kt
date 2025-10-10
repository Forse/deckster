package no.forse.decksterkms.bigtwo

import no.forse.decksterkms.crazyeight.GameState
import no.forse.decksterlib.model.common.Card

data class BigTwoUiState(
    val playerHand: List<Card>,
    val topOfPile: List<Card>,
    val isYourTurn: Boolean,
    val gameState: GameState,
    val nameOfLooser: String? = null,
    val error: String?,
)
