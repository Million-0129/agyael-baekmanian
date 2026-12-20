using System;
using System.Drawing;
using System.Drawing.Drawing2D;
// 좌표는 960 × 300. 입장 중에만 그린다.
sealed partial class EntranceArt{
Graphics g;float t,k;Color ink,accent;string face;
static readonly int[] shades={0,0x10132e,0x170d40,0xbde7ff,0x100b20,0x0a1931,0x212329,0x290723};
static readonly int[] colors={0,0xe8c675,0xf2c97d,0x1289f8,0xffbf67,0x00bbff,0xff7800,0xff3c89};
static Color C(int rgb){return Color.FromArgb(rgb>>16,(rgb>>8)&255,rgb&255);}
static Color A(Color c,int a){return Color.FromArgb(a,c);}
static float Ease(float a){a=1-Math.Max(0,Math.Min(1,a));return 1-a*a*a;}
static float S(double a){return (float)Math.Sin(a);}
static float D(double a){return (float)Math.Cos(a);}
void Box(Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
void Line(Color c,float w,float x,float y,float u,float v){using(var p=new Pen(c,w))g.DrawLine(p,x,y,u,v);}
void Poly(Color c,params float[] a){var pts=new PointF[a.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=new PointF(a[2*i],a[2*i+1]);using(var b=new SolidBrush(c))g.FillPolygon(b,pts);}
void Ring(Color c,float r,float w,float angle,float length){using(var p=new Pen(c,w))g.DrawArc(p,240-r,150-r,2*r,2*r,angle,length);}
void Star(float x,float y,float r,Color c){float z=r*.2f;Poly(c,x-r,y,x-z,y-z,x,y-r*1.4f,x+z,y-z,x+r,y,x+z,y+z,x,y+r*1.4f,x-z,y+z);}
void Glow(float x,float y,float r,Color c){using(var path=new GraphicsPath()){path.AddEllipse(x-r,y-r,2*r,2*r);using(var b=new PathGradientBrush(path)){b.CenterColor=c;b.SurroundColors=new[]{A(c,0)};g.FillPath(b,path);}}}
void Text(string s,float x,float y,float h,float width,Color c,bool latin){
using(var f=new Font(latin?"Arial":face,h,latin?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
using(var b=new SolidBrush(c))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
float scale=Math.Min(1,width/Math.Max(1,g.MeasureString(s,f).Width));var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);g.DrawString(s,f,b,0,0,fmt);g.Restore(state);}}
void Hero(Image pic,float y,float r){
if(pic==null||r<1)return;
var state=g.Save();g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
float z=r/Math.Max(pic.Width,pic.Height);g.DrawImage(pic,240-pic.Width*z/2,y-pic.Height*z/2,pic.Width*z,pic.Height*z);g.Restore(state);}
void Challenge(string word,string tag){
float x=480+1000*(1-Ease(t*1.8f))-1040*(1-Ease((5f-t)*2))-(t-2.5f)*22;
Glow(480,150,470,A(accent,140));
for(int i=0;i<66;i++){float a=1080-((i*129+t*(420+i*21))%1320),b=i*97%300;Line(A(accent,i%4==0?190:75),i%4+1,a,b,a+64+i*3,b);}
Poly(A(ink,215),0,86,960,60,960,218,0,238);
Line(accent,3,0,86,960,60);Line(accent,3,0,238,960,218);
using(var f=new Font(word=="HERE COMES NEW CHALLENGER"?"Arial":"Malgun Gothic",100,FontStyle.Bold,GraphicsUnit.Pixel))using(var family=f.FontFamily)
using(var path=new GraphicsPath())using(var format=new StringFormat()){
path.AddString(word,family,(int)FontStyle.Bold,100,PointF.Empty,format);var b=path.GetBounds();if(b.Width<=0||b.Height<=0)return;
using(var m=new Matrix()){m.Translate(x,150);m.Rotate(-1.5f);m.Shear(-.12f,0);m.Scale(868/b.Width,102/b.Height);m.Translate(-b.X-b.Width/2,-b.Y-b.Height/2);path.Transform(m);}
foreach(int w in new[]{24,14,8,5})using(var p=new Pen(w==5?Color.White:w==8?C(0x981035):A(accent,90),w)){p.LineJoin=LineJoin.Round;g.DrawPath(p,path);}
using(var fill=new LinearGradientBrush(new Point(0,75),new Point(0,220),C(0xffabc4),C(0xd40036))){fill.InterpolationColors=new ColorBlend{Positions=new[]{0f,.48f,.49f,1f},Colors=new[]{Color.White,C(0xff699e),C(0xcb0032),C(0xff4580)}};g.FillPath(fill,path);}}
Text(tag,x,261,25,800,Color.White,false);Star(x-415+850*((t*.65f)%1),89,17,Color.White);}
void Frame(int id,string name,string line,Image pic,Image art,float span){
var white=Color.White;float mid=480,hero=240;
g.Clear(ink);
for(int i=0;i<64;i++){
float x=mid-span/2+(i*193+t*(26+i%6*31))%span,y=i*79%300;
if(id==5||id==7||id==8||id==10)Line(A(accent,95),1+i%4,x,y,x+158,y-32);
else if(id==6){Line(A(white,24),1,x,0,x-600,300);Line(A(white,24),1,x,0,x+600,300);}
else Star(x,y,1.8f+S(i+3*t),A(accent,155));}
if(id==7||id==8){Challenge(id==7?"HERE COMES NEW CHALLENGER":"HERE COMES "+name,id==7?name+"   /   "+line:line);return;}
float z=Ease((t-.35f)*2),y0=148+6*S(t*3);
if(id==4){
float m=Math.Min(1,Math.Max(0,(t-1.2f)));float n=Math.Min(1,Math.Max(0,(t-.5f)/.7f));
Glow(480,180,370,A(accent,45));
for(int j=-1;j<=1;j+=2){Line(A(accent,(int)(155*n)),1,480+190*j,82,480+368*j,82);Star(480+175*j,82,n*7,accent);}
Text(line,480,80,32,310,A(accent,(int)(255*n)),false);
var save=g.Save();g.TranslateTransform(480,183);g.ScaleTransform(.91f+.09f*m,1);
for(int i=0;i<4;i++)Text(name,(i%2==0?1:-1)*3,(i<2?1:-1)*3,103,875,A(accent,(int)(65*m)),false);
Text(name,0,0,103,875,A(white,(int)(255*m)),false);g.Restore(save);return;}
if(id==1||id==9){
var state=g.Save();g.TranslateTransform(hero,151);g.RotateTransform(t*35);if(art!=null)g.DrawImage(art,-140,-140,280,280);g.Restore(state);
for(int i=0;i<34;i++){float a=i*2.4f+t,d=85+(i*23+t*56)%97;Star(240+D(a)*d,150+S(a)*d,4,accent);}
Hero(pic,y0+95*(1-z),156*z);
Poly(A(Color.Black,142),365,150,430,43,898,43,963,150,898,257,430,257);
for(int j=0;j<2;j++)Line(accent,2,417,43+j*214,909,43+j*214);
Text(id==1?line:"DUTY COMMENCED",662,96,31,433,accent,id==9);
Text(id==1?name:"임무 시작",662,181,76,478,white,false);
if(id==9)Text(name,662,233,23,420,accent,false);return;}
if(id==2){
for(int i=0;i<3;i++){var state=g.Save();g.TranslateTransform(255,150);g.RotateTransform(-27+i*16+t*4);using(var pen=new Pen(A(accent,152)))g.DrawEllipse(pen,-234,-76,468,152);Star(233*D(i+t),75*S(i+t),9,white);g.Restore(state);}
Hero(pic,y0,205*z);float x=710+700*(1-k);if(art!=null)g.DrawImage(art,x-297,43,594,210);
Text("ASTRAL    /    02",x,87,22,410,accent,true);Text(name,x,147,64,482,white,false);Text(line,x,208,26,480,white,false);return;}
if(id==3){
Hero(pic,172,201*z);using(var pen=new Pen(white,6))g.DrawEllipse(pen,168,29+6*S(3*t),144,27);
if(art!=null)g.DrawImage(art,440,12,395,120);
Text(name,640,182,68,500,ink,false);Text(line,640,250,28,500,ink,false);return;}
if(id==5){
for(int i=0;i<21;i++){float x0=(i*235+t*570)%1960-500,h=i*41%310;Poly(A(accent,125),x0,h,x0+145,h-62,x0+48,h-32);}
Poly(accent,-1210,288,1810,-151,1810,5,-1210,444);
var save=g.Save();using(var clip=new GraphicsPath()){clip.AddPolygon(new[]{new Point(-210,152),new Point(551,41),new Point(496,197),new Point(-210,302)});g.SetClip(clip);Hero(pic,182,438*k);}g.Restore(save);
Poly(C(0x0a1931),438,33,1000,10,940,206,413,224);float x=701+950*(1-z);Text(name,x,102,85,427,white,false);Text("MIDNIGHT SHIFT",x,176,40,433,accent,true);Text(line,x,253,27,460,white,false);return;}
if(id==6){
Poly(A(accent,100),51,207,240,123,429,207,240,290);Line(accent,4,51,207,240,290);Line(accent,4,240,290,429,207);
Hero(pic,135-353*(1-z),180);Box(A(Color.Black,205),450,27,522,246);Box(accent,6+444,27,8,246);
Text("OPERATOR   /   06",705,68,25,403,accent,true);Text(name,705,130,70,446,white,false);Text(line,705,193,25,444,white,false);
for(int i=0;i<82;i++)Box(white,497+i*5,230,1+i%3,17);return;}
if(art!=null)g.DrawImage(art,hero-167,-30,334,360);Hero(pic,y0,209*k);
Poly(C(0x160f1d),387,102,455,15,939,15,878,102);Line(accent,4,387,102,878,102);Text("도전자 난입",656,59,47,420,accent,false);
Text(name,640,168,78,473,white,false);Text(line,640,243,28,470,accent,false);}
public static void Paint(Graphics g,Size size,int effect,float t,string name,string line,Image portrait,string face,Image art){
if(effect>=11){new EntranceArt{g=g,t=t,face=face}.Arena(size,effect-11,name,portrait,art);return;}
var state=g.Save();float scale=Math.Min(size.Height/300f,size.Width/1050f);
g.TranslateTransform(size.Width/2f-480*scale,size.Height/2f-150*scale);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
int id=effect==8?7:effect==9?1:effect==10?7:effect;
new EntranceArt{g=g,t=t,k=Ease(t*2.2f),face=effect==4||effect==1||effect==9?"Batang":face,ink=C(shades[id]),accent=effect==10?C(0xffb242):C(colors[id])}.Frame(effect,name,line,portrait,art,size.Width/scale);g.Restore(state);}
}
