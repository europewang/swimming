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

import androidx.core.view.WindowCompat

internal class Portal(private val host:AppCompatActivity,private val account:()->Unit,
                     private val device:(Boolean)->Unit,private val disconnect:()->Unit,
                     private val cameraAdmin:()->Unit):FrameLayout(host) {
    private val pages=FrameLayout(host)
    private val nav=host.stack(true)
    private val discovery=Discovery(host)
    private val album by lazy { Album(host) }
    private val nearby=Nearby(host)
    private var tab=0
    var deviceName="ESP32-CAM"
    private var connected=false
    private val light get()=tab==1 || tab==4
    init {
        isClickable=true
        place(pages)
        pages.setPadding(0,0,0,79.dp)
        place(nav,FULL,80.dp,Gravity.BOTTOM)
        select(0,false)
    }
    fun bars(){
        val bg=if(light)paper else BLACK
        host.window.statusBarColor=bg
        host.window.navigationBarColor=if(light)WHITE else BLACK
        WindowCompat.getInsetsController(host.window,this).apply {
            isAppearanceLightStatusBars=light
            isAppearanceLightNavigationBars=light
        }
    }
    fun back():Boolean {
        if(tab==0)return false
        select(0)
        return true
    }
    fun updateConnection(ready:Boolean){
        connected=ready
        if(tab==4 && isShown)select(4,false)
    }
    fun resumePage(){
        visibility=VISIBLE
        if(tab==4)select(4,false)
        if(tab==3)album.refresh()
        bars()
    }
    private fun select(index:Int,animate:Boolean=true) {
        if(tab==1)nearby.stop()
        tab=index
        val content=when(tab){
            1-> nearby.view.also{nearby.start()}
            3->album.view.also{album.refresh()}
            4->profile()
            else->discovery.view
        }
        pages.removeAllViews()
        pages.place(content)
        setBackgroundColor(if(light)paper else BLACK)
        bars()
        if(animate) {
            pages.alpha=.5f
            pages.translationY=8.dp.toFloat()
            pages.animate().translationY(0f).alpha(1f).setDuration(215).setInterpolator(android.view.animation.DecelerateInterpolator()).start()
        }
        nav.removeAllViews()
        nav.setBackgroundColor(if(light) WHITE else 0xff0c0c0e.toInt())
        nav.clipChildren=false
        nav.elevation=5.dp.toFloat()
        listOf("首页","附近","相机","相册","我的").forEachIndexed{i,name->
            val color=if(tab==i){if(light)ink else WHITE}else faint
            val item=host.stack().apply {
                gravity=Gravity.CENTER
                clipChildren=false
                if(i==2){
                    put(FrameLayout(host).apply {
                        background=round(if(light)ink else WHITE,40)
                        place(Glyph(host,name,if(light)WHITE else ink),29.dp,29.dp)
                        elevation=4.dp.toFloat()
                        translationY=-7.dp.toFloat()
                    },60.dp,60.dp)
                } else {
                    put(Glyph(host,name,color),24.dp,24.dp)
                    put(host.label(name,11,color,tab==i),AUTO,top=5)
                }
                contentDescription=name
                isSelected=i==tab
                action { if(i==2) device(true) else if(tab!=i) select(i) }
            }
            nav.put(item,0,FULL,1f)
        }
    }
    fun release(){ nearby.stop() }
    private fun profile()=with(host){
        val body=stack().apply {gravity=Gravity.CENTER_HORIZONTAL;pad(18,22)}
        val head=stack().apply {
            gravity=Gravity.CENTER_HORIZONTAL
            put(label(if(connected)deviceName else "点击连接设备",26,ink,true),AUTO,top=45)
            put(label(if(connected)"已连接  ·  智能跟拍小车" else "连接设备后可查看设备信息",15,faint),AUTO,top=9)
            if(connected) put(stack(true).apply {
                put(pill("进入拍摄",ink,WHITE){device(true)},AUTO,48.dp,side=4)
                put(pill("断开连接",WHITE,ink){disconnect()},AUTO,48.dp,side=4)
            },AUTO,48.dp,top=22)
            else put(iconButton("加",ink,WHITE){device(false)},48.dp,48.dp,top=22)
            action{device(connected)}
        }
        body.put(head,h=231.dp)
        fun row(title:String,click:()->Unit)=stack(true).apply {
            pad(20,0)
            put(Glyph(host,title,0xff5f6269.toInt()),22.dp,22.dp)
            put(label(title,17,ink,true),0,FULL,1f,side=15)
            put(Glyph(host,"›",0xffa8a9ad.toInt()),17.dp,17.dp)
            action(click)
        }
        body.put(stack().apply {
            background=round(WHITE)
            put(row("个人中心",account),h=69.dp)
            put(View(host).apply{setBackgroundColor(paper)},h=1.dp,side=18)
            put(row("相机绑定管理",cameraAdmin),h=69.dp)
        },top=15)
        body.put(stack().apply {
            background=round(WHITE)
            put(row("自助寄修"){info("自助寄修","请准备设备编号、购买凭证与故障说明。线上寄修暂未开放，请先联系购买渠道。")},h=67.dp)
            put(View(host).apply{setBackgroundColor(paper)},h=1.dp,side=18)
            put(row("服务进度"){info("服务进度","线上工单查询暂未开放。如已寄修，请向受理方查询。")},h=67.dp)
        },top=16)
        val help={info("联系我们","请通过购买渠道联系售后，附上设备编号与问题描述。应用内客服即将开放。")}
        body.put(stack(true).apply {
            background=round(WHITE)
            pad(20)
            put(stack().apply {
                put(label("需要帮助与支持？",17,ink,true))
                put(pill("联系我们",paper,ink,help),AUTO,top=14)
            },0,AUTO,1f)
            put(Glyph(host,"联系我们",0xffa4b7c9.toInt()),58.dp,58.dp)
            action(help)
        },top=16)
        ScrollView(host).apply {
            background=GradientDrawable(GradientDrawable.Orientation.TOP_BOTTOM,intArrayOf(0xffe3ecf5.toInt(),paper,paper))
            addView(body)
        }
    }
    fun intro(){
        val logo=host.stack(true).apply {
            put(Glyph(host,"水波",WHITE),26.dp,26.dp)
            put(host.label("  SWIM",15,WHITE,true),AUTO)
            alpha=0f
            scaleX=1.8f;scaleY=1.8f
        }
        val waves=Ripples(host,true)
        val cover=FrameLayout(host).apply{
            isClickable=true
            elevation=10.dp.toFloat()
            setBackgroundColor(BLACK)
            place(waves)
            place(logo,AUTO,AUTO)
        }
        place(cover)
        logo.animate().alpha(1f).scaleX(2.55f).scaleY(2.55f).setDuration(490).start()
        cover.postDelayed({
            if(!isAttachedToWindow)return@postDelayed
            val target=IntArray(2)
            val pos=IntArray(2)
            discovery.brand.getLocationInWindow(target)
            cover.getLocationInWindow(pos)
            waves.animate().alpha(0f).setDuration(400).start()
            logo.animate().scaleX(1f).scaleY(1f).x((target[0]-pos[0]).toFloat()).y((target[1]-pos[1]).toFloat())
                .setDuration(560).setInterpolator(android.view.animation.PathInterpolator(.6f,0f,.2f,1f)).start()
            cover.animate().alpha(0f).setStartDelay(330).setDuration(350).withEndAction {
                removeView(cover)
            }.start()
        },850)
    }
}
