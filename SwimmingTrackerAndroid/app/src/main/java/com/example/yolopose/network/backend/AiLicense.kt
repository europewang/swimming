package com.example.yolopose.network.backend

import android.content.Context
import android.os.SystemClock
import android.security.keystore.KeyGenParameterSpec
import android.security.keystore.KeyProperties
import android.util.Base64
import com.example.yolopose.network.BackendConfig
import org.json.JSONObject
import java.net.HttpURLConnection
import java.net.URL
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.security.*
import java.security.spec.MGF1ParameterSpec
import java.security.spec.X509EncodedKeySpec
import javax.crypto.Cipher
import javax.crypto.spec.GCMParameterSpec
import javax.crypto.spec.OAEPParameterSpec
import javax.crypto.spec.PSource
import javax.crypto.spec.SecretKeySpec

internal class AiLicense(
    context:Context,
    val sn:String,
    private val linkKey:String,
    private val local:(String)->HttpURLConnection
) {
    @Volatile private var sid=""
    private val assets=context.assets
    private val auth=AuthRepository(context)
    private val client=SimpleBackendClient(context)
    private val token=checkNotNull(auth.token())
    private val issuer by lazy {
        val der=assets.open("models/issuer.der").use { it.readBytes() }
        KeyFactory.getInstance("EC").generatePublic(X509EncodedKeySpec(der))
    }
    private val digest by lazy {
        val md=MessageDigest.getInstance("SHA-256")
        assets.open("models/swim.enc").use { input ->
            val buf=ByteArray(65536)
            while(true) {
                val n=input.read(buf)
                if(n<0) break
                md.update(buf,0,n)
            }
        }
        md.digest().hex()
    }
    private fun ByteArray.hex()=joinToString(""){"%02x".format(it)}
    private fun sha(data:ByteArray)=MessageDigest.getInstance("SHA-256").digest(data).hex()
    private fun signed(value:String, hex:String) {
        val signature=hex.chunked(2).map{it.toInt(16).toByte()}.toByteArray()
        val verifier=Signature.getInstance("SHA256withECDSA")
        verifier.initVerify(issuer)
        verifier.update(value.toByteArray())
        check(verifier.verify(signature)){"服务器签名无效"}
    }
    private fun phone():KeyStore.PrivateKeyEntry {
        val store=KeyStore.getInstance("AndroidKeyStore").apply {load(null)}
        val alias="swim.install.v1"
        if(!store.containsAlias(alias)){
            val gen=KeyPairGenerator.getInstance("RSA","AndroidKeyStore")
            gen.initialize(KeyGenParameterSpec.Builder(alias,KeyProperties.PURPOSE_DECRYPT or KeyProperties.PURPOSE_SIGN)
                .setKeySize(2048).setDigests(KeyProperties.DIGEST_SHA256,KeyProperties.DIGEST_SHA1)
                .setSignaturePaddings(KeyProperties.SIGNATURE_PADDING_RSA_PKCS1)
                .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_RSA_OAEP).build())
            gen.generateKeyPair()
        }
        return store.getEntry(alias,null) as KeyStore.PrivateKeyEntry
    }
    private fun call(op:String,body:JSONObject):JSONObject {
        check(token==auth.token()){"账号已变更"}
        val response=client.post("/api/v1/licenses/"+op,body,token)
        check(response.code==0){response.message}
        return checkNotNull(response.data)
    }
    private fun onBoard(path:String, body:String?=null):String {
        val c=local(path)
        try {
            c.connectTimeout=1800
            c.readTimeout=4000
            c.instanceFollowRedirects=false
            if(body!=null){
                c.setRequestProperty("Content-Type","text/plain; charset=utf-8")
                c.doOutput=true
                c.setFixedLengthStreamingMode(body.toByteArray().size)
                c.outputStream.use{it.write(body.toByteArray())}
            }
            if (c.responseCode==403) error("小车正在使用中或授权已失效")
            check(c.responseCode==200 && c.contentLength in 1..512){"设备未登记或签发方不匹配"}
            val data=ByteArray(c.contentLength)
            java.io.DataInputStream(c.inputStream).use{it.readFully(data)}
            return String(data,Charsets.UTF_8)
        } finally { c.disconnect() }
    }

    data class Result(val deadline:Long,val model:ByteBuffer?)
    fun issue(first:Boolean):Result {
        val url=URL(BackendConfig.baseUrl)
        check(url.protocol=="https" || url.host=="127.0.0.1"){"AI 需要 HTTPS 服务，请联系管理员"}
        val state=JSONObject(onBoard("/identity"))
        check(state.getString("code")==sn){"当前小车编号不匹配"}
        check(!state.optBoolean("busy")){"小车正在使用中"}
        val salt=state.optString("salt")
        check(salt.matches(Regex("[0-9a-f]{32}"))){"请先升级小车固件"}
        val session=sha((salt+linkKey).toByteArray()).take(32)
        if(first) sid=session else check(sid==session){"小车会话已释放"}
        val entry=phone()
        val public=entry.certificate.publicKey.encoded
        val body=JSONObject().put("sid",sid).put("model",digest).put("sn",sn)
            .put("public",Base64.encodeToString(public,Base64.NO_WRAP))
        val ticket=call("challenge",body)
        val msg=ticket.getString("message")
        val serverSig=ticket.getString("signature")
        signed(msg,serverSig)
        val parts=msg.split('|')
        val uid=contextUid()
        check(parts.size==8 && parts.take(6)==listOf("swim1",sn,uid,sha(public),sid,digest))
        val ttl=parts.last().toLong()-System.currentTimeMillis()/1000
        check(ttl in 1..90){"请检查手机时间"}
        val mobile=Signature.getInstance("SHA256withRSA").run {
            initSign(entry.privateKey)
            update(msg.toByteArray())
            Base64.encodeToString(sign(),Base64.NO_WRAP)
        }
        val proof=onBoard("/proof",msg+"\n"+serverSig)
        body.put("nonce",parts[6]).put("mobile",mobile).put("board",proof)
        val reply=try {call("issue",body)} catch(e:java.io.IOException){call("issue",body)}
        val wrapped=Base64.decode(reply.getString("wrapped"),Base64.DEFAULT)
        val expiry=reply.getLong("expires")
        val receipt="grant1|"+sha(msg.toByteArray())+"|"+expiry+"|"+sha(wrapped)
        val signature=reply.getString("signature")
        signed(receipt,signature)
        val remaining=expiry*1000-System.currentTimeMillis()
        check(remaining in 1..330000){"授权已过期"}
        val deadline=SystemClock.elapsedRealtime()+minOf(remaining,300000L)
        val claim=receipt+"\n"+signature
        try { onBoard("/lease",claim) } catch(e:java.io.IOException) { onBoard("/lease",claim) }
        if(!first)return Result(deadline,null)
        val rsa=Cipher.getInstance("RSA/ECB/OAEPPadding")
        rsa.init(Cipher.DECRYPT_MODE,entry.privateKey,OAEPParameterSpec("SHA-256","MGF1",
            MGF1ParameterSpec.SHA1,PSource.PSpecified.DEFAULT))
        val key=rsa.doFinal(wrapped)
        try {
            val blob=assets.open("models/swim.enc").use{it.readBytes()}
            val aes=Cipher.getInstance("AES/GCM/NoPadding")
            aes.init(Cipher.DECRYPT_MODE,SecretKeySpec(key,"AES"),GCMParameterSpec(128,blob,0,12))
            aes.updateAAD("swim-v2:320:hip".toByteArray())
            val plain=aes.doFinal(blob,12,blob.size-12)
            try {
                val model=ByteBuffer.allocateDirect(plain.size).order(ByteOrder.nativeOrder())
                model.put(plain).rewind()
                return Result(deadline,model)
            } finally {plain.fill(0)}
        } finally {key.fill(0)}
    }
    private val prefs=context.getSharedPreferences("backend_auth",Context.MODE_PRIVATE)
    private fun contextUid()=prefs.getLong("user_id",-1).toString()
    fun beat() { check(onBoard("/lease","beat")=="OK") }

    fun releaseBoard() { runCatching { onBoard("/lease","end") } }

    fun end() {
        if(sid.isEmpty()) return
        repeat(2) {
            if(runCatching { call("end",JSONObject().put("sid",sid)) }.isSuccess) return
        }
    }
}
