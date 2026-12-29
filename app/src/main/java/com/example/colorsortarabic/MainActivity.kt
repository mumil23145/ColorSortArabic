package com.example.colorsortarabic

import android.app.Activity
import android.os.Bundle
import android.graphics.*
import android.view.MotionEvent
import android.view.View
import android.content.Context
import android.content.pm.ActivityInfo
import android.media.AudioAttributes
import android.media.AudioFormat
import android.media.AudioTrack
import kotlin.math.*
import kotlin.random.Random

class MainActivity : Activity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        requestedOrientation = ActivityInfo.SCREEN_ORIENTATION_PORTRAIT
        @Suppress("DEPRECATION")
        window.decorView.systemUiVisibility = (View.SYSTEM_UI_FLAG_FULLSCREEN
            or View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
            or View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
            or View.SYSTEM_UI_FLAG_LAYOUT_STABLE)
        setContentView(SortView(this))
    }
}

private class GameAudio {
    private val rate = 22050
    private var muted = false
    private var music: AudioTrack? = null
    private var click: AudioTrack? = null
    private var win: AudioTrack? = null
    private var land: AudioTrack? = null
    init {
        music = makeTrack(makeMusic(), true)
        click = makeTrack(makeClick(), false)
        win = makeTrack(makeWin(), false)
        land = makeTrack(makeLand(), false)
        music?.play()
    }
    private fun makeTrack(data: ShortArray, loop: Boolean): AudioTrack {
        val track = AudioTrack.Builder()
            .setAudioAttributes(AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_GAME)
                .setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build())
            .setAudioFormat(AudioFormat.Builder().setEncoding(AudioFormat.ENCODING_PCM_16BIT)
                .setSampleRate(rate).setChannelMask(AudioFormat.CHANNEL_OUT_MONO).build())
            .setTransferMode(AudioTrack.MODE_STATIC).setBufferSizeInBytes(data.size * 2).build()
        track.write(data, 0, data.size, AudioTrack.WRITE_BLOCKING)
        if (loop) track.setLoopPoints(0, data.size, -1)
        track.setVolume(if (muted) 0f else .30f)
        return track
    }
    private fun makeMusic(): ShortArray {
        val seconds = 12
        val count = rate * seconds
        val out = ShortArray(count)
        val chords = arrayOf(doubleArrayOf(110.0,164.81,220.0), doubleArrayOf(98.0,146.83,196.0),
            doubleArrayOf(130.81,196.0,261.63), doubleArrayOf(87.31,130.81,174.61))
        for (i in 0 until count) {
            val t = i.toDouble() / rate
            val bar = ((t / 3.0).toInt()).coerceIn(0, 3)
            val local = t % 3.0
            val fade = min(1.0,t*2.0) * min(1.0,(seconds-t)*2.0)
            var v = 0.0
            for ((k,hz) in chords[bar].withIndex()) {
                val phase = 2.0*Math.PI*hz*t
                v += sin(phase) * (if (k==0) .13 else .075) + sin(phase*2.0)*.018
            }
            val note = when ((local/.75).toInt()) { 0 -> 440.0; 1 -> 523.25; 2 -> 392.0; else -> 349.23 }
            v += sin(2.0*Math.PI*note*t)*.045*exp(-((local%.75)*2.8))
            out[i] = (v*fade*32767.0).toInt().coerceIn(-32767,32767).toShort()
        }
        return out
    }
    private fun makeClick(): ShortArray {
        val n = (rate*.095).toInt()
        return ShortArray(n) { i ->
            val t=i.toDouble()/rate; val f=760.0-360.0*i.toDouble()/n
            val v=(sin(2.0*Math.PI*f*t)*.34+sin(2.0*Math.PI*f*2.1*t)*.09)*exp(-t*34.0)
            (v*32767).toInt().toShort()
        }
    }
    private fun makeLand(): ShortArray {
        val n = (rate * .13).toInt()
        return ShortArray(n) { i ->
            val t = i.toDouble() / rate
            val tone = sin(2.0 * Math.PI * (420.0 - 180.0 * t) * t) * .22
            val soft = sin(2.0 * Math.PI * 1180.0 * t) * .055
            ((tone + soft) * exp(-t * 27.0) * 32767.0).toInt().toShort()
        }
    }
    private fun makeWin(): ShortArray {
        val n=rate*2; val notes=doubleArrayOf(523.25,659.25,783.99,1046.5)
        return ShortArray(n) { i ->
            val t=i.toDouble()/rate; val k=min(3,(t/.38).toInt()); val local=t-k*.38
            val env=exp(-local*3.2)*min(1.0,(2.0-t)*3.0)
            val v=(sin(2.0*Math.PI*notes[k]*t)*.24+sin(4.0*Math.PI*notes[k]*t)*.06)*env
            (v*32767).toInt().coerceIn(-32767,32767).toShort()
        }
    }
    fun click() { if (!muted) { click?.pause(); click?.reloadStaticData(); click?.play() } }
    fun victory() { if (!muted) { win?.pause(); win?.reloadStaticData(); win?.play() } }
    fun land() { if (!muted) { land?.pause(); land?.reloadStaticData(); land?.play() } }
    fun setMuted(value:Boolean) { muted=value; music?.setVolume(if(muted) 0f else .30f) }
    fun release() { listOf(music,click,win,land).forEach { it?.release() }; music=null; click=null; win=null; land=null }
}

