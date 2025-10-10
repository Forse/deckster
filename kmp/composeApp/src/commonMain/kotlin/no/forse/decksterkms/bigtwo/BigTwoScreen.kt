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
            onPass = viewModel::onPass,
        )
    }
}

@Composable
fun BigTwoContent(
    bigTwoUiState: BigTwoUiState,
    onCardClicked: (card: Card) -> Unit,
    onPass: () -> Unit,
) {
    Column(modifier = Modifier.fillMaxWidth()) {
        Row(modifier = Modifier.fillMaxWidth()) {
            Column(modifier = Modifier.weight(.8F)) {
                Text("Status: ", fontSize = 22.sp)
                if (bigTwoUiState.isYourTurn) {
                    if (bigTwoUiState.error == null) {
                        Text("It's your turn!", fontSize = 22.sp)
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
                Button(onClick = onPass, modifier = Modifier.width(120.dp)) {
                    Text("Pass")
                }
            }
        }
        Spacer(Modifier.padding(16.dp))

        if (bigTwoUiState.gameState == GameState.STARTED) {
            // top of pile
            bigTwoUiState.topOfPile.map { card ->
                // TODO: offset cards.
                GameCardIcon(card, null)
            }

            Spacer(Modifier.padding(8.dp))


            Hand(bigTwoUiState, onCardClicked)
        }
        if (bigTwoUiState.gameState == GameState.ENDED) {
            Spacer(Modifier.padding(8.dp))
            Text("LOSER:", modifier = Modifier.fillMaxWidth().align(Alignment.CenterHorizontally), fontSize = 32.sp)
            Text(bigTwoUiState.nameOfLooser ?: "?", modifier = Modifier.fillMaxWidth().align(Alignment.CenterHorizontally), fontSize = 32.sp)
        }
    }
}

@Composable
fun Hand(bigTwoUiState: BigTwoUiState, onCardClicked: (Card) -> Unit) {
    Text("Your cards:", fontSize = 20.sp)
    Spacer(Modifier.padding(8.dp))
    Row {
        // hand
        ShowHand(bigTwoUiState.playerHand, onCardClicked)
    }
}