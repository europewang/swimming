package com.example.yolopose.network.gopro

import android.content.Context
import android.net.ConnectivityManager
import android.net.Network
import android.net.NetworkCapabilities
import android.net.NetworkRequest
import android.net.wifi.WifiNetworkSpecifier

/** Connects the phone to a GoPro AP for the post-session media handoff. */
class GoProWifiConnector(
    context: Context,
    private val ssid: String,
    private val password: String,
    private val onConnected: (Network) -> Unit,
    private val onUnavailable: (String) -> Unit
) {
    private val connectivity = context.applicationContext
        .getSystemService(Context.CONNECTIVITY_SERVICE) as ConnectivityManager

    @Volatile
    private var callback: ConnectivityManager.NetworkCallback? = null

    @Volatile
    var activeNetwork: Network? = null
        private set

    fun connect() {
        release()
        if (ssid.isBlank() || password.isBlank()) {
            onUnavailable("GoPro Wi-Fi 配置为空")
            return
        }
        val specifier = WifiNetworkSpecifier.Builder()
            .setSsid(ssid)
            .setWpa2Passphrase(password)
            .build()
        val request = NetworkRequest.Builder()
            .addTransportType(NetworkCapabilities.TRANSPORT_WIFI)
            .removeCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET)
            .setNetworkSpecifier(specifier)
            .build()
        val requestCallback = object : ConnectivityManager.NetworkCallback() {
            override fun onAvailable(network: Network) {
                if (callback !== this) return
                activeNetwork = network
                onConnected(network)
            }

            override fun onUnavailable() {
                if (callback === this) onUnavailable("手机未连接到 GoPro Wi-Fi")
            }

            override fun onLost(network: Network) {
                if (callback !== this) return
                if (activeNetwork == network) activeNetwork = null
                onUnavailable("GoPro Wi-Fi 已断开")
            }
        }
        callback = requestCallback
        runCatching {
            connectivity.requestNetwork(request, requestCallback, 30_000)
        }.onFailure {
            if (callback === requestCallback) onUnavailable(it.message ?: "GoPro Wi-Fi 请求失败")
        }
    }

    fun release() {
        callback?.let { runCatching { connectivity.unregisterNetworkCallback(it) } }
        callback = null
        activeNetwork = null
    }
}