private class SortView(ctx: Context) : View(ctx) {
    private val specs = listOf(3 to 4, 4 to 4, 5 to 4, 6 to 4, 7 to 4, 8 to 4, 8 to 5, 9 to 5, 10 to 5, 12 to 5)
    private val palette = intArrayOf(
        0xfff04452.toInt(), 0xff2699e8.toInt(), 0xffffc044.toInt(), 0xff35c78a.toInt(),
        0xffa75ce5.toInt(), 0xff19c4ce.toInt(), 0xffff783b.toInt(), 0xffed69a9.toInt(),
        0xff9ba9bb.toInt(), 0xffa9ce43.toInt(), 0xffa4774b.toInt(), 0xff6678e8.toInt()
    )
    private val prefs = ctx.getSharedPreferences("progress", Context.MODE_PRIVATE)
    private val audio = GameAudio()
    private val paint = Paint(Paint.ANTI_ALIAS_FLAG or Paint.FILTER_BITMAP_FLAG)
    private val random = Random(7412)
    private var page = 0
    private var level = 0
    private var tubes = mutableListOf<MutableList<Int>>()
    private var selected = -1
    private var moves = 0
    private var won = false
    private var muted = false
    private var hint = ""
    private val history = mutableListOf<Triple<Int, Int, Int>>()
    private var pulse = 0f
    private var frame = 0
    private var lastTap = -1
    private var tapScale = 1f
    private data class Spark(var x: Float, var y: Float, var vx: Float, var vy: Float, var life: Float, val color: Int, val size: Float)
    private val sparks = mutableListOf<Spark>()
    private var ambientPhase = 0f
    private data class BallFlight(val color: Int, val destination: Int, val fromX: Float, val fromY: Float, val toX: Float, val toY: Float, val startedAt: Long = System.nanoTime())
    private var ballFlight: BallFlight? = null
    private val density = resources.displayMetrics.density
    private fun dp(v: Float) = v * density

    init {
        setLayerType(LAYER_TYPE_SOFTWARE, null)
        start(0)
    }

    private fun start(n: Int) {
        level = n.coerceIn(0, 9)
        val (colors, capacity) = specs[level]
        val rng = Random(812 + level)
        val deck = mutableListOf<Int>()
        repeat(colors) { color -> repeat(capacity) { deck.add(color) } }
        deck.shuffle(rng)
        tubes = MutableList(colors) { i -> deck.subList(i * capacity, (i + 1) * capacity).toMutableList() }
        tubes.add(mutableListOf())
        tubes.add(mutableListOf())
        history.clear()
        moves = 0
        selected = -1
        won = false
        hint = ""
        page = 2
        invalidate()
    }

    private fun tubeRects(): List<RectF> {
        val n = tubes.size
        val cols = when { n <= 6 -> 3; n <= 10 -> 4; else -> 5 }
        val rows = ceil(n.toFloat() / cols).toInt()
        val top = height * .19f
        val bottom = height * .81f
        val areaH = bottom - top
        val gapX = width * .032f
        val cellW = (width - width * .075f - (cols - 1) * gapX) / cols
        val gapY = min(30f, areaH * .065f)
        val tubeH = min(dp(218f), (areaH - (rows - 1) * gapY) / rows)
        val tubeW = min(cellW * .94f, tubeH * .43f)
        val usedH = rows * tubeH + (rows - 1) * gapY
        val startY = top + (areaH - usedH) * .5f
        return tubes.indices.map { i ->
            val row = i / cols
            val col = i % cols
            val count = min(cols, n - row * cols)
            val rowW = count * cellW + (count - 1) * gapX
            val startX = (width - rowW) * .5f
            val cx = startX + col * (cellW + gapX) + cellW * .5f
            RectF(cx - tubeW * .5f, startY + row * (tubeH + gapY),
                cx + tubeW * .5f, startY + row * (tubeH + gapY) + tubeH)
        }
    }

