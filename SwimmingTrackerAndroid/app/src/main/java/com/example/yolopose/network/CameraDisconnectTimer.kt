package com.example.yolopose.network

import android.os.SystemClock
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch

/** Main thread only. A second idle signal must never extend the original deadline. */
internal class CameraDisconnectTimer(
    private val scope: CoroutineScope,
    private val now: () -> Long = { SystemClock.elapsedRealtime() },
    private val expire: () -> Unit
) {
    private var deadline: Long? = null
    private var job: Job? = null

    fun start() {
        if (deadline != null) return
        deadline = now() + 60_000L
        job = scope.launch {
            delay(60_000L)
            checkDeadline()
        }
    }

    // elapsedRealtime includes deep sleep, whereas Android's main-thread delay may not.
    fun checkDeadline(): Boolean {
        val due = deadline ?: return false
        if (now() < due) return false
        cancel()
        expire()
        return true
    }

    fun cancel() {
        job?.cancel()
        job = null
        deadline = null
    }
}
