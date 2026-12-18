package com.example.yolopose.ml

internal fun PoseResult.iou(other: PoseResult): Float {
    val a = boundingBox
    val b = other.boundingBox
    val width = (minOf(a[2], b[2]) - maxOf(a[0], b[0])).coerceAtLeast(0f)
    val height = (minOf(a[3], b[3]) - maxOf(a[1], b[1])).coerceAtLeast(0f)
    val intersection = width * height
    val total = (a[2]-a[0])*(a[3]-a[1]) + (b[2]-b[0])*(b[3]-b[1])
    return intersection / (total - intersection).coerceAtLeast(0.001f)
}

/** Main-thread session state. Never update the enrolled colours from later detections. */
class SwimTarget {
    enum class Phase { ENROLL, PICK, WAIT_HIP, LOCKED, SEARCH, LOST }

    var phase = Phase.ENROLL
        private set
    var remaining = 5
        private set
    var focus: Pair<Float, Float>? = null
        private set
    var colorScore = 0f
        private set
    private var started = -1L
    private var lastSeen = -1L
    private var firstSample = -1L
    private var last: PoseResult? = null
    private var candidates = emptyList<SwimAppearance>()
    private var id = 0
    private var samples = 0
    private var hips = 0
    private var lastHip = -1L
    private var confirming: PoseResult? = null
    private var confirmations = 0
    private var confirmedAt = -1L
    private val body = FloatArray(16)
    private val waist = FloatArray(16)

    fun reset() {
        candidates = emptyList()
        phase = Phase.ENROLL
        started = -1L
        remaining = 5
        clearIdentity()
    }

    fun interrupt() {
        val wasTracking = phase == Phase.LOCKED || phase == Phase.SEARCH || phase == Phase.LOST || phase == Phase.PICK
        reset()
        if (wasTracking) phase = Phase.LOST
    }

    fun pauseForFrames() {
        if (phase != Phase.LOCKED && phase != Phase.SEARCH) {
            interrupt()
            return
        }
        phase = Phase.SEARCH
        candidates = emptyList()
        focus = null
        confirming = null
        confirmations = 0
    }

    private fun clearIdentity() {
        confirming = null
        confirmations = 0
        last = null
        firstSample = -1L
        lastSeen = -1L
        samples = 0
        hips = 0
        lastHip = -1L
        body.fill(0f)
        waist.fill(0f)
        colorScore = 0f
        focus = null
    }

    fun select(x: Float, y: Float, now: Long): Boolean {
        val hit = candidates.filter {
            val b = it.pose.boundingBox
            x in b[0]..b[2] && y in b[1]..b[3]
        }.minByOrNull {
            val b = it.pose.boundingBox
            val dx = (b[0]+b[2])*0.5f-x
            val dy = (b[1]+b[3])*0.5f-y
            dx*dx + dy*dy
        } ?: return false
        reset()
        started = now
        collect(hit, now)
        return true
    }

    private fun collect(c: SwimAppearance, now: Long) {
        if (samples == 0) firstSample = now
        samples++
        for (i in body.indices) body[i] += (c.body[i]-body[i])/samples
        c.waist?.let { histogram ->
            hips++
            lastHip = now
            for (i in waist.indices) waist[i] += (histogram[i]-waist[i])/hips
        }
        last = c.pose
        lastSeen = now
    }

    private fun similarity(c: SwimAppearance): Float {
        fun overlap(a: FloatArray, b: FloatArray): Float {
            var sum = 0f
            for (i in a.indices) sum += minOf(a[i], b[i])
            return sum
        }
        val torso = overlap(c.body, body)
        return if (hips > 0 && c.waist != null) {
            0.6f*torso + 0.4f*overlap(c.waist, waist)
        } else torso
    }