    private fun checkWin() {
        val capacity = specs[level].second
        if (tubes.all { it.isEmpty() || (it.size == capacity && it.all { v -> v == it.first() }) }) {
            won = true
            repeat(5) { burst(width * (.2f + random.nextFloat() * .6f), height * (.34f + random.nextFloat() * .3f), palette[random.nextInt(palette.size)], 34) }
            val stars = if (moves < specs[level].first * 3) 3 else if (moves < specs[level].first * 6) 2 else 1
            prefs.edit()
                .putInt("open", max(prefs.getInt("open", 0), min(9, level + 1)))
                .putInt("star" + level, max(prefs.getInt("star" + level, 0), stars)).apply()
            audio.victory()
        }
    }

    override fun onDraw(canvas: Canvas) {
        super.onDraw(canvas)
        frame++
        drawWood(canvas)
        if (page == 0) { drawHome(canvas); return }
        if (page == 1) { drawLevelMap(canvas); return }
        drawHeader(canvas)
        val rects = tubeRects()
        rects.forEachIndexed { i, rect -> drawTube(canvas, rect, i) }
        ballFlight?.let { flight ->
            val elapsedMs = (System.nanoTime() - flight.startedAt) / 1_000_000f
            val t = (elapsedMs / 390f).coerceIn(0f, 1f)
            val eased = 1f - (1f - t) * (1f - t) * (1f - t)
            val x = flight.fromX + (flight.toX - flight.fromX) * eased
            val arc = sin(t * Math.PI).toFloat() * dp(58f)
            val landingBounce = if (t > .82f) sin(((t - .82f) / .18f) * Math.PI * 2f).toFloat() * dp(5f) * (1f - t) / .18f else 0f
            val y = flight.fromY + (flight.toY - flight.fromY) * eased - arc - landingBounce
            val radius = min(rects.first().width() * .34f, (rects.first().height() - rects.first().width() * .52f) / (specs[level].second * 2.12f))
            drawMarble(canvas, x, y, radius, palette[flight.color], frame)
            if (t >= 1f) {
                ballFlight = null
                audio.land()
                burst(flight.toX, flight.toY + radius * .75f, palette[flight.color], 9)
            }
        }
        drawAmbientEffects(canvas)
        drawToolbar(canvas)
        if (won) drawWinOverlay(canvas)
        if (page == 2) postInvalidateOnAnimation()
    }

