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

import com.google.android.material.bottomsheet.BottomSheetDialog
import com.google.android.material.bottomsheet.BottomSheetBehavior

internal class Ripples(c:Context,private val dark:Boolean=false):FrameLayout(c) {
    private val pen=Paint(Paint.ANTI_ALIAS_FLAG)
    init {setWillNotDraw(false)}
    override fun onDraw(canvas:Canvas){
        val t=(android.os.SystemClock.uptimeMillis()%2400)/2400f
        for(i in 0..2){
            val p=(t+i/3f)%1f
            pen.color=if(dark)0xff64d2ff.toInt() else 0xff6b9ac0.toInt()
            pen.alpha=(45*(1-p)).toInt()
            canvas.drawCircle(width/2f,height/2f,minOf(width,height)*(.14f+.35f*p),pen)
        }
        if(isShown)postInvalidateOnAnimation()
    }
}

internal class DeviceSheet(private val host:AppCompatActivity,private val search:()->Unit,
                           private val cancel:()->Unit,
                           private val more:()->Unit,private val shoot:()->Unit) {
    private var dialog:BottomSheetDialog?=null
    var deviceName="ESP32-CAM"
    private var openCamera=false
    private var waiting=false
    private lateinit var heading:TextView
    private lateinit var detail:TextView
    private lateinit var center:FrameLayout
    private lateinit var button:TextView
    val searching get()=dialog?.isShowing==true && waiting
    val visible get()=dialog?.isShowing==true
    private lateinit var actions:LinearLayout
    fun show(camera:Boolean) = with(host) {
        if(dialog!=null)return@with
        openCamera=camera
        val sheet=BottomSheetDialog(host)
        dialog=sheet
        val panel=stack().apply {
            background=round(paper,30)
            pad(17,16)
            gravity=Gravity.CENTER_HORIZONTAL
        }
        heading=label("",20,ink,true)
        panel.put(FrameLayout(host).apply {
            place(heading,AUTO,AUTO)
            place(iconButton("关闭",0xffe6e6eb.toInt(),ink){sheet.dismiss()},38.dp,38.dp,Gravity.END or Gravity.CENTER_VERTICAL)
        },h=46.dp)
        center=FrameLayout(host)
        panel.put(center,h=minOf(238.dp,resources.displayMetrics.heightPixels/4))
        detail=label("",14,faint).apply{gravity=Gravity.CENTER}
        panel.put(detail)
        button=pill("",ink,WHITE){begin()}
        panel.put(button,h=48.dp,side=18,top=18)
        actions=stack(true).apply {
            put(pill("连接帮助",0,faint){more()},0,48.dp,1f)
        }
        panel.put(actions,top=8)
        val frame=androidx.core.widget.NestedScrollView(host).apply {
            pad(14)
            addView(panel)
        }
        sheet.setContentView(frame)
        sheet.setOnShowListener {
            sheet.findViewById<View>(com.google.android.material.R.id.design_bottom_sheet)?.setBackgroundColor(0)
            sheet.behavior.state=BottomSheetBehavior.STATE_EXPANDED
            sheet.behavior.skipCollapsed=true
            sheet.window?.setDimAmount(.54f)
        }
        sheet.setOnDismissListener {
            if(waiting)cancel()
            waiting=false
            dialog=null
        }
        sheet.show()
        begin()
    }
    fun begin(){
        if(!visible)return
        actions.visibility=View.VISIBLE
        waiting=true
        heading.text="正在搜索附近设备…"
        detail.text="请打开小车电源，保持设备靠近手机"
        button.visibility=View.GONE
        center.removeAllViews()
        center.place(Ripples(host))
        center.place(Glyph(host,"水波",ink),51.dp,51.dp)
        search()
    }
    fun connecting(name:String) {
        if(!visible)return
        waiting=true
        deviceName=name
        actions.visibility=View.GONE
        button.visibility=View.GONE
        heading.text="正在连接…"
        detail.text="$name  ·  请留意系统 Wi-Fi 提示"
        center.removeAllViews()
        center.place(Ripples(host))
        center.place(Glyph(host,"相机",ink),48.dp,48.dp)
    }

    fun choices(names:List<String>,known:Set<String>,pick:(String)->Unit,savedOnly:Boolean=false) = with(host) {
        if(!visible)return@with
        waiting=true
        actions.visibility=View.VISIBLE
        heading.text=if(savedOnly)"最近使用" else if(names.size==1)"发现跟拍小车" else "选择跟拍小车"
        button.visibility=View.GONE
        detail.text=if(savedOnly)"暂未搜到附近设备，可尝试连接最近使用的小车" else "确认小车编号，按系统提示加入 Wi-Fi"
        center.removeAllViews()
        val rows=stack()
        names.forEach { name ->
            val saved=name in known
            val row=stack(true).apply {
                background=round(WHITE,18)
                pad(16,13)
                put(Glyph(host,"相机",ink),28.dp,28.dp)
                put(stack().apply {
                    put(label(name,15,ink,true))
                    put(label(if(saved)"最近使用" else "附近设备",12,faint),top=4)
                },0,AUTO,1f,side=10)
                put(label("确认  ›",14,0xff007aff.toInt(),true),AUTO)
                action { pick(name) }
            }
            rows.put(row,top=9)
        }
        center.place(androidx.core.widget.NestedScrollView(host).apply {addView(rows)},FULL,AUTO)
        center.alpha=0f
        center.animate().alpha(1f).setDuration(200).start()
    }
    fun failed(message:String){
        if(!searching)return
        waiting=false
        cancel()
        actions.visibility=View.VISIBLE
        heading.text="暂未连接"
        detail.text=message
        center.removeAllViews()
        center.place(Glyph(host,"相机",faint),58.dp,58.dp)
        button.visibility=View.VISIBLE
        button.text="重新搜索"
        button.action { begin() }
    }
    fun ready(){
        if(!searching)return
        waiting=false
        dialog?.dismiss()
        if(openCamera)shoot()
    }
}
