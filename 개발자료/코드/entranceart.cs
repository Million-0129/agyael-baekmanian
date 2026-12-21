using System;
using System.Drawing;
using System.Drawing.Drawing2D;
// 좌표는 960 × 300. 입장 중에만 그린다.
sealed partial class EntranceArt{
Graphics g;float t,k;Color ink,accent;string face;
static readonly int[] colors={0,0xe8c675,0xf2c97d,0x1289f8,0xffdf91,0x00bbff,0xffc52d,0xff3c89};
static Color C(int rgb){return Color.FromArgb(rgb>>16,(rgb>>8)&255,rgb&255);}
static Color A(Color c,int a){return Color.FromArgb(a,c);}
static float Ease(float a){a=1-Math.Max(0,Math.Min(1,a));return 1-a*a*a;}
static float S(double a){return (float)Math.Sin(a);}
static float D(double a){return (float)Math.Cos(a);}
void Box(Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
void Line(Color c,float w,float x,float y,float u,float v){using(var p=new Pen(c,w))g.DrawLine(p,x,y,u,v);}
void Poly(Color c,params float[] a){var pts=new PointF[a.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=new PointF(a[2*i],a[2*i+1]);using(var b=new SolidBrush(c))g.FillPolygon(b,pts);}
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
using(var m=new Matrix()){m.Translate(x,150);m.Rotate(-1.5f);m.Shear(-.12f,0);m.Scale(1110/b.Width,102/b.Height);m.Translate(-b.X-b.Width/2,-b.Y-b.Height/2);path.Transform(m);}
foreach(int w in new[]{24,14,8,5})using(var p=new Pen(w==5?Color.White:w==8?C(0x981035):A(accent,90),w)){p.LineJoin=LineJoin.Round;g.DrawPath(p,path);}
using(var fill=new LinearGradientBrush(new Point(0,75),new Point(0,220),C(0xffabc4),C(0xd40036))){fill.InterpolationColors=new ColorBlend{Positions=new[]{0f,.48f,.49f,1f},Colors=new[]{Color.White,C(0xff699e),C(0xcb0032),C(0xff4580)}};g.FillPath(fill,path);}}
g.DrawImage(labels,x-720,0,1440,300);Star(x-415+850*((t*.65f)%1),89,17,Color.White);}
Bitmap sky,labels,caption;int pieces;float pitch;float scale,span;int mode;string nick;
public void Release(){if(sky!=null)sky.Dispose();if(labels!=null)labels.Dispose();if(caption!=null)caption.Dispose();}
public static EntranceArt Stage(Size size,int id,string name,string line){
var a=new EntranceArt{mode=id,nick=name,accent=C(colors[id==8?7:id==9?4:id]),face=Environment.OSVersion.Platform==PlatformID.Win32NT?"Batang":"Noto Serif CJK KR"};
try{a.Prepare(size,line);return a;}catch{a.Release();throw;}}
void MakeTitle(string text){
var starts=System.Globalization.StringInfo.ParseCombiningCharacters(text);pieces=starts.Length;if(pieces==0)return;
pitch=Math.Min(133,1020f/pieces-18);caption=new Bitmap(160*pieces,154);
using(var dc=Graphics.FromImage(caption))using(var f=new Font(face,116,FontStyle.Bold,GraphicsUnit.Pixel))
using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
using(var halo=new SolidBrush(A(accent,66))){
dc.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
for(int j=0;j<pieces;j++){string ch=text.Substring(starts[j],(j+1<pieces?starts[j+1]:text.Length)-starts[j]);float x=80+160*j;
for(int n=0;n<8;n++)dc.DrawString(ch,f,halo,x+3*D(n*.785),77+3*S(n*.785),fmt);
dc.DrawString(ch,f,Brushes.White,x,77,fmt);}}}
void Prepare(Size size,string line){
scale=Math.Min(size.Height/300f,size.Width/1500f);span=size.Width/scale;
int i=mode;var dark=C(new[]{0,0x090f28,0x090921,0xd6f7ff,0x030915,0x020929,0x0b0e11,0x200319,0x200319,0x030915}[i]);
ink=dark;var w=Color.White;var cyan=C(0x63ecff);var rng=new Random(69);
sky=new Bitmap(size.Width,size.Height);
using(g=Graphics.FromImage(sky)){
g.Clear(dark);g.TranslateTransform(size.Width/2f-480*scale,size.Height/2f-150*scale);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
float l=480-span/2,r=480+span/2;
if(i==2||i==4||i==9){
Glow(120,141,840,A(C(0x006fc2),135));Glow(1030,220,660,A(C(i==2?0xbd45ff:0x2264b6),105));
for(int j=0;j<650;j++){float x=l+rng.Next((int)span),y=rng.Next(300);float radius=rng.Next(1,5)*.6f;
Star(x,y,radius,A(j%3==0?accent:w,rng.Next(60,240)));}
for(int j=-1;j<=1;j+=2){
for(int n=0;n<3;n++){float x=480+j*(795+n*97);Glow(x,150,80,A(accent,36));Star(x,150,n==0?20:9,accent);}
Line(A(accent,130),1,480+j*706,150,480+j*span/2,150);}
if(i==2){using(var p=new Pen(A(cyan,100),2))for(int j=0;j<6;j++)g.DrawEllipse(p,-780-j*56,24-j*32,1840+j*120,596+j*78);}
if(i==4||i==9){for(int j=0;j<70;j++){float x=l+rng.Next((int)span);Poly(A(cyan,10),x,300,x+30,300,x+120,0);}
for(int j=0;j<3;j++)using(var p=new Pen(A(cyan,100-j*25),2))g.DrawEllipse(p,-150-j*140,244-j*4,1260+j*280,95+j*18);}
}else if(i==3){
for(float x=l;x<r+200;x+=58){Line(A(accent,40),2,x,0,x-170,300);Line(A(accent,28),2,x-170,0,x,300);}
for(int y=0;y<2;y++){Box(accent,l,276*y,span,24);for(float x=l;x<r;x+=43)Poly(A(w,200),x,y*276,x+18,y*276,x+3,y*276+24,x-15,y*276+24);}
Poly(w,4,0,1190,0,992,300,-186,300);Poly(C(0x0c76d7),-90,0,390,0,180,300,-300,300);
}else if(i==6){
g.Clear(C(0x46464a));
for(int j=0;j<4;j++){float y0=26+45*j+5*j*j,y1=26+45*(j+1)+5*(j+1)*(j+1);
for(int n=-24;n<25;n++){float u=200+n*(145+j*17),v=200+n*(162+j*17);
Poly(C(0x363639+rng.Next(17)*0x010101),u,y0,u+145+j*17-3,y0,v+162+j*17-3,y1-4,v,y1-4);
Line(A(w,48),2,u,y0,u+145+j*17-4,y0);Line(C(0x15161a),3,u,y0,v,y1);}}
Box(C(0xf7f7f6),l,0,span,26);Box(accent,l,277,span,23);
for(float x=l;x<r;x+=45)Poly(A(ink,135),x,281,x+15,281,x+2,296,x-13,296);
for(int j=-1;j<=1;j+=2)for(int n=0;n<6;n++){float x=480+j*(777+n*38);Line(accent,6,x,123,x-j*21,150);Line(accent,6,x-j*21,150,x,177);}
}else{
Glow(480,150,960,A(accent,125));for(int j=0;j<125;j++){float x=l+rng.Next((int)span),y=rng.Next(300);Line(A(accent,100),rng.Next(1,6),x,y,480+(x-480)*.65f,150+(y-150)*.65f);}
for(int j=-1;j<=1;j+=2)for(int n=0;n<7;n++){float x=480+j*(720+n*68);Line(A(accent,175),18,x,30,x-j*98,150);Line(A(accent,175),18,x-j*98,150,x,270);}}
for(int j=0;j<2;j++)Line(A(accent,180),3,l,5+j*290,r,5+j*290);}
labels=new Bitmap(1440,300);
using(g=Graphics.FromImage(labels)){
g.SmoothingMode=SmoothingMode.AntiAlias;var font=new ArenaLettering();
if(i==7||i==8){font.Write(g,i==7?nick+"   /   "+line:line,720,261,29,1080,w,48);return;}
if(i==4||i==9){font.Write(g,i==4?line:"DUTY COMMENCED",720,65,29,595,accent,126);
MakeTitle(i==4?nick:"임무 시작");if(i==9)font.Write(g,nick,720,243,25,620,w,90);return;}
if(i==2){font.Write(g,"ASTRAL   /   02",958,72,24,410,cyan,160);font.Write(g,nick,958,151,80,532,w,46);font.Write(g,line,958,225,29,508,w,40);}
if(i==3){font.Write(g,nick,931,174,68,493,C(0x102851),40);font.Write(g,line,931,242,29,500,C(0x166ec2),30);}
if(i==6){font.Write(g,"NEW OPERATOR   /   06",954,66,23,465,ink,110);font.Write(g,nick,954,141,78,500,ink,28);font.Write(g,line,954,218,30,508,C(0x424349),20);}}
}
public void Play(Graphics target,float time,Image pic,Image art){
g=target;t=time;k=Ease(t*2.2f);var state=g.Save();g.DrawImageUnscaled(sky,0,0);
g.TranslateTransform(sky.Width/2f-480*scale,sky.Height/2f-150*scale);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
Frame(mode,pic,art);g.Restore(state);}
void Frame(int id,Image pic,Image art){
var white=Color.White;float z=Ease((t-.28f)*2.3f),y=148+4*S(t*3),dx=930*(1-k);
for(int j=0;j<55;j++){float x=480-span/2+(j*199+t*(36+j%6*40))%span,b=(j*79+600-t*53)%300;
if(id==7||id==8)Line(A(accent,116),1+j%4,x,b,x+194,b-39);
else Star(x,b,3+2*S(j+3*t),A(accent,180));}
if(id==7||id==8){Challenge(id==7?"HERE COMES NEW CHALLENGER":"HERE COMES "+nick,"");return;}
if(id==4||id==9){
for(int j=0;j<32;j++){float b=(j*61+450-t*89)%300;Line(A(C(0x8eeaff),90),1,90+j*25,b,90+j*25,b+23);}
float a=Ease((t-.33f)*.88f);Glow(480,155,395,A(C(0x65dbff),72));
for(int j=-1;j<=1;j+=2){float x=480+345*j;Line(accent,2,x,65,x+251*j*z,65);Star(x,65,10*z,accent);Star(x+251*j*z,65,6*z,white);}
if(a>0){float advance=pitch+18*a;float height=Math.Min(154,pitch*1.45f);
for(int j=0;j<pieces;j++){float x=480+(j-(pieces-1)*.5f)*advance;
Slice(caption,x-pitch/2,156-height/2+13*(1-a),pitch,height,j*160,0,160,154);}}
if(z>0)g.DrawImage(labels,-240,28*(1-z),1440,300);return;}
if(id==2){
for(int j=0;j<3;j++){var s=g.Save();g.TranslateTransform(176,150);g.RotateTransform(-27+j*16+t*4);using(var p=new Pen(A(j==1?white:accent,185),2))g.DrawEllipse(p,-275,-77,550,154);Star(274*D(j+t),75*S(j+t),12,white);g.Restore(s);}
var st=g.Save();g.TranslateTransform(-64,0);Hero(pic,y,213*z);g.Restore(st);
if(art!=null)g.DrawImage(art,420+dx,29,600,242);
}else if(id==3){
Hero(pic,166,200*z);Star(317,45,12+4*S(7*t),white);using(var p=new Pen(white,7))g.DrawEllipse(p,151,36+5*S(t*3),178,26);
float pulse=Math.Max(0,1-Math.Abs(t-.38f)*7);if(art!=null)g.DrawImage(art,539+dx-38*pulse,19-12*pulse,304+76*pulse,94+24*pulse);
}else if(id==6){
var st=g.Save();g.TranslateTransform(193,151);
using(var brush=new SolidBrush(A(Color.Black,100)))g.FillEllipse(brush,-106,64,212,39);
using(var p=new Pen(accent,5))g.DrawEllipse(p,-95,64,190,35);
Poly(accent,100,55,130,82,100,106,109,82);
g.TranslateTransform(-240,0);Hero(pic,-350*(1-z),181);g.Restore(st);
float shield=Ease((t-.6f)*3),hit=Math.Max(0,1-Math.Abs(t-3.16f)*3.5f);
if(shield>0){
st=g.Save();g.TranslateTransform(193,151);float radius=116*shield+hit*12;
using(var path=new GraphicsPath()){path.AddEllipse(-radius,-radius,2*radius,2*radius);
using(var b=new PathGradientBrush(path)){b.CenterColor=A(accent,8);b.SurroundColors=new[]{A(accent,158)};b.Blend=new Blend{Positions=new[]{0f,.15f,.7f,1f},Factors=new[]{0f,.79f,.96f,1f}};g.FillPath(b,path);}
using(var p=new Pen(C(0xffe18b),2))g.DrawPath(p,path);}
for(int j=0;j<3;j++)using(var p=new Pen(A(white,212),4))g.DrawArc(p,-radius,-radius,radius*2,radius*2,t*84+120*j,33);
for(int j=0;j<41;j++){float a=j*2.4f+t,d=radius*(.61f+.44f*S(j*77+t*2));Star(D(a)*d,S(a)*d,2+2*S(t*5+j),white);}
for(int j=0;j<3;j++){float pulse=Math.Max(0,1-Math.Abs(t-1.3f-j*.89f)*5);if(pulse>0)Glow(j==1?-96:91,-28+j*24,91*pulse,A(white,220));}
float burst=(t-3.1f)*1.6f;if(burst>0&&burst<1){int opacity=(int)(248*(1-burst));float d=100+Ease(burst)*246;
using(var p=new Pen(A(accent,opacity),6))g.DrawEllipse(p,-d,-d*.49f,2*d,d*.98f);
for(int n=0;n<45;n++){float a=n*2.4f,r=91+burst*(90+n%7*42);Line(A(n%2==0?white:accent,opacity),2+n%5,D(a)*r,S(a)*r,D(a)*(r+61),S(a)*(r+61));}}
g.Restore(st);}
Poly(C(0xfafaf8),436+dx,31,1061+dx,31,1001+dx,269,376+dx,269);
Poly(accent,433+dx,31,458+dx,31,397+dx,269,372+dx,269);
Box(accent,508+dx,44,412,43);Line(A(ink,86),2,477+dx,192,949+dx,192);}
g.DrawImage(labels,-240+dx,0,1440,300);
}
public static void Paint(Graphics g,Size size,int effect,float t,string name,string line,Image portrait,string face,Image art){
if(effect>=11){new EntranceArt{g=g,t=t,face=face}.Arena(size,effect-11,name,portrait,art);return;}
var stage=Stage(size,effect==10?7:effect,name,line);try{stage.Play(g,t,portrait,art);}finally{stage.Release();}}
}
