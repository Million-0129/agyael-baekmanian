using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
// 백마니안 수정판 1.01 · 티비플 효과: 채팅이 화면 오른쪽에서 왼쪽으로 흘러간다 (니코니코 동화 방식)
// 메시지마다 작은 투명 창 하나. 마우스는 통과하고 포커스는 가져가지 않는다.
// 움직임은 모니터 새로고침(보통 60Hz)에 맞춘다: 흐르는 글이 있을 때만 백그라운드 스레드가 DwmFlush로 화면 갱신을 기다렸다가
// 다음 칸 이동을 UI 스레드에 넘긴다. 글이 다 지나가면 스레드도 끝난다. 동시에 최대 10개까지만 띄운다.
partial class Oshi{
bool danmaku;
sealed class Comment:PetWindow{
public double x;public int lane;public long born;public double speed;
protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x20;return p;}}
}
readonly List<Comment> comments=new List<Comment>();
double danmakuLast;volatile bool flowing;int stepQueued;Action moveStep;
[DllImport("dwmapi.dll")]static extern int DwmFlush();
void StartComments(){if(flowing)return;flowing=true;danmakuLast=watch.Elapsed.TotalMilliseconds;
if(moveStep==null){moveStep=delegate{Interlocked.Exchange(ref stepQueued,0);if(!IsDisposed)MoveComments();};FormClosing+=delegate{flowing=false;foreach(var c in comments)c.Dispose();comments.Clear();};}
new Thread(()=>{while(flowing){if(DwmFlush()!=0)Thread.Sleep(16);
if(flowing&&Interlocked.Exchange(ref stepQueued,1)==0){try{BeginInvoke(moveStep);}catch{flowing=false;}}}}){IsBackground=true,Name="danmaku"}.Start();}
void StopComments(){flowing=false;}
const int LaneHeight=44,MaxComments=10;
void FlyComment(string text,bool mine,bool preview=false){
if((!danmaku&&!preview)||quiet||string.IsNullOrWhiteSpace(text))return;
if(comments.Count>=MaxComments){comments[0].Dispose();comments.RemoveAt(0);}
var a=Screen.FromControl(desk).WorkingArea;
using(var font=new Font(Face,20,FontStyle.Bold))using(var path=new GraphicsPath()){
path.AddString(text,font.FontFamily,(int)FontStyle.Bold,font.Size*1.33f,new Point(4,4),StringFormat.GenericDefault);
var r=Rectangle.Ceiling(path.GetBounds());int w=r.Right+8,h=Math.Max(LaneHeight-4,r.Bottom+8);
var bmp=new Bitmap(w,h);
using(var g=Graphics.FromImage(bmp)){g.Clear(MaskColor);g.SmoothingMode=SmoothingMode.None;
using(var pen=new Pen(Color.FromArgb(30,30,36),5){LineJoin=LineJoin.Round})g.DrawPath(pen,path);
using(var fill=new SolidBrush(mine?Color.FromArgb(255,236,150):Color.White))g.FillPath(fill,path);}
// 무작위 높이: 화면 위에서 60% 안. 막 들어온 글과 겹치면 최대 8번 다시 뽑는다
int span=Math.Max(1,a.Height*3/5-h),top=a.Top+16,lane=top+rng.Next(span);
for(int t=0;t<8;t++){bool hit=false;foreach(var c in comments)if(Math.Abs(c.lane-lane)<h&&c.x+c.Width>a.Right-40){hit=true;break;}
if(!hit)break;lane=top+rng.Next(span);}
var win=new Comment{Passive=true,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,BackColor=MaskColor,TransparencyKey=MaskColor,ClientSize=new Size(w,h),BackgroundImage=bmp,BackgroundImageLayout=ImageLayout.None,lane=lane,x=a.Right,born=watch.ElapsedMilliseconds};
win.speed=(a.Width+w)/7.0;
win.Location=new Point(a.Right,lane);
win.Disposed+=delegate{bmp.Dispose();};
comments.Add(win);win.Show();}
StartComments();}
void MoveComments(){
double now=watch.Elapsed.TotalMilliseconds;double dt=Math.Min(0.1,(now-danmakuLast)/1000.0);danmakuLast=now;
for(int i=comments.Count-1;i>=0;i--){var c=comments[i];
c.x-=c.speed*dt;
if(c.IsDisposed||c.x+c.Width<Screen.FromControl(c).WorkingArea.Left||(quiet&&!c.IsDisposed)){c.Dispose();comments.RemoveAt(i);continue;}
c.Left=(int)c.x;}
if(comments.Count==0)StopComments();}
}
