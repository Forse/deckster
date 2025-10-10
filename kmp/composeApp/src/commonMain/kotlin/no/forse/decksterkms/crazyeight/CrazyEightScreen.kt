package no.forse.decksterkms.crazyeight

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
import no.forse.decksterkms.ui.GameCardIcon
import no.forse.decksterkms.ui.ShowHand
import no.forse.decksterlib.model.common.Card
import no.forse.decksterlib.model.common.Suit

@Composable
fun CrazyEightScreen(viewModel: CrazyEightViewModel, onBackpressed: () -> Unit) {
    BaseScreen(topBarTitle = "Crazy Eights", onBackPressed = {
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
        CrazyEightContent(
            state,
            onCardClicked = viewModel::onCardClicked,
            onSuitSelected = viewModel::onSuitSelected,
            onDrawCard = viewModel::onDrawCard,
            onPass = viewModel::onPass,
        )
    }
}

@Composable
fun CrazyEightContent(
    crazyEightUiState: CrazyEightUiState,
    onCardClicked: (card: Card) -> Unit,
    onSuitSelected: (Suit) -> Unit,
    onDrawCard: () -> Unit,
    onPass: () -> Unit,
) {
    Column(modifier = Modifier.fillMaxWidth()) {
        Row(modifier = Modifier.fillMaxWidth()) {
            Column(modifier = Modifier.weight(.8F)) {
                Text("Status: ", fontSize = 22.sp)
                if (crazyEightUiState.isYourTurn) {
                    if (crazyEightUiState.error == null) {
                        Text("It's your turn!", fontSize = 22.sp)
                    } else {
                        Text(crazyEightUiState.error, fontSize = 22.sp, color = Color.Red)
                    }
                } else {
                    val text = when (crazyEightUiState.gameState) {
                        GameState.WAITING -> "Game not started"
                        GameState.STARTED -> "Waiting for other player to make a move..."
                        GameState.ENDED -> "Game ended"
                    }
                    Text(text, fontSize = 22.sp)
                }
            }
            Column(modifier = Modifier.weight(.2F)) {
                Button(onClick = onDrawCard, modifier = Modifier.width(120.dp)) {
                    Text("Draw card")
                }
                Spacer(modifier = Modifier.padding(vertical = 4.dp))
                Button(onClick = onPass, modifier = Modifier.width(120.dp)) {
                    Text("Pass")
                }
            }
        }
        Spacer(Modifier.padding(16.dp))

        if (crazyEightUiState.gameState == GameState.STARTED) {
            // top of pile
            GameCardIcon(crazyEightUiState.topOfPile, null)
            Text("Current suit: ${crazyEightUiState.currentSuit}", modifier = Modifier.padding(top = 8.dp), fontSize = 22.sp)

            Spacer(Modifier.padding(8.dp))

            if (crazyEightUiState.doSuitQuestion) {
                SuitQuestion(onSuitSelected)
            } else {
                Hand(crazyEightUiState, onCardClicked)
            }
        }
        if (crazyEightUiState.gameState == GameState.ENDED) {
            Spacer(Modifier.padding(8.dp))
            Text("LOSER:", modifier = Modifier.fillMaxWidth().align(Alignment.CenterHorizontally), fontSize = 32.sp)
            Text(crazyEightUiState.loseName ?: "?", modifier = Modifier.fillMaxWidth().align(Alignment.CenterHorizontally), fontSize = 32.sp)
        }
    }
}

@Composable
fun SuitQuestion(onSuitSelected: (Suit) -> Unit) {
    Text("Choose suit to change to:", modifier = Modifier.padding(16.dp), color = Color.Blue, fontSize = 24.sp)
    Row {
        GameCardIcon(Card(1, Suit.Spades), { onSuitSelected(Suit.Spades) } )
        Spacer(Modifier.padding(horizontal = 4.dp))
        GameCardIcon(Card(1, Suit.Hearts), { onSuitSelected(Suit.Hearts) } )
        Spacer(Modifier.padding(horizontal = 4.dp))
        GameCardIcon(Card(1, Suit.Clubs), { onSuitSelected(Suit.Clubs) } )
        Spacer(Modifier.padding(horizontal = 4.dp))
        GameCardIcon(Card(1, Suit.Diamonds), { onSuitSelected(Suit.Diamonds) } )

    }
}

@Composable
fun Hand(crazyEightUiState: CrazyEightUiState, onCardClicked: (Card) -> Unit) {
    Text("Your cards:", fontSize = 20.sp)
    Spacer(Modifier.padding(8.dp))
    Row {
        // hand
        ShowHand(crazyEightUiState.playerHand, onCardClicked)
    }
}
