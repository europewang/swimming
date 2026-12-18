package com.example.yolopose

import android.app.*
import android.content.Intent
import android.content.pm.ServiceInfo
import android.os.*
import androidx.core.app.NotificationCompat
import androidx.core.app.ServiceCompat

class TrackingService : Service() {
    companion object {
        const val CHANNEL = "tracking"
        var onStarted: ((Boolean)->Unit)? = null
        var onRemoved: (()->Unit)? = null
    }
    private var lock: PowerManager.WakeLock? = null
    override fun onBind(intent: Intent) = null

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        val callback = onStarted
        onStarted = null
        if(callback == null) {
            stopSelf()
            return START_NOT_STICKY
        }
        val ok = runCatching {
            getSystemService(NotificationManager::class.java).createNotificationChannel(
                NotificationChannel(CHANNEL,"智能跟拍",NotificationManager.IMPORTANCE_LOW))
            val open = Intent(this,MainActivity::class.java).addFlags(
                Intent.FLAG_ACTIVITY_SINGLE_TOP or Intent.FLAG_ACTIVITY_CLEAR_TOP)
            val note = NotificationCompat.Builder(this,CHANNEL)
                .setSmallIcon(R.drawable.ic_swim_tracker_badge)
                .setContentTitle("智能跟拍进行中")
                .setContentText("点按返回拍摄界面")
                .setContentIntent(PendingIntent.getActivity(this,0,open,PendingIntent.FLAG_IMMUTABLE))
                .setOngoing(true).setUsesChronometer(true)
                .setForegroundServiceBehavior(NotificationCompat.FOREGROUND_SERVICE_IMMEDIATE)
                .build()
            ServiceCompat.startForeground(this,21,note,ServiceInfo.FOREGROUND_SERVICE_TYPE_CAMERA or
                ServiceInfo.FOREGROUND_SERVICE_TYPE_CONNECTED_DEVICE)
            lock=getSystemService(PowerManager::class.java).newWakeLock(
                PowerManager.PARTIAL_WAKE_LOCK,"swim:record").apply { acquire(65*60*1000L) }
        }.isSuccess
        if(!ok) stopSelf()
        callback(ok)
        return START_NOT_STICKY
    }

    override fun onTaskRemoved(rootIntent: Intent?) {
        onRemoved?.invoke()
        stopSelf()
    }

    override fun onDestroy() {
        lock?.let { if(it.isHeld) it.release() }
        lock=null
        super.onDestroy()
    }
}

// CameraX must stay started only while visible or covered by the camera foreground service.
internal class RecordingLifecycle : androidx.lifecycle.LifecycleOwner {
    override val lifecycle = androidx.lifecycle.LifecycleRegistry(this)
    fun active(value:Boolean) {
        if(lifecycle.currentState != androidx.lifecycle.Lifecycle.State.DESTROYED)
            lifecycle.currentState = if(value) androidx.lifecycle.Lifecycle.State.RESUMED
                else androidx.lifecycle.Lifecycle.State.CREATED
    }
    fun close() {
        if(lifecycle.currentState == androidx.lifecycle.Lifecycle.State.INITIALIZED) active(false)
        lifecycle.currentState=androidx.lifecycle.Lifecycle.State.DESTROYED
    }
}
