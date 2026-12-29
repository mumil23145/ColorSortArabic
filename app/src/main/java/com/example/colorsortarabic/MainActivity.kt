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
 // Rich walnut game-room background: warm radial light, dark vignette and fine wood grain.
 p.shader=LinearGradient(0f,0f,width.toFloat(),height.toFloat(),intArrayOf(0xff19090e.toInt(),0xff42151e.toInt(),0xff210b13.toInt()),null,Shader.TileMode.CLAMP);c.drawRect(0f,0f,width.toFloat(),height.toFloat(),p);p.shader=null
 val glow=Paint(3);glow.shader=RadialGradient(width*.5f,height*.48f,width*.78f,intArrayOf(0x33ff9a70,0x12c45b55,0x00000000),null,Shader.TileMode.CLAMP);c.drawRect(0f,0f,width.toFloat(),height.toFloat(),glow);glow.shader=null
 val wood=Paint(3);wood.strokeWidth=1.2f
 for(i in 0..46){val x=(i*43f+17f)%width;wood.color=if(i%3==0)0x249d5360 else 0x186d3440;c.drawLine(x,0f,x+(sin(i*1.7)*10f).toFloat(),height.toFloat(),wood)}
 val shade=Paint(3);shade.shader=LinearGradient(0f,0f,0f,height.toFloat(),0x66000000,0x08000000,Shader.TileMode.CLAMP);c.drawRect(0f,0f,width.toFloat(),height.toFloat(),shade);shade.shader=null
 fun label(s:String,x:Float,y:Float,size:Float,col:Int=Color.WHITE){p.color=col;p.textSize=size;p.textAlign=Paint.Align.CENTER;p.typeface=Typeface.DEFAULT_BOLD;c.drawText(s,x,y,p)}
 fun button(s:String,l:Float,t:Float,r:Float,b:Float){p.color=0xff55252a.toInt();c.drawRoundRect(l,t+3,r,b+3,15f,15f,p);p.color=0xffa85b48.toInt();c.drawRoundRect(l,t,r,b,15f,15f,p);p.style=Paint.Style.STROKE;p.strokeWidth=1.5f;p.color=0xffffc49a.toInt();c.drawRoundRect(l,t,r,b,15f,15f,p);p.style=Paint.Style.FILL;label(s,(l+r)/2,(t+b)/2+6,15f,0xffffead9.toInt())}
 if(page==0){label("فرز الكرات الملونة",width/2f,height*.36f,34f);label("لعبة ذكاء عربية",width/2f,height*.43f,18f);button("ابدأ اللعب",width*.2f,height*.54f,width*.8f,height*.64f);return}
 if(page==1){label("خريطة المراحل",width/2f,70f,28f);for(i in 0..9){val x=20f+(i%2)*(width/2f);val y=105f+(i/2)*((height-140)/5f);val open=i<=pref.getInt("open",0);button(if(open)"المرحلة "+(i+1)+"  ★".repeat(pref.getInt("star$i",0)) else "🔒 المرحلة "+(i+1),x,y,x+width/2-30,y+65)};return}
 label("✦  المرحلة "+(level+1)+" / 10  ✦",width/2f,48f,23f,0xffffd7a4.toInt());label("الحركات  $moves",width/2f,80f,16f,0xffffeee0.toInt())
 val rects=tubeRects()
 rects.forEachIndexed{i,rect->
  val x=rect.centerX();val y=rect.top;val tw=rect.width();val th=rect.height()
  // Soft cast shadow behind the glass.
  p.style=Paint.Style.FILL;p.color=0x66000000;c.drawRoundRect(rect.left+3,y+5,rect.right+3,rect.bottom+5,tw*.23f,tw*.23f,p)
  // Subtle tinted glass body and luminous double rim.
  p.shader=LinearGradient(rect.left,y,rect.right,y,intArrayOf(0x2279d9ed,0x0879d9ed,0x3379d9ed),null,Shader.TileMode.CLAMP)
  c.drawRoundRect(rect,tw*.23f,tw*.23f,p);p.shader=null
  p.style=Paint.Style.STROKE;p.strokeWidth=if(i==selected)10f else 7f
  p.color=if(i==selected)0x66ffd36b else 0x44ffb58e
  c.drawRoundRect(rect.left-3,y-3,rect.right+3,rect.bottom+3,tw*.23f,tw*.23f,p)
  p.strokeWidth=if(i==selected)4f else 2.8f;p.color=if(i==selected)0xffffdf83.toInt() else 0xffffd9c4.toInt()
  c.drawRoundRect(rect,tw*.23f,tw*.23f,p);p.style=Paint.Style.FILL
  p.shader=LinearGradient(rect.left,y,rect.left+tw*.28f,y,0x88ffffff.toInt(),0x00ffffff,Shader.TileMode.CLAMP)
  c.drawRoundRect(rect.left+4,y+8,rect.left+tw*.22f,rect.bottom-8,tw*.12f,tw*.12f,p);p.shader=null
  p.color=0x55ffffff;c.drawLine(rect.left+tw*.13f,y+12,rect.left+tw*.13f,rect.bottom-12,p)
  tubes[i].forEachIndexed{j,col->
   val r=min(tw*.37f,(th-22f)/(specs[level].second*2.18f))
   val by=rect.bottom-10-r-j*(r*2+2)
   // Sphere shadow, rich radial color, specular highlight and tiny sparkle.
   p.color=0x66000000;c.drawCircle(x+1.5f,by+2.5f,r,p)
   p.shader=RadialGradient(x-r*.38f,by-r*.48f,r*1.7f,intArrayOf(0xfffff5df.toInt(),Color.luminance(palette[col]).let{palette[col]},0xff32151e.toInt()),floatArrayOf(0f,.48f,1f),Shader.TileMode.CLAMP)
   c.drawCircle(x,by,r,p);p.shader=null
   p.color=0xbaffffff.toInt();c.drawOval(x-r*.57f,by-r*.72f,x-r*.18f,by-r*.43f,p)
   p.color=0x66ffffff;c.drawCircle(x+r*.48f,by+r*.42f,max(1.5f,r*.09f),p)
  }
 }
 val by=height-104f;button("تراجع",width*.03f,by,width*.25f,by+48);button("تلميح",width*.27f,by,width*.49f,by+48);button("إعادة",width*.51f,by,width*.73f,by+48);button(if(muted)"الصوت" else "كتم",width*.75f,by,width*.97f,by+48);label(if(won)"أحسنت! اضغط للمتابعة" else hint.ifEmpty{"اختر أنبوباً ثم أنبوباً آخر"},width/2f,height-30f,14f,0xffdbe9f5.toInt())
 }
 override fun onTouchEvent(e:MotionEvent):Boolean{if(e.action!=MotionEvent.ACTION_UP)return true;val x=e.x;val y=e.y;if(page==0){page=1;invalidate();return true};if(page==1){for(i in 0..9){val l=20f+(i%2)*(width/2f);val t=105f+(i/2)*((height-140)/5f);if(x in l..(l+width/2-30)&&y in t..(t+65)&&i<=pref.getInt("open",0)){start(i);return true}};return true};if(won){if(level<9)start(level+1) else page=1;invalidate();return true};val by=height-104f;if(y>=by){when{x<width*.25f->{if(history.isNotEmpty()){val m=history.removeAt(history.lastIndex);tubes[m.second].removeAt(tubes[m.second].lastIndex);tubes[m.first].add(m.third);moves=max(0,moves-1)}};x<width*.5f->{hint="انقل الكرة العليا إلى أنبوب فارغ أو لون مطابق"};x<width*.75f->start(level);else->muted=!muted};invalidate();return true}
 val rects=tubeRects();for(i in tubes.indices){val r=rects[i];if(r.contains(x,y)){if(selected<0){if(tubes[i].isNotEmpty())selected=i}else{val a=selected;val b=i;val cap=specs[level].second;if(a!=b&&tubes[a].isNotEmpty()&&tubes[b].size<cap&&(tubes[b].isEmpty()||tubes[b].last()==tubes[a].last())){val v=tubes[a].removeAt(tubes[a].lastIndex);tubes[b].add(v);history.add(Triple(a,b,v));moves++;winCheck()};selected=-1};invalidate();return true}};selected=-1;invalidate();return true}
}