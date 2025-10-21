package no.forse.deckster.chat

import no.forse.deckster.robloxcloud.MessageData
import retrofit2.Response
import retrofit2.http.Body
import retrofit2.http.POST

interface RobloxCloudApi {
    @POST("cloud/v2/universes/8912338953:publishMessage")
    suspend fun publishMessage(@Body data: MessageData): Response<Unit>
}