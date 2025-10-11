package no.forse.decksterkms.bigtwo

import BaseScreen
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.material.Button
import androidx.compose.material.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import no.forse.decksterkms.crazyeight.GameState
import no.forse.decksterkms.ui.GameCardIcon
import no.forse.decksterkms.ui.ShowHand
import no.forse.decksterlib.model.common.Card

@Composable
fun BigTwoScreen(viewModel: BigTwoViewModel, onBackpressed: () -> Unit) {
    BaseScreen(topBarTitle = "Big Two", onBackPressed = {
        viewModel.leave()
        onBackpressed.invoke()
    },modifier = Modifier.padding(16.dp)) {
        LaunchedEffect(Unit) {
            viewModel.initialize()
        }
        Text("Game: ${viewModel.gameId} ")
        if (viewModel.spectateMode) {
            Text("SPECTATOR MODE")
        } else {
            Text("Player type: "  + if (viewModel.asbot) "Bot" else "Human"  )
        }

        val state = viewModel.uiState.collectAsState().value
        BigTwoContent(
            state,
            onCardClicked = viewModel::onCardClicked,
            onPlaySelectedCards = viewModel::onPlaySelectedCards,
            onPass = viewModel::onPass,
        )
    }
}

@Composable
fun BigTwoContent(
    bigTwoUiState: BigTwoUiState,
    onCardClicked: (card: Card) -> Unit,
    onPlaySelectedCards: () -> Unit,
    onPass: () -> Unit,
) {
    Column(modifier = Modifier.fillMaxWidth()) {
        Row(modifier = Modifier.fillMaxWidth()) {
            Column(modifier = Modifier.weight(.8F)) {
                Text("Status: ", fontSize = 22.sp)
                if (bigTwoUiState.isYourTurn) {
                    if (bigTwoUiState.error == null) {
                        Text("It's your turn!", fontSize = 22.sp)
                        if (bigTwoUiState.selectedCards.isNotEmpty()) {
                            Text("${bigTwoUiState.selectedCards.size} card(s) selected", fontSize = 16.sp, color = Color.Blue)
                        }
                    } else {
                        Text(bigTwoUiState.error, fontSize = 22.sp, color = Color.Red)
                    }
                } else {
                    val text = when (bigTwoUiState.gameState) {
                        GameState.WAITING -> "Game not started"
                        GameState.STARTED -> "Waiting for other player to make a move..."
                        GameState.ENDED -> "Game ended"
                    }
                    Text(text, fontSize = 22.sp)
                }
            }
            Column(modifier = Modifier.weight(.2F)) {
                if (bigTwoUiState.canPlayCards) {
                    Button(onClick = onPlaySelectedCards, modifier = Modifier.width(120.dp)) {
                        Text("Play")
                    }
                    Spacer(modifier = Modifier.padding(vertical = 4.dp))
                }
                Button(onClick = onPass, modifier = Modifier.width(120.dp), enabled = bigTwoUiState.isYourTurn) {
                    Text("Pass")
                }
            }
        }
        Spacer(Modifier.padding(16.dp))

        if (bigTwoUiState.gameState == GameState.STARTED) {
            // Show other players
            if (bigTwoUiState.otherPlayers.isNotEmpty()) {
                Text("Other Players:", fontSize = 18.sp)
                bigTwoUiState.otherPlayers.forEach { player ->
                    Text("${player.name}: ${player.numberOfCards} cards", fontSize = 14.sp, modifier = Modifier.padding(vertical = 2.dp))
                }
                Spacer(Modifier.padding(8.dp))
            }

            // Top of pile
            if (bigTwoUiState.topOfPile.isNotEmpty()) {
                Text("Top of pile:", fontSize = 18.sp)
                Row {
                    bigTwoUiState.topOfPile.forEach { card ->
                        GameCardIcon(card, null)
                        Spacer(Modifier.padding(horizontal = 4.dp))
                    }
                }
            } else {
                Text("Pile is empty - play any valid combination", fontSize = 16.sp, color = Color.Gray)
            }

            Spacer(Modifier.padding(8.dp))

            Hand(bigTwoUiState, onCardClicked)
        }
        if (bigTwoUiState.gameState == GameState.ENDED) {
            Spacer(Modifier.padding(8.dp))
            Text("WINNER:", modifier = Modifier.fillMaxWidth().align(Alignment.CenterHorizontally), fontSize = 32.sp)
            Text(bigTwoUiState.winnerName ?: "?", modifier = Modifier.fillMaxWidth().align(Alignment.CenterHorizontally), fontSize = 32.sp)
        }
    }
}

@Composable
fun Hand(bigTwoUiState: BigTwoUiState, onCardClicked: (Card) -> Unit) {
    Text("Your cards:", fontSize = 20.sp)
    Spacer(Modifier.padding(8.dp))
    Row {
        bigTwoUiState.playerHand.forEach { card ->
            val isSelected = card in bigTwoUiState.selectedCards
            SelectableGameCard(card, isSelected, onCardClicked)
            Spacer(Modifier.padding(horizontal = 2.dp))
        }
    }
}

@Composable
fun SelectableGameCard(card: Card, isSelected: Boolean, onCardClicked: (Card) -> Unit) {
    Column(horizontalAlignment = Alignment.CenterHorizontally) {
        if (isSelected) {
            Text("✓", fontSize = 24.sp, color = Color.Green)
        } else {
            Spacer(Modifier.padding(vertical = 12.dp))
        }
        GameCardIcon(card, { onCardClicked(card) })
    }
}