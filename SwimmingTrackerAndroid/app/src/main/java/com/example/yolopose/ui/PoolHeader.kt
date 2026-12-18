package com.example.yolopose.ui

import android.content.Context
import android.graphics.Canvas
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.Shader
import android.util.AttributeSet
import android.view.View
import androidx.core.graphics.PathParser
import kotlin.random.Random

/** Pool illustration in a 400 × 300 design space. Geometry is built once per view. */
class PoolHeader(context: Context, attrs: AttributeSet?) : View(context, attrs) {
    private val paint = Paint(Paint.ANTI_ALIAS_FLAG)
    private val water = LinearGradient(
        70f, 0f, 215f, 300f,
        intArrayOf(0xff032d60.toInt(), 0xff0167b0.toInt(), 0xff00bad6.toInt()),
        null, Shader.TileMode.CLAMP
    )
    private val swimmer = listOf(
        0x4052e8ff to "M-60 111 Q92 102 202 153 Q110 197 -45 192Z",
        0x872adffc.toInt() to "M-20 145 Q115 117 220 156 Q96 148 1 197 L70 162Z",
        0xff06528e.toInt() to "M36 135 Q64 122 137 149 L162 154 L167 175 Q103 178 34 165 L4 172 Q8 161 40 159 L103 157 L53 146 L20 139Z",
        0xff082850.toInt() to "M82 136 Q116 136 165 144 L171 166 Q124 166 86 154 L106 150Z",
        0xff0c3970.toInt() to "M146 142 Q163 139 184 146 L185 166 L137 162Z",
        0xffffae76.toInt() to "M168 144 Q200 143 218 131 Q239 126 253 141 L245 173 Q208 173 170 164Z",
        0xffed7952.toInt() to "M169 160 Q215 160 234 143 L251 153 L245 172 Q207 171 170 164Z",
        0xffffc28e.toInt() to "M216 139 Q207 119 188 100 Q189 93 200 90 L263 102 L278 109 L256 111 L207 105 L239 132Z",
        0xffff9767.toInt() to "M234 158 Q262 173 302 162 L357 150 Q377 144 382 153 L353 159 L302 176 Q256 193 227 168Z",
        0xff082850.toInt() to "M231 144 Q245 128 263 139 L272 151 Q256 166 238 161Z",
        0xffff572c.toInt() to "M234 142 Q245 124 266 133 Q278 140 273 154 Q263 164 245 157Z",
        0xffffac66.toInt() to "M238 138 Q253 124 269 137 Q252 132 241 145Z",
        0xbbdaffff.toInt() to "M-12 157 Q68 114 152 145 Q96 135 59 149 L97 148 Q44 149 -9 174Z",
        0xccabffff.toInt() to "M-5 193 Q61 162 160 168 Q67 175 34 193 L52 180Z",
        0xcce5ffff.toInt() to "M106 192 Q207 170 265 190 Q194 179 161 190 L185 182Z",
        0xbbe3ffff.toInt() to "M274 189 Q326 186 372 157 Q352 176 324 184Z",
        0x99caffff.toInt() to "M77 125 Q129 122 191 135 Q128 128 77 125Z"
    ).map { (color, data) -> color to PathParser.createPathFromPathData(data) }

    override fun onDraw(canvas: Canvas) {
        val scale = maxOf(width / 400f, height / 300f)
        canvas.translate((width - 400 * scale) / 2, (height - 300 * scale) / 2)
        canvas.scale(scale, scale)
        paint.shader = water
        canvas.drawPaint(paint)
        paint.shader = null
        canvas.rotate(-16f, 200f, 155f)
        val random = Random(81)
        repeat(95) {
            val x = random.nextInt(-100, 450).toFloat()
            val y = random.nextInt(-40, 380).toFloat()
            paint.color = 0x1320efff
            canvas.drawRoundRect(x, y, x + random.nextInt(8, 97), y + 2f, 1f, 1f, paint)
        }
        for (y in listOf(54f, 250f)) {
            paint.color = 0x55304a87
            canvas.drawRect(-90f, y + 3, 490f, y + 10, paint)
            for (x in -80..490 step 8) {
                paint.color = if (x in 80..155 || x in 336..415) 0xffff8158.toInt() else 0xbf8af3ff.toInt()
                canvas.drawRoundRect(x.toFloat(), y, x + 6.8f, y + 6f, 1.8f, 1.8f, paint)
            }
        }
        swimmer.forEach { (color, path) ->
            paint.color = color
            canvas.drawPath(path, paint)
        }
        repeat(230) {
            val x = random.nextInt(0, 388).toFloat()
            val y = 152f + (if (random.nextBoolean()) 1 else -1) * random.nextInt(14, 55)
            if (x < 150 || x > 270 || y > 175) {
                paint.color = 0x99edffff.toInt()
                canvas.drawCircle(x, y, random.nextFloat() * 1.6f, paint)
            }
        }
    }
}
