package com.example.colorsortarabic
import android.app.Activity
import android.os.Bundle
import android.graphics.*
import android.view.*
import android.content.Context
import android.content.pm.ActivityInfo
import android.media.ToneGenerator
import kotlin.math.*
import kotlin.random.Random
class MainActivity:Activity(){override fun onCreate(savedInstanceState:Bundle?){super.onCreate(savedInstanceState);requestedOrientation=ActivityInfo.SCREEN_ORIENTATION_PORTRAIT;window.decorView.systemUiVisibility=5894 or 1024 or 512;setContentView(SortView(this))}}
class SortView(ctx:Context):View(ctx){
 private val specs=listOf(3 to 4,4 to 4,5 to 4,6 to 4,7 to 4,8 to 4,8 to 5,9 to 5,10 to 5,12 to 5)
 private val palette=intArrayOf(0xffed5260.toInt(),0xff42a5f5.toInt(),0xffffc247.toInt(),0xff4bc78b.toInt(),0xffb47bea.toInt(),0xff27c4c9.toInt(),0xffff8848.toInt(),0xffec78b8.toInt(),0xff9ba9b8.toInt(),0xffb4d44a.toInt(),0xff92705e.toInt(),0xff7885dc.toInt())
 private val pref=ctx.getSharedPreferences("progress",0);private val tone=ToneGenerator(3,60);private val p=Paint(3)
 private var page=0;private var level=0;private var tubes= mutableListOf<MutableList<Int>>();private var selected=-1;private var moves=0;private var won=false;private var muted=false;private val history= mutableListOf<Triple<Int,Int,Int>>();private var hint=""
 init{setLayerType(View.LAYER_TYPE_SOFTWARE,null);start(0)}
 private fun start(n:Int){level=n;val (k,cap)=specs[n]
  // Deal a fully mixed, count-balanced board directly from a shuffled deck.
  // Two empty tubes are kept as buffers, so every generated board remains solvable.
  val rng=Random(812+n)
  var dealt:MutableList<MutableList<Int>>
  var attempts=0
  do{
   val deck=mutableListOf<Int>();repeat(k){color->repeat(cap){deck.add(color)}}
   deck.shuffle(rng)
   dealt=MutableList(k){i->deck.subList(i*cap,(i+1)*cap).toMutableList()}
   attempts++
  }while(attempts<200 && dealt.any{tube->tube.all{it==tube.first()}})
  tubes=dealt
  tubes.add(mutableListOf());tubes.add(mutableListOf())
  history.clear();moves=0;selected=-1;won=false;hint="";page=2;invalidate()
 }
 private fun tubeRects():List<RectF>{
  val n=tubes.size
  val cols=when { n<=6 -> 3; n<=8 -> 4; n<=12 -> 4; else -> 5 }
  val rows=ceil(n.toFloat()/cols).toInt()
  val top=height*.16f
  val bottom=height*.84f
  val areaH=bottom-top
  val gapX=width*.025f
  val cellW=(width-2*width*.045f-(cols-1)*gapX)/cols
  val gapY=min(26f,areaH*.055f)
  val tubeH=min(238f,(areaH-(rows-1)*gapY)/rows)
  val tubeW=min(cellW*.84f,tubeH*.52f)
  val usedH=rows*tubeH+(rows-1)*gapY
  val startY=top+(areaH-usedH)/2f
  return tubes.indices.map { i ->
   val row=i/cols; val col=i%cols
   val countInRow=min(cols,n-row*cols)
   val rowWidth=countInRow*cellW+(countInRow-1)*gapX
   val startX=(width-rowWidth)/2f
   val cx=startX+col*(cellW+gapX)+cellW/2f
   RectF(cx-tubeW/2f,startY+row*(tubeH+gapY),cx+tubeW/2f,startY+row*(tubeH+gapY)+tubeH)
  }
 }
 private fun winCheck(){val ok=tubes.all{it.isEmpty()||(it.size==specs[level].second&&it.all{v->v==it.first()})};if(ok){won=true;val star=if(moves<specs[level].first*3)3 else if(moves<specs[level].first*6)2 else 1;pref.edit().putInt("open",max(pref.getInt("open",0),min(9,level+1))).putInt("star$level",max(pref.getInt("star$level",0),star)).apply();if(!muted)tone.startTone(ToneGenerator.TONE_PROP_ACK,500)}}
 override fun onDraw(c:Canvas){super.onDraw(c)
 // Premium dark mahogany panels with warm central spotlight.
 p.shader=LinearGradient(0f,0f,width.toFloat(),height.toFloat(),intArrayOf(0xff16080c.toInt(),0xff4a1d20.toInt(),0xff260d13.toInt()),null,Shader.TileMode.CLAMP);c.drawRect(0f,0f,width.toFloat(),height.toFloat(),p);p.shader=null
 val spotlight=Paint(3);spotlight.shader=RadialGradient(width*.5f,height*.38f,width*.68f,intArrayOf(0x44ffc27c,0x1cff9c65,0x00000000),null,Shader.TileMode.CLAMP);c.drawRect(0f,0f,width.toFloat(),height.toFloat(),spotlight);spotlight.shader=null
 for(i in 0..6){val x=i*width/6f;val panel=Paint(3);panel.color=0x227b3b36;c.drawRect(x,0f,x+2f,height.toFloat(),panel);panel.color=0x168e5146;c.drawRect(x+5f,0f,x+7f,height.toFloat(),panel)}
 val grain=Paint(3);grain.strokeWidth=1f
 for(i in 0..32){val x=(i*67f+19f)%width;grain.color=if(i%2==0)0x1effb28a else 0x149b514e;c.drawLine(x,0f,x+(sin(i*1.3)*7f).toFloat(),height.toFloat(),grain)}
 for(i in 0..22){val x=(i*97f+31f)%width;val yy=(i*173f+90f)%(height*.78f);val dust=Paint(3);dust.color=0x55ffd99b;c.drawCircle(x,yy,if(i%4==0)2f else 1f,dust)}
 val vignette=Paint(3);vignette.shader=LinearGradient(0f,0f,0f,height.toFloat(),0x77000000,0x08000000,Shader.TileMode.CLAMP);c.drawRect(0f,0f,width.toFloat(),height.toFloat(),vignette);vignette.shader=null
 fun label(s:String,x:Float,y:Float,size:Float,col:Int=Color.WHITE){p.color=col;p.textSize=size;p.textAlign=Paint.Align.CENTER;p.typeface=Typeface.DEFAULT_BOLD;c.drawText(s,x,y,p)}
 fun button(s:String,l:Float,t:Float,r:Float,b:Float){
  val rad=(b-t)*.27f
  p.color=0xff17090a.toInt();c.drawRoundRect(l+2,t+6,r+2,b+7,rad,rad,p)
  p.shader=LinearGradient(l,t,l,b,intArrayOf(0xffffdf9c.toInt(),0xffb66b3f.toInt(),0xff673027.toInt(),0xff32151a.toInt()),null,Shader.TileMode.CLAMP);c.drawRoundRect(l,t,r,b,rad,rad,p);p.shader=null
  p.style=Paint.Style.STROKE;p.strokeWidth=3f;p.color=0xffffd99a.toInt();c.drawRoundRect(l+1.5f,t+1.5f,r-1.5f,b-1.5f,rad,rad,p)
  p.strokeWidth=1f;p.color=0xff6e3929.toInt();c.drawRoundRect(l+6,t+6,r-6,b-6,rad*.72f,rad*.72f,p);p.style=Paint.Style.FILL
  p.shader=LinearGradient(l,t,l,b,0x55ffffff,0x00ffffff,Shader.TileMode.CLAMP);c.drawRoundRect(l+7,t+5,r-7,(t+b)*.5f,rad*.6f,rad*.6f,p);p.shader=null
  label(s,(l+r)/2,(t+b)/2+6,(b-t)*.31f,0xfffff0cf.toInt())
 }
 if(page==0){label("فرز الكرات الملونة",width/2f,height*.36f,34f);label("لعبة ذكاء عربية",width/2f,height*.43f,18f);button("ابدأ اللعب",width*.2f,height*.54f,width*.8f,height*.64f);return}
 if(page==1){label("خريطة المراحل",width/2f,70f,28f);for(i in 0..9){val x=20f+(i%2)*(width/2f);val y=105f+(i/2)*((height-140)/5f);val open=i<=pref.getInt("open",0);button(if(open)"المرحلة "+(i+1)+"  ★".repeat(pref.getInt("star$i",0)) else "🔒 المرحلة "+(i+1),x,y,x+width/2-30,y+65)};return}
 // Gold-framed level plaque and move counter.
 // Ornate double-layer gold stage plaque.
 val hl=width*.22f;val hr=width*.78f
 val plaque=Path().apply{moveTo(hl+18,15f);lineTo(hr-18,15f);lineTo(hr,34f);lineTo(hr-10,59f);lineTo(hl+10,59f);lineTo(hl,34f);close()}
 p.color=0xff1a090b.toInt();c.drawPath(plaque,p)
 p.shader=LinearGradient(0f,15f,0f,62f,intArrayOf(0xffffe7ae.toInt(),0xff9b5737.toInt(),0xff3c1a1b.toInt()),null,Shader.TileMode.CLAMP);c.drawPath(plaque,p);p.shader=null
 p.style=Paint.Style.STROKE;p.strokeWidth=2.2f;p.color=0xffffdf9c.toInt();c.drawPath(plaque,p);p.style=Paint.Style.FILL
 label("✦  المرحلة "+(level+1)+" / 10  ✦",width/2f,43f,21f,0xffffedc4.toInt())
 p.shader=LinearGradient(0f,64f,0f,99f,0xffa55d3c.toInt(),0xff3b1719.toInt(),Shader.TileMode.CLAMP);c.drawRoundRect(width*.34f,62f,width*.66f,96f,13f,13f,p);p.shader=null
 p.style=Paint.Style.STROKE;p.strokeWidth=1.5f;p.color=0xffe8b878.toInt();c.drawRoundRect(width*.34f,62f,width*.66f,96f,13f,13f,p);p.style=Paint.Style.FILL
 label("➜  الحركات: $moves",width/2f,85f,15f,0xffffedcf.toInt())
 val rects=tubeRects()
 rects.forEachIndexed{i,rect->
  val x=rect.centerX();val y=rect.top;val tw=rect.width();val th=rect.height()
  // Deep crystal vessel: shaded body, thick foot, rolled open rim and reflected light.
  p.color=0x99000000.toInt();c.drawRoundRect(rect.left+5,y+7,rect.right+5,rect.bottom+8,tw*.22f,tw*.22f,p)
  val body=Path().apply{moveTo(rect.left+tw*.19f,y+tw*.13f);quadTo(rect.left+tw*.06f,y+tw*.13f,rect.left+tw*.07f,y+tw*.27f);lineTo(rect.left+tw*.07f,rect.bottom-tw*.13f);quadTo(rect.left+tw*.07f,rect.bottom-tw*.035f,rect.left+tw*.19f,rect.bottom-tw*.035f);lineTo(rect.right-tw*.19f,rect.bottom-tw*.035f);quadTo(rect.right-tw*.07f,rect.bottom-tw*.035f,rect.right-tw*.07f,rect.bottom-tw*.13f);lineTo(rect.right-tw*.07f,y+tw*.27f);quadTo(rect.right-tw*.06f,y+tw*.13f,rect.right-tw*.19f,y+tw*.13f);close()}
  p.shader=LinearGradient(rect.left,y,rect.right,y,intArrayOf(0x887e9ca7.toInt(),0x332b5360,0x166a8990,0x557c929e),null,Shader.TileMode.CLAMP);c.drawPath(body,p);p.shader=null
  p.style=Paint.Style.STROKE;p.strokeWidth=if(i==selected)8f else 5f;p.color=if(i==selected)0xffffd77f.toInt() else 0xffb77d5c.toInt();c.drawPath(body,p)
  p.strokeWidth=2.4f;p.color=0xffffe3b5.toInt();c.drawPath(body,p);p.style=Paint.Style.FILL
  // Glass rim, elliptical mouth and heavy glass base.
  p.color=0xff3b2222.toInt();c.drawOval(rect.left+tw*.035f,y+tw*.035f,rect.right-tw*.035f,y+tw*.22f,p)
  p.style=Paint.Style.STROKE;p.strokeWidth=3f;p.color=0xffffdca8.toInt();c.drawOval(rect.left+tw*.035f,y+tw*.035f,rect.right-tw*.035f,y+tw*.22f,p);p.style=Paint.Style.FILL
  p.color=0x88fff0d0.toInt();c.drawRoundRect(rect.left+tw*.13f,rect.bottom-tw*.12f,rect.right-tw*.13f,rect.bottom-tw*.075f,tw*.04f,tw*.04f,p)
  p.shader=LinearGradient(rect.left,y,rect.left+tw*.31f,y,0xddffffff.toInt(),0x00ffffff,Shader.TileMode.CLAMP);c.drawRoundRect(rect.left+tw*.12f,y+tw*.24f,rect.left+tw*.22f,rect.bottom-tw*.16f,tw*.08f,tw*.08f,p);p.shader=null
  p.shader=LinearGradient(rect.right-tw*.2f,y,rect.right-tw*.08f,y,0x00ffffff,0x66ffffff,Shader.TileMode.CLAMP);c.drawRoundRect(rect.right-tw*.18f,y+tw*.27f,rect.right-tw*.10f,rect.bottom-tw*.17f,tw*.05f,tw*.05f,p);p.shader=null
  tubes[i].forEachIndexed{j,col->
   val r=min(tw*.37f,(th-22f)/(specs[level].second*2.18f))
   val by=rect.bottom-10-r-j*(r*2+2)
   // Sphere shadow, rich radial color, specular highlight and tiny sparkle.
   p.color=0x66000000;c.drawCircle(x+1.5f,by+2.5f,r,p)
   p.shader=RadialGradient(x-r*.42f,by-r*.52f,r*1.72f,intArrayOf(0xfffff9e9.toInt(),palette[col],Color.rgb((Color.red(palette[col])*.42f).toInt(),(Color.green(palette[col])*.42f).toInt(),(Color.blue(palette[col])*.48f).toInt())),floatArrayOf(0f,.43f,1f),Shader.TileMode.CLAMP);c.drawCircle(x,by,r,p);p.shader=null
   p.style=Paint.Style.STROKE;p.strokeWidth=max(1f,r*.055f);p.color=0x557fffff.toInt();c.drawCircle(x,by,r*.96f,p);p.style=Paint.Style.FILL
   p.shader=LinearGradient(x-r*.65f,by-r*.72f,x-r*.1f,by-r*.32f,0xddffffff.toInt(),0x00ffffff,Shader.TileMode.CLAMP);c.drawOval(x-r*.63f,by-r*.72f,x-r*.12f,by-r*.36f,p);p.shader=null
   p.color=0x99ffffff.toInt();c.drawCircle(x+r*.43f,by+r*.35f,max(1.7f,r*.1f),p)
   p.color=0x55ffffff.toInt();c.drawCircle(x-r*.34f,by+r*.22f,max(1f,r*.055f),p)
  }
 }
 val by=height-104f;button("تراجع",width*.03f,by,width*.25f,by+48);button("تلميح",width*.27f,by,width*.49f,by+48);button("إعادة",width*.51f,by,width*.73f,by+48);button(if(muted)"الصوت" else "كتم",width*.75f,by,width*.97f,by+48);label(if(won)"أحسنت! اضغط للمتابعة" else hint.ifEmpty{"اختر أنبوباً ثم أنبوباً آخر"},width/2f,height-30f,14f,0xffdbe9f5.toInt())
 }
 override fun onTouchEvent(e:MotionEvent):Boolean{if(e.action!=MotionEvent.ACTION_UP)return true;val x=e.x;val y=e.y;if(page==0){page=1;invalidate();return true};if(page==1){for(i in 0..9){val l=20f+(i%2)*(width/2f);val t=105f+(i/2)*((height-140)/5f);if(x in l..(l+width/2-30)&&y in t..(t+65)&&i<=pref.getInt("open",0)){start(i);return true}};return true};if(won){if(level<9)start(level+1) else page=1;invalidate();return true};val by=height-104f;if(y>=by){when{x<width*.25f->{if(history.isNotEmpty()){val m=history.removeAt(history.lastIndex);tubes[m.second].removeAt(tubes[m.second].lastIndex);tubes[m.first].add(m.third);moves=max(0,moves-1)}};x<width*.5f->{hint="انقل الكرة العليا إلى أنبوب فارغ أو لون مطابق"};x<width*.75f->start(level);else->muted=!muted};invalidate();return true}
 val rects=tubeRects();for(i in tubes.indices){val r=rects[i];if(r.contains(x,y)){if(selected<0){if(tubes[i].isNotEmpty())selected=i}else{val a=selected;val b=i;val cap=specs[level].second;if(a!=b&&tubes[a].isNotEmpty()&&tubes[b].size<cap&&(tubes[b].isEmpty()||tubes[b].last()==tubes[a].last())){val v=tubes[a].removeAt(tubes[a].lastIndex);tubes[b].add(v);history.add(Triple(a,b,v));moves++;winCheck()};selected=-1};invalidate();return true}};selected=-1;invalidate();return true}
}