    private fun drawWood(c: Canvas) {
        val w = width.toFloat(); val h = height.toFloat()
        paint.shader = LinearGradient(0f, 0f, w, h, intArrayOf(0xff100609.toInt(), 0xff351318.toInt(), 0xff713b29.toInt(), 0xff48201d.toInt(), 0xff16070b.toInt()), floatArrayOf(0f, .30f, .52f, .76f, 1f), Shader.TileMode.CLAMP)
        c.drawRect(0f, 0f, w, h, paint); paint.shader = null
        paint.shader = RadialGradient(w * .5f, h * .48f, w * .92f, intArrayOf(0x66ffc17c, 0x35d8794e, 0x0f9d493b, 0x00000000), floatArrayOf(0f, .38f, .72f, 1f), Shader.TileMode.CLAMP)
        c.drawRect(0f, 0f, w, h, paint); paint.shader = null
        for (i in 0..4) {
            val cx = w * (.12f + i * .19f) + sin(ambientPhase * .55f + i) * dp(18f)
            paint.shader = LinearGradient(cx, h * .08f, cx + w * .12f, h * .86f,
                intArrayOf(0x00ffd99a, 0x12ffd18a, 0x08ffb66e, 0x00ffd99a), null, Shader.TileMode.CLAMP)
            val beam = Path().apply { moveTo(cx - w * .035f, 0f); lineTo(cx + w * .035f, 0f); lineTo(cx + w * .22f, h); lineTo(cx - w * .18f, h); close() }
            c.drawPath(beam, paint); paint.shader = null
        }
        paint.shader = RadialGradient(w * .5f, h * .58f, w * .7f, intArrayOf(0x24ffd69a, 0x10e8784c, 0x00000000), null, Shader.TileMode.CLAMP)
        c.drawRect(0f, 0f, w, h, paint); paint.shader = null
        for (i in 0 until 38) {
            val yy = (i * h / 38f) + sin(i * 1.7f) * dp(3f)
            paint.color = if (i % 3 == 0) 0x0effd4a0 else 0x0d16080a
            paint.strokeWidth = dp(.7f)
            c.drawLine(w * .04f, yy, w * .96f, yy + sin(i.toFloat()) * dp(2f), paint)
        }
        for (i in 0 until 6) {
            val l = w * i / 6f; val r = w * (i + 1) / 6f
            val colors = if (i % 2 == 0) intArrayOf(0x20f5ad79, 0x12551d19, 0x28f3a16c) else intArrayOf(0x12501c1c, 0x20d17b56, 0x16401819)
            paint.shader = LinearGradient(l, 0f, r, 0f, colors, null, Shader.TileMode.CLAMP); c.drawRect(l, 0f, r, h, paint); paint.shader = null
            paint.shader = LinearGradient(l, 0f, l + dp(5f), 0f, intArrayOf(0x00000000, 0x55300910, 0x00000000), null, Shader.TileMode.CLAMP); c.drawRect(l, 0f, l + dp(5f), h, paint); paint.shader = null
            paint.color = 0x24ffbf83; c.drawLine(l + dp(7f), 0f, l + dp(7f), h, paint)
        }
        for (i in 0 until 125) {
            val x = (i * 47.31f + (i % 7) * 9f) % w; val y = (i * 113.7f + (i % 5) * 31f) % h
            val len = h * (.035f + (i % 8) * .021f)
            paint.color = when (i % 4) { 0 -> 0x25f8c18b; 1 -> 0x1c120709; 2 -> 0x1ba95b4d; else -> 0x18ffe0a4 }
            paint.strokeWidth = if (i % 9 == 0) dp(1.5f) else dp(.65f)
            val grain = Path().apply { moveTo(x, y); cubicTo(x + sin(i * .7).toFloat() * dp(4f), y + len * .28f, x + cos(i * .4).toFloat() * dp(3f), y + len * .72f, x, y + len) }; c.drawPath(grain, paint)
        }
        for (i in 0 until 9) {
            val x = w * (.08f + (i % 4) * .28f); val y = h * (.14f + (i / 4) * .34f)
            paint.color = 0x1e16080a; c.drawOval(x - dp(5f), y - dp(15f), x + dp(5f), y + dp(15f), paint)
            paint.style = Paint.Style.STROKE; paint.strokeWidth = dp(1f); paint.color = 0x20ffc18a; c.drawOval(x - dp(3f), y - dp(10f), x + dp(3f), y + dp(10f), paint); paint.style = Paint.Style.FILL
        }
        ambientPhase += .012f
        for (i in 0 until 52) {
            val x = (i * 79f + 23f + sin(ambientPhase + i * .7f) * dp(15f)) % w
            val baseY = (i * 151f + 47f) % (h * .88f); val y = (baseY - (frame * (.15f + (i % 4) * .08f)) % (h * .88f) + h * .88f) % (h * .88f)
            val alpha = if ((frame / 16 + i) % 5 == 0) 0xb0 else 0x38; paint.color = (alpha shl 24) or 0x00ffe0a2; c.drawCircle(x, y, if (i % 7 == 0) dp(2f) else dp(.9f), paint)
        }
        paint.shader = RadialGradient(w * .5f, h * .48f, max(w, h) * .72f, intArrayOf(0x00000000, 0x08000000, 0x76000000), floatArrayOf(.48f, .76f, 1f), Shader.TileMode.CLAMP); c.drawRect(0f, 0f, w, h, paint); paint.shader = null
    }
    private fun text(c: Canvas, value: String, x: Float, y: Float, size: Float, color: Int, bold: Boolean = true) {
        paint.shader = null
        paint.color = color
        paint.textSize = size
        paint.textAlign = Paint.Align.CENTER
        paint.typeface = if (bold) Typeface.create("sans-serif", Typeface.BOLD) else Typeface.create("sans-serif", Typeface.NORMAL)
        paint.setShadowLayer(if (bold) 2.5f else 0f, 0f, 1f, 0x99000000.toInt())
        c.drawText(value, x, y, paint)
        paint.clearShadowLayer()
    }

    private fun drawButton(c: Canvas, label: String, rect: RectF, large: Boolean = false) {
        val radius = rect.height() * .25f
        paint.color = 0xff100608.toInt()
        c.drawRoundRect(RectF(rect.left + 2f, rect.top + 5f, rect.right + 2f, rect.bottom + 7f), radius, radius, paint)
        paint.shader = LinearGradient(rect.left, rect.top, rect.right, rect.bottom,
            intArrayOf(0xffffefc5.toInt(), 0xffd99b61.toInt(), 0xff81412e.toInt(), 0xff482027.toInt()),
            floatArrayOf(0f, .22f, .65f, 1f), Shader.TileMode.CLAMP)
        c.drawRoundRect(rect, radius, radius, paint)
        paint.shader = null
        paint.style = Paint.Style.STROKE
        paint.strokeWidth = if (large) 3f else 2f
        paint.color = 0xffffd99a.toInt()
        c.drawRoundRect(RectF(rect.left + 1.5f, rect.top + 1.5f, rect.right - 1.5f, rect.bottom - 1.5f), radius, radius, paint)
        paint.strokeWidth = 1f
        paint.color = 0xff6b382d.toInt()
        c.drawRoundRect(RectF(rect.left + 5f, rect.top + 5f, rect.right - 5f, rect.bottom - 5f), radius * .7f, radius * .7f, paint)
        paint.style = Paint.Style.FILL
        paint.shader = LinearGradient(0f, rect.top, 0f, rect.centerY(),
            0x66ffffff, 0x00ffffff, Shader.TileMode.CLAMP)
        c.drawRoundRect(RectF(rect.left + 7f, rect.top + 5f, rect.right - 7f, rect.centerY()), radius * .6f, radius * .6f, paint)
        paint.shader = null
        text(c, label, rect.centerX(), rect.centerY() + rect.height() * .13f, rect.height() * .31f, 0xfffff0d4.toInt())
    }

