package com.example.yolopose.ml

import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.Rect
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import org.tensorflow.lite.DataType
import org.tensorflow.lite.Interpreter
import java.nio.ByteBuffer
import java.nio.ByteOrder
import kotlin.math.roundToInt

/** Swim V2. RGB float32 320x320 -> [1, 8, 2100], normalized box and hip coordinates. */
class YoloPoseDetector(private val model: ByteBuffer) {
    private val interpreter = Interpreter(model, Interpreter.Options().apply { setNumThreads(4) })
    private val scaled = Bitmap.createBitmap(SIZE, SIZE, Bitmap.Config.ARGB_8888)
    private val canvas = Canvas(scaled)
    private val paint = Paint(Paint.FILTER_BITMAP_FLAG)
    private val pixels = IntArray(SIZE * SIZE)
    private val input = ByteBuffer.allocateDirect(pixels.size * 12).order(ByteOrder.nativeOrder())
    private val output = Array(1) { Array(8) { FloatArray(2100) } }
    private var closed = false

    init {
        val src = interpreter.getInputTensor(0)
        val dst = interpreter.getOutputTensor(0)
        if (src.dataType() != DataType.FLOAT32 || dst.dataType() != DataType.FLOAT32 ||
            !src.shape().contentEquals(intArrayOf(1, SIZE, SIZE, 3)) ||
            !dst.shape().contentEquals(intArrayOf(1, 8, 2100))) {
            interpreter.close()
            error("Invalid Swim V2 tensor layout")
        }
    }

    suspend fun detect(bitmap: Bitmap): List<PoseResult> = withContext(Dispatchers.Default) {
        synchronized(this@YoloPoseDetector) {
            if (closed) emptyList() else infer(bitmap)
        }
    }

    private fun infer(bitmap: Bitmap): List<PoseResult> {
        val w = bitmap.width
        val h = bitmap.height
        val scale = SIZE.toFloat() / maxOf(w, h)
        val dw = (w * scale).roundToInt().coerceAtLeast(1)
        val dh = (h * scale).roundToInt().coerceAtLeast(1)
        val x0 = (SIZE - dw) / 2
        val y0 = (SIZE - dh) / 2
        canvas.drawColor(Color.rgb(114, 114, 114))
        canvas.drawBitmap(bitmap, null, Rect(x0, y0, x0 + dw, y0 + dh), paint)
        scaled.getPixels(pixels, 0, SIZE, 0, 0, SIZE, SIZE)
        input.rewind()
        for (p in pixels) {
            input.putFloat(((p shr 16) and 255) / 255f)
            input.putFloat(((p shr 8) and 255) / 255f)
            input.putFloat((p and 255) / 255f)
        }
        input.rewind()
        interpreter.run(input, output)
        fun x(value: Float) = ((value * SIZE - x0) / scale).coerceIn(0f, w.toFloat())
        fun y(value: Float) = ((value * SIZE - y0) / scale).coerceIn(0f, h.toFloat())
        val f = output[0]
        val candidates = mutableListOf<PoseResult>()
        for (i in f[4].indices) {
            if (f[4][i] < 0.25f || f.any { !it[i].isFinite() }) continue
            val dx = f[2][i] / 2
            val dy = f[3][i] / 2
            val box = floatArrayOf(x(f[0][i]-dx), y(f[1][i]-dy), x(f[0][i]+dx), y(f[1][i]+dy))
            if (box[2] <= box[0] || box[3] <= box[1]) continue
            val hip = KeyPoint(x(f[5][i]), y(f[6][i]), f[7][i])
            candidates.add(PoseResult(box, f[4][i], listOf(hip)))
        }
        val kept = mutableListOf<PoseResult>()
        for (candidate in candidates.sortedByDescending { it.confidence }) {
            if (kept.none { it.iou(candidate) > 0.7f }) kept.add(candidate)
        }
        return kept
    }

    @Synchronized
    fun close() {
        if (!closed) {
            closed = true
            interpreter.close()
            scaled.recycle()
            model.clear()
            val zeros=ByteArray(16384)
            while(model.hasRemaining()) model.put(zeros,0,minOf(model.remaining(),zeros.size))
        }
    }

    companion object {
        private const val SIZE = 320
    }
}
