package com.example.yolopose.network.gopro

import android.net.Network
import java.io.File
import java.net.HttpURLConnection
import java.net.URL
import java.security.MessageDigest
import org.json.JSONArray

data class GoProMediaFile(
    val folder: String,
    val name: String,
    val sizeBytes: Long
) {
    val relativePath: String get() = "$folder/$name"
}

/** Uses the official GoPro HTTP media endpoints over the selected Wi-Fi Network. */
class GoProMediaClient(private val network: Network) {
    private val baseUrl = "http://10.5.5.9:8080"

    fun listFiles(): List<GoProMediaFile> {
        val json = request("/gopro/media/list")
        val media = json.optJSONArray("media") ?: JSONArray()
        val result = mutableListOf<GoProMediaFile>()
        for (i in 0 until media.length()) {
            val folder = media.optJSONObject(i) ?: continue
            val directory = folder.optString("d").trim('/')
            val files = folder.optJSONArray("fs") ?: continue
            for (j in 0 until files.length()) {
                val file = files.optJSONObject(j) ?: continue
                val name = file.optString("n")
                if (directory.isNotBlank() && name.isNotBlank()) {
                    result += GoProMediaFile(directory, name, file.optLong("s", -1L))
                }
            }
        }
        return result
    }

    fun download(file: GoProMediaFile, destination: File): String {
        require(file.folder.matches(Regex("[A-Za-z0-9_-]+"))) { "Invalid GoPro folder" }
        require(file.name.matches(Regex("[A-Za-z0-9_.-]+"))) { "Invalid GoPro filename" }
        require(!destination.exists()) { "Destination already exists" }
        destination.parentFile?.mkdirs()
        val partial = File(destination.path + ".part")
        val connection = open("/videos/DCIM/${file.relativePath}")
        try {
            check(connection.responseCode == HttpURLConnection.HTTP_OK) {
                "GoPro media HTTP ${connection.responseCode}"
            }
            val expected = connection.contentLengthLong
            connection.inputStream.use { input ->
                partial.outputStream().use { output -> input.copyTo(output, 512 * 1024) }
            }
            check(expected <= 0L || partial.length() == expected) {
                "GoPro file length mismatch"
            }
            check(partial.renameTo(destination)) { "Could not publish downloaded GoPro file" }
        } catch (error: Throwable) {
            partial.delete()
            throw error
        } finally {
            connection.disconnect()
        }
        return sha256(destination)
    }

    private fun request(path: String): org.json.JSONObject {
        val connection = open(path)
        return try {
            check(connection.responseCode == HttpURLConnection.HTTP_OK) {
                "GoPro media HTTP ${connection.responseCode}"
            }
            org.json.JSONObject(connection.inputStream.bufferedReader().use { it.readText() })
        } finally {
            connection.disconnect()
        }
    }

    private fun open(path: String): HttpURLConnection {
        return network.openConnection(URL(baseUrl + path)) as HttpURLConnection
    }

    private fun sha256(file: File): String {
        val digest = MessageDigest.getInstance("SHA-256")
        file.inputStream().use { input ->
            val buffer = ByteArray(512 * 1024)
            while (true) {
                val count = input.read(buffer)
                if (count < 0) break
                digest.update(buffer, 0, count)
            }
        }
        return digest.digest().joinToString("") { "%02x".format(it) }
    }
}