    private fun drawHeader(c: Canvas) {
        val left = width * .12f
        val right = width * .88f
        val path = Path().apply {
            moveTo(left + dp(19f), dp(12f)); lineTo(right - dp(19f), dp(12f))
            lineTo(right, dp(34f)); lineTo(right - dp(11f), dp(58f))
            lineTo(left + dp(11f), dp(58f)); lineTo(left, dp(34f)); close()
        }
        paint.color = 0xff17090b.toInt(); c.drawPath(path, paint)
        paint.shader = LinearGradient(0f, dp(12f), 0f, dp(60f),
            intArrayOf(0xffffe7b0.toInt(), 0xffbd794b.toInt(), 0xff54272a.toInt()), null, Shader.TileMode.CLAMP)
        c.drawPath(path, paint); paint.shader = null
        paint.style = Paint.Style.STROKE; paint.strokeWidth = 2.5f; paint.color = 0xffffd995.toInt()
        c.drawPath(path, paint)
        paint.strokeWidth = 1f; paint.color = 0x99fff0c8.toInt()
        c.drawPath(path, paint); paint.style = Paint.Style.FILL
        text(c, "✦  المرحلة " + (level + 1) + " من 10  ✦", width * .5f, dp(42f), dp(20f), 0xfffff0cb.toInt())
        val counter = RectF(width * .25f, dp(63f), width * .75f, dp(101f))
        paint.shader = LinearGradient(0f, counter.top, 0f, counter.bottom,
            intArrayOf(0xffa75e3d.toInt(), 0xff4c2022.toInt()), null, Shader.TileMode.CLAMP)
        c.drawRoundRect(counter, 14f, 14f, paint); paint.shader = null
        paint.style = Paint.Style.STROKE; paint.strokeWidth = 1.5f; paint.color = 0xffffc783.toInt()
        c.drawRoundRect(counter, 14f, 14f, paint); paint.style = Paint.Style.FILL
        text(c, "الحركات  " + moves + "  ✦", width * .5f, dp(87f), dp(15f), 0xffffefd2.toInt())
    }

