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

import androidx.core.graphics.PathParser

internal const val FULL = -1
internal const val AUTO = -2
internal const val WHITE = -1
internal const val BLACK = -0x1000000
internal val ink = 0xff17181b.toInt()
internal val faint = 0xff75767e.toInt()
internal val paper = 0xfff4f4f7.toInt()
internal val Int.dp get() = (this * android.content.res.Resources.getSystem().displayMetrics.density + .5f).toInt()
internal fun round(color:Int, radius:Int = 20) = GradientDrawable().apply {
    setColor(color)
    cornerRadius = radius.dp.toFloat()
}
internal fun View.pad(x:Int,y:Int=x) = setPadding(x.dp,y.dp,x.dp,y.dp)
internal fun Context.label(value:String,size:Int,color:Int,bold:Boolean=false) = TextView(this).apply {
    text=value
    textSize=size.toFloat()
    setTextColor(color)
    includeFontPadding=false
    gravity=Gravity.CENTER_VERTICAL
    if(bold) typeface=Typeface.DEFAULT_BOLD
}
internal fun Context.stack(horizontal:Boolean=false) = LinearLayout(this).apply {
    orientation=if(horizontal) LinearLayout.HORIZONTAL else LinearLayout.VERTICAL
    gravity=Gravity.CENTER_VERTICAL
}
internal fun LinearLayout.put(v:View,w:Int=FULL,h:Int=AUTO,weight:Float=0f,top:Int=0,side:Int=0) {
    addView(v,LinearLayout.LayoutParams(w,h,weight).apply {setMargins(side.dp,top.dp,side.dp,0)})
}
internal fun FrameLayout.place(v:View,w:Int=FULL,h:Int=FULL,at:Int=Gravity.CENTER,x:Int=0,y:Int=0) {
    addView(v,FrameLayout.LayoutParams(w,h,at).apply {setMargins(x.dp,y.dp,x.dp,y.dp)})
}
internal fun View.action(block:()->Unit) {
    setOnClickListener { performHapticFeedback(HapticFeedbackConstants.CLOCK_TICK); block() }
    setOnTouchListener { _,e ->
        when(e.actionMasked) {
            MotionEvent.ACTION_DOWN -> animate().scaleX(.965f).scaleY(.965f).setDuration(95).start()
            MotionEvent.ACTION_CANCEL,MotionEvent.ACTION_UP -> animate().scaleX(1f).scaleY(1f)
                .setDuration(190).setInterpolator(android.view.animation.OvershootInterpolator(.8f)).start()
        }
        false
    }
}
internal fun Context.pill(value:String,bg:Int,fg:Int,run:()->Unit) = label(value,14,fg,true).apply {
    pad(18,9)
    gravity=Gravity.CENTER
    background=round(bg,36)
    action(run)
}
internal fun Context.info(title:String,description:String) {
    MaterialAlertDialogBuilder(this).setTitle(title).setMessage(description).setPositiveButton("知道了",null).show()
}

internal class Glyph(c:Context,name:String,color:Int):View(c) {
    private val pen=Paint(Paint.ANTI_ALIAS_FLAG).apply {
        this.color=color
        style=Paint.Style.STROKE
        strokeWidth=1.85f
        strokeCap=Paint.Cap.ROUND
        strokeJoin=Paint.Join.ROUND
    }
    private val path=PathParser.createPathFromPathData(when(name) {
        "首页" -> "M3 10L12 2L21 10V21H15V14H9V21H3Z"
        "附近" -> "M12 22Q-3 9 7 4Q12 1 17 4Q27 9 12 22ZM9 10A3 3 0 1 0 15 10A3 3 0 1 0 9 10"
        "相机" -> "M2 7H7L9 4H15L17 7H22V20H2ZM8 13A4 4 0 1 0 16 13A4 4 0 1 0 8 13"
        "相册" -> "M3 6H21V21H3ZM6 2H18M3 17L8 12L12 16L15 13L21 19M15.8 10h.4"
        "我的","个人中心" -> "M8 7A4 4 0 1 0 16 7A4 4 0 1 0 8 7M4 21Q4 14 12 14Q20 14 20 21Z"
        "自助寄修" -> "M3 7L12 2L21 7V17L12 22L3 17ZM3 7L12 12L21 7M12 12V22M8 5L16 9"
        "服务进度" -> "M2 12A10 10 0 1 0 22 12A10 10 0 1 0 2 12M12 6V12L16 15"
        "联系我们" -> "M3 15V11A9 9 0 1 1 21 11V16Q21 22 13 22M3 11H7V17H3ZM21 11H17V17H21Z"
        "返回" -> "M15 4L7 12L15 20"
        "关闭" -> "M6 6L18 18M6 18L18 6"
        "加" -> "M4 12H20M12 4V20"
        "水波" -> "M1 10Q5 4 12 9T23 8M1 16Q5 10 12 15T23 14"
        else -> "M9 5L16 12L9 19"
    })!!
    override fun onDraw(canvas:Canvas) {
        canvas.scale(width/24f,height/24f)
        canvas.drawPath(path,pen)
    }
}
internal fun Context.iconButton(name:String,bg:Int,fg:Int,run:()->Unit) = FrameLayout(this).apply {
    background=round(bg,48)
    contentDescription=name
    place(Glyph(context,name,fg),21.dp,21.dp)
    action(run)
}
