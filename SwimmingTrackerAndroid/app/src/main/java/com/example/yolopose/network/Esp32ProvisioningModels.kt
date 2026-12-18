package com.example.yolopose.network

data class Esp32ProvisioningConfig(
    val autoProvisionEnabled: Boolean,
    val deviceNamePrefix: String,
    val hotspotSsid: String,
    val hotspotPassword: String,
    val lastKnownHost: String?
)
