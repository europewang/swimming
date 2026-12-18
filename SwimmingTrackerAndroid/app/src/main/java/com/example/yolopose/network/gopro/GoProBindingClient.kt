package com.example.yolopose.network.gopro

import java.net.HttpURLConnection
import org.json.JSONArray
import org.json.JSONObject

data class GoProCandidate(val address: String, val name: String, val rssi: Int)

/** Device-side binding operations. The ESP32 stores the selected BLE address in NVS. */
class GoProBindingClient(private val open: (String) -> HttpURLConnection) {
    fun scan(): List<GoProCandidate> {
        val json = request("/gopro/admin/scan", "POST", "")
        val array = JSONArray(json)
        return (0 until array.length()).mapNotNull { i ->
            val item = array.optJSONObject(i) ?: return@mapNotNull null
            val address = item.optString("address")
            if (address.isBlank()) null else GoProCandidate(address, item.optString("name", "GoPro"), item.optInt("rssi"))
        }
    }

    fun bind(address: String) { request("/gopro/admin/bind", "POST", address) }
    fun unbind() { request("/gopro/admin/unbind", "POST", "unbind") }

    fun status(): JSONObject = JSONObject(request("/gopro/status", "GET", null))

    private fun request(path: String, method: String, body: String?): String {
        val connection = open("http://192.168.4.1$path").apply {
            requestMethod = method
            connectTimeout = 3000
            readTimeout = 6000
            doOutput = body != null
            if (body != null) setRequestProperty("Content-Type", "text/plain; charset=utf-8")
        }
        return try {
            if (body != null) connection.outputStream.use { it.write(body.toByteArray(Charsets.UTF_8)) }
            check(connection.responseCode == HttpURLConnection.HTTP_OK) { "ESP32 请求失败：HTTP ${connection.responseCode}" }
            connection.inputStream.bufferedReader().use { it.readText() }
        } finally { connection.disconnect() }
    }
}
