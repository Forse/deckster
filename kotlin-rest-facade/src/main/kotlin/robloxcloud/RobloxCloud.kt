package no.forse.deckster.robloxcloud

import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.launch
import kotlinx.coroutines.runBlocking
import no.forse.deckster.chat.RobloxCloudApi
import no.forse.decksterlib.communication.MessageSerializer
import no.forse.decksterlib.model.chatroom.ChatNotification
import okhttp3.Interceptor
import okhttp3.OkHttpClient
import okhttp3.Response
import okhttp3.logging.HttpLoggingInterceptor
import retrofit2.Retrofit
import retrofit2.converter.jackson.JacksonConverterFactory
import threadpoolScope

class RobloxCloud {
    val okHttpClient = OkHttpClient.Builder()
        .addInterceptor(AuthInterceptor())
        .addInterceptor(

        HttpLoggingInterceptor().setLevel(
            HttpLoggingInterceptor.Level.BASIC
        )
    ).build()

    private val client = Retrofit.Builder()
        .baseUrl("https://apis.roblox.com/")
        .client(okHttpClient)
        .addConverterFactory(JacksonConverterFactory.create(MessageSerializer.jackson))
        .build()
        .create(RobloxCloudApi::class.java)

    fun startForwardingChat(playerSaid: Flow<ChatNotification>, gameId: String) {
        threadpoolScope.launch {
            playerSaid.collect { chatNotif ->
                onChatReceived(chatNotif, gameId)
            }
        }
    }

    private fun onChatReceived(chatNotif: ChatNotification, gameId: String) {
        val gameIdUnderscored = gameId.replace(" ", "_")
        val formattedMsg = "${chatNotif.sender}: ${chatNotif.message}"
        return runBlocking {
            client.publishMessage(
                MessageData(
                    topic = "deckster_chat_$gameIdUnderscored",
                    message = formattedMsg
                )
            )
            Unit
        }
    }

    class AuthInterceptor : Interceptor {
        override fun intercept(chain: Interceptor.Chain): Response {
            val newReq = chain.request().newBuilder()
                .addHeader("x-api-key", ApiKey.value).build()
            return chain.proceed(newReq)
        }
    }
}

data class MessageData(
    val topic: String,
    val message: String,
)