    private fun drawTube(c: Canvas, rect: RectF, index: Int) {
        val w = rect.width()
        val h = rect.height()
        val lipY = rect.top + w * .12f
        val body = Path().apply {
            moveTo(rect.left + w * .12f, lipY)
            cubicTo(rect.left + w * .055f, lipY, rect.left + w * .055f, lipY + w * .06f,
                rect.left + w * .055f, lipY + w * .14f)
            lineTo(rect.left + w * .055f, rect.bottom - w * .12f)
            cubicTo(rect.left + w * .055f, rect.bottom - w * .025f,
                rect.left + w * .12f, rect.bottom - w * .015f, rect.left + w * .22f, rect.bottom - w * .015f)
            lineTo(rect.right - w * .22f, rect.bottom - w * .015f)
            cubicTo(rect.right - w * .12f, rect.bottom - w * .015f,
                rect.right - w * .055f, rect.bottom - w * .025f, rect.right - w * .055f, rect.bottom - w * .12f)
            lineTo(rect.right - w * .055f, lipY + w * .14f)
            cubicTo(rect.right - w * .055f, lipY + w * .06f,
                rect.right - w * .055f, lipY, rect.right - w * .12f, lipY)
            close()
        }
        val shadow = RectF(rect.left - 5f, rect.top + 6f, rect.right + 6f, rect.bottom + 9f)
        paint.color = 0xaa080306.toInt()
        c.drawRoundRect(shadow, w * .2f, w * .2f, paint)
        paint.shader = LinearGradient(rect.left, rect.top, rect.right, rect.top,
            intArrayOf(0x557e9baa, 0x182e5660, 0x102f6870, 0x668ca3ae),
            floatArrayOf(0f, .28f, .68f, 1f), Shader.TileMode.CLAMP)
        c.drawPath(body, paint); paint.shader = null

        // A subtle inner darkness gives the glass real thickness without hiding the contents.
        paint.shader = LinearGradient(rect.left, 0f, rect.right, 0f,
            intArrayOf(0x553b5360, 0x08202b30, 0x05202b30, 0x55485b62), null, Shader.TileMode.CLAMP)
        c.drawPath(body, paint); paint.shader = null

        // Selected tube receives a soft golden halo.
        if (index == selected) {
            paint.color = 0x44ffca6b
            paint.style = Paint.Style.STROKE; paint.strokeWidth = 12f
            c.drawPath(body, paint); paint.style = Paint.Style.FILL
        }
        paint.style = Paint.Style.STROKE
        paint.strokeWidth = 5f
        paint.color = if (index == selected) 0xffffd37d.toInt() else 0xffb98a68.toInt()
        c.drawPath(body, paint)
        paint.strokeWidth = 2f; paint.color = 0xffffe8bd.toInt(); c.drawPath(body, paint)
        paint.style = Paint.Style.FILL

        // Soft contact shadow and a warm reflected pool beneath each vessel.
        paint.shader = RadialGradient(rect.centerX(), rect.bottom - w * .03f, w * .8f,
            intArrayOf(0x55ffbd78, 0x1cff9b62, 0x00000000), null, Shader.TileMode.CLAMP)
        c.drawOval(rect.left - w * .22f, rect.bottom - w * .12f,
            rect.right + w * .22f, rect.bottom + w * .20f, paint)
        paint.shader = null

        // Open mouth: dark glass interior, elliptical rolled rim and twin glints.
        paint.color = 0xff241317.toInt()
        c.drawOval(rect.left + w * .035f, rect.top + w * .025f, rect.right - w * .035f, rect.top + w * .22f, paint)
        paint.style = Paint.Style.STROKE; paint.strokeWidth = 4f; paint.color = 0xffffdfad.toInt()
        c.drawOval(rect.left + w * .035f, rect.top + w * .025f, rect.right - w * .035f, rect.top + w * .22f, paint)
        paint.strokeWidth = 1.4f; paint.color = 0xff7b4b3d.toInt()
        c.drawOval(rect.left + w * .11f, rect.top + w * .07f, rect.right - w * .11f, rect.top + w * .185f, paint)
        paint.style = Paint.Style.FILL

        // Broad curved reflections along the front glass surface.
        paint.shader = LinearGradient(rect.left, 0f, rect.left + w * .28f, 0f,
            intArrayOf(0x00ffffff, 0x88ffffff.toInt(), 0x22ffffff, 0x00ffffff),
            null, Shader.TileMode.CLAMP)
        c.drawRoundRect(rect.left + w * .11f, rect.top + w * .22f,
            rect.left + w * .25f, rect.bottom - w * .13f, w * .07f, w * .07f, paint)
        paint.shader = null
        paint.shader = LinearGradient(rect.right - w * .22f, 0f, rect.right - w * .04f, 0f,
            0x00ffffff, 0x66ffffff, Shader.TileMode.CLAMP)
        c.drawRoundRect(rect.right - w * .16f, rect.top + w * .28f,
            rect.right - w * .09f, rect.bottom - w * .16f, w * .04f, w * .04f, paint)
        paint.shader = null
        paint.color = 0x99ffe7b8.toInt()
        c.drawRoundRect(rect.left + w * .19f, rect.bottom - w * .11f,
            rect.right - w * .19f, rect.bottom - w * .075f, w * .04f, w * .04f, paint)

        val capacity = specs[level].second
        val radius = min(w * .34f, (h - w * .52f) / (capacity * 2.12f))
        tubes[index].forEachIndexed { j, colorIndex ->
            if (ballFlight?.destination == index && j == tubes[index].lastIndex) return@forEachIndexed
            val r = radius
            val bx = rect.centerX()
            val lift = if (index == selected && j == tubes[index].lastIndex) (sin(frame * .11f) * 5f - 5f) else 0f
            val by = rect.bottom - w * .22f - r - j * (r * 2f + w * .035f) + lift
            drawMarble(c, bx, by, r, palette[colorIndex], j)
        }
        // Thin secondary reflections create a layered, polished-glass finish.
        paint.shader = LinearGradient(rect.left + w * .25f, 0f, rect.left + w * .42f, 0f,
            intArrayOf(0x00ffffff, 0x18ffffff, 0x00ffffff), null, Shader.TileMode.CLAMP)
        c.drawRoundRect(rect.left + w * .29f, rect.top + w * .27f,
            rect.left + w * .34f, rect.bottom - w * .19f, w * .025f, w * .025f, paint)
        paint.shader = null
        // Front-side glass edge is deliberately drawn over the balls for depth.
        paint.shader = LinearGradient(rect.left, 0f, rect.left + w * .12f, 0f,
            0x00ffffff, 0x55ffffff, Shader.TileMode.CLAMP)
        c.drawRoundRect(rect.left + w * .055f, lipY + w * .1f,
            rect.left + w * .10f, rect.bottom - w * .1f, 5f, 5f, paint)
        paint.shader = null
    }

