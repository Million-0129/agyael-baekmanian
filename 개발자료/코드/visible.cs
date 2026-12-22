using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
partial class Oshi{
sealed class PetArea{public Rectangle crop,ink;}
static readonly ConditionalWeakTable<Image,PetArea> areas=new ConditionalWeakTable<Image,PetArea>();
static Rectangle Ink(Image src){
int w=src.Width,h=src.Height,l=w,t=h,r=0,b=0;
bool gif=ImageAnimator.CanAnimate(src);int count=gif?src.GetFrameCount(FrameDimension.Time):1;
var row=new int[w];var full=new Rectangle(0,0,w,h);
using(var copy=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
try{for(int f=0;f<count;f++){
if(gif)src.SelectActiveFrame(FrameDimension.Time,f);
using(var g=Graphics.FromImage(copy)){g.CompositingMode=CompositingMode.SourceCopy;g.Clear(Color.Transparent);g.DrawImageUnscaled(src,0,0);}
var data=copy.LockBits(full,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
try{for(int y=0;y<h;y++){
Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,w);
int x=0;while(x<w&&row[x]>=0)x++;if(x==w)continue;
l=Math.Min(l,x);t=Math.Min(t,y);b=Math.Max(b,y+1);
x=w-1;while(x>=0&&row[x]>=0)x--;r=Math.Max(r,x+1);}}
finally{copy.UnlockBits(data);}
if(l==0&&t==0&&r==w&&b==h)break;}}
finally{if(gif)src.SelectActiveFrame(FrameDimension.Time,0);}}
return r>l?Rectangle.FromLTRB(l,t,r,b):Rectangle.Empty;}
static PetArea MeasurePet(Image src){
var ink=Ink(src);if(ink.IsEmpty)ink=new Rectangle(Point.Empty,src.Size);
return new PetArea{crop=ink,ink=ink};}
static PetArea AreaFor(Image im){PetArea a;return areas.TryGetValue(im,out a)?a:areas.GetValue(im,MeasurePet);}
static Rectangle Crop(Image im){return AreaFor(im).crop;}
// 같은 캔버스의 포즈는 공통 여백만 빼서 발 위치가 흔들리지 않게 한다.
static void FitFrames(params Image[] frames){
foreach(var im in frames)if(im!=null){
var a=AreaFor(im);var union=a.ink;
foreach(var other in frames)if(other!=null&&other.Size==im.Size)union=Rectangle.Union(union,AreaFor(other).ink);
a.crop=union;}}
static Rectangle PetBox(PictureBox pic){
if(pic.Image==null||pic.SizeMode!=PictureBoxSizeMode.Zoom)return pic.ClientRectangle;
var src=Crop(pic.Image);double z=Math.Min((double)pic.Width/src.Width,(double)pic.Height/src.Height);
int w=Math.Max(1,(int)Math.Round(src.Width*z)),h=Math.Max(1,(int)Math.Round(src.Height*z));
return new Rectangle((pic.Width-w)/2,pic.Height-h,w,h);}
static Rectangle Painted(PictureBox pic){
var box=PetBox(pic);if(pic.Image==null)return box;
var a=AreaFor(pic.Image);var s=a.crop;var q=a.ink;
if(s==q)return box;
double x=(double)box.Width/s.Width,y=(double)box.Height/s.Height;
return Rectangle.FromLTRB(box.Left+(int)((q.Left-s.Left)*x),box.Top+(int)((q.Top-s.Top)*y),box.Right-(int)((s.Right-q.Right)*x),box.Bottom-(int)((s.Bottom-q.Bottom)*y));}
static bool OverPet(PictureBox pic,Point p){
p.Offset(-pic.Left,-pic.Top);var px=pic as PixelPet;return px!=null&&px.Hit(p);}
sealed class PetPreview:PictureBox{
protected override void OnPaint(PaintEventArgs e){
var im=Image;if(im==null)return;
if(ImageAnimator.CanAnimate(im)){var state=e.Graphics.Save();try{e.Graphics.SetClip(Rectangle.Empty);base.OnPaint(e);}finally{e.Graphics.Restore(state);}}
var r=PetBox(this);r.Y=(Height-r.Height)/2;e.Graphics.DrawImage(im,r,Crop(im),GraphicsUnit.Pixel);}}
}
