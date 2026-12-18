using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Oshi {
// 투명색. 빨강=파랑이어야 투명 부분 클릭이 뒤 창으로 통과한다(Windows 색 키 판정 특성).
static readonly Color MaskColor=Color.FromArgb(1,2,1);
sealed class PixelPet:PictureBox{
Bitmap buffer;
int[] rgba;
Image source;
PictureBoxSizeMode fit;
bool animated;
protected override void Dispose(bool disposing){
if(disposing&&buffer!=null){buffer.Dispose();buffer=null;}base.Dispose(disposing);}
protected override void OnPaintBackground(PaintEventArgs e){}
protected override void OnPaint(PaintEventArgs e){
var img=Image;
if(img==null||Width<1||Height<1){e.Graphics.Clear(MaskColor);return;}
bool resized=buffer==null||buffer.Size!=ClientSize;
if(resized){
if(buffer!=null)buffer.Dispose();
buffer=new Bitmap(Width,Height,PixelFormat.Format32bppArgb);
if(rgba==null||rgba.Length<Width*Height)rgba=new int[Math.Max(Width*Height,256*160)];}
if(img!=source)animated=ImageAnimator.CanAnimate(img);
if(resized||img!=source||animated||fit!=SizeMode){
source=img;fit=SizeMode;
using(var g=Graphics.FromImage(buffer)){
g.Clear(Color.Transparent);
g.InterpolationMode=InterpolationMode.NearestNeighbor;
g.PixelOffsetMode=PixelOffsetMode.Half;
if(animated){using(var pe=new PaintEventArgs(g,ClientRectangle))base.OnPaint(pe);}
else{
int w=Width,h=Height;
if(fit==PictureBoxSizeMode.Zoom){
double z=Math.Min((double)Width/img.Width,(double)Height/img.Height);
w=Math.Max(1,(int)Math.Round(img.Width*z));h=Math.Max(1,(int)Math.Round(img.Height*z));}
g.DrawImage(img,new Rectangle((Width-w)/2,(Height-h)/2,w,h),0,0,img.Width,img.Height,GraphicsUnit.Pixel);
}}
var data=buffer.LockBits(ClientRectangle,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
try{
int n=Width*Height,mask=MaskColor.ToArgb();
Marshal.Copy(data.Scan0,rgba,0,n);
for(int i=0;i<n;i++){
int c=rgba[i];if((uint)c<0x80000000u)rgba[i]=mask;
else{int rgb=c|unchecked((int)0xff000000);rgba[i]=rgb==mask?rgb^1:rgb;}}
Marshal.Copy(rgba,0,data.Scan0,n);
}finally{buffer.UnlockBits(data);}
}
e.Graphics.DrawImageUnscaled(buffer,0,0);
}
}
}
