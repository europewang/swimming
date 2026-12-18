package com.example.yolopose.ml

import android.graphics.Bitmap
import android.graphics.Color
import kotlin.math.abs
import kotlin.math.max

/** Per-frame appearance, in RAM only. A soft hue histogram plus dark/neutral bins. */
class SwimAppearance private constructor(
    val pose: PoseResult,
    val body: FloatArray,
    val waist: FloatArray?,
    val swatch: Int
) {
    companion object {
        private const val BINS = 16
        private const val GRID = 20

        private val scratch = ThreadLocal<IntArray>()

        fun sample(frame: Bitmap, poses: List<PoseResult>): List<SwimAppearance> {
            if (poses.isEmpty()) return emptyList()
            val size = frame.width * frame.height
            val pixels = scratch.get()?.takeIf { it.size >= size }
                ?: IntArray(size).also { scratch.set(it) }
            frame.getPixels(pixels, 0, frame.width, 0, 0, frame.width, frame.height)
            return poses.map { extract(it, pixels, frame.width, frame.height) }
        }

        private fun extract(pose: PoseResult, pixels: IntArray, width: Int, height: Int): SwimAppearance {
            val box = pose.boundingBox
            val w = box[2] - box[0]
            val h = box[3] - box[1]
            val body = FloatArray(BINS)
            val ring = FloatArray(BINS)
            val waist = FloatArray(BINS)
            val hip = pose.visibleHip()
            val hsv = FloatArray(3)
            val rgb = Array(BINS) { IntArray(4) }
            // Sample outside the box separately so pool water is less distinctive than clothing.
            for (j in -2 until GRID+2) for (i in -2 until GRID+2) {
                val u = (i + 0.5f) / GRID
                val v = (j + 0.5f) / GRID
                val x = box[0] + u*w
                val y = box[1] + v*h
                if (x < 0 || x >= width || y < 0 || y >= height) continue
                val c = pixels[y.toInt()*width + x.toInt()]
                Color.colorToHSV(c, hsv)
                val bin = when {
                    hsv[2] < 0.18f -> 12
                    hsv[1] < 0.20f -> 13 + (hsv[2]*3).toInt().coerceAtMost(2)
                    else -> ((hsv[0]+15f)/30f).toInt() % 12
                }
                val outside = i !in 0 until GRID || j !in 0 until GRID
                val weight = if (outside) 1f else 1.4f - abs(u-0.5f) - abs(v-0.5f)
                val hist = if (outside) ring else body
                hist[bin] += weight
                if (bin < 12) {
                    hist[(bin + 11) % 12] += 0.15f*weight
                    hist[(bin + 1) % 12] += 0.15f*weight
                }
                if (outside) continue
                val bucket = rgb[bin]
                bucket[0] += Color.red(c)
                bucket[1] += Color.green(c)
                bucket[2] += Color.blue(c)
                bucket[3]++
                if (hip != null && abs(x-hip.x) <= max(2f,w*0.18f) &&
                    abs(y-hip.y) <= max(2f,h*0.18f)) waist[bin]++
            }
            fun normalize(a: FloatArray) {
                val sum = a.sum()
                if (sum > 0) for (i in a.indices) a[i] /= sum
            }
            normalize(ring)
            normalize(body)
            normalize(waist)
            for (i in body.indices) {
                body[i] *= 1f / (1f + 8f*ring[i])
                waist[i] *= 1f / (1f + 4f*ring[i])
            }
            normalize(body)
            normalize(waist)
            val main = body.indices.maxByOrNull { body[it] + waist[it]*0.5f } ?: 0
            val c = rgb[main]
            val n = max(1,c[3])
            return SwimAppearance(pose, body, waist.takeIf { it.sum() > 0 },
                Color.rgb(c[0]/n,c[1]/n,c[2]/n))
        }
    }
}

fun PoseResult.visibleHip(): KeyPoint? = keyPoints.singleOrNull()?.takeIf {
    it.confidence >= 0.5f && it.x in boundingBox[0]..boundingBox[2] &&
        it.y in boundingBox[1]..boundingBox[3]
}