    // Distance is expressed in box widths/heights, independent of image resolution.
    private fun associate(previous: PoseResult, recovering: Boolean): SwimAppearance? {
        val a = previous.boundingBox
        val ranked = candidates.mapNotNull { c ->
            val b = c.pose.boundingBox
            val w = (a[2]-a[0]).coerceAtLeast(1f)
            val h = (a[3]-a[1]).coerceAtLeast(1f)
            val dx = (b[0]+b[2]-a[0]-a[2]) / (2*w)
            val dy = (b[1]+b[3]-a[1]-a[3]) / (2*h)
            val distance = kotlin.math.sqrt(dx*dx + dy*dy)
            val scale = (b[2]-b[0])*(b[3]-b[1]) / (w*h)
            val overlap = previous.iou(c.pose)
            val color = similarity(c)
            if (scale !in 0.28f..3.5f) return@mapNotNull null
            if (recovering) {
                if (distance > 1.65f || color < 0.68f || c.pose.confidence < 0.45f)
                    return@mapNotNull null
            } else {
                if (color < 0.42f || (overlap < 0.10f && (distance > 1.1f || color < 0.70f)))
                    return@mapNotNull null
            }
            val proximity = (1f - distance/1.7f).coerceAtLeast(0f)
            val score = 0.52f*color + 0.20f*overlap + 0.16f*proximity + 0.12f*c.pose.confidence
            c to score
        }.sortedByDescending { it.second }
        val best = ranked.firstOrNull() ?: return null
        if (best.second < 0.47f || best.second - (ranked.getOrNull(1)?.second ?: 0f) < 0.09f) return null
        return best.first
    }

    private fun center(pose: PoseResult): Pair<Float, Float> {
        val b = pose.boundingBox
        val hip = pose.visibleHip()
        val weight = if (hip == null) 0f else 0.45f * hip.confidence.coerceIn(0f, 1f)
        fun axis(i: Int, hipPos: Float?, old: Float?): Float {
            val mid = (b[i]+b[i+2])*0.5f
            val offset = (b[i+2]-b[i])*0.15f
            val raw = mid + ((hipPos ?: mid)-mid)*weight
            val smooth = if (old == null) raw else old*0.35f + raw*0.65f
            return smooth.coerceIn(mid-offset, mid+offset)
        }
        return axis(0, hip?.x, focus?.first) to axis(1, hip?.y, focus?.second)
    }

    fun update(input: List<SwimAppearance>, now: Long): TrackedPerson {
        candidates = input
        if (started < 0) started = now
        remaining = ((5000L - (now-started) + 999L)/1000L).coerceIn(0,5).toInt()
        val tracking = phase == Phase.LOCKED || phase == Phase.SEARCH
        val recovering = tracking && now-lastSeen >= 800L
        val timeout = if (tracking) 5000L else 1200L
        if (last != null && now-lastSeen > timeout) {
            clearIdentity()
            phase = if (tracking) Phase.LOST else Phase.PICK
        }
        if (phase == Phase.LOST || phase == Phase.PICK) return result(null)
        val prev = last
        if (prev == null && input.size > 1) {
            phase = Phase.PICK
            return result(null)
        }
        val candidate = if (prev == null) input.singleOrNull()?.takeIf { it.pose.confidence >= 0.4f }
            else associate(prev, recovering)
        if (candidate == null) {
            focus = null
            confirmations = 0
            confirming = null
            if (tracking) phase = Phase.SEARCH
            return result(null)
        }
        if (recovering) {
            val prior = confirming
            confirmations = if (prior != null && now-confirmedAt <= 550L &&
                prior.iou(candidate.pose) >= 0.25f) confirmations + 1 else 1
            confirming = candidate.pose
            confirmedAt = now
            if (confirmations < 3) {
                phase = Phase.SEARCH
                focus = null
                return result(null)
            }
        }
        confirmations = 0
        confirming = null
        if (!tracking) {
            collect(candidate, now)
            val needsHip = hips < 3 || now-lastHip > 2000L
            if (remaining > 0 || samples < 6 || now-firstSample < 1000L || needsHip) {
                phase = if (remaining == 0 && needsHip) Phase.WAIT_HIP else Phase.ENROLL
                return result(candidate)
            }
            id++
        }
        phase = Phase.LOCKED
        lastSeen = now
        last = candidate.pose
        colorScore = similarity(candidate).coerceIn(0f,1f)
        focus = center(candidate.pose)
        return result(candidate)
    }

    private fun result(c: SwimAppearance?): TrackedPerson {
        val locked = phase == Phase.LOCKED && c != null
        return TrackedPerson(
            poseResult = c?.pose,
            mode = if (locked) DetectionMode.FULL_BODY else if (c != null) DetectionMode.INITIALIZING else DetectionMode.LOST,
            trackId = id, trackingBox = if (locked) c?.pose?.boundingBox else null,
            confidence = c?.pose?.confidence ?: 0f, averageColor = c?.swatch,
            anchorColor = null, skinColor = null, swimwearColor = null, skinBox = null, swimwearBox = null,
            skinContour = null, swimwearContour = null, skinCells = null, swimwearCells = null, colorComboBox = null
        )
    }
}
