package com.example.yolopose.network.backend

import android.content.Context

class QuotaRepository(
    private val authRepository: AuthRepository,
    context: Context,
    private val client: SimpleBackendClient = SimpleBackendClient(context)
) {
    fun getSummary(): Result<QuotaSummary> = runCatching {
        val response = client.get("/api/v1/quota/summary", authRepository.token())
        require(response.code == 0) { response.message.ifBlank { "quota summary failed" } }
        BackendJson.parseQuotaSummary(response.data ?: error("quota data missing"))
    }
}
