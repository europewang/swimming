package com.example.yolopose.network

import android.graphics.Bitmap
import android.graphics.BitmapFactory
import android.net.Network
import android.os.SystemClock
import java.util.concurrent.atomic.AtomicInteger
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.coroutineScope
import java.io.EOFException
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.io.ByteArrayOutputStream
import java.io.InputStream
import java.net.HttpURLConnection
import java.net.URL

class Esp32MjpegFrameSource(
    private val scope: CoroutineScope,
    private val streamUrl: String,
    private val linkKey: String,
    private val networkProvider: () -> Network?,
    private val onFrame: (Bitmap) -> Unit,
    private val onError: (String) -> Unit
) {
    private data class Frame(val bytes: ByteArray, val receivedAt: Long)
    private val received = AtomicInteger()
    fun takeReceivedCount() = received.getAndSet(0)
    var decodeAndDispatchMs = 0L
        private set

    private var streamJob: Job? = null

    fun start() {
        if (streamJob?.isActive == true) return
        streamJob = scope.launch(Dispatchers.IO) {
            while (isActive) {
                runCatching {
                    openAndConsumeStream()
                }.onFailure { error ->
                    withContext(Dispatchers.Main) {
                        onError(error.message ?: error.javaClass.simpleName)
                    }
                    kotlinx.coroutines.delay(500L)
                }
            }
        }
    }

    fun stop() {
        streamJob?.cancel()
        streamJob = null
    }

    private suspend fun openAndConsumeStream() {
        val url = URL(streamUrl)
        val network = networkProvider()
        val connection = ((network?.openConnection(url) ?: url.openConnection()) as HttpURLConnection).apply {
            setRequestProperty("X-Swim-Key",linkKey)
            instanceFollowRedirects=false
            requestMethod = "GET"
            connectTimeout = 2500
            readTimeout = 3000
            useCaches = false
            setRequestProperty("Connection", "Keep-Alive")
        }
        try {
            connection.connect()
            when (connection.responseCode) {
                403 -> throw java.io.IOException("SWIM_BUSY")
                404 -> throw java.io.IOException("STREAM_UNSUPPORTED")
            }
            connection.inputStream.use { input ->
                consumeMjpegFrames(input)
                throw EOFException("MJPEG disconnected")
            }
        } finally {
            connection.disconnect()
        }
    }

    private suspend fun consumeMjpegFrames(input: InputStream) = coroutineScope {
        // Keep draining the socket even while Android is decoding or drawing.
        val frames = Channel<Frame>(Channel.CONFLATED)
        val decoder = launch(Dispatchers.Default) {
            for (frame in frames) {
                val jpeg = frame.bytes
                val bitmap = BitmapFactory.decodeByteArray(jpeg, 0, jpeg.size) ?: continue
                withContext(Dispatchers.Main) {
                    decodeAndDispatchMs = SystemClock.elapsedRealtime() - frame.receivedAt
                    // Never drive tracking with stale data after a UI stall.
                    if (decodeAndDispatchMs < 500L) onFrame(bitmap)
                }
            }
        }
        val buffer = ByteArray(8192)
        val frame = ByteArrayOutputStream(48 * 1024)
        var collecting = false
        var previous = -1
        try {
            while (isActive) {
                val count = input.read(buffer)
                ensureActive()
                if (count < 0) break
                var start = 0
                for (i in 0 until count) {
                    val current = buffer[i].toInt() and 0xff
                    if (previous == 0xff && current == 0xd8) {
                        frame.reset()
                        frame.write(0xff)
                        start = i
                        collecting = true
                    } else if (collecting && previous == 0xff && current == 0xd9) {
                        frame.write(buffer, start, i + 1 - start)
                        received.incrementAndGet()
                        frames.trySend(Frame(frame.toByteArray(), SystemClock.elapsedRealtime()))
                        collecting = false
                    }
                    previous = current
                }
                if (collecting) {
                    frame.write(buffer, start, count - start)
                    if (frame.size() > 1024 * 1024) throw java.io.IOException("Invalid JPEG size")
                }
            }
        } finally {
            frames.close()
            decoder.cancel()
        }
    }
}
