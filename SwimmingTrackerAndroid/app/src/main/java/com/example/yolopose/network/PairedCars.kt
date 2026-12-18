package com.example.yolopose.network

import android.net.wifi.WifiManager
import android.os.SystemClock

internal object CarDiscovery {
    fun matches(name: String, known: Set<String>) =
        name in known || name.matches(Regex("SW-[A-Z0-9_-]{1,29}"))

    @Suppress("DEPRECATION")
    fun nearby(wifi: WifiManager, known: Set<String>): List<String> {
        val now = SystemClock.elapsedRealtime()
        return wifi.scanResults.filter {
            matches(it.SSID, known) && now - it.timestamp / 1000 in 0L..30000L
        }.sortedByDescending { it.level }.map { it.SSID }.distinct()
    }
}
