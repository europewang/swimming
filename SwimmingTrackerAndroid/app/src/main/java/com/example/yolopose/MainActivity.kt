package com.example.yolopose

import androidx.lifecycle.repeatOnLifecycle
import kotlinx.coroutines.isActive
import android.Manifest
import com.example.yolopose.network.backend.AiLicense
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.os.PowerManager
import com.example.yolopose.ui.portal.Portal
import com.example.yolopose.ui.portal.DeviceSheet
import android.content.pm.ActivityInfo
import android.content.ContentValues
import android.content.pm.PackageManager
import android.os.Build
import android.os.Bundle
import android.provider.MediaStore
import android.os.SystemClock
import android.util.Size
import android.view.MotionEvent
import android.view.View
import android.view.animation.AccelerateDecelerateInterpolator
import android.widget.Toast
import androidx.activity.result.contract.ActivityResultContracts
import androidx.activity.OnBackPressedCallback
import com.google.android.material.dialog.MaterialAlertDialogBuilder
import androidx.appcompat.app.AppCompatActivity
import androidx.camera.core.CameraSelector
import androidx.camera.core.Preview
import androidx.camera.video.Quality
import androidx.camera.video.FallbackStrategy
import androidx.camera.video.QualitySelector
import androidx.camera.video.Recorder
import androidx.camera.video.Recording
import androidx.camera.video.VideoCapture
import androidx.camera.video.VideoRecordEvent
import androidx.camera.lifecycle.ProcessCameraProvider
import androidx.core.content.ContextCompat
import androidx.lifecycle.lifecycleScope
import com.example.yolopose.databinding.ActivityMainBinding
import com.example.yolopose.ml.DetectionMode
import com.example.yolopose.ml.SwimAppearance
import com.example.yolopose.ml.visibleHip
import com.example.yolopose.ml.SwimTarget
import com.example.yolopose.ml.TrackedPerson
import com.example.yolopose.ml.YoloPoseDetector
import com.example.yolopose.network.BackendConfig
import com.example.yolopose.network.CarDiscovery
import com.example.yolopose.network.Esp32MjpegFrameSource
import com.example.yolopose.network.Esp32ProvisioningStore
import com.example.yolopose.network.Esp32SnapshotFrameSource
import com.example.yolopose.network.Esp32WifiConnector
import com.example.yolopose.network.gopro.GoProBindingClient
import com.example.yolopose.network.backend.BackendCoordinator
import com.example.yolopose.network.backend.UserProfile
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.net.HttpURLConnection
import java.net.URL
import java.text.SimpleDateFormat
import java.util.ArrayDeque
import java.util.Date
import java.util.Locale
import java.util.concurrent.ExecutorService
import java.util.concurrent.Executors

class MainActivity : AppCompatActivity() {
    private data class MovementSample(
        val timestampMs: Long,
        val area: Float
    )

    private data class MotionBaseline(
        val centerX: Float,
        val centerY: Float,
        val area: Float
    )

    private data class MotionCommand(
        val found: Boolean,
        val centerX: Float = 0f,
        val centerY: Float = 0f,
        val dxPx: Float = 0f,
        val dyPx: Float = 0f,
        val dxNorm: Float = 0f,
        val dyNorm: Float = 0f,
        val scale: Float = 1f,
        val forward: Float = 0f,
        val boxWidth: Float = 0f,
        val boxHeight: Float = 0f
    )

    private enum class ScreenMode {
        HOME,
        FUSION
    }

    private enum class HomeStage {
        LOGIN,
        REGISTER,
        DASHBOARD
    }

    private lateinit var binding: ActivityMainBinding
    private var detector: YoloPoseDetector? = null
    private var frameWatchdog: Job? = null
    private val swimTarget = SwimTarget()
    private lateinit var cameraExecutor: ExecutorService
    private var inferenceJob: Job? = null
    private var esp32WifiConnector: Esp32WifiConnector? = null
    private var esp32MjpegFrameSource: Esp32MjpegFrameSource? = null
    private var esp32FrameSource: Esp32SnapshotFrameSource? = null
    private var lastFpsUiMs = 0L
    private var displayedFps = 0f
    private var previewFrames = 0
    private var analyzedFrames = 0
    private var analysisMs = 0L
    private var streamRetry: Job? = null
    private var lastInferenceStartedAt = 0L
    private var cameraStarted = false
    private var recognitionStarted = false
    private var useFrontCamera = true
    private var latestSourceWidth = 0
    private var latestSourceHeight = 0
    private var videoCapture: VideoCapture<Recorder>? = null
    private var activeRecording: Recording? = null
    private var recordingPreparing = false
    private var recordingPulseRunning = false
    private var recordingStartedAtMs = 0L
    private var recordingTimerJob: Job? = null
    private val movementSamples = ArrayDeque<MovementSample>()
    private var movementStatusText: String = ""
    private var motionBaseline: MotionBaseline? = null
    private var lastMotionReportAt = 0L
    private var motionReportJob: Job? = null
    private var goProStatusJob: Job? = null
    private var goProLowBatteryWarned = false
    private var goProWasConnected = false
    private var clearMotionPending = false
    private var screenMode: ScreenMode = ScreenMode.HOME
    private val backendCoordinator by lazy { BackendCoordinator(applicationContext) }
    private var backendQuotaText: String = ""
    private var currentUserProfile: UserProfile? = null
    private var currentSessionId: String? = null
    private var lastBackendHeartbeatMs = 0L
    private var lastCameraFrameMs = 0L
    private var esp32PreviewWidthPx = 0
    private var esp32PreviewMaximized = false
    private var captureGuide: com.example.yolopose.ui.portal.CaptureGuide? = null
    private var homeStage = HomeStage.LOGIN
    private var homeBusy = false
    private var preparingJob: Job? = null
    private var sessionJob: Job? = null
    private val provisioningStore by lazy { Esp32ProvisioningStore(applicationContext) }
    private var currentEsp32Host: String = DEFAULT_ESP32_HOST
    private var pendingConnectivityAction: (() -> Unit)? = null
    private var provisionReadyThisSession = true
    private var homeDeviceCheckRunning = false
    private var esp32SourceErrorCount = 0
    private var esp32RecoveryRunning = false
    private var esp32StatusProbeJob: Job? = null
    private var esp32StatusProbeFailureCount = 0

