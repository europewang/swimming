package com.example.yolopose.ui.portal

import android.content.Context
import android.graphics.Canvas
import android.graphics.ImageDecoder
import android.graphics.Movie
import android.graphics.drawable.AnimatedImageDrawable
import android.os.Build
import android.os.SystemClock
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.widget.FrameLayout
import android.widget.ImageView
import android.widget.ScrollView
import com.example.yolopose.R
import kotlin.math.abs

/** One instance per entry to the camera. Never persist "skip" across visits. */
internal class CaptureGuide(context: Context, private val done: () -> Unit) : FrameLayout(context) {
    private val art = intArrayOf(R.raw.guide_record, R.raw.guide_center, R.raw.guide_lock, R.raw.guide_save)
    private val titles = resources.getStringArray(R.array.guide_titles)
    private val copy = resources.getStringArray(R.array.guide_copy)
    private val picture = FrameLayout(context)
    private val panel = context.stack()
    private val dots = context.stack(true)
    private val title = context.label("", 27, WHITE, true)
    private val body = context.label("", 15, 0xffc4c4c7.toInt())
    private val spacer = View(context)
    private val previous = context.pill("上一页", 0xff252528.toInt(), WHITE) { page(index - 1) }
    private val next = context.pill("下一步", WHITE, BLACK) {
        if (index == art.lastIndex) done() else page(index + 1)
    }
    private var index = 0
    private var startX = 0f
    private var startY = 0f
    private var swiping = false

    init {
        setBackgroundColor(BLACK)
        elevation = 60.dp.toFloat()
        isClickable = true
        isFocusableInTouchMode = true
        val row = context.stack(true)
        row.setPadding(12.dp, 46.dp, 24.dp, 12.dp)
        place(row)
        row.put(picture, 0, FULL, 1f)
        panel.setPadding(10.dp, 14.dp, 0, 14.dp)
        panel.put(dots, AUTO, 10.dp)
        panel.put(title, top = 16)
        body.setLineSpacing(5.dp.toFloat(), 1f)
        panel.put(body, top = 9)
        val actions = context.stack(true)
        actions.put(previous, AUTO, 46.dp)
        actions.put(spacer, 12.dp, 1)
        actions.put(next, 116.dp, 46.dp)
        panel.put(actions, top = 22)
        row.put(ScrollView(context).apply {
            isFillViewport = true
            isVerticalScrollBarEnabled = false
            addView(panel)
        }, 0, FULL, 1f)
        place(context.label("跳过", 15, WHITE).apply {
            gravity = Gravity.CENTER
            action(done)
        }, 76.dp, 48.dp, Gravity.TOP or Gravity.END, 8, 4)
        page(0)
    }

    private fun page(number: Int) {
        if (number !in art.indices) return
        val direction = if (number < index) -1 else 1
        index = number
        title.text = titles[index]
        body.text = copy[index]
        (panel.parent as ScrollView).scrollTo(0, 0)
        previous.visibility = if (index == 0) GONE else VISIBLE
        spacer.visibility = previous.visibility
        next.text = if (index == art.lastIndex) "我知道了" else "下一步"
        dots.removeAllViews()
        dots.contentDescription = "第 ${index + 1} 页，共 4 页"
        for (i in art.indices) {
            dots.put(View(context).apply {
                background = round(if (index == i) WHITE else 0xff505054.toInt())
            }, if (index == i) 24.dp else 7.dp, 7.dp, side = 3)
        }
        picture.removeAllViews()
        val id = art[index]
        if (Build.VERSION.SDK_INT >= 28) {
            val gif = ImageDecoder.decodeDrawable(ImageDecoder.createSource(resources, id)) as AnimatedImageDrawable
            picture.place(object : ImageView(context) {
                init { setImageDrawable(gif) }
                override fun onAttachedToWindow() {
                    super.onAttachedToWindow()
                    gif.start()
                }
                override fun onDetachedFromWindow() {
                    gif.stop()
                    super.onDetachedFromWindow()
                }
            })
        } else picture.place(LegacyGif(context, id))
        for (v in listOf(picture, title, body)) {
            v.animate().cancel()
            v.alpha = 0f
            v.translationX = direction * 16.dp.toFloat()
            v.animate().alpha(1f).translationX(0f).setDuration(230).start()
        }
        if (isAttachedToWindow) announceForAccessibility("${title.text}。${body.text}")
    }

    override fun onInterceptTouchEvent(event: MotionEvent): Boolean {
        when (event.actionMasked) {
            MotionEvent.ACTION_DOWN -> {
                startX = event.x
                startY = event.y
                swiping = false
            }
            MotionEvent.ACTION_MOVE -> {
                val dx = abs(event.x - startX)
                if (dx > 14.dp && dx > abs(event.y - startY) * 1.4f) swiping = true
            }
        }
        return swiping
    }

    override fun onTouchEvent(event: MotionEvent): Boolean {
        if (event.actionMasked == MotionEvent.ACTION_UP) {
            val dx = event.x - startX
            if (abs(dx) > 40.dp && abs(dx) > abs(event.y - startY) * 1.4f)
                page(index + if (dx < 0) 1 else -1)
        }
        return true
    }

    @Suppress("DEPRECATION")
    private class LegacyGif(context: Context, id: Int) : View(context) {
        private val movie = resources.openRawResource(id).use { Movie.decodeStream(it) }
        private val start = SystemClock.uptimeMillis()
        init { setLayerType(LAYER_TYPE_SOFTWARE, null) }
        override fun onDraw(canvas: Canvas) {
            val gif = movie ?: return
            gif.setTime(((SystemClock.uptimeMillis() - start) % gif.duration().coerceAtLeast(1)).toInt())
            val scale = minOf(width.toFloat() / gif.width(), height.toFloat() / gif.height())
            canvas.save()
            canvas.translate((width - gif.width()*scale)/2, (height - gif.height()*scale)/2)
            canvas.scale(scale, scale)
            gif.draw(canvas, 0f, 0f)
            canvas.restore()
            postInvalidateDelayed(50)
        }
    }
}
