package com.example.yolopose.ui.portal

import android.content.*
import android.graphics.*
import android.graphics.drawable.GradientDrawable
import android.net.Uri
import android.view.*
import android.widget.*
import androidx.appcompat.app.AppCompatActivity
import androidx.lifecycle.lifecycleScope
import com.google.android.material.dialog.MaterialAlertDialogBuilder
import kotlinx.coroutines.*

import android.location.Location
import android.location.LocationManager
import android.os.CancellationSignal
import androidx.activity.result.contract.ActivityResultContracts
import androidx.core.location.LocationManagerCompat
import androidx.core.widget.doAfterTextChanged
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.repeatOnLifecycle
import com.example.yolopose.network.backend.SimpleBackendClient

internal class Nearby(private val host:AppCompatActivity) {
    private data class Venue(val name:String,val address:String,val hours:String,
        val lat:Double,val lon:Double,val total:Int,val connected:Int,val streaming:Int)

    private val client=SimpleBackendClient(host)
    private val rows=host.stack()
    private val status=host.label("正在更新场馆…",13,faint)
    private val locate=host.pill("按距离",WHITE,ink){permission.launch(android.Manifest.permission.ACCESS_COARSE_LOCATION)}
    private val search=EditText(host)
    private var origin:Location?=null
    private var signal:CancellationSignal?=null
    private var job:Job?=null
    private var example=false
    private var recentOnly=false
    private var venues=emptyList<Venue>()
    private val permission=host.registerForActivityResult(ActivityResultContracts.RequestPermission()) {
        if(it) locateOnce() else message("未开启定位，仍可搜索场馆")
    }
    private fun message(text:String)=Toast.makeText(host,text,Toast.LENGTH_SHORT).show()
    val view=host.stack().apply {
        setBackgroundColor(paper)
        put(host.stack(true).apply {
            put(host.label("附近场馆",27,ink,true),0,AUTO,1f)
            put(locate,AUTO,42.dp)
        },h=78.dp,side=19)
        put(search.apply {
            hint="搜索游泳馆或地址"
            setSingleLine()
            background=round(WHITE,16)
            textSize=15f
            setTextColor(ink)
            setHintTextColor(faint)
            pad(16,0)
            doAfterTextChanged {render()}
        },h=48.dp,side=18)
        val toggle=host.pill("近期连接",WHITE,ink){}
        toggle.action {
            recentOnly=!recentOnly
            toggle.background=round(if(recentOnly)ink else WHITE,30)
            toggle.setTextColor(if(recentOnly)WHITE else ink)
            render()
        }
        put(host.stack(true).apply{
            put(toggle,AUTO,38.dp)
            put(Space(host),0,1,1f)
            put(host.pill("刷新 ↻",0,ink){start()},AUTO,44.dp)
        },top=10,side=18)
        put(status,side=20,top=6)
        put(ScrollView(host).apply{addView(rows)},FULL,0,1f,top=6)
    }
    @android.annotation.SuppressLint("MissingPermission")
    private fun locateOnce(){
        val manager=host.getSystemService(LocationManager::class.java)
        val provider=listOf(LocationManager.NETWORK_PROVIDER,LocationManager.GPS_PROVIDER)
            .firstOrNull {manager.isProviderEnabled(it)}
        if(provider==null){message("请先打开手机定位服务");return}
        signal?.cancel()
        val current=CancellationSignal()
        signal=current
        locate.text="定位中…"
        fun finish(loc:Location?){
            if(signal!==current)return
            signal=null
            current.cancel()
            locate.text="按距离"
            if(loc!=null){origin=loc;render()}else message("暂时无法定位，可按地址搜索")
        }
        runCatching{
            LocationManagerCompat.getCurrentLocation(manager,provider,current,
                androidx.core.content.ContextCompat.getMainExecutor(host)){finish(it)}
            locate.postDelayed({finish(null)},12000)
        }.onFailure {finish(null)}
    }
    fun stop(){
        job?.cancel()
        signal?.cancel()
        signal=null
        locate.text="按距离"
    }
    fun start(){
        stop()
        job=host.lifecycleScope.launch {
            host.repeatOnLifecycle(Lifecycle.State.STARTED){
                while(isActive){
                    val result=withContext(Dispatchers.IO){
                        runCatching {
                            val response=client.get("/api/v1/venues")
                            check(response.code==0)
                            val data=checkNotNull(response.data).getJSONArray("venues")
                            List(data.length()){i->
                                val v=data.getJSONObject(i)
                                Venue(v.getString("name"),v.getString("address"),v.getString("hours"),
                                    v.getDouble("latitude"),v.getDouble("longitude"),
                                    v.getInt("total"),v.getInt("connected"),v.getInt("streaming"))
                            }
                        }
                    }
                    example=result.isFailure && com.example.yolopose.BuildConfig.DEBUG
                    venues=result.getOrElse {if(example) samples else emptyList()}
                    status.text=when {
                        example -> "示例数据 · 暂未连接场馆服务"
                        result.isFailure -> "暂时无法获取场馆，请稍后刷新"
                        venues.isEmpty() -> "暂无已发布的场馆"
                        else -> "共 "+venues.size+" 家  ·  连接状态仅供参考"
                    }
                    render()
                    delay(30000)
                }
            }
        }
    }
    private fun distance(v:Venue):Float?=origin?.let{
        val d=FloatArray(1)
        Location.distanceBetween(it.latitude,it.longitude,v.lat,v.lon,d)
        d[0]
    }
    private fun render()=with(host) {
        rows.removeAllViews()
        val q=search.text.toString().trim()
        val matches=venues.filter {
            (it.name+it.address).contains(q,true) && (!recentOnly || it.connected+it.streaming>0)
        }.sortedBy {distance(it)}
        if(matches.isEmpty() && venues.isNotEmpty())rows.put(label("没有匹配的场馆",16,faint),side=20,top=32)
        for(v in matches){
            rows.put(stack().apply {
                background=round(WHITE,22)
                pad(18)
                put(stack(true).apply {
                    put(label(v.name,19,ink,true),0,AUTO,1f)
                    distance(v)?.let{d->put(label(if(d<1000)"约 "+d.toInt()+" m" else "约 %.1f km".format(d/1000),12,faint),AUTO)}
                })
                put(label(v.address,14,faint),top=7)
                put(label("营业时间  "+v.hours,13,faint),top=5)
                put(View(host).apply{setBackgroundColor(paper)},h=1.dp,top=17)
                put(stack(true).apply {
                    val recent=v.connected+v.streaming
                    put(stack().apply{
                        put(label("跟拍小车  "+v.total+" 台",15,ink,true))
                        put(label(if(recent==0)"状态未知" else "近期连接 "+recent+" 台 · 推流 "+v.streaming+" 台",
                            12,if(recent>0)0xff007b66.toInt() else faint),top=5)
                    },0,AUTO,1f)
                    put(pill(if(example)"示例" else "去导航 ↗",if(example)paper else ink,if(example)faint else WHITE){
                        if(example) info("示例场馆","演示点位不提供导航。接入真实场馆后，可使用手机里的地图导航。")
                        else navigate(v)
                    },AUTO,42.dp)
                },top=15)
            },side=17,top=13)
        }
        rows.setPadding(0,0,0,26.dp)
    }
    private fun navigate(v:Venue){
        // Search by street address to let each external app resolve its own coordinate system.
        val uri=Uri.parse("geo:0,0?q="+Uri.encode(v.address+" "+v.name))
        try {host.startActivity(Intent(Intent.ACTION_VIEW,uri))}
        catch(_:ActivityNotFoundException){
            MaterialAlertDialogBuilder(host).setTitle("未找到地图应用").setMessage(v.address)
                .setPositiveButton("复制地址"){_,_->host.getSystemService(ClipboardManager::class.java)
                    .setPrimaryClip(ClipData.newPlainText(v.name,v.address))}.setNegativeButton("关闭",null).show()
        }
    }
    private val samples=listOf(
        Venue("滨江游泳馆","上海市徐汇区 · 滨江片区","08:00 – 21:30",31.184,121.461,3,1,1),
        Venue("城市游泳中心","上海市黄浦区 · 江南片区","09:00 – 22:00",31.207,121.488,2,0,0),
        Venue("江畔体育中心","上海市浦东新区 · 江畔片区","07:00 – 21:00",31.193,121.518,4,1,0)
    )
}