    private val startupPermissionLauncher =
        registerForActivityResult(ActivityResultContracts.RequestMultiplePermissions()) { result ->
            val locationGranted = result[Manifest.permission.ACCESS_FINE_LOCATION] == true ||
                ContextCompat.checkSelfPermission(this, Manifest.permission.ACCESS_FINE_LOCATION) == PackageManager.PERMISSION_GRANTED
            val wifiGranted = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
                result[Manifest.permission.NEARBY_WIFI_DEVICES] == true ||
                    ContextCompat.checkSelfPermission(this, Manifest.permission.NEARBY_WIFI_DEVICES) == PackageManager.PERMISSION_GRANTED
            } else {
                true
            }
            if (locationGranted && wifiGranted) {
                pendingConnectivityAction?.invoke()
                pendingConnectivityAction = null
            } else {
                pendingConnectivityAction = null
                if (screenMode != ScreenMode.HOME) {
                    binding.modelStatusText.setText(R.string.esp32_permission_denied)
                    binding.retryConnection.visibility = View.VISIBLE
                } else if (devices.searching) devices.failed(getString(R.string.esp32_permission_denied))
                else homeError(getString(R.string.esp32_permission_denied))
            }
        }
    private val cameraPermissionLauncher =
        registerForActivityResult(ActivityResultContracts.RequestPermission()) { granted ->
            if (screenMode != ScreenMode.HOME) {
                if (granted) startCamera()
                else Toast.makeText(this, R.string.camera_permission_denied, Toast.LENGTH_LONG).show()
                connectPreview()
            }
        }

    private lateinit var portal: Portal
    private lateinit var devices: DeviceSheet
    private var deviceCheck: Job? = null
    private var shootAfterLogin = false
    @Volatile private var verified = false
    private val fleetRelay by lazy { com.example.yolopose.network.backend.FleetRelay(applicationContext) }

    private var cameraSuspended = false
    private val screenReceiver = object : BroadcastReceiver() {
        override fun onReceive(context: Context, intent: Intent) {
            when (intent.action) {
                Intent.ACTION_SCREEN_OFF -> suspendCamera()
                Intent.ACTION_SCREEN_ON, Intent.ACTION_USER_PRESENT -> {
                    if (lifecycle.currentState.isAtLeast(androidx.lifecycle.Lifecycle.State.RESUMED)) {
                        resumeCameraIfVisible()
                    }
                }
            }
        }
    }

    private fun releaseDevice() {
        deviceCheck?.cancel()
        pendingConnectivityAction = null
        shootAfterLogin = false
        esp32WifiConnector?.release()
        esp32WifiConnector = null
        verified = false
        portal.updateConnection(false)
    }

    private fun startRelay() {
        lifecycleScope.launch {
            lifecycle.repeatOnLifecycle(androidx.lifecycle.Lifecycle.State.STARTED) {
                while (kotlinx.coroutines.currentCoroutineContext().isActive) {
                    val connected = verified && esp32WifiConnector?.currentCameraNetwork() != null
                    if (connected && backendCoordinator.isAuthenticated()) {
                        withContext(Dispatchers.IO) {
                            runCatching {
                                fleetRelay.report { path ->
                                    check(verified && esp32WifiConnector?.currentCameraNetwork() != null)
                                    openEsp32Connection("http://$DEFAULT_ESP32_HOST$path")
                                }
                            }.onFailure { android.util.Log.d("FleetRelay", "Relay deferred: "+it.javaClass.simpleName) }
                        }
                        delay(20000)
                    } else delay(2000)
                }
            }
        }
    }

    private fun accountPage(forCamera: Boolean = false) {
        shootAfterLogin = forCamera
        portal.visibility = View.GONE
        binding.homeMenu.visibility = View.VISIBLE
        binding.homeMenu.scrollTo(0, 0)
        window.statusBarColor = 0xff032d60.toInt()
        window.navigationBarColor = android.graphics.Color.WHITE
        androidx.core.view.WindowCompat.getInsetsController(window,binding.root).apply {
            isAppearanceLightStatusBars = false
            isAppearanceLightNavigationBars = true
        }
        showLoginOrProvisionStage()
        if (forCamera && !homeBusy && backendCoordinator.isAuthenticated()) loadAccount()
    }

    private fun returnToPortal() {
        shootAfterLogin = false
        hideKeyboard()
        binding.homeMenu.visibility = View.GONE
        portal.resumePage()
    }

    private val recent by lazy { getSharedPreferences("recent_units", MODE_PRIVATE) }
    private var linkKey = newLinkKey()
    private fun newLinkKey() = java.util.UUID.randomUUID().toString().replace("-","")
    private var busyDevice = false

    private fun openDevice(camera:Boolean) {
        if (!devices.visible) devices.show(camera)
    }

    private fun showGoProAdmin() {
        val network = esp32WifiConnector?.currentCameraNetwork()
        if (!verified || network == null) {
            Toast.makeText(this, "请先连接小车，再管理 GoPro", Toast.LENGTH_LONG).show()
            return
        }
        val client = GoProBindingClient(::openEsp32Connection)
        val progress = MaterialAlertDialogBuilder(this).setTitle("相机绑定管理")
            .setMessage("正在读取小车里的绑定信息…").setNegativeButton("关闭", null).create()
        progress.show()
        lifecycleScope.launch {
            val result = withContext(Dispatchers.IO) { runCatching { client.scan() } }
            progress.dismiss()
            result.onSuccess { candidates ->
                val labels = candidates.map { "${it.name.ifBlank { "GoPro" }}  ${it.address.takeLast(5)}  (${it.rssi} dBm)" }.toTypedArray()
                MaterialAlertDialogBuilder(this@MainActivity)
                    .setTitle("选择要绑定的 GoPro")
                    .setMessage(if (candidates.isEmpty()) "没有找到 GoPro。请打开相机蓝牙并靠近小车。" else "选择后会写入 ESP32 NVS，后续换机不需要重新烧录。")
                    .setItems(labels) { _, which ->
                        val selected = candidates[which]
                        lifecycleScope.launch {
                            val saved = withContext(Dispatchers.IO) { runCatching { client.bind(selected.address) } }
                            Toast.makeText(this@MainActivity, if (saved.isSuccess) "已绑定 ${selected.name.ifBlank { "GoPro" }}" else "绑定失败：${saved.exceptionOrNull()?.message}", Toast.LENGTH_LONG).show()
                        }
                    }
                    .setNeutralButton("解除当前绑定") { _, _ ->
                        lifecycleScope.launch {
                            val removed = withContext(Dispatchers.IO) { runCatching { client.unbind() } }
                            Toast.makeText(this@MainActivity, if (removed.isSuccess) "已解除 GoPro 绑定" else "解除失败：${removed.exceptionOrNull()?.message}", Toast.LENGTH_LONG).show()
                        }
                    }.show()
            }.onFailure { error ->
                MaterialAlertDialogBuilder(this@MainActivity).setTitle("相机管理不可用")
                    .setMessage(error.message ?: "ESP32 未开启 GoPro BLE 功能").setPositiveButton("知道了", null).show()
            }
        }
    }

    private fun pairingOptions() {
        val name=android.widget.EditText(this).apply {
            hint="仅未搜到时输入机身编号"
            setSingleLine()
        }
        MaterialAlertDialogBuilder(this).setTitle("连接帮助")
            .setMessage("请打开小车电源、手机 Wi-Fi 和定位，保持移动数据开启。已在使用的小车需等录制结束。")
            .setView(name).setNegativeButton("返回",null)
            .setPositiveButton("按编号连接") { _,_ ->
                val sn=name.text.toString().trim().uppercase()
                if(sn.matches(Regex("[A-Z0-9_-]{1,32}"))) chooseCar(sn)
            }.show()
    }

    private fun chooseCar(name:String) {
        if(!devices.visible)return
        if(verified && name==ESP32_WIFI_SSID && esp32WifiConnector?.currentCameraNetwork()!=null) {
            devices.connecting(name)
            verifyDevice()
            return
        }
        releaseDevice()
        linkKey=newLinkKey()
        ESP32_WIFI_SSID=name
        ESP32_WIFI_PASSWORD=BuildConfig.DEVICE_WIFI_PASSWORD
        devices.deviceName=name
        portal.deviceName=name
        devices.connecting(name)
        requestConnectivityPermissionsThen {
            if(devices.searching) {
                if(Build.VERSION.SDK_INT < 29) verifyDevice() else ensureEsp32WifiConnection()
            }
        }
    }

    @Suppress("DEPRECATION")
    private fun searchDevice() {
        deviceCheck?.cancel()
        if (verified && esp32WifiConnector?.currentCameraNetwork()!=null) {
            devices.choices(listOf(ESP32_WIFI_SSID),setOf(ESP32_WIFI_SSID),::chooseCar)
            return
        }
        requestConnectivityPermissionsThen {
            if(!devices.searching) return@requestConnectivityPermissionsThen
            deviceCheck=lifecycleScope.launch {
                val wifi=applicationContext.getSystemService(android.net.wifi.WifiManager::class.java)
                if(wifi==null || !wifi.isWifiEnabled) {
                    devices.failed("请先打开手机 Wi-Fi，再搜索小车")
                    return@launch
                }
                val known=recent.all.keys
                val names=withContext(Dispatchers.IO) {
                    runCatching {
                        var found=CarDiscovery.nearby(wifi,known)
                        if(found.isEmpty()) {
                            wifi.startScan()
                            for(i in 1..12) {
                                delay(400)
                                found=CarDiscovery.nearby(wifi,known)
                                if(found.isNotEmpty()) break
                            }
                        }
                        found
                    }.getOrDefault(emptyList())
                }
                if(!devices.searching) return@launch
                val list=names.ifEmpty { known.sorted() }
                if(list.isEmpty()) devices.failed("未发现附近的小车，请检查电源和定位，或按编号连接")
                else {
                    devices.choices(list,known,::chooseCar, savedOnly=names.isEmpty())
                }
            }
        }
    }

    private fun matchesDevice():Boolean {
        val host=DEFAULT_ESP32_HOST
        if(ESP32_WIFI_SSID=="ESP32-CAM" && ESP32_WIFI_PASSWORD.isEmpty()) return isEsp32StatusReachable(host)
        return runCatching {
            val conn=openEsp32Connection("http://$host/identity").apply {
                instanceFollowRedirects=false
                connectTimeout=1500
                readTimeout=1800
                useCaches=false
            }
            try {
                conn.responseCode==200 && conn.contentLength in 1..512 &&
                    org.json.JSONObject(conn.inputStream.bufferedReader().use{it.readText()}).let {
                        busyDevice=it.optBoolean("busy")
                        it.getString("code")==ESP32_WIFI_SSID && !busyDevice
                    }
            } finally { conn.disconnect() }
        }.getOrDefault(false)
    }

    private fun verifyDevice() {
        if (!devices.searching) return
        deviceCheck?.cancel()
        deviceCheck = lifecycleScope.launch {
            busyDevice=false
            val ok = withContext(Dispatchers.IO) {
                matchesDevice() || run {
                    delay(400)
                    matchesDevice()
                }
            }
            if (!devices.searching) return@launch
            verified = ok
            portal.updateConnection(ok)
            if (ok) {
                recent.edit().putLong(ESP32_WIFI_SSID,System.currentTimeMillis()).apply()
                devices.ready()
            } else devices.failed(if(busyDevice) "小车正在使用中，请稍后再试" else "小车没有响应，请检查连接后重试")
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        binding = ActivityMainBinding.inflate(layoutInflater)
        setContentView(binding.root)

        cameraExecutor = Executors.newSingleThreadExecutor()
        currentEsp32Host = DEFAULT_ESP32_HOST
        bindProvisioningConfig(provisioningStore.load())
        provisionReadyThisSession = true
        binding.esp32PreviewSurface.clipToOutline = true
        setupActions()
        portal = Portal(this, { accountPage() }, ::openDevice, ::releaseDevice, ::showGoProAdmin)
        binding.root.addView(portal, android.view.ViewGroup.LayoutParams.MATCH_PARENT, android.view.ViewGroup.LayoutParams.MATCH_PARENT)
        devices = DeviceSheet(this, ::searchDevice, {
            deviceCheck?.cancel()
            if (!verified) releaseDevice()
        }, ::pairingOptions) {
            if (verified && currentUserProfile != null && backendCoordinator.isAuthenticated()) {
                enterRecognitionMode(ScreenMode.FUSION)
            } else accountPage(true)
        }
        ContextCompat.registerReceiver(this, screenReceiver, IntentFilter().apply {
            addAction(Intent.ACTION_SCREEN_OFF)
            addAction(Intent.ACTION_SCREEN_ON)
            addAction(Intent.ACTION_USER_PRESENT)
        }, ContextCompat.RECEIVER_NOT_EXPORTED)
        binding.accountBack.setOnClickListener { returnToPortal() }
        binding.root.addOnLayoutChangeListener { _, l, t, r, b, oldL, oldT, oldR, oldB ->
            if (screenMode != ScreenMode.HOME && (r - l != oldR - oldL || b - t != oldB - oldT)) {
                applyEsp32PreviewScale()
            }
        }
        showHomeMode()
        if (savedInstanceState == null) portal.intro()
        bootstrapBackend()
        startRelay()

        onBackPressedDispatcher.addCallback(this, object : OnBackPressedCallback(true) {
            override fun handleOnBackPressed() {
                when {
                    captureGuide != null -> finishGuide()
                    screenMode != ScreenMode.HOME -> leaveCamera()
                    portal.visibility == View.VISIBLE -> if (!portal.back()) moveTaskToBack(true)
                    homeStage == HomeStage.REGISTER && !homeBusy -> showLoginPanel()
                    else -> returnToPortal()
                }
            }
        })
    }

    override fun onStop() {
        suspendCamera()
        super.onStop()
    }

    private fun suspendCamera() {
        if (foregroundRecording || captureGuide != null) return
        recordingLifecycle.active(false)
        if (screenMode == ScreenMode.FUSION && !cameraSuspended) {
            cameraSuspended = true
            stopEsp32MjpegFrameSource()
            stopEsp32FrameSource()
            stopEsp32StatusProbe()
            inferenceJob?.cancel()
            frameWatchdog?.cancel()
            swimTarget.interrupt()
            showTrackingIndicator(null)
            binding.poseOverlay.swimmers = emptyList()
            binding.poseOverlay.aim = null
            binding.poseOverlay.invalidate()
            binding.fusionTimer.visibility = View.GONE
            resetMotionTrackingBaseline()
            sendMotionCommandToEsp32(MotionCommand(found = false))
        }
    }

    override fun onResume() {
        super.onResume()
        resumeCameraIfVisible()
    }

    private fun resumeCameraIfVisible() {
        if (screenMode != ScreenMode.FUSION ||
            !getSystemService(PowerManager::class.java).isInteractive ||
            getSystemService(android.app.KeyguardManager::class.java).isKeyguardLocked) return
        recordingLifecycle.active(true)
        if (!cameraSuspended) return
        cameraSuspended = false
        if (verified) connectPreview() else binding.retryConnection.visibility = View.VISIBLE
    }

    override fun onDestroy() {
        if (foregroundRecording || currentLicense!=null) finishSession()
        recordingLifecycle.close()
        unregisterReceiver(screenReceiver)
        portal.release()
        if (!closing) esp32WifiConnector?.release()
        stopEsp32MjpegFrameSource()
        stopEsp32FrameSource()
        stopVideoRecording()
        lifecycleScope.launch(Dispatchers.IO) {
            backendCoordinator.endActiveSession(currentDisplayedFps(), buildSessionSummaryForBackend())
        }
        detector?.close()
        cameraExecutor.shutdown()
        super.onDestroy()
    }

    private var ESP32_WIFI_SSID = "ESP32-CAM"
    private var ESP32_WIFI_PASSWORD = ""
    private var currentLicense: AiLicense? = null
    private var licenseJob: Job? = null
    private var expireJob: Job? = null
    private var validUntil = 0L

    private fun aiActive() = detector != null && SystemClock.elapsedRealtime() < validUntil

    private fun stopAi() {
        goProStatusJob?.cancel()
        goProStatusJob = null
        goProLowBatteryWarned = false
        goProWasConnected = false
        showTrackingIndicator(null)
        beatJob?.cancel()
        licenseJob?.cancel()
        expireJob?.cancel()
        inferenceJob?.cancel()
        frameWatchdog?.cancel()
        validUntil = 0L
        val old = detector
        detector = null
        val grant = currentLicense
        currentLicense = null
        if (old != null || grant != null) {
            sendMotionCommandToEsp32(MotionCommand(found = false))
            restartLock()
            lifecycleScope.launch(Dispatchers.IO) {
                old?.close()

            }
        }
        binding.restartLock.visibility = View.GONE
    }

    private val recordingLifecycle = RecordingLifecycle()
    private var foregroundRecording=false
    private var closing=false
    private var finishPrompt:androidx.appcompat.app.AlertDialog?=null
    private var beatJob:Job?=null
    private val notifyPermission=registerForActivityResult(ActivityResultContracts.RequestPermission()) {
        if(recordingPreparing && !closing) startForegroundCapture()
    }

    private fun confirmAi() {
        if (closing || recordingPreparing || currentLicense!=null || cameraSuspended || screenMode==ScreenMode.HOME) return
        if(!verified || !cameraStarted || videoCapture==null) {
            Toast.makeText(this,"请等待小车与手机相机就绪",Toast.LENGTH_SHORT).show()
            return
        }
        MaterialAlertDialogBuilder(this).setTitle("开始录制？")
            .setMessage("授权成功扣 1 次，最长 60 分钟。切到后台或锁屏将继续录制，续期不重复扣次。")
            .setNegativeButton("取消",null)
            .setPositiveButton("开始录制") { _,_ ->
                if(verified && !closing && !cameraSuspended && !recordingPreparing && currentLicense==null && screenMode==ScreenMode.FUSION) {
                    recordingPreparing=true
                    updateRecordingUi()
                    animateRecordTapFeedback()
                    if(Build.VERSION.SDK_INT>=33 && ContextCompat.checkSelfPermission(this,Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)
                        notifyPermission.launch(Manifest.permission.POST_NOTIFICATIONS)
                    else startForegroundCapture()
                }
            }.show()
    }

    private fun startForegroundCapture() {
        if(cameraSuspended || !verified || videoCapture==null || !backendCoordinator.isAuthenticated() ||
            !lifecycle.currentState.isAtLeast(androidx.lifecycle.Lifecycle.State.STARTED)) {
            recordingPreparing=false
            updateRecordingUi()
            return
        }
        TrackingService.onRemoved={ finishSession() }
        TrackingService.onStarted={ ok ->
            if(!ok || !recordingPreparing || closing || isDestroyed || !verified || cameraSuspended) {
                stopForegroundCapture()
                recordingPreparing=false
                updateRecordingUi()
                binding.modelStatusText.text="无法启动后台录制，请回到拍摄页重试"
            } else {
                foregroundRecording=true
                beginAi()
            }
        }
        try {
            ContextCompat.startForegroundService(this, Intent(this,TrackingService::class.java))
        } catch(e:Exception) {
            TrackingService.onStarted?.invoke(false)
        }
    }

    private fun stopForegroundCapture() {
        TrackingService.onStarted=null
        TrackingService.onRemoved=null
        foregroundRecording=false
        stopService(Intent(this,TrackingService::class.java))
    }

    private fun finishSession(reason:String?=null) {
        if(closing)return
        closing=true
        finishPrompt?.dismiss()
        finishPrompt=null
        if(reason!=null) Toast.makeText(this,reason,Toast.LENGTH_LONG).show()
        binding.recordButton.isEnabled=false
        binding.restartLock.isEnabled=false
        binding.modelStatusText.text="正在结束本次跟拍…"
        val previous=licenseJob
        val grant=currentLicense
        stopAi()
        stopEsp32MjpegFrameSource()
        stopEsp32FrameSource()
        stopEsp32StatusProbe()
        val capture=activeRecording
        if(capture!=null) runCatching { capture.stop() }
        val oldConnector=esp32WifiConnector
        val app=applicationContext
        // Complete cleanup even if a task removal destroys this Activity.
        kotlinx.coroutines.CoroutineScope(Dispatchers.Main.immediate).launch {
            // Let CameraX finish and persist the phone recording while the ESP32 lease
            // is still alive. The same lease is required for any final GoPro commands.
            kotlinx.coroutines.withTimeoutOrNull(5000) { while(activeRecording!=null) delay(50) }
            if(grant!=null) {
                val release=launch(Dispatchers.IO) {
                    previous?.join()
                    grant.releaseBoard()
                }
                launch(Dispatchers.IO) {
                    previous?.join()
                    grant.end()
                }
                kotlinx.coroutines.withTimeoutOrNull(2500) { release.join() }
            }
            if (esp32WifiConnector===oldConnector && !isDestroyed) releaseDevice() else oldConnector?.release()
            if(!isDestroyed) {
                stopForegroundCapture()
                showHomeMode()
                binding.restartLock.isEnabled=true
                closing=false
            } else app.stopService(Intent(app,TrackingService::class.java))
        }
    }

    private fun startLeaseHeartbeat(grant:AiLicense) {
        beatJob?.cancel()
        beatJob=lifecycleScope.launch {
            var last=SystemClock.elapsedRealtime()
            while(currentLicense===grant && isActive) {
                delay(3500)
                try {
                    withContext(Dispatchers.IO){grant.beat()}
                    last=SystemClock.elapsedRealtime()
                } catch(e:Exception) {
                    if(!isActive)return@launch
                    if(e !is java.io.IOException || SystemClock.elapsedRealtime()-last>11000) {
                        finishSession("小车连接中断，正在保存录像")
                        return@launch
                    }
                }
            }
        }
    }

    private fun refreshQuotaAfterIssue() {
        val profile = currentUserProfile ?: return
        lifecycleScope.launch {
            val quota = withContext(Dispatchers.IO) {
                backendCoordinator.currentQuotaSummary().getOrNull()
            } ?: return@launch
            if (currentUserProfile !== profile) return@launch
            currentUserProfile = profile.copy(quotaTotal = quota.quotaTotal, quotaRemain = quota.quotaRemain)
            binding.userQuotaText.text = getString(R.string.user_quota_template, quota.quotaRemain, quota.quotaTotal)
        }
    }

    private fun beginAi() {
        val sn = ESP32_WIFI_SSID
        val network=esp32WifiConnector?.currentCameraNetwork() ?: return finishSession("请重新连接小车")
        if(!verified || cameraSuspended || videoCapture==null || !backendCoordinator.isAuthenticated())
            return finishSession("请确认登录和相机状态后重试")
        val key=linkKey
        val grant = AiLicense(applicationContext,sn,key) {
            (network.openConnection(URL("http://$DEFAULT_ESP32_HOST$it")) as HttpURLConnection).apply {
                setRequestProperty("X-Swim-Key",key)
            }
        }
        currentLicense = grant
        binding.modelStatusText.text = "正在验证小车和手机…"
        licenseJob = lifecycleScope.launch {
            while (isActive && currentLicense === grant) {
                val first = detector == null
                val result = try {
                    withContext(Dispatchers.IO) { grant.issue(first) }
                } catch (e: Exception) {
                    if (!isActive) return@launch
                    if (!first && e is java.io.IOException && aiActive()) {
                        delay(10_000)
                        continue
                    }
                    binding.modelStatusText.text = if (e is IllegalStateException) e.message else "授权未完成，请检查网络和设备"
                    finishSession(binding.modelStatusText.text.toString())
                    return@launch
                }
                if (currentLicense !== grant || !isActive) return@launch
                if (first) {
                    val buffer = checkNotNull(result.model)
                    detector = runCatching { YoloPoseDetector(buffer) }.getOrElse {
                        binding.modelStatusText.text = "模型加载失败，请联系管理员核账"
                        finishSession(binding.modelStatusText.text.toString())
                        return@launch
                    }
                    binding.restartLock.visibility = View.VISIBLE
                    restartLock()
                }
                validUntil = result.deadline
                if (first) {
                    startLeaseHeartbeat(grant)
                    startGoProStatusMonitor(network)
                    refreshQuotaAfterIssue()
                    startEsp32InputSource()
                    startVideoRecording()
                    if (closing) return@launch
                }
                expireJob?.cancel()
                expireJob = lifecycleScope.launch {
                    delay((result.deadline-SystemClock.elapsedRealtime()).coerceAtLeast(0))
                    if (currentLicense === grant) {
                        binding.modelStatusText.text = "授权已到期，跟随暂停"
                        finishSession(binding.modelStatusText.text.toString())
                    }
                }
                delay((result.deadline-SystemClock.elapsedRealtime()-45000L).coerceAtLeast(30000L))
                while (cameraSuspended && isActive) delay(1000)
            }
        }
    }

    private fun bindProvisioningConfig(config: com.example.yolopose.network.Esp32ProvisioningConfig) {
        binding.hotspotSsidEditText.setText(config.hotspotSsid)
        binding.hotspotPasswordEditText.setText(config.hotspotPassword)
        binding.devicePrefixEditText.setText(config.deviceNamePrefix)
    }

    private fun saveProvisioningConfig() {
        val hotspotSsid = binding.hotspotSsidEditText.text?.toString()?.trim().orEmpty()
        val hotspotPassword = binding.hotspotPasswordEditText.text?.toString()?.trim().orEmpty()
        val devicePrefix = binding.devicePrefixEditText.text?.toString()?.trim().orEmpty()
        if (hotspotSsid.isBlank() || hotspotPassword.isBlank() || devicePrefix.isBlank()) {
            binding.homeSubtitleText.text = getString(R.string.provision_empty_fields)
            return
        }
        val newConfig = provisioningStore.load().copy(
            hotspotSsid = hotspotSsid,
            hotspotPassword = hotspotPassword,
            deviceNamePrefix = devicePrefix
        )
        runCatching {
            provisioningStore.save(newConfig)
        }.onSuccess {
            binding.homeSubtitleText.text = getString(R.string.provision_save_success)
            provisionReadyThisSession = true
            homeDeviceCheckRunning = false
            showLoginOrProvisionStage()
            requestConnectivityPermissionsThen {
                ensureEsp32WifiConnection(startSourceIfReady = false)
            }
        }.onFailure { error ->
            binding.homeSubtitleText.text = getString(
                R.string.provision_save_failed,
                error.message ?: error.javaClass.simpleName
            )
        }
    }

    private fun setupActions() {
        binding.restartLock.setOnClickListener {
            if (!aiActive()) return@setOnClickListener
            restartLock()
            binding.modelStatusText.setText(R.string.fusion_intro)
        }
        binding.connectButton.setOnClickListener {
            openDevice(true)
        }
        binding.passwordEditText.setOnEditorActionListener { _, action, _ ->
            if (action != android.view.inputmethod.EditorInfo.IME_ACTION_DONE) false
            else binding.loginButton.performClick()
        }
        binding.registerConfirmPasswordEditText.setOnEditorActionListener { _, action, _ ->
            if (action != android.view.inputmethod.EditorInfo.IME_ACTION_DONE) false
            else binding.registerSubmitButton.performClick()
        }
        binding.loginButton.setOnClickListener {
            performLogin()
        }
        binding.registerButton.setOnClickListener {
            showRegisterStage()
        }
        binding.registerSubmitButton.setOnClickListener {
            performRegister()
        }
        binding.registerBackButton.setOnClickListener {
            showLoginPanel()
        }
        binding.saveProvisionButton.setOnClickListener {
            saveProvisioningConfig()
        }
        binding.logoutButton.setOnClickListener {
            MaterialAlertDialogBuilder(this)
                .setMessage(R.string.logout_confirm)
                .setNegativeButton(R.string.register_cancel, null)
                .setPositiveButton(R.string.logout_button) { _, _ ->
                    backendCoordinator.logout()
                    currentUserProfile = null
                    backendQuotaText = ""
                    binding.passwordEditText.text?.clear()
                    clearRegisterForm()
                    showLoginPanel()
                }.show()
        }
        binding.recordButton.setOnClickListener {
            toggleRecording()
        }
        binding.previewMaximizeButton.setOnClickListener {
            android.transition.TransitionManager.beginDelayedTransition(
                binding.root, android.transition.ChangeBounds().apply {
                    duration = 210
                    addTarget(binding.esp32PreviewCard)
                    addTarget(binding.esp32PreviewSurface)
                    addTarget(binding.testImageView)
                    addTarget(binding.poseOverlay)
                }
            )
            if (!esp32PreviewMaximized) {
                savedEnd = previewEnd
                savedTop = previewTop
            } else {
                previewEnd = savedEnd
                previewTop = savedTop
            }
            esp32PreviewMaximized = !esp32PreviewMaximized
            applyEsp32PreviewScale()
        }
        binding.backButton.setOnClickListener { leaveCamera() }
        binding.retryConnection.setOnClickListener {
            if (cameraStarted) connectPreview() else ensureCameraPermission()
        }
        binding.switchCameraButton.setOnClickListener {
            useFrontCamera = !useFrontCamera
            if (screenMode != ScreenMode.HOME) {
                startCamera()
            }
        }
        setupPreviewGestures()
    }

    private fun enterRecognitionMode(mode: ScreenMode) {
        if (screenMode != ScreenMode.HOME || captureGuide != null) return
        esp32PreviewMaximized = false
        esp32PreviewWidthPx = 0
        previewEnd = 0
        previewTop = 0
        backendCoordinator.deviceCode = ESP32_WIFI_SSID
        binding.restartLock.visibility = View.GONE
        currentEsp32Host = DEFAULT_ESP32_HOST
        requestedOrientation = ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE
        screenMode = mode
        cameraSuspended = false
        recognitionStarted = true
        movementSamples.clear()
        resetMotionTrackingBaseline()
        swimTarget.reset()
        binding.poseOverlay.swimmers = emptyList()
        binding.poseOverlay.aim = null
        binding.fusionTimer.visibility = View.GONE
        binding.poseOverlay.updateSelectionPoint(null, null)
        binding.poseOverlay.updatePose(null, 1, 1, DetectionMode.LOST, null, null, null, null, null, null, null, null, null, null)
        binding.modelStatusText.setText(R.string.fusion_intro)
        binding.resultText.setText(R.string.fusion_tip)
        displayedFps = 0f
        lastFpsUiMs = SystemClock.elapsedRealtime()
        previewFrames = 0
        analyzedFrames = 0
        analysisMs = 0
        binding.fpsText.text = ""
        portal.visibility = View.GONE
        binding.homeMenu.visibility = View.GONE
        val guide = com.example.yolopose.ui.portal.CaptureGuide(this, ::finishGuide)
        captureGuide = guide
        binding.root.addView(guide, -1, -1)
        guide.requestFocus()
    }

    private fun finishGuide() {
        val guide = captureGuide ?: return
        captureGuide = null
        binding.root.removeView(guide)
        if (screenMode == ScreenMode.HOME || isFinishing || isDestroyed) return
        showRecognitionUi()
        binding.modelStatusText.text = "免费预览 · 轻点录制键"
        openBackendSession(screenMode)
        ensureCameraPermission()
    }

    private fun leaveCamera() {
        if(closing || finishPrompt?.isShowing==true)return
        if(activeRecording==null && !recordingPreparing && currentLicense==null) {
            showHomeMode()
            return
        }
        finishPrompt=MaterialAlertDialogBuilder(this)
            .setTitle("是否结束本次录制？")
            .setMessage("结束后将保存当前视频并断开小车。已扣除的本次额度不会退回。")
            .setNegativeButton("继续录制",null)
            .setPositiveButton("结束并断开") { _,_-> finishSession() }
            .setOnDismissListener { finishPrompt=null }
            .show().also { it.getButton(android.app.AlertDialog.BUTTON_POSITIVE).setTextColor(0xffd93430.toInt()) }
    }

    private fun bootstrapBackend() {
        binding.accountEditText.setText(backendCoordinator.savedAccount().orEmpty())
        if (backendCoordinator.isAuthenticated()) loadAccount()
    }

    private fun performLogin() = submitCredentials(register = false)

    private fun performRegister() = submitCredentials(register = true)

    private fun submitCredentials(register: Boolean) {
        if (homeBusy) return
        val account = (if (register) binding.registerAccountEditText else binding.accountEditText)
            .text.toString().trim()
        val password = (if (register) binding.registerPasswordEditText else binding.passwordEditText)
            .text.toString()
        val nickname = binding.registerNicknameEditText.text.toString().trim()
        if (account.isBlank() || password.isBlank() || (register && nickname.isBlank())) {
            homeError(getString(R.string.login_empty_fields))
            return
        }
        if (register && password != binding.registerConfirmPasswordEditText.text.toString()) {
            homeError(getString(R.string.register_password_mismatch))
            return
        }
        loadAccount(account, password, if (register) nickname else null)
    }

    private fun loadAccount(
        account: String? = null,
        password: String = "",
        nickname: String? = null
    ) {
        if (homeBusy) return
        hideKeyboard()
        setHomeBusy(true)
        binding.homeSubtitleText.setTextColor(0xff596b82.toInt())
        binding.homeSubtitleText.setText(when {
            nickname != null -> R.string.backend_register_running
            account != null -> R.string.backend_login_running
            else -> R.string.checking_account
        })
        lifecycleScope.launch {
            try {
                if (nickname != null && account != null) {
                    val registration = withContext(Dispatchers.IO) {
                        backendCoordinator.register(account, password, nickname)
                    }
                    registration.exceptionOrNull()?.let {
                        homeError(serviceError(it))
                        return@launch
                    }
                    binding.accountEditText.setText(account)
                    clearRegisterForm()
                    showLoginPanel()
                    binding.homeSubtitleText.setText(R.string.backend_login_running)
                }
                val result = withContext(Dispatchers.IO) {
                    if (account == null) backendCoordinator.bootstrap()
                    else backendCoordinator.login(account, password)
                }
                result.onSuccess { state ->
                    currentUserProfile = state.profile
                    binding.passwordEditText.text?.clear()
                    showLoginOrProvisionStage()
                    if (shootAfterLogin && screenMode == ScreenMode.HOME) {
                        shootAfterLogin = false
                        if (verified) enterRecognitionMode(ScreenMode.FUSION) else openDevice(true)
                    }

                }.onFailure { error ->
                    if (error is IllegalArgumentException && account == null) {
                        backendCoordinator.logout()
                        currentUserProfile = null
                        showLoginPanel()
                    }
                    homeError(serviceError(error))
                }
            } finally {
                setHomeBusy(false)
            }
        }
    }

    private fun serviceError(error: Throwable): String = when (error) {
        is java.io.IOException, is org.json.JSONException -> getString(R.string.service_unavailable)
        else -> error.message?.take(100) ?: getString(R.string.session_expired)
    }

    private fun homeError(message: String) {
        binding.homeSubtitleText.setTextColor(0xffbd3434.toInt())
        binding.homeSubtitleText.text = message
        binding.homeMenu.post { binding.homeMenu.smoothScrollTo(0, binding.homeSheet.top) }
    }

    private fun setHomeBusy(busy: Boolean) {
        homeBusy = busy
        binding.homeProgress.visibility = if (busy) View.VISIBLE else View.INVISIBLE
        listOf(binding.loginButton, binding.registerButton, binding.registerSubmitButton,
            binding.registerBackButton, binding.connectButton, binding.logoutButton).forEach { it.isEnabled = !busy }
    }

    private fun hideKeyboard() {
        getSystemService(android.view.inputmethod.InputMethodManager::class.java)
            .hideSoftInputFromWindow(binding.root.windowToken, 0)
        currentFocus?.clearFocus()
    }

    private fun openBackendSession(mode: ScreenMode) {
        val closing = sessionJob
        sessionJob = lifecycleScope.launch(Dispatchers.IO) {
            closing?.join()
            val result = backendCoordinator.startTrackingSession(
                mode = mode.toBackendMode(),
                videoSource = if (PREFER_STREAM_SOURCE) "esp32_stream" else "esp32_snapshot"
            )
            result.onSuccess { sessionId ->
                currentSessionId = sessionId
                lastBackendHeartbeatMs = 0L
            }.onFailure { error ->
                withContext(Dispatchers.Main) {
                    binding.resultText.text = appendStatusSuffix(
                        binding.resultText.text.toString(),
                        getString(R.string.backend_session_failed, error.message ?: error.javaClass.simpleName)
                    )
                }
            }
        }
    }

    private fun requestStartupPermissionsIfNeeded() {
        val permissions = mutableListOf<String>()
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.ACCESS_FINE_LOCATION) != PackageManager.PERMISSION_GRANTED) {
            permissions += Manifest.permission.ACCESS_COARSE_LOCATION
            permissions += Manifest.permission.ACCESS_FINE_LOCATION
        }
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU &&
            ContextCompat.checkSelfPermission(this, Manifest.permission.NEARBY_WIFI_DEVICES) != PackageManager.PERMISSION_GRANTED
        ) {
            permissions += Manifest.permission.NEARBY_WIFI_DEVICES
        }
        if (permissions.isEmpty()) {
            pendingConnectivityAction?.invoke()
            pendingConnectivityAction = null
        } else {
            startupPermissionLauncher.launch(permissions.toTypedArray())
        }
    }

    private fun requestConnectivityPermissionsThen(action: () -> Unit) {
        pendingConnectivityAction = action
        runCatching {
            requestStartupPermissionsIfNeeded()
        }.onFailure { error ->
            pendingConnectivityAction = null
            if (devices.searching) devices.failed("请检查附近设备及定位权限")
            binding.homeSubtitleText.text = getString(R.string.startup_safe_mode, error.message ?: error.javaClass.simpleName)
        }
    }

    private fun ensureCameraPermission() {
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) ==
            PackageManager.PERMISSION_GRANTED
        ) {
            startCamera()
            connectPreview()
        } else {
            cameraPermissionLauncher.launch(Manifest.permission.CAMERA)
        }
    }

    private fun connectPreview() {
        binding.retryConnection.visibility = View.GONE
        requestConnectivityPermissionsThen {
            if (screenMode != ScreenMode.HOME) prepareEsp32Connection(startSourceIfReady = true)
        }
    }

    private fun ensureEsp32WifiConnection(startSourceIfReady: Boolean = true) {
        if (isFinishing || isDestroyed) return
        currentEsp32Host = DEFAULT_ESP32_HOST
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.Q) {
            binding.homeSubtitleText.text = getString(R.string.esp32_connect_requires_q)
            if (startSourceIfReady && screenMode != ScreenMode.HOME) {
                startEsp32InputSource()
            }
            return
        }
        if (esp32WifiConnector == null) {
            lateinit var requested: Esp32WifiConnector
            requested = Esp32WifiConnector(
                context = this,
                ssid = ESP32_WIFI_SSID,
                password = ESP32_WIFI_PASSWORD,
                onConnected = { network ->
                    runOnUiThread {
                        if (isDestroyed || esp32WifiConnector?.activeNetwork != network) return@runOnUiThread
                        if (screenMode == ScreenMode.HOME) {
                            verifyDevice()
                            return@runOnUiThread
                        }
                        markProvisionReady(DEFAULT_ESP32_HOST)
                        binding.homeSubtitleText.text = getString(R.string.esp32_connected_home, ESP32_WIFI_SSID)
                        if (startSourceIfReady && screenMode != ScreenMode.HOME) {
                            binding.modelStatusText.text = appendStatusSuffix(
                                binding.modelStatusText.text.toString(),
                                appendStatusSuffix(
                                    getString(R.string.esp32_connected_status, ESP32_WIFI_SSID),
                                    getRecognitionNetworkStatus()
                                )
                            )
                            startEsp32InputSource()
                        }
                    }
                },
                onUnavailable = { message ->
                    runOnUiThread {
                        if (isDestroyed || esp32WifiConnector !== requested) return@runOnUiThread
                        if(foregroundRecording || recordingPreparing) {
                            finishSession("小车连接中断，正在结束本次跟拍")
                            return@runOnUiThread
                        }
                        stopAi()
                        verified = false
                        portal.updateConnection(false)
                        if (screenMode == ScreenMode.HOME) {
                            val reason = message.trim().ifBlank { "系统没有返回原因" }
                            devices.failed("连接未完成：$reason\n请确认已连接 $ESP32_WIFI_SSID，并允许附近设备/Wi‑Fi 权限。")
                        } else {
                            inferenceJob?.cancel()
                            frameWatchdog?.cancel()
                            swimTarget.interrupt()
                            binding.fusionTimer.visibility = View.GONE
                            resetMotionTrackingBaseline()
                            sendMotionCommandToEsp32(MotionCommand(found = false))
                            binding.retryConnection.visibility = View.VISIBLE
                            binding.testImageView.setImageDrawable(null)
                            binding.poseOverlay.visibility = View.INVISIBLE
                            binding.esp32PreviewBadge.visibility = View.VISIBLE
                            binding.modelStatusText.text = getString(R.string.esp32_error_status, message)
                        }
                    }
                }
            )
            esp32WifiConnector = requested
        }
        if (esp32WifiConnector?.currentCameraNetwork() != null) {
            if (screenMode == ScreenMode.HOME) {
                verifyDevice()
                return
            }
            markProvisionReady(DEFAULT_ESP32_HOST)
            if (startSourceIfReady && screenMode != ScreenMode.HOME) {
                startEsp32InputSource()
            }
            binding.homeSubtitleText.text = getString(R.string.esp32_connected_home, ESP32_WIFI_SSID)
            return
        }
        if (screenMode == ScreenMode.HOME) {
            binding.homeSubtitleText.text = getString(R.string.esp32_connecting_home)
        } else {
            binding.modelStatusText.text = appendStatusSuffix(
                getString(R.string.esp32_connecting_status, ESP32_WIFI_SSID),
                getRecognitionNetworkStatus()
            )
        }
        runCatching {
            esp32WifiConnector?.connectIfNeeded()
        }.onFailure { error ->
            if (screenMode == ScreenMode.HOME) {
                binding.homeSubtitleText.text = getString(R.string.esp32_error_status, error.message ?: error.javaClass.simpleName)
            } else {
                binding.retryConnection.visibility = View.VISIBLE
                binding.modelStatusText.text = getString(R.string.esp32_error_status, error.message ?: error.javaClass.simpleName)
            }
        }
    }

    private fun prepareEsp32Connection(
        startSourceIfReady: Boolean
    ) {
        updateEsp32DiscoveryStatus(getString(R.string.esp32_connecting_status, ESP32_WIFI_SSID))
        ensureEsp32WifiConnection(startSourceIfReady)
    }

    private fun handleDirectConnectionUnavailable() {
        if (screenMode == ScreenMode.HOME) {
            binding.homeSubtitleText.text = getString(R.string.esp32_direct_unavailable_need_manual)
        } else {
            binding.modelStatusText.text = appendStatusSuffix(
                getString(R.string.esp32_direct_unavailable_need_manual),
                getRecognitionNetworkStatus()
            )
        }
    }

    private fun markProvisionReady(host: String) {
        currentEsp32Host = host
        provisioningStore.updateLastKnownHost(host)
        provisionReadyThisSession = true
        homeDeviceCheckRunning = false
        if (screenMode == ScreenMode.HOME) {
            showLoginOrProvisionStage()
            if (backendCoordinator.isAuthenticated()) {
                binding.homeSubtitleText.text = getString(R.string.provision_stage_ready)
            } else {
                binding.homeSubtitleText.text = getString(R.string.esp32_auto_provision_ready, host)
            }
        } else {
            binding.modelStatusText.text = appendStatusSuffix(
                getString(R.string.esp32_session_ip, host),
                getRecognitionNetworkStatus()
            )
        }
    }

    private fun startCamera() {
        if (screenMode == ScreenMode.HOME || activeRecording != null || recordingPreparing) return
        cameraStarted = false
        videoCapture = null
        updateRecordingUi()
        val cameraProviderFuture = ProcessCameraProvider.getInstance(this)
        cameraProviderFuture.addListener({
            if (screenMode == ScreenMode.HOME || isDestroyed) return@addListener
            runCatching {
                val cameraProvider = cameraProviderFuture.get()
                val preview = Preview.Builder().build().apply {
                    setSurfaceProvider(binding.previewView.surfaceProvider)
                }
                val recorder = Recorder.Builder()
                    .setExecutor(cameraExecutor)
                    .setQualitySelector(QualitySelector.from(Quality.SD, FallbackStrategy.higherQualityOrLowerThan(Quality.SD)))
                    .build()
                videoCapture = VideoCapture.withOutput(recorder)

                cameraProvider.unbindAll()
                recordingLifecycle.active(true)
                cameraProvider.bindToLifecycle(
                    recordingLifecycle,
                    buildCameraSelector(),
                    preview,
                    videoCapture
                )
                cameraStarted = true
                updateRecordingUi()
            }.onFailure { error ->
                videoCapture = null
                updateRecordingUi()
                binding.modelStatusText.text = getString(R.string.camera_start_failed, error.message ?: error.javaClass.simpleName)
            }
        }, ContextCompat.getMainExecutor(this))
    }

    private fun analyzeFrame(bitmap: android.graphics.Bitmap) {
        if (cameraSuspended || !recognitionStarted || screenMode == ScreenMode.HOME ||
            (!foregroundRecording && !lifecycle.currentState.isAtLeast(androidx.lifecycle.Lifecycle.State.STARTED))) {
            return
        }
        val now = SystemClock.elapsedRealtime()
        lastCameraFrameMs = now
        renderEsp32Frame(bitmap)
        previewFrames++
        updateFps(now)
        if (!aiActive()) return
        if (now - lastInferenceStartedAt < INFERENCE_INTERVAL_MS) {
            return
        }
        if (inferenceJob?.isActive == true) return
        lastInferenceStartedAt = now
        inferenceJob = lifecycleScope.launch {
            val poses = detector?.detect(bitmap).orEmpty()
            val colors = withContext(Dispatchers.Default) { SwimAppearance.sample(bitmap, poses) }
            val frameTime = SystemClock.elapsedRealtime()
            if (!aiActive()) return@launch
            if (frameTime - now > 1000L) {
                showTrackingIndicator(false)
                binding.modelStatusText.setText(R.string.fusion_paused)
                return@launch
            }
            if (latestSourceWidth != bitmap.width || latestSourceHeight != bitmap.height) {
                swimTarget.reset()
                resetMotionTrackingBaseline()
            }
            latestSourceWidth = bitmap.width
            latestSourceHeight = bitmap.height
            val tracked = swimTarget.update(colors, frameTime)
            binding.poseOverlay.swimmers = poses
            binding.poseOverlay.aim = swimTarget.focus
            updateTrackingIndicator(swimTarget.phase, swimTarget.remaining)
            val countdown = swimTarget.remaining
            val enrolling = swimTarget.phase == SwimTarget.Phase.ENROLL
            binding.fusionTimer.visibility = if (enrolling && countdown > 0) View.VISIBLE else View.GONE
            if (enrolling && countdown > 0) binding.fusionTimer.text = countdown.toString()
            binding.modelStatusText.text = when (swimTarget.phase) {
                SwimTarget.Phase.ENROLL -> getString(if (tracked.poseResult == null)
                    R.string.fusion_intro else R.string.fusion_collect)
                SwimTarget.Phase.PICK -> getString(R.string.fusion_pick)
                SwimTarget.Phase.WAIT_HIP -> getString(R.string.fusion_hip)
                SwimTarget.Phase.LOCKED -> getString(R.string.fusion_locked)
                SwimTarget.Phase.SEARCH -> getString(R.string.swim_searching)
                SwimTarget.Phase.LOST -> getString(R.string.fusion_lost)
            }
            frameWatchdog?.cancel()
            frameWatchdog = lifecycleScope.launch {
                delay(1200L)
                if (screenMode == ScreenMode.FUSION) {
                    swimTarget.pauseForFrames()
                    showTrackingIndicator(false)
                    updateFps(SystemClock.elapsedRealtime())
                    binding.poseOverlay.swimmers = emptyList()
                    binding.poseOverlay.aim = null
                    binding.poseOverlay.invalidate()
                    binding.fusionTimer.visibility = View.GONE
                    binding.modelStatusText.setText(R.string.fusion_paused)
                    resetMotionTrackingBaseline()
                    sendMotionCommandToEsp32(MotionCommand(found = false))
                }
            }
            updateMovementState(tracked, frameTime)
            updateAndSendMotionCommand(tracked, bitmap.width, bitmap.height, frameTime)
            maybeSyncBackend(tracked)
            binding.poseOverlay.updatePose(
                tracked.poseResult,
                bitmap.width,
                bitmap.height,
                tracked.mode,
                tracked.averageColor,
                tracked.anchorColor,
                tracked.trackingBox,
                tracked.skinBox,
                tracked.swimwearBox,
                tracked.skinContour,
                tracked.swimwearContour,
                tracked.skinCells,
                tracked.swimwearCells,
                tracked.colorComboBox
            )
            if (binding.resultText.isShown) binding.resultText.text = buildTrackedStatus(tracked)
            analyzedFrames++
            analysisMs += frameTime - now
        }
    }

    private fun buildTrackedStatus(tracked: TrackedPerson): String {
        if (tracked.mode == DetectionMode.LOST) {
            return getString(R.string.track_lost)
        }
        val result = tracked.poseResult
        val header = buildString {
            append(getString(R.string.track_id_template, tracked.trackId))
            append(" | ")
            append(
                getString(
                    when (tracked.mode) {
                        DetectionMode.INITIALIZING -> R.string.mode_initializing
                        DetectionMode.COLOR_TRACK -> R.string.mode_color_tracking
                        DetectionMode.FULL_BODY -> R.string.mode_full_body
                        DetectionMode.LEG_ONLY -> R.string.mode_leg_only
                        DetectionMode.FOOT_ONLY -> R.string.mode_foot_only
                        DetectionMode.TRACKED_MEMORY -> R.string.mode_tracked
                        DetectionMode.LOST -> R.string.track_lost
                    }
                )
            )
        }
        val colorText = tracked.averageColor?.let(::formatColorText) ?: getString(R.string.track_color_unknown)
        val lockText = getString(R.string.fusion_tip)
        val bodyText = if (result != null) {
            getString(
                R.string.image_test_result_detected,
                tracked.confidence,
                if (result.visibleHip() == null) 0 else 1
            )
        } else if (tracked.mode == DetectionMode.COLOR_TRACK || tracked.mode == DetectionMode.TRACKED_MEMORY) {
            getString(R.string.color_only_tracking_status, tracked.confidence)
        } else {
            getString(R.string.image_test_result_failed)
        }
        val hipText = result?.let {
            getString(if (it.visibleHip() != null) R.string.hip_visible else R.string.hip_hidden)
        }.orEmpty()
        val sourceText = getString(
            R.string.esp32_source_status,
            if (PREFER_STREAM_SOURCE) {
                getString(R.string.esp32_source_stream, buildEsp32StreamUrl())
            } else {
                getString(R.string.esp32_source_snapshot, buildEsp32CaptureUrl())
            }
        )
        val recordText = if (activeRecording != null) {
            getString(R.string.phone_recording_running)
        } else {
            getString(R.string.phone_recording_waiting)
        }
        val movementText = currentMovementStatus()
        return listOf(header, lockText, sourceText, recordText, movementText, bodyText, colorText, hipText)
            .filter { it.isNotBlank() }
            .joinToString("\n")
    }

    private fun formatColorText(color: Int): String {
        val hex = String.format(
            "#%02X%02X%02X",
            android.graphics.Color.red(color),
            android.graphics.Color.green(color),
            android.graphics.Color.blue(color)
        )
        return getString(R.string.track_color_template, hex)
    }

    private fun updateFps(now: Long) {
        val elapsed = now - lastFpsUiMs
        if (elapsed < 1000) return
        displayedFps = analyzedFrames * 1000f / elapsed
        val stream = esp32MjpegFrameSource
        val source = if (stream == null) "抓拍" else {
            val receivedFps = stream.takeReceivedCount() * 1000L / elapsed
            "收 $receivedFps · 解码调度 ${stream.decodeAndDispatchMs}ms · 显示"
        }
        binding.fpsText.text = getString(R.string.fps_template,
            source,
            previewFrames * 1000f / elapsed, displayedFps, analysisMs / analyzedFrames.coerceAtLeast(1))
        lastFpsUiMs = now
        previewFrames = 0
        analyzedFrames = 0
        analysisMs = 0
    }

    private fun buildCameraSelector(): CameraSelector {
        return CameraSelector.Builder()
            .requireLensFacing(
                if (useFrontCamera) CameraSelector.LENS_FACING_FRONT
                else CameraSelector.LENS_FACING_BACK
            )
            .build()
    }

    private fun updateTrackingIndicator(phase: SwimTarget.Phase, remaining: Int) {
        showTrackingIndicator(when (phase) {
            SwimTarget.Phase.LOCKED -> true
            SwimTarget.Phase.ENROLL -> if (remaining > 0) null else false
            SwimTarget.Phase.PICK, SwimTarget.Phase.WAIT_HIP,
            SwimTarget.Phase.SEARCH, SwimTarget.Phase.LOST -> false
        })
    }

    // Only animate transitions, never restart the animation on each inference.
    private fun showTrackingIndicator(locked: Boolean?) {
        val icon = binding.trackingIndicator
        if (icon.tag == locked) return
        icon.tag = locked
        icon.animate().cancel()
        if (locked == null) {
            icon.visibility = View.GONE
            icon.contentDescription = null
            return
        }
        icon.setImageResource(if (locked) R.drawable.ic_tracking_locked else R.drawable.ic_tracking_problem)
        icon.contentDescription = getString(if (locked) R.string.fusion_locked else R.string.tracking_problem)
        icon.alpha = 0.55f
        icon.scaleX = 0.88f
        icon.scaleY = 0.88f
        icon.visibility = View.VISIBLE
        icon.animate().alpha(0.82f).scaleX(1f).scaleY(1f).setDuration(160).start()
    }

    private fun restartLock() {
        showTrackingIndicator(null)
        inferenceJob?.cancel()
        frameWatchdog?.cancel()
        swimTarget.reset()
        resetMotionTrackingBaseline()
        binding.poseOverlay.aim = null
        binding.poseOverlay.swimmers = emptyList()
        binding.poseOverlay.invalidate()
        binding.fusionTimer.visibility = View.GONE
        sendMotionCommandToEsp32(MotionCommand(found = false))
    }

    private fun handleTargetTap(viewX: Float, viewY: Float) {
        if (latestSourceWidth <= 0 || latestSourceHeight <= 0) {
            return
        }
        val mapped = mapViewPointToSource(viewX, viewY) ?: return
        if (!swimTarget.select(mapped.first, mapped.second, SystemClock.elapsedRealtime())) {
            binding.modelStatusText.setText(R.string.fusion_pick)
            return
        }
        showTrackingIndicator(null)
        inferenceJob?.cancel()
        frameWatchdog?.cancel()
        binding.poseOverlay.aim = null
        sendMotionCommandToEsp32(MotionCommand(found = false))
        binding.modelStatusText.setText(R.string.fusion_collect)
        binding.poseOverlay.performHapticFeedback(android.view.HapticFeedbackConstants.CLOCK_TICK)
        recognitionStarted = true
        resetMotionTrackingBaseline()
    }

    private fun mapViewPointToSource(viewX: Float, viewY: Float): Pair<Float, Float>? {
        val sourceWidth = latestSourceWidth.toFloat()
        val sourceHeight = latestSourceHeight.toFloat()
        if (sourceWidth <= 0f || sourceHeight <= 0f) return null
        val overlayWidth = binding.poseOverlay.width.toFloat()
        val overlayHeight = binding.poseOverlay.height.toFloat()
        if (overlayWidth <= 0f || overlayHeight <= 0f) return null

        val scale = minOf(overlayWidth / sourceWidth, overlayHeight / sourceHeight)
        val drawnWidth = sourceWidth * scale
        val drawnHeight = sourceHeight * scale
        val offsetX = (overlayWidth - drawnWidth) / 2f
        val offsetY = (overlayHeight - drawnHeight) / 2f
        if (viewX !in offsetX..(offsetX + drawnWidth) || viewY !in offsetY..(offsetY + drawnHeight)) {
            return null
        }
        val sourceX = ((viewX - offsetX) / scale).coerceIn(0f, sourceWidth)
        val sourceY = ((viewY - offsetY) / scale).coerceIn(0f, sourceHeight)
        return Pair(sourceX, sourceY)
    }

    private fun showHomeMode() {
        captureGuide?.let { binding.root.removeView(it) }
        captureGuide = null
        stopAi()
        cameraSuspended = false
        frameWatchdog?.cancel()
        if (screenMode == ScreenMode.FUSION) sendMotionCommandToEsp32(MotionCommand(found = false))
        inferenceJob?.cancel()
        preparingJob?.cancel()
        pendingConnectivityAction = null
        latestSourceWidth = 0
        latestSourceHeight = 0
        if (screenMode != ScreenMode.HOME) {
            val opening = sessionJob
            val fps = currentDisplayedFps()
            val summary = buildSessionSummaryForBackend()
            sessionJob = lifecycleScope.launch(Dispatchers.IO) {
                opening?.join()
                backendCoordinator.endActiveSession(fps, summary)
            }
        }
        recognitionStarted = false
        movementSamples.clear()
        movementStatusText = ""
        resetMotionTrackingBaseline()
        screenMode = ScreenMode.HOME
        currentSessionId = null
        lastBackendHeartbeatMs = 0L
        swimTarget.reset()
        binding.poseOverlay.swimmers = null
        binding.poseOverlay.aim = null
        binding.fusionTimer.visibility = View.GONE
        stopEsp32MjpegFrameSource()
        stopEsp32FrameSource()
        stopEsp32StatusProbe()
        stopVideoRecording()
        stopRecordingTimer()
        binding.previewView.visibility = View.GONE
        binding.topHintCard.visibility = View.GONE
        binding.esp32PreviewCard.visibility = View.GONE
        binding.poseOverlay.visibility = View.INVISIBLE
        binding.esp32PreviewBadge.visibility = View.VISIBLE
        binding.testImageView.setImageDrawable(null)
        binding.statusCard.visibility = View.GONE
        binding.controlBar.visibility = View.GONE
        binding.topActionBar.visibility = View.GONE
        binding.homeMenu.visibility = View.VISIBLE
        window.navigationBarColor = android.graphics.Color.WHITE
        window.statusBarColor = 0xff032d60.toInt()
        androidx.core.view.WindowCompat.getInsetsController(window, binding.root)
            .isAppearanceLightNavigationBars = true
        updateRecordingUi()
        binding.poseOverlay.updateSelectionPoint(null, null)
        binding.poseOverlay.updatePose(null, 1, 1, DetectionMode.LOST, null, null, null, null, null, null, null, null, null, null)
        binding.resultText.text = ""
        displayedFps = 0f
        lastFpsUiMs = SystemClock.elapsedRealtime()
        previewFrames = 0
        analyzedFrames = 0
        analysisMs = 0
        binding.fpsText.text = ""
        showLoginOrProvisionStage()
        refreshHomeSubtitle()
        requestedOrientation = ActivityInfo.SCREEN_ORIENTATION_PORTRAIT
        returnToPortal()
        if (cameraStarted) {
            ProcessCameraProvider.getInstance(this).get().unbindAll()
            cameraStarted = false
        }
        videoCapture = null
    }

    private fun showRecognitionUi() {
        portal.visibility = View.GONE
        androidx.core.view.WindowCompat.getInsetsController(window,binding.root).isAppearanceLightStatusBars = false
        binding.homeMenu.visibility = View.GONE
        binding.retryConnection.visibility = View.GONE
        window.navigationBarColor = android.graphics.Color.BLACK
        window.statusBarColor = android.graphics.Color.BLACK
        androidx.core.view.WindowCompat.getInsetsController(window, binding.root)
            .isAppearanceLightNavigationBars = false
        binding.controlBar.alpha = 0f
        binding.controlBar.animate().alpha(1f).setDuration(220).start()
        binding.previewView.visibility = View.VISIBLE
        binding.topHintCard.visibility = View.GONE
        binding.esp32PreviewCard.visibility = View.VISIBLE
        binding.statusCard.visibility = View.VISIBLE
        binding.resultText.visibility = View.GONE
        binding.fpsText.visibility = View.GONE
        binding.statusCard.setOnClickListener {
            val visibility = if (binding.resultText.isShown) View.GONE else View.VISIBLE
            binding.resultText.visibility = visibility
            binding.fpsText.visibility = visibility
        }
        binding.controlBar.visibility = View.VISIBLE
        binding.topActionBar.visibility = View.VISIBLE
        updateRecordingUi()
        binding.root.post {
            applyEsp32PreviewScale()
        }
    }

    private fun startEsp32FrameSource() {
        val connector = esp32WifiConnector
        if (currentEsp32Host == DEFAULT_ESP32_HOST && connector?.currentCameraNetwork() == null && connector?.isAlreadyConnected() != true) {
            return
        }
        stopEsp32MjpegFrameSource()
        stopEsp32FrameSource()
        esp32FrameSource = Esp32SnapshotFrameSource(
            scope = lifecycleScope,
            snapshotUrl = buildEsp32CaptureUrl(),
            linkKey = linkKey,
            networkProvider = { if (currentEsp32Host == DEFAULT_ESP32_HOST) esp32WifiConnector?.currentCameraNetwork() else null },
            pollIntervalMs = ESP32_POLL_INTERVAL_MS,
            onFrame = { bitmap ->
                esp32SourceErrorCount = 0
                analyzeFrame(bitmap)
            },
            onError = { message ->
                if (screenMode != ScreenMode.HOME) {
                    binding.modelStatusText.text = getString(R.string.esp32_error_status, message)
                }
                handleEsp32SourceFailure(message)
            }
        ).also { it.start() }
    }

    private fun startEsp32MjpegFrameSource() {
        val connector = esp32WifiConnector
        if (currentEsp32Host == DEFAULT_ESP32_HOST && connector?.currentCameraNetwork() == null && connector?.isAlreadyConnected() != true) {
            return
        }
        stopEsp32FrameSource()
        stopEsp32MjpegFrameSource()
        esp32MjpegFrameSource = Esp32MjpegFrameSource(
            scope = lifecycleScope,
            streamUrl = buildEsp32StreamUrl(),
            linkKey = linkKey,
            networkProvider = { if (currentEsp32Host == DEFAULT_ESP32_HOST) esp32WifiConnector?.currentCameraNetwork() else null },
            onFrame = { bitmap ->
                esp32SourceErrorCount = 0
                analyzeFrame(bitmap)
            },
            onError = { message ->
                if (screenMode != ScreenMode.HOME) {
                    binding.modelStatusText.text = getString(R.string.esp32_stream_error_status, message)
                }
                handleEsp32SourceFailure(message, fallbackToSnapshot = true)
            }
        ).also { it.start() }
    }

    private fun startEsp32InputSource() {
        if (cameraSuspended || screenMode == ScreenMode.HOME || captureGuide != null) return
        startEsp32StatusProbe()
        if (PREFER_STREAM_SOURCE) {
            startEsp32MjpegFrameSource()
        } else {
            startEsp32FrameSource()
        }
    }

    private fun stopEsp32MjpegFrameSource() {
        esp32MjpegFrameSource?.stop()
        esp32MjpegFrameSource = null
    }

    private fun stopEsp32FrameSource() {
        streamRetry?.cancel()
        streamRetry = null
        esp32FrameSource?.stop()
        esp32FrameSource = null
    }

    private fun startEsp32StatusProbe() {
        if (screenMode == ScreenMode.HOME) return
        val host = currentEsp32Host.takeIf { it.isNotBlank() } ?: return
        esp32StatusProbeJob?.cancel()
        esp32StatusProbeFailureCount = 0
        esp32StatusProbeJob = lifecycleScope.launch(Dispatchers.IO) {
            while (screenMode != ScreenMode.HOME) {
                val recentlyStreaming = withContext(Dispatchers.Main) {
                    SystemClock.elapsedRealtime() - lastCameraFrameMs < ESP32_STATUS_PROBE_INTERVAL_MS
                }
                val reachable = recentlyStreaming || isEsp32StatusReachable(host)
                withContext(Dispatchers.Main) {
                    if (screenMode == ScreenMode.HOME) return@withContext
                    if (reachable) {
                        esp32StatusProbeFailureCount = 0
                    } else {
                        esp32StatusProbeFailureCount += 1
                        if (esp32StatusProbeFailureCount >= ESP32_STATUS_PROBE_FAILURE_THRESHOLD) {
                            handleEsp32SourceFailure("status probe failed")
                        }
                    }
                }
                delay(ESP32_STATUS_PROBE_INTERVAL_MS)
            }
        }
    }

    private fun stopEsp32StatusProbe() {
        esp32StatusProbeJob?.cancel()
        esp32StatusProbeJob = null
        esp32StatusProbeFailureCount = 0
    }

    private fun handleEsp32SourceFailure(
        message: String,
        fallbackToSnapshot: Boolean = false
    ) {
        if (closing || screenMode == ScreenMode.HOME) return
        if (aiActive() && message != "status probe failed") showTrackingIndicator(false)
        if(message=="SWIM_BUSY" && currentLicense==null) {
            showHomeMode()
            releaseDevice()
            MaterialAlertDialogBuilder(this).setTitle("小车正在使用中")
                .setMessage("另一位用户已开始跟拍，请等对方结束后再连接。本次未扣次。")
                .setPositiveButton("知道了",null).show()
            return
        }
        esp32SourceErrorCount += 1
        if (fallbackToSnapshot && (esp32SourceErrorCount == 2 || message == "STREAM_UNSUPPORTED")) {
            startEsp32FrameSource()
            // Legacy boards have no /preview. Retry only when the source changes.
            if (message == "STREAM_UNSUPPORTED") return
            streamRetry = lifecycleScope.launch {
                delay(15000L)
                streamRetry = null
                if (screenMode == ScreenMode.FUSION && esp32FrameSource != null) startEsp32MjpegFrameSource()
            }
            return
        }
        if (esp32SourceErrorCount < ESP32_SOURCE_FAILURE_THRESHOLD || esp32RecoveryRunning) {
            return
        }
        esp32RecoveryRunning = true
        binding.modelStatusText.text = appendStatusSuffix(
            getString(R.string.esp32_stream_recovering, DEFAULT_ESP32_HOST),
            getRecognitionNetworkStatus()
        )
        stopEsp32MjpegFrameSource()
        stopEsp32FrameSource()
        requestConnectivityPermissionsThen {
            esp32RecoveryRunning = false
            esp32SourceErrorCount = 0
            ensureEsp32WifiConnection(startSourceIfReady = true)
        }
    }

    private fun enterProvisionRecoveryMode(reason: String) {
        esp32SourceErrorCount = 0
        provisionReadyThisSession = true
        currentEsp32Host = DEFAULT_ESP32_HOST
        showHomeMode()
        binding.homeSubtitleText.text = getString(R.string.esp32_runtime_reprovision_needed, reason)
        requestConnectivityPermissionsThen {
            ensureEsp32WifiConnection(startSourceIfReady = false)
        }
    }

    private fun renderEsp32Frame(bitmap: android.graphics.Bitmap) {
        binding.retryConnection.visibility = View.GONE
        binding.poseOverlay.visibility = View.VISIBLE
        binding.esp32PreviewBadge.visibility = View.GONE
        binding.testImageView.setImageBitmap(bitmap)
    }

    private fun startVideoRecording() {
        if (activeRecording != null || screenMode == ScreenMode.HOME || closing) return
        val capture = videoCapture ?: run {
            recordingPreparing = false
            updateRecordingUi()
            finishSession("相机未就绪，请核对额度")
            return
        }
        val timestamp = SimpleDateFormat("yyyyMMdd_HHmmss", Locale.US).format(Date())
        val contentValues = ContentValues().apply {
            put(MediaStore.MediaColumns.DISPLAY_NAME, "swimming_phone_record_$timestamp")
            put(MediaStore.MediaColumns.MIME_TYPE, "video/mp4")
            if (Build.VERSION.SDK_INT>=29) put(MediaStore.Video.Media.RELATIVE_PATH, "Movies/SwimmingTool")
        }
        val mediaStoreOutput = androidx.camera.video.MediaStoreOutputOptions.Builder(
            contentResolver,
            MediaStore.Video.Media.EXTERNAL_CONTENT_URI
        ).setContentValues(contentValues).build()

        runCatching {
            activeRecording = capture.output
                .prepareRecording(this, mediaStoreOutput)
                .start(ContextCompat.getMainExecutor(this)) { event ->
                    when (event) {
                        is VideoRecordEvent.Start -> {
                            if (closing || isDestroyed) return@start
                            recordingPreparing = false
                            startRecordingTimer()
                            updateRecordingUi()
                            if (screenMode != ScreenMode.HOME) {
                                binding.modelStatusText.text = appendStatusSuffix(
                                    binding.modelStatusText.text.toString(),
                                    getString(R.string.phone_recording_running_short)
                                )
                            }
                        }
                        is VideoRecordEvent.Finalize -> {
                            activeRecording = null
                            recordingPreparing = false
                            stopRecordingTimer()
                            updateRecordingUi()
                            if (!isDestroyed) {
                                val notice=if(event.hasError()) "录像结束异常，请检查相册和存储空间" else "视频已保存到相册"
                                Toast.makeText(this,notice,Toast.LENGTH_LONG).show()
                                if (!closing && currentLicense!=null) finishSession()
                            }
                        }
                    }
                }
        }.onFailure {
            recordingPreparing = false
            stopRecordingTimer()
            updateRecordingUi()
            finishSession("手机录制失败，请检查存储和本次额度")
        }
    }

    private fun stopVideoRecording() {
        recordingPreparing = false
        stopRecordingTimer()
        activeRecording?.stop()
        activeRecording = null
        updateRecordingUi()
    }

    private fun toggleRecording() {
        if (closing || captureGuide != null) return
        if (activeRecording!=null || currentLicense!=null) leaveCamera()
        else if (!recordingPreparing) confirmAi()
    }

    private fun updateRecordingUi() {
        val recording = activeRecording != null
        val ready = cameraStarted && videoCapture != null && screenMode != ScreenMode.HOME
        binding.switchCameraButton.isEnabled = !recording && !recordingPreparing
        binding.switchCameraButton.alpha = if (binding.switchCameraButton.isEnabled) 1f else 0.4f
        binding.recordButton.isEnabled = recording || (ready && !recordingPreparing)
        binding.recordButton.alpha = if (ready || recording) 1f else 0.45f
        binding.recordButton.setImageResource(
            when {
                recording -> R.drawable.ic_record_active_iphone
                recordingPreparing -> R.drawable.ic_record_pending_iphone
                else -> R.drawable.ic_record_idle_iphone
            }
        )
        binding.recordButton.contentDescription = getString(when {
            recording -> R.string.record_stop
            recordingPreparing -> R.string.prepare_record
            else -> R.string.record_start
        })
        if (recording) {
            startRecordingPulse()
        } else if (!recordingPreparing) {
            stopRecordingPulse()
        }
    }

    private fun animateRecordTapFeedback() {
        binding.recordButton.animate()
            .scaleX(0.88f)
            .scaleY(0.88f)
            .setDuration(90L)
            .withEndAction {
                binding.recordButton.animate()
                    .scaleX(1.06f)
                    .scaleY(1.06f)
                    .setDuration(140L)
                    .withEndAction {
                        if (!recordingPreparing && activeRecording == null) {
                            binding.recordButton.scaleX = 1f
                            binding.recordButton.scaleY = 1f
                        }
                    }
                    .start()
            }
            .start()
    }

    private fun startRecordingPulse() {
        if (recordingPulseRunning) return
        recordingPulseRunning = true
        binding.recordButton.animate().cancel()
        binding.recordButton.animate()
            .scaleX(1.14f)
            .scaleY(1.14f)
            .alpha(0.92f)
            .setDuration(620L)
            .setInterpolator(AccelerateDecelerateInterpolator())
            .withEndAction {
                if (activeRecording != null) {
                    binding.recordButton.animate()
                        .scaleX(1f)
                        .scaleY(1f)
                        .alpha(1f)
                        .setDuration(620L)
                        .setInterpolator(AccelerateDecelerateInterpolator())
                        .withEndAction {
                            recordingPulseRunning = false
                            if (activeRecording != null) startRecordingPulse()
                        }
                        .start()
                }
            }
            .start()
    }

    private fun stopRecordingPulse() {
        recordingPulseRunning = false
        binding.recordButton.animate().cancel()
        binding.recordButton.scaleX = 1f
        binding.recordButton.scaleY = 1f
        binding.recordButton.alpha = 1f
    }

    private fun startRecordingTimer() {
        recordingStartedAtMs = SystemClock.elapsedRealtime()
        binding.recordingTimerBar.visibility = View.VISIBLE
        updateRecordingTimerText()
        recordingTimerJob?.cancel()
        recordingTimerJob = lifecycleScope.launch {
            while (activeRecording != null) {
                updateRecordingTimerText()
                delay(500L)
            }
        }
    }

    private fun stopRecordingTimer() {
        recordingTimerJob?.cancel()
        recordingTimerJob = null
        recordingStartedAtMs = 0L
        binding.recordingTimerText.text = getString(R.string.recording_timer_initial)
        binding.recordingTimerBar.visibility = View.GONE
    }

    private fun updateRecordingTimerText() {
        val elapsedMs = (SystemClock.elapsedRealtime() - recordingStartedAtMs).coerceAtLeast(0L)
        val totalSeconds = elapsedMs / 1000L
        val minutes = totalSeconds / 60L
        val seconds = totalSeconds % 60L
        binding.recordingTimerText.text = String.format(Locale.US, "%02d:%02d", minutes, seconds)
    }

    private fun updateMovementState(tracked: TrackedPerson, nowMs: Long) {
        val box = tracked.trackingBox ?: tracked.colorComboBox
        if (tracked.mode == DetectionMode.LOST || box == null) {
            movementStatusText = getString(R.string.movement_unknown)
            return
        }
        val area = ((box[2] - box[0]) * (box[3] - box[1])).coerceAtLeast(1f)
        movementSamples += MovementSample(nowMs, area)
        while (movementSamples.isNotEmpty() && nowMs - movementSamples.first().timestampMs > MOVEMENT_WINDOW_MS) {
            movementSamples.removeFirst()
        }
        val oldest = movementSamples.firstOrNull()
        if (oldest == null || movementSamples.size < 3) {
            movementStatusText = getString(R.string.movement_collecting)
            return
        }
        val ratio = area / oldest.area
        movementStatusText = when {
            ratio >= APPROACH_RATIO_THRESHOLD -> getString(R.string.movement_forward)
            ratio <= RETREAT_RATIO_THRESHOLD -> getString(R.string.movement_backward)
            else -> getString(R.string.movement_stable)
        }
    }

    private fun updateAndSendMotionCommand(
        tracked: TrackedPerson,
        frameWidth: Int,
        frameHeight: Int,
        nowMs: Long
    ) {
        val box = tracked.trackingBox
        if (box == null && motionBaseline != null) {
            resetMotionTrackingBaseline()
            lastMotionReportAt = nowMs
            sendMotionCommandToEsp32(MotionCommand(found = false))
            return
        }
        if (nowMs - lastMotionReportAt < MOTION_REPORT_INTERVAL_MS) return
        val command = if (tracked.mode != DetectionMode.FULL_BODY || box == null || frameWidth <= 0 || frameHeight <= 0) {
            MotionCommand(found = false)
        } else {
            buildMotionCommand(box, frameWidth, frameHeight)
        }
        lastMotionReportAt = nowMs
        sendMotionCommandToEsp32(command)
    }

    private fun buildMotionCommand(box: FloatArray, frameWidth: Int, frameHeight: Int): MotionCommand {
        val left = box.getOrNull(0)?.coerceIn(0f, frameWidth.toFloat()) ?: 0f
        val top = box.getOrNull(1)?.coerceIn(0f, frameHeight.toFloat()) ?: 0f
        val right = box.getOrNull(2)?.coerceIn(left, frameWidth.toFloat()) ?: left
        val bottom = box.getOrNull(3)?.coerceIn(top, frameHeight.toFloat()) ?: top
        val width = (right - left).coerceAtLeast(1f)
        val height = (bottom - top).coerceAtLeast(1f)
        val area = (width * height).coerceAtLeast(1f)
        val aim = swimTarget.focus ?: return MotionCommand(found = false)
        val centerX = aim.first
        val centerY = aim.second
        val baseline = motionBaseline ?: MotionBaseline(centerX, centerY, area).also {
            motionBaseline = it
        }
        val frameCenterX = frameWidth / 2f
        val frameCenterY = frameHeight / 2f
        val dxPx = centerX - frameCenterX
        val dyPx = centerY - frameCenterY
        val scale = area / baseline.area.coerceAtLeast(1f)
        return MotionCommand(
            found = true,
            centerX = centerX,
            centerY = centerY,
            dxPx = dxPx,
            dyPx = dyPx,
            dxNorm = dxPx / frameCenterX.coerceAtLeast(1f),
            dyNorm = dyPx / frameCenterY.coerceAtLeast(1f),
            scale = scale,
            forward = scale - 1f,
            boxWidth = width,
            boxHeight = height
        )
    }

    private fun sendMotionCommandToEsp32(command: MotionCommand) {
        if (motionReportJob?.isActive == true) {
            if (!command.found) clearMotionPending = true
            return
        }
        motionReportJob = lifecycleScope.launch {
            var next = command
            do {
                clearMotionPending = false
                val endpoint = buildEsp32MotionUrl(next)
                withContext(Dispatchers.IO) { postMotion(endpoint) }
                next = MotionCommand(found = false)
            } while (clearMotionPending)
        }
    }

    private fun postMotion(endpoint: String) {
        runCatching {
            val connection = openEsp32Connection(endpoint).apply {
                requestMethod = "GET"
                connectTimeout = 350
                readTimeout = 350
                useCaches = false
                setRequestProperty("Connection", "close")
            }
            try {
                connection.responseCode
            } finally {
                connection.disconnect()
            }
        }
    }

    private fun buildEsp32MotionUrl(command: MotionCommand): String {
        return buildString {
            append("http://")
            append(currentEsp32Host)
            append("/motion?")
            append("found=")
            append(if (command.found) 1 else 0)
            append("&cx=")
            append(formatMotionFloat(command.centerX))
            append("&cy=")
            append(formatMotionFloat(command.centerY))
            append("&dx=")
            append(formatMotionFloat(command.dxPx))
            append("&dy=")
            append(formatMotionFloat(command.dyPx))
            append("&dxn=")
            append(formatMotionFloat(command.dxNorm))
            append("&dyn=")
            append(formatMotionFloat(command.dyNorm))
            append("&scale=")
            append(formatMotionFloat(command.scale))
            append("&forward=")
            append(formatMotionFloat(command.forward))
            append("&bw=")
            append(formatMotionFloat(command.boxWidth))
            append("&bh=")
            append(formatMotionFloat(command.boxHeight))
        }
    }

    private fun formatMotionFloat(value: Float): String {
        return String.format(Locale.US, "%.4f", value)
    }

    private fun resetMotionTrackingBaseline() {
        movementSamples.clear()
        movementStatusText = ""
        motionBaseline = null
        lastMotionReportAt = 0L
    }

    private fun currentMovementStatus(): String = movementStatusText.ifBlank {
        getString(R.string.movement_collecting)
    }

    private fun maybeSyncBackend(tracked: TrackedPerson) {
        if (!backendCoordinator.isSessionActive() || tracked.mode == DetectionMode.LOST) {
            return
        }
        val now = SystemClock.elapsedRealtime()
        if (lastBackendHeartbeatMs != 0L && now - lastBackendHeartbeatMs < BACKEND_HEARTBEAT_MS) return
        lastBackendHeartbeatMs = now
        val fps = currentDisplayedFps()
        val recording = activeRecording != null
        val connected = esp32WifiConnector?.activeNetwork != null || esp32WifiConnector?.isAlreadyConnected() == true
        lifecycleScope.launch(Dispatchers.IO) {
            backendCoordinator.heartbeat(
                trackStatus = tracked.mode.name,
                fps = fps,
                recording = recording,
                esp32Connected = connected
            )
        }
    }

    private fun appendStatusSuffix(base: String, suffix: String): String {
        return if (base.isBlank()) suffix else "$base | $suffix"
    }

    private fun ScreenMode.toBackendMode(): String {
        return when (this) {
            ScreenMode.FUSION -> "fusion_lock"
            ScreenMode.HOME -> "home"
        }
    }

    private var previewEnd = 0
    private var previewTop = 0
    private var savedEnd = 0
    private var savedTop = 0
    private val pinch by lazy {
        android.view.ScaleGestureDetector(this, object : android.view.ScaleGestureDetector.SimpleOnScaleGestureListener() {
            override fun onScale(detector: android.view.ScaleGestureDetector): Boolean {
                if (esp32PreviewMaximized) return false
                esp32PreviewWidthPx = (binding.esp32PreviewCard.width * detector.scaleFactor).toInt()
                applyEsp32PreviewScale()
                return true
            }
        }).apply { isQuickScaleEnabled = false }
    }

    private fun applyEsp32PreviewScale() {
        val root = binding.root
        if (root.width == 0 || root.height == 0) return
        val edge = dpToPx(14)
        val strip = dpToPx(90)
        val space = (root.width - strip - edge).coerceAtLeast(4)
        val expanded = minOf(space, ((root.height - dpToPx(128)) * 4 / 3).coerceAtLeast(4))
        val limit = minOf(expanded, root.width * 44 / 100, root.height * 4 / 5)
        val normal = esp32PreviewWidthPx.takeIf { it > 0 }
            ?: minOf(dpToPx(202), root.width / 4, root.height / 2)
        esp32PreviewWidthPx = normal.coerceIn(minOf(dpToPx(134), limit), limit)
        val width = if (esp32PreviewMaximized) expanded else esp32PreviewWidthPx
        val height = width * 3 / 4
        val maxEnd = (root.width - width - edge).coerceAtLeast(strip)
        previewEnd = if (esp32PreviewMaximized) (maxEnd + strip)/2 else previewEnd.coerceIn(strip, maxEnd)
        val left = root.width - previewEnd - width
        val topClearance = if (esp32PreviewMaximized || left < dpToPx(200)) dpToPx(62) else edge
        val bottomClearance = if (left < dpToPx(334)) dpToPx(66) else edge
        val maxTop = (root.height - height - bottomClearance).coerceAtLeast(topClearance)
        previewTop = if (esp32PreviewMaximized) topClearance else previewTop.coerceIn(topClearance, maxTop)
        val card = binding.esp32PreviewCard
        val params = card.layoutParams as android.view.ViewGroup.MarginLayoutParams
        params.width = width
        params.height = height
        params.marginEnd = previewEnd
        params.topMargin = previewTop
        card.layoutParams = params
        binding.previewMaximizeButton.setImageResource(
            if (esp32PreviewMaximized) R.drawable.ic_preview_collapse else R.drawable.ic_preview_expand
        )
        binding.previewMaximizeButton.contentDescription = getString(
            if (esp32PreviewMaximized) R.string.preview_collapse else R.string.preview_expand
        )
    }

    private fun setupPreviewGestures() {
        val slop = android.view.ViewConfiguration.get(this).scaledTouchSlop
        var downX = 0f
        var downY = 0f
        var end = 0
        var top = 0
        var dragged = false
        var scaled = false
        binding.esp32PreviewSurface.setOnTouchListener { _, event ->
            if (screenMode == ScreenMode.HOME) return@setOnTouchListener false
            pinch.onTouchEvent(event)
            when (event.actionMasked) {
                MotionEvent.ACTION_DOWN -> {
                    downX = event.rawX
                    downY = event.rawY
                    end = previewEnd
                    top = previewTop
                    dragged = false
                    scaled = false
                }
                MotionEvent.ACTION_POINTER_DOWN -> scaled = true
                MotionEvent.ACTION_MOVE -> if (!scaled && !esp32PreviewMaximized) {
                    val dx = (event.rawX - downX).toInt()
                    val dy = (event.rawY - downY).toInt()
                    if (kotlin.math.abs(dx) + kotlin.math.abs(dy) > slop) dragged = true
                    if (dragged) {
                        previewEnd = end - dx
                        previewTop = top + dy
                        applyEsp32PreviewScale()
                    }
                }
                MotionEvent.ACTION_UP -> if (!scaled && !dragged) {
                    if (aiActive()) handleTargetTap(event.x, event.y)
                    else binding.previewMaximizeButton.performClick()
                }
            }
            true
        }
    }

    private fun dpToPx(dp: Int): Int {
        return (dp * resources.displayMetrics.density).toInt()
    }

    private fun getRecognitionNetworkStatus(): String {
        return if (esp32WifiConnector?.supportsConcurrentDeviceLink() == true) {
            getString(R.string.network_dual_ready)
        } else {
            getString(R.string.network_single_path)
        }
    }

    private fun refreshHomeSubtitle() {
        binding.homeSubtitleText.setTextColor(0xff596b82.toInt())
        binding.homeSubtitleText.setText(when (homeStage) {
            HomeStage.LOGIN -> R.string.home_subtitle
            HomeStage.REGISTER -> R.string.register_intro
            HomeStage.DASHBOARD -> R.string.dashboard_intro
        })
    }

    private fun showStage(stage: HomeStage) {
        val changed = homeStage != stage
        homeStage = stage
        hideKeyboard()
        binding.provisionCard.visibility = View.GONE
        binding.homeTitleText.setText(when (stage) {
            HomeStage.LOGIN -> R.string.login_title
            HomeStage.REGISTER -> R.string.register_title
            HomeStage.DASHBOARD -> R.string.profile_title
        })
        refreshHomeSubtitle()
        binding.loginPanel.visibility = if (stage == HomeStage.LOGIN) View.VISIBLE else View.GONE
        binding.registerPanel.visibility = if (stage == HomeStage.REGISTER) View.VISIBLE else View.GONE
        binding.dashboardPanel.visibility = if (stage == HomeStage.DASHBOARD) View.VISIBLE else View.GONE
        if (stage == HomeStage.DASHBOARD) {
            currentUserProfile?.let { user ->
                binding.userNicknameText.text = getString(R.string.user_nickname_template, user.nickname)
                binding.userQuotaText.text = getString(R.string.user_quota_template, user.quotaRemain, user.quotaTotal)
                binding.userPlanText.text = getString(R.string.user_plan_template, if (user.planType == "trial") getString(R.string.plan_trial) else user.planType)
                binding.userExpireText.text = getString(R.string.user_expire_template, user.planExpireAt ?: "—")
            }
        }
        if (changed) {
            binding.homeMenu.scrollTo(0, 0)
            binding.homeSheet.translationY = dpToPx(14).toFloat()
            binding.homeSheet.alpha = 0.5f
            binding.homeSheet.animate().translationY(0f).alpha(1f).setDuration(240)
                .setInterpolator(android.view.animation.DecelerateInterpolator()).start()
        }
    }

    private fun showRegisterStage() = showStage(HomeStage.REGISTER)

    private fun showLoginPanel() = showStage(HomeStage.LOGIN)

    private fun showLoginOrProvisionStage() {
        val loggedIn = backendCoordinator.isAuthenticated() && currentUserProfile != null
        showStage(if (loggedIn) HomeStage.DASHBOARD else HomeStage.LOGIN)
    }

    private fun verifyProvisionStatusForHome() {
        provisionReadyThisSession = true
        homeDeviceCheckRunning = false
    }

    private fun hasProvisioningConfig(): Boolean {
        return true
    }

    private fun clearRegisterForm() {
        binding.registerNicknameEditText.setText("")
        binding.registerAccountEditText.setText("")
        binding.registerPasswordEditText.setText("")
        binding.registerConfirmPasswordEditText.setText("")
    }

    private fun buildEsp32CaptureUrl(): String {
        return "http://$currentEsp32Host/capture"
    }

    private fun buildEsp32StreamUrl(): String {
        val route = if (aiActive()) "stream" else "preview"
        return "http://$currentEsp32Host:81/$route"
    }

    private fun openEsp32Connection(endpoint: String): HttpURLConnection {
        val url = URL(endpoint)
        val cameraNetwork = esp32WifiConnector?.currentCameraNetwork()
        return ((cameraNetwork?.openConnection(url) ?: url.openConnection()) as HttpURLConnection).apply {
            instanceFollowRedirects=false
            setRequestProperty("X-Swim-Key",linkKey)
        }
    }

    /** Reports battery only when the GoPro BLE link is truly up; an offline camera is unknown, not 0%. */
    private fun startGoProStatusMonitor(network: android.net.Network) {
        goProStatusJob?.cancel()
        goProStatusJob = lifecycleScope.launch {
            while (isActive && currentLicense != null && !closing) {
                val status = withContext(Dispatchers.IO) {
                    runCatching {
                        val connection = (network.openConnection(URL("http://$DEFAULT_ESP32_HOST/gopro/status")) as HttpURLConnection).apply {
                            connectTimeout = 1500
                            readTimeout = 1800
                            setRequestProperty("X-Swim-Key", linkKey)
                        }
                        try {
                            if (connection.responseCode != HttpURLConnection.HTTP_OK) return@runCatching null
                            org.json.JSONObject(connection.inputStream.bufferedReader().use { it.readText() })
                        } finally { connection.disconnect() }
                    }.getOrNull()
                }
                if (status?.optBoolean("enabled", false) == true) {
                    val connected = status.optBoolean("connected", false)
                    val battery = status.optInt("battery_percent", -1).takeIf { it in 0..100 }
                    if (goProWasConnected && !connected) {
                        Toast.makeText(this@MainActivity, "GoPro 蓝牙已断开，请检查相机电量或距离", Toast.LENGTH_LONG).show()
                    }
                    goProWasConnected = connected
                    if (connected && battery != null && battery <= 20 && !goProLowBatteryWarned) {
                        goProLowBatteryWarned = true
                        Toast.makeText(this@MainActivity, "GoPro 电量较低：${battery}%", Toast.LENGTH_LONG).show()
                    }
                }
                delay(5000)
            }
        }
    }

    private fun isEsp32HostReachable(host: String): Boolean {
        val endpoints = listOf(
            "http://$host/capture",
            "http://$host/status"
        )
        return endpoints.any { endpoint ->
            runCatching {
                val connection = openEsp32Connection(endpoint).apply {
                    requestMethod = "GET"
                    connectTimeout = 1200
                    readTimeout = 1500
                    useCaches = false
                    setRequestProperty("Connection", "close")
                }
                try {
                    connection.connect()
                    connection.responseCode in 200..299
                } finally {
                    connection.disconnect()
                }
            }.getOrDefault(false)
        }
    }

    private fun isEsp32StatusReachable(host: String): Boolean {
        return runCatching {
            val connection = openEsp32Connection("http://$host/status").apply {
                requestMethod = "GET"
                connectTimeout = 900
                readTimeout = 1100
                useCaches = false
                setRequestProperty("Connection", "close")
            }
            try {
                connection.connect()
                connection.responseCode in 200..299
            } finally {
                connection.disconnect()
            }
        }.getOrDefault(false)
    }

    private suspend fun resolveReachableEsp32Host(
        rememberedHost: String
    ): String? {
        updateEsp32DiscoveryStatus(getString(R.string.esp32_discovery_try_host, rememberedHost))
        if (isEsp32HostReachable(rememberedHost)) {
            return rememberedHost
        }
        updateEsp32DiscoveryStatus(getString(R.string.esp32_discovery_wait_ip))
        return null
    }

    private suspend fun fetchBackendLatestEsp32Host(): String? {
        if (!backendCoordinator.isAuthenticated()) return null
        val runtime = runCatching { backendCoordinator.getLatestDeviceRuntime().getOrThrow() }.getOrNull()
            ?: return null
        val ip = runtime.currentIp?.trim().orEmpty()
        if (ip.isBlank()) return null
        updateEsp32DiscoveryStatus(getString(R.string.esp32_backend_ip, ip))
        return ip
    }

    private suspend fun resolveReachableEsp32HostWithRetries(
        seedHost: String
    ): String? {
        repeat(ESP32_DIRECT_CONNECT_RETRY_COUNT) { attempt ->
            updateEsp32DiscoveryStatus(
                getString(
                    R.string.esp32_discovery_retry,
                    attempt + 1,
                    ESP32_DIRECT_CONNECT_RETRY_COUNT
                )
            )
            val resolved = if (seedHost == DEFAULT_ESP32_HOST) null else resolveReachableEsp32Host(seedHost)
            if (resolved != null) {
                return resolved
            }
            if (attempt < ESP32_DIRECT_CONNECT_RETRY_COUNT - 1) {
                delay(ESP32_DIRECT_CONNECT_RETRY_DELAY_MS)
            }
        }
        return null
    }

    private suspend fun waitForEsp32ServiceStartup(host: String): String? {
        updateEsp32DiscoveryStatus(getString(R.string.esp32_backend_ip, host))
        repeat(ESP32_SERVICE_STARTUP_WAIT_COUNT) { attempt ->
            updateEsp32DiscoveryStatus(
                getString(
                    R.string.esp32_service_starting_wait,
                    host,
                    attempt + 1,
                    ESP32_SERVICE_STARTUP_WAIT_COUNT
                )
            )
            // 同一地址分多轮探测，尽量覆盖 ESP32 刚拿到 IP、但 /status 还没起来的空窗。
            val resolved = resolveReachableEsp32HostWithRetries(host)
            if (resolved != null) {
                return resolved
            }
            if (attempt < ESP32_SERVICE_STARTUP_WAIT_COUNT - 1) {
                delay(ESP32_SERVICE_STARTUP_WAIT_DELAY_MS)
            }
        }
        return null
    }

    private fun updateEsp32DiscoveryStatus(text: String) {
        runOnUiThread {
            if (screenMode == ScreenMode.HOME) {
                binding.homeSubtitleText.text = text
            } else {
                binding.modelStatusText.text = text
            }
        }
    }


    private fun currentDisplayedFps(): Float = displayedFps

    private fun buildSessionSummaryForBackend(): String? {
        val summary = buildString {
            append(currentMovementStatus())
            val result = binding.resultText.text?.toString().orEmpty()
            if (result.isNotBlank()) {
                append(" | ")
                append(result.lineSequence().firstOrNull().orEmpty())
            }
        }.trim()
        return summary.ifBlank { null }
    }

    companion object {
        private const val INFERENCE_INTERVAL_MS = 50L

        private const val DEFAULT_ESP32_HOST = "192.168.4.1"
        private const val ESP32_POLL_INTERVAL_MS = 35L
        private const val ESP32_SOURCE_FAILURE_THRESHOLD = 4
        private const val ESP32_DIRECT_CONNECT_RETRY_COUNT = 6
        private const val ESP32_DIRECT_CONNECT_RETRY_DELAY_MS = 1200L
        private const val ESP32_SERVICE_STARTUP_WAIT_COUNT = 4
        private const val ESP32_SERVICE_STARTUP_WAIT_DELAY_MS = 1500L
        private const val ESP32_STATUS_PROBE_INTERVAL_MS = 1800L
        private const val ESP32_STATUS_PROBE_FAILURE_THRESHOLD = 3

        private const val MOTION_REPORT_INTERVAL_MS = 200L
        private const val PREFER_STREAM_SOURCE = true
        private const val MOVEMENT_WINDOW_MS = 1200L
        private const val APPROACH_RATIO_THRESHOLD = 1.12f
        private const val RETREAT_RATIO_THRESHOLD = 0.90f
        private const val BACKEND_HEARTBEAT_MS = 30000L
    }
}
