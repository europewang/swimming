package com.example.yolopose.network.backend

import android.content.Context
import java.net.HttpURLConnection
import org.json.JSONObject

/** Only the board signs. No camera data, phone coordinates, Wi-Fi credentials or account token sent to it. */
internal class FleetRelay(context: Context) {
    private val auth = AuthRepository(context)
    private val api = SimpleBackendClient(context)

    fun report(openLocal: (String) -> HttpURLConnection) {
        val token = auth.token()?.takeIf { it.isNotBlank() } ?: return
        val challenge = api.post("/api/v1/fleet/challenge", JSONObject(), token)
        val nonce = challenge.data?.getString("nonce") ?: return
        require(nonce.matches(Regex("[0-9a-f]{32}")))
        val local = openLocal("/telemetry?nonce=$nonce")
        val frame = try {
            local.connectTimeout = 900
            local.readTimeout = 1100
            local.instanceFollowRedirects = false
            local.useCaches = false
            if (local.responseCode != 200) return
            val length = local.contentLength
            require(length in 1..512)
            val bytes = ByteArray(length)
            java.io.DataInputStream(local.inputStream).use { it.readFully(bytes) }
            JSONObject(String(bytes, Charsets.UTF_8))
        } finally {
            local.disconnect()
        }
        val payload = frame.getString("payload")
        require(payload.startsWith("v1|$nonce|"))
        val signature = frame.getString("signature")
        if (auth.token() != token) return
        val reply = api.post("/api/v1/fleet/heartbeat",
            JSONObject().put("payload", payload).put("signature", signature), token)
        check(reply.code == 0)
    }
}