    private fun drawMarble(c: Canvas, x: Float, y: Float, r: Float, base: Int, seed: Int) {
        paint.color = 0x77000000
        c.drawCircle(x + r * .12f, y + r * .2f, r * 1.02f, paint)
        val dark = Color.rgb((Color.red(base) * .42f).toInt(), (Color.green(base) * .42f).toInt(), (Color.blue(base) * .46f).toInt())
        paint.shader = RadialGradient(x - r * .42f, y - r * .5f, r * 1.7f,
            intArrayOf(0xfffff7e5.toInt(), blend(base, 0xffffffff.toInt(), .22f), base, dark),
            floatArrayOf(0f, .18f, .53f, 1f), Shader.TileMode.CLAMP)
        c.drawCircle(x, y, r, paint); paint.shader = null
        paint.style = Paint.Style.STROKE; paint.strokeWidth = max(1f, r * .045f)
        paint.color = 0x667fffff
        c.drawCircle(x, y, r * .96f, paint); paint.style = Paint.Style.FILL
        paint.shader = LinearGradient(x - r * .7f, y - r * .75f, x - r * .1f, y - r * .25f,
            intArrayOf(0xeeffffff.toInt(), 0x99ffffff.toInt(), 0x00ffffff),
            null, Shader.TileMode.CLAMP)
        c.drawOval(x - r * .62f, y - r * .7f, x - r * .12f, y - r * .35f, paint)
        paint.shader = null
        paint.color = 0x99ffffff.toInt()
        c.drawCircle(x + r * .43f, y + r * .38f, max(1.6f, r * .095f), paint)
        paint.color = 0x55ffffff
        c.drawCircle(x - r * .34f, y + r * .28f, max(1f, r * .05f), paint)
        if ((seed + frame / 22) % 5 == 0) {
            paint.color = 0x99fff4ce.toInt()
            c.drawCircle(x - r * .45f, y - r * .48f, max(1f, r * .045f), paint)
        }
    }

    private fun blend(a: Int, b: Int, amount: Float): Int {
        val t = amount.coerceIn(0f, 1f)
        return Color.rgb(
            (Color.red(a) * (1f - t) + Color.red(b) * t).toInt(),
            (Color.green(a) * (1f - t) + Color.green(b) * t).toInt(),
            (Color.blue(a) * (1f - t) + Color.blue(b) * t).toInt()
        )
    }

    private fun drawAmbientEffects(c: Canvas) {
        val iterator = sparks.iterator()
        while (iterator.hasNext()) {
            val p = iterator.next()
            p.x += p.vx; p.y += p.vy; p.vy -= .035f; p.life -= .018f
            if (p.life <= 0f) { iterator.remove(); continue }
            paint.color = (p.life.coerceIn(0f, 1f) * 210).toInt().shl(24) or (p.color and 0x00ffffff)
            paint.setShadowLayer(8f, 0f, 0f, p.color)
            c.drawCircle(p.x, p.y, p.size * p.life, paint)
            paint.clearShadowLayer()
        }
    }

    private fun burst(x: Float, y: Float, color: Int, count: Int = 22) {
        repeat(count) { i ->
            val angle = (Math.PI * 2.0 * i / count) + random.nextDouble(-.18, .18)
            val speed = 1.2f + random.nextFloat() * 3.8f
            sparks.add(Spark(x, y, cos(angle).toFloat() * speed, sin(angle).toFloat() * speed, .8f + random.nextFloat() * .2f, color, 2f + random.nextFloat() * 4f))
        }
    }

    private fun drawToolbar(c: Canvas) {
        val y = height - dp(126f)
        val deck = RectF(dp(8f), y - dp(17f), width - dp(8f), height - dp(7f))
        paint.shader = LinearGradient(0f, deck.top, 0f, deck.bottom, intArrayOf(0x00300e12, 0x88300f15.toInt(), 0xdd16080d.toInt()), null, Shader.TileMode.CLAMP)
        c.drawRoundRect(deck, dp(18f), dp(18f), paint); paint.shader = null
        paint.style = Paint.Style.STROKE; paint.strokeWidth = dp(1f); paint.color = 0x55e5ad77
        c.drawRoundRect(RectF(deck.left + dp(3f), deck.top + dp(3f), deck.right - dp(3f), deck.bottom - dp(3f)), dp(15f), dp(15f), paint)
        paint.style = Paint.Style.FILL
        val labels = listOf("↶  تراجع", "✦  تلميح", "⟳  إعادة", if (muted) "♪  الصوت" else "♫  كتم")
        for (i in 0..3) {
            val left = width * (.025f + i * .247f)
            drawButton(c, labels[i], RectF(left, y, left + width * .225f, y + dp(58f)))
        }
        text(c, if (won) "أحسنت! اضغط للمتابعة" else hint.ifEmpty { "اختر أنبوباً ثم أنبوباً آخر" },
            width * .5f, height - dp(30f), dp(14f), 0xffffdfb7.toInt(), false)
    }

