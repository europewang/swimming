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

import androidx.viewpager.widget.PagerAdapter
import androidx.viewpager.widget.ViewPager

internal class Discovery(private val host:AppCompatActivity) {
    private data class Story(val id:Int,val title:String,val subtitle:String)
    private val stories=listOf(
        Story(0,"入水，跟上每一划","水下视角  ·  智能跟拍"),
        Story(11,"冲刺的瞬间","水面视角  ·  泳道实拍"),
        Story(18,"看清每一次伸展","侧面视角  ·  动作回看"),
        Story(5,"转身与蹬壁","泳池训练"),
        Story(6,"自由泳侧拍","水上跟拍"),
        Story(14,"水下滑行","水下训练")
    )
    private val body=host.stack()
    private var store=false
    private var category=0
    val brand=host.stack(true).apply {
        put(Glyph(host,"水波",WHITE),26.dp,26.dp)
        put(host.label("  SWIM",15,WHITE,true),AUTO)
    }
    val view=ScrollView(host).apply {
        isVerticalScrollBarEnabled=false
        setBackgroundColor(BLACK)
        addView(body)
    }
    init { render() }
    private fun resource(name:String)=host.resources.getIdentifier(name,"raw",host.packageName)
    private fun play(item:Story) {
        val raw=resource("clip"+item.id)
        if(raw!=0) host.playVideo(Uri.parse("android.resource://"+host.packageName+"/"+raw))
        else host.info(item.title,"示例影片仅在体验版提供。")
    }
    private fun card(item:Story,hero:Boolean=false,shop:Boolean=false)=with(host) {
        FrameLayout(host).apply {
            background=round(0xff15415d.toInt(),19)
            clipToOutline=true
            place(ImageView(host).apply {
                scaleType=ImageView.ScaleType.CENTER_CROP
                setImageResource(resource("cover"+item.id))
            })
            place(View(host).apply {
                background=GradientDrawable(GradientDrawable.Orientation.TOP_BOTTOM,
                    intArrayOf(0x26000000,0x04000000,0xcf000000.toInt()))
            })
            place(label(if(shop)"即将推出" else "▶  示例",11,WHITE,true).apply {
                pad(10,5)
                background=round(0x68000000,18)
            },AUTO,AUTO,Gravity.TOP or Gravity.END,13,13)
            place(stack().apply {
                put(label(if(shop)"智能游泳跟拍器" else item.title,if(hero)24 else 18,WHITE,true))
                put(label(if(shop)"设备与配件  ·  敬请期待" else item.subtitle,13,0xeaffffff.toInt()),top=5)
            },FULL,AUTO,Gravity.BOTTOM,if(hero)20 else 15,if(hero)26 else 15)
            action { if(shop) info("智能游泳跟拍器","设备和配件尚未开售。") else play(item) }
        }
    }
    private fun carousel()=with(host) {
        val dots=stack(true)
        val pages=ViewPager(host).apply {
            clipToPadding=false
            setPadding(19.dp,0,19.dp,0)
            pageMargin=10.dp
            adapter=object:PagerAdapter() {
                override fun getCount()=3
                override fun isViewFromObject(view:View,obj:Any)=view===obj
                override fun instantiateItem(container:ViewGroup,position:Int):Any =
                    card(stories[position],true).also {container.addView(it)}
                override fun destroyItem(container:ViewGroup,position:Int,obj:Any) { container.removeView(obj as View) }
            }
            addOnPageChangeListener(object:ViewPager.SimpleOnPageChangeListener() {
                override fun onPageSelected(position:Int) {
                    for(i in 0..2) dots.getChildAt(i)?.alpha=if(i==position)1f else .38f
                }
            })
        }
        repeat(3) { dots.put(View(host).apply {background=round(WHITE);alpha=if(it==0)1f else .38f},6.dp,6.dp,side=3) }
        FrameLayout(host).apply {
            place(pages)
            place(dots,AUTO,AUTO,Gravity.BOTTOM or Gravity.CENTER_HORIZONTAL,0,10)
        }
    }
    private fun render():Unit=with(host) {
        body.removeAllViews()
        (brand.parent as? ViewGroup)?.removeView(brand)
        body.put(stack(true).apply {
            listOf("发现","商城").forEachIndexed { i,title ->
                val active=(i==1)==store
                put(stack().apply {
                    gravity=Gravity.CENTER_HORIZONTAL
                    put(label(title,25,if(active) WHITE else faint,true),AUTO)
                    put(View(host).apply{background=round(if(active)WHITE else 0)},19.dp,3.dp,top=8)
                    action { if(!active){store=!store;render();view.scrollTo(0,0)} }
                },AUTO)
                put(Space(host),20.dp,1)
            }
            put(Space(host),0,1,1f)
            put(brand,AUTO)
        },h=82.dp,side=20)
        if(store) {
            body.put(card(stories[2],true,true),h=235.dp,side=19)
            body.put(label("探索配件",21,WHITE,true),side=20,top=25)
            listOf("泳道固定组件","相机防护套件").forEach { name ->
                body.put(label(name+"     ·     即将推出",16,WHITE).apply {
                    background=round(ink);pad(20,25)
                },side=19,top=14)
            }
            return@with
        }
        body.put(carousel(),h=214.dp)
        val content=stack()
        val chips=stack(true).apply { pad(15,0) }
        fun filter(index:Int) {
            category=index
            content.removeAllViews()
            for(i in 0 until chips.childCount) {
                val item=chips.getChildAt(i) as TextView
                item.background=round(if(i==index)WHITE else BLACK,25).apply {setStroke(1.dp,if(i==index)WHITE else 0xff36363b.toInt())}
                item.setTextColor(if(i==index)BLACK else WHITE)
            }
            val items=when(index){
                1 -> listOf(0,2,3,5)
                2 -> listOf(4,1)
                else -> listOf(2,4,3,5,0,1)
            }
            content.put(label(listOf("精选跟拍","水下视角","水面视角")[index],21,WHITE,true),side=20,top=22)
            items.chunked(2).forEach { pair ->
                content.put(stack(true).apply {
                    pair.forEach { put(card(stories[it]),0,164.dp,1f,side=5) }
                },side=14,top=13)
            }
        }
        listOf("全部","水下","水面").forEachIndexed { i,title ->
            chips.put(pill(title,ink,WHITE){ filter(i) },AUTO,38.dp,side=4)
        }
        body.put(chips,top=20)
        body.put(label("新手学堂",21,WHITE,true),side=20,top=23)
        body.put(card(stories[3]).apply {
            place(label("从连接到锁定  ›",13,BLACK,true).apply{
                background=round(WHITE);pad(12,8)
            },AUTO,AUTO,Gravity.END or Gravity.BOTTOM,14,16)
            action {
                MaterialAlertDialogBuilder(host).setTitle("第一次跟拍")
                    .setMessage("1   打开小车电源，轻点底部相机并确认 Wi-Fi 连接。\n\n2   进入画面，露出腰胯与泳衣。多人时轻点目标框，等待 5 秒采样。\n\n3   绿环出现后检查跟随位置，轻点录制。")
                    .setPositiveButton("播放示例"){_,_->play(stories[3])}.setNegativeButton("关闭",null).show()
            }
        },h=182.dp,side=19,top=12)
        body.put(content)
        body.setPadding(0,0,0,30.dp)
        filter(category)
    }
}
