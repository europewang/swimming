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

import android.app.Dialog
import android.os.Build
import android.provider.MediaStore.Video.Media
import android.util.Size
import androidx.recyclerview.widget.GridLayoutManager
import androidx.recyclerview.widget.RecyclerView
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

internal fun AppCompatActivity.playVideo(uri:Uri) {
    val dialog=Dialog(this,android.R.style.Theme_Material_NoActionBar_Fullscreen)
    val video=VideoView(this)
    val controls=MediaController(this)
    val frame=FrameLayout(this).apply {
        setBackgroundColor(BLACK)
        place(video)
        place(iconButton("关闭",0x77000000,WHITE){dialog.dismiss()},44.dp,44.dp,Gravity.TOP or Gravity.START,16,24)
    }
    dialog.setContentView(frame)
    dialog.setOnDismissListener { controls.hide();video.stopPlayback() }
    dialog.show()
    video.setMediaController(controls)
    video.setOnErrorListener { _,_,_-> dialog.dismiss();info("无法播放","请检查视频是否仍保存在手机上。");true }
    video.setOnCompletionListener { controls.show(0) }
    video.setVideoURI(uri)
    video.start()
}

internal class Album(private val host:AppCompatActivity) {
    private data class Entry(val text:String,val uri:Uri?=null)
    private val entries=mutableListOf<Entry>()
    private var query:Job?=null
    private val resolver=host.contentResolver
    private val status=host.label("",15,WHITE).apply {gravity=Gravity.CENTER}
    private val grid=RecyclerView(host).apply {
        layoutManager=GridLayoutManager(host,3).apply {
            spanSizeLookup=object:GridLayoutManager.SpanSizeLookup(){
                override fun getSpanSize(position:Int)=if(entries[position].uri==null)3 else 1
            }
        }
        adapter=Clips()
    }
    val view=host.stack().apply {
        setBackgroundColor(BLACK)
        put(host.label("相册",29,WHITE,true),h=78.dp,side=20)
        put(status)
        put(grid,FULL,0,1f)
    }
    fun refresh() {
        query?.cancel()
        query=host.lifecycleScope.launch {
            val result=withContext(Dispatchers.IO){runCatching{load()}}
            entries.clear()
            entries.addAll(result.getOrDefault(emptyList()))
            grid.adapter?.notifyDataSetChanged()
            status.text=when {
                result.isFailure -> "暂时无法读取录像，轻点重试"
                entries.isEmpty() -> "还没有录像\n\n用中间的相机拍下第一段泳姿"
                else -> ""
            }
            status.visibility=if(entries.isEmpty())View.VISIBLE else View.GONE
            status.pad(12,80)
            status.action { refresh() }
        }
    }
    private fun load():List<Entry> {
        val rows=mutableListOf<Entry>()
        val date=SimpleDateFormat("yyyy年M月d日",Locale.CHINA)
        var last=""
        val where=if(Build.VERSION.SDK_INT>=29) " AND relative_path='Movies/SwimmingTool/' AND is_pending=0" else ""
        val columns=arrayOf(Media._ID,Media.DATE_ADDED,Media.DURATION)
        resolver.query(Media.EXTERNAL_CONTENT_URI,columns,"_display_name GLOB 'swimming_phone_record_*.mp4'"+where,null,"date_added DESC")?.use {
            while(it.moveToNext()){
                val day=date.format(Date(it.getLong(1)*1000))
                if(day!=last){rows.add(Entry(day));last=day}
                val seconds=it.getLong(2)/1000
                rows.add(Entry("%02d:%02d".format(seconds/60,seconds%60),
                    ContentUris.withAppendedId(Media.EXTERNAL_CONTENT_URI,it.getLong(0))))
            }
        }
        return rows
    }
    private fun options(uri:Uri) {
        MaterialAlertDialogBuilder(host).setItems(arrayOf("播放","分享","删除")){_,i->
            when(i){
                0 -> host.playVideo(uri)
                1 -> host.startActivity(Intent.createChooser(Intent(Intent.ACTION_SEND).apply {
                    type="video/mp4";putExtra(Intent.EXTRA_STREAM,uri);addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
                },"分享录像"))
                else -> MaterialAlertDialogBuilder(host).setMessage("从手机删除这段录像？删除后无法恢复。")
                    .setNegativeButton("取消",null).setPositiveButton("删除"){_,_->
                        host.lifecycleScope.launch {
                            val count=withContext(Dispatchers.IO){runCatching{resolver.delete(uri,null,null)}.getOrDefault(0)}
                            if(count==0)host.info("删除失败","请在系统相册中检查这段录像。")
                            refresh()
                        }
                    }.show()
            }
        }.show()
    }
    private inner class Tile(val box:FrameLayout):RecyclerView.ViewHolder(box){
        val photo=ImageView(host).apply{scaleType=ImageView.ScaleType.CENTER_CROP}
        val label=host.label("",13,WHITE,true)
        var job:Job?=null
        init {box.place(photo);box.place(label,AUTO,AUTO,Gravity.BOTTOM or Gravity.START,9,8)}
    }
    private inner class Clips:RecyclerView.Adapter<Tile>() {
        override fun getItemCount()=entries.size
        override fun onCreateViewHolder(parent:ViewGroup,type:Int)=Tile(FrameLayout(host))
        override fun onViewRecycled(holder:Tile){holder.job?.cancel()}
        override fun onBindViewHolder(holder:Tile,position:Int) {
            val entry=entries[position]
            val uri=entry.uri
            holder.job?.cancel()
            holder.label.text=entry.text
            holder.photo.setImageDrawable(null)
            holder.box.layoutParams=RecyclerView.LayoutParams(FULL,if(uri==null)52.dp else grid.width/3)
                .apply{setMargins(2,2,2,2)}
            holder.box.setOnLongClickListener(null)
            holder.box.setOnClickListener(null)
            holder.box.setBackgroundColor(if(uri==null)BLACK else ink)
            if(uri==null)return
            holder.label.setShadowLayer(5f,0f,1f,BLACK)
            holder.box.setOnClickListener { host.playVideo(uri) }
            holder.box.setOnLongClickListener { options(uri);true }
            holder.job=host.lifecycleScope.launch {
                holder.photo.setImageBitmap(withContext(Dispatchers.IO){
                    runCatching {
                        if(Build.VERSION.SDK_INT>=29) resolver.loadThumbnail(uri,Size(360,360),null)
                        else android.provider.MediaStore.Video.Thumbnails.getThumbnail(resolver,ContentUris.parseId(uri),1,null)
                    }.getOrNull()
                })
            }
        }
    }
}
