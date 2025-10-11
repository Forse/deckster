package no.forse.decksterkms

import androidx.compose.ui.window.Window
import androidx.compose.ui.window.application
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import java.net.URLDecoder
import java.net.URLEncoder
import java.nio.charset.StandardCharsets
import no.forse.decksterandroid.chatroom.Chat
import no.forse.decksterandroid.chatroom.ChatViewModel
import no.forse.decksterandroid.gamebrowser.GamesLobby
import no.forse.decksterandroid.gamebrowser.GamesLobbyViewModel
import no.forse.decksterandroid.login.AppRepository
import no.forse.decksterandroid.login.LoginScreen
import no.forse.decksterandroid.login.LoginViewModel
import no.forse.decksterkms.bigtwo.BigTwoScreen
import no.forse.decksterkms.bigtwo.BigTwoViewModel
import no.forse.decksterkms.crazyeight.CrazyEightScreen
import no.forse.decksterkms.crazyeight.CrazyEightViewModel
import no.forse.decksterkms.gamebrowser.GameTypeSelector

fun main() = application {
    Window(
        onCloseRequest = ::exitApplication,
        title = "DecksterKMS",
    ) {

        val appState = AppState()

        val navController = rememberNavController()

        NavHost(
            navController = navController,
            startDestination = "login",

            ) {
            composable("login") {
                LoginScreen(
                    LoginViewModel(AppRepository()),
                    onLoginSuccess = { decksterServer ->
                        appState.loggedInDecksterServer = decksterServer
                        navController.navigate(route = "gameTypeSelect")
                    }
                )
            }

            composable("gameTypeSelect") {
                GameTypeSelector(onBackpressed = navController::popBackStack) { gameName ->
                    navController.navigate(gameName)
                }
            }

            composable("chatLobby") {
                val gameRoomVm = viewModel(
                    modelClass = GamesLobbyViewModel::class,
                    factory = GamesLobbyViewModel.Factory("chatroom", appState.loggedInDecksterServer!!)
                )
                GamesLobby(gameRoomVm,
                    onEnterGameName = { gameName ->
                        appState.gameNameToJoin = gameName
                        appState.doSpectate = false
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "chat/$encodedName"
                        )
                    },
                    onBotGameName = { gameName ->
                        appState.gameNameToJoin = gameName
                        appState.doSpectate = true
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "chat/$encodedName"
                        )
                    },
                    onSpectateGameName = { gameName ->
                        appState.gameNameToJoin = gameName
                        appState.doSpectate = true
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "chat/$encodedName"
                        )
                    },
                onBackpressed = navController::popBackStack)
            }

            composable("chat/{gameId}") { backstack ->
                val encodedGameId = backstack.arguments?.getString("gameId")!!
                val gameId = URLDecoder.decode(encodedGameId, StandardCharsets.UTF_8.toString())
                val chatViewModel = viewModel(
                    modelClass = ChatViewModel::class,
                    factory = ChatViewModel.Factory(gameId, appState.loggedInDecksterServer!!)
                )
                Chat(viewModel = chatViewModel, onBackpressed = {
                    navController.popBackStack()
                })
            }

            composable("bigtwolobby") {
                val gameRoomVm = viewModel(
                    modelClass = GamesLobbyViewModel::class,
                    factory = GamesLobbyViewModel.Factory("bigtwo", appState.loggedInDecksterServer!!)
                )
                GamesLobby(gameRoomVm,
                    onEnterGameName = { gameName ->
                        appState.doSpectate = false
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "bigtwo/$encodedName/false"
                        )
                    },
                    onBotGameName = { gameName ->
                        appState.doSpectate = false
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "bigtwo/$encodedName/true"
                        )
                    },
                    onSpectateGameName = { gameName ->
                        appState.doSpectate = true
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "bigtwo/$encodedName/false"
                        )
                    },
                    onBackpressed = navController::popBackStack)
            }

            composable("crazyeightLobby") {
                val gameRoomVm = viewModel(
                    modelClass = GamesLobbyViewModel::class,
                    factory = GamesLobbyViewModel.Factory("crazyeights", appState.loggedInDecksterServer!!)
                )
                GamesLobby(gameRoomVm,
                    onEnterGameName = { gameName ->
                        println("main onPlyeer")
                        appState.doSpectate = false
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "crazyeight/$encodedName/false"
                        )
                    },
                    onBotGameName = { gameName ->
                        println("main onbot")
                        appState.doSpectate = false
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "crazyeight/$encodedName/true"
                        )
                    },
                    onSpectateGameName = { gameName ->
                        appState.doSpectate = true
                        val encodedName = URLEncoder.encode(gameName, StandardCharsets.UTF_8.toString())
                        navController.navigate(
                            "crazyeight/$encodedName/false"
                        )
                    },
                    onBackpressed = navController::popBackStack)
            }

            composable("bigtwo/{gameName}/{asBot}") { backstack ->
                val encodedGameId = backstack.arguments?.getString("gameName")!!
                val gameId = URLDecoder.decode(encodedGameId, StandardCharsets.UTF_8.toString())
                val asBot = backstack.arguments?.getString("asBot") == "true"
                val viewModel = viewModel(
                    modelClass = BigTwoViewModel::class,
                    factory = BigTwoViewModel.Factory(
                        gameId,
                        asBot,
                        appState.doSpectate,
                        appState.loggedInDecksterServer!!
                    )
                )
                BigTwoScreen(viewModel, onBackpressed = navController::popBackStack)
            }

            composable("crazyeight/{gameName}/{asBot}") { backstack ->
                val encodedGameId = backstack.arguments?.getString("gameName")!!
                val gameId = URLDecoder.decode(encodedGameId, StandardCharsets.UTF_8.toString())
                val asBot = backstack.arguments?.getString("asBot") == "true"
                val viewModel = viewModel(
                    modelClass = CrazyEightViewModel::class,
                    factory = CrazyEightViewModel.Factory(
                        gameId,
                        asBot,
                        appState.doSpectate,
                        appState.loggedInDecksterServer!!
                    )
                )
                CrazyEightScreen(viewModel, onBackpressed = navController::popBackStack)
            }
        }
    }
}