    private fun drawHome(c: Canvas) {
        text(c, "فرز الكرات الملونة", width * .5f, height * .35f, 34f, 0xffffe5b3.toInt())
        text(c, "اختبر ذكاءك ورتّب الألوان", width * .5f, height * .42f, 18f, 0xffffd2a2.toInt(), false)
        drawButton(c, "ابدأ اللعب", RectF(width * .2f, height * .54f, width * .8f, height * .63f), true)
    }

    private fun drawLevelMap(c: Canvas) {
        text(c, "خريطة المراحل", width * .5f, 72f, 29f, 0xffffe2ad.toInt())
        for (i in 0..9) {
            val x = width * .08f + (i % 2) * width * .47f
            val y = 115f + (i / 2) * ((height - 170f) / 5f)
            val open = i <= prefs.getInt("open", 0)
            drawButton(c, if (open) "المرحلة " + (i + 1) + "  ★".repeat(prefs.getInt("star" + i, 0)) else "🔒  " + (i + 1),
                RectF(x, y, x + width * .39f, y + 61f))
        }
    }

    private fun drawWinOverlay(c: Canvas) {
        paint.color = 0x990b0507.toInt()
        c.drawRect(0f, height * .32f, width.toFloat(), height * .68f, paint)
        text(c, "رائع! اكتملت المرحلة", width * .5f, height * .44f, 27f, 0xffffe8b0.toInt())
        text(c, "★  ★  ★", width * .5f, height * .51f, 34f, 0xffffc44d.toInt())
        text(c, "اضغط للانتقال إلى المرحلة التالية", width * .5f, height * .57f, 15f, 0xffffe0bd.toInt(), false)
    }

    override fun onTouchEvent(event: MotionEvent): Boolean {
        if (event.action != MotionEvent.ACTION_UP) return true
        val x = event.x
        val y = event.y
        if (page == 0) { page = 1; invalidate(); return true }
        if (page == 1) {
            for (i in 0..9) {
                val l = width * .08f + (i % 2) * width * .47f
                val t = 115f + (i / 2) * ((height - 170f) / 5f)
                if (x in l..(l + width * .39f) && y in t..(t + 61f) && i <= prefs.getInt("open", 0)) {
                    start(i); return true
                }
            }
            return true
        }
        if (won) {
            if (level < 9) start(level + 1) else page = 1
            invalidate(); return true
        }
        val toolbarY = height - dp(126f)
        if (y >= toolbarY) {
            when {
                x < width * .25f -> if (history.isNotEmpty()) {
                    val move = history.removeAt(history.lastIndex)
                    tubes[move.second].removeAt(tubes[move.second].lastIndex)
                    tubes[move.first].add(move.third)
                    moves = max(0, moves - 1)
                }
                x < width * .5f -> hint = "انقل الكرة إلى أنبوب فارغ أو فوق لون مطابق"
                x < width * .75f -> start(level)
                else -> { muted = !muted; audio.setMuted(muted) }
            }
            invalidate(); return true
        }
        val rects = tubeRects()
        for (i in tubes.indices) {
            if (rects[i].contains(x, y)) {
                if (selected < 0) {
                    if (tubes[i].isNotEmpty()) selected = i
                } else {
                    val from = selected
                    val cap = specs[level].second
                    if (from != i && tubes[from].isNotEmpty() && tubes[i].size < cap &&
                        (tubes[i].isEmpty() || tubes[i].last() == tubes[from].last())) {
                        val sourceRect = rects[from]
                        val targetRect = rects[i]
                        val capNow = specs[level].second
                        val radiusNow = min(sourceRect.width() * .34f, (sourceRect.height() - sourceRect.width() * .52f) / (capNow * 2.12f))
                        val sourceY = sourceRect.bottom - sourceRect.width() * .22f - radiusNow - (tubes[from].lastIndex) * (radiusNow * 2f + sourceRect.width() * .035f)
                        val targetY = targetRect.bottom - targetRect.width() * .22f - radiusNow - tubes[i].size * (radiusNow * 2f + targetRect.width() * .035f)
                        val ball = tubes[from].removeAt(tubes[from].lastIndex)
                        ballFlight = BallFlight(ball, i, sourceRect.centerX(), sourceY, targetRect.centerX(), targetY)
                        tubes[i].add(ball)
                        if (tubes[i].size == cap && tubes[i].all { it == ball }) burst(rects[i].centerX(), rects[i].centerY(), palette[ball], 30)
                        history.add(Triple(from, i, ball))
                        moves++
                        audio.click()
                        checkWin()
                    } else if (from == i) {
                        selected = -1
                        invalidate()
                        return true
                    }
                    selected = -1
                }
                invalidate(); return true
            }
        }
        selected = -1
        invalidate()
        return true
    }
}
