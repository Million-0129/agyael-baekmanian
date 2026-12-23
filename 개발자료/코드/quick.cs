using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
partial class Oshi{
Form quick;TextBox quickText;Button quickSend;Point offset;bool slide;
[DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,string text);
void QuickState(){
if(quick==null||quick.IsDisposed)return;
bool ok=group!=null;
quickText.ReadOnly=!ok;quickSend.Text=ok?"전송":"그룹";
if(!ok)quickText.Text="그룹에 먼저 참여하세요";
else if(quickText.Text=="그룹에 먼저 참여하세요")quickText.Clear();
if(ok&&!noTracking)SendMessage(quickText.Handle,0x1501,(IntPtr)1,"그룹에 메시지 보내기");}
void QuickSubmit(){
if(group==null){quick.Hide();Settings(0);return;}
string msg=quickText.Text.Trim();if(msg.Length==0)return;
if(!CheckChatLength(quick,msg))return;group.Chat(msg);quickText.Clear();Network();quickText.Focus();}
Point SafePoint(Point pos){
var a=Screen.FromPoint(pos).WorkingArea;
return new Point(Math.Max(a.Left,Math.Min(a.Right-quick.Width,pos.X)),Math.Max(a.Top,Math.Min(a.Bottom-quick.Height,pos.Y)));}
void RememberQuick(){try{File.WriteAllLines(Path.Combine(root,"quick.pos"),new[]{quick.Left.ToString(),quick.Top.ToString()});}catch{}}
void Quick(){
if(quick!=null&&!quick.IsDisposed&&quick.Visible){quick.Hide();return;}
if(quick==null||quick.IsDisposed){
quick=new ToolForm{Text="니미하이 · 채팅창",Icon=Icon,TopMost=true,ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,BackColor=Color.White,Font=Font,StartPosition=FormStartPosition.Manual,ClientSize=new Size(432,48),KeyPreview=true};
using(var path=new GraphicsPath()){path.AddArc(0,0,32,32,180,90);path.AddArc(400,0,32,32,270,90);path.AddArc(400,16,32,32,0,90);path.AddArc(0,16,32,32,90,90);path.CloseFigure();quick.Region=new Region(path);}
quick.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
using(var pen=new Pen(Color.FromArgb(171,177,187),2)){
g.DrawLine(pen,16,1,416,1);g.DrawLine(pen,16,47,416,47);g.DrawLine(pen,1,16,1,32);g.DrawLine(pen,431,16,431,32);
g.DrawArc(pen,1,1,30,30,180,90);g.DrawArc(pen,401,1,30,30,270,90);g.DrawArc(pen,401,17,30,30,0,90);g.DrawArc(pen,1,17,30,30,90,90);}};
var grip=Place(quick,new Panel{Cursor=Cursors.SizeAll},41,6,26,36);
grip.Paint+=(s,e)=>{for(int i=0;i<6;i++)e.Graphics.FillEllipse(Brushes.Gray,10+i%2*6,10+i/2*6,3,3);};
foreach(Control c in new Control[]{grip,quick}){
c.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){slide=true;offset=quick.PointToClient(Cursor.Position);}};
c.MouseMove+=(s,e)=>{if(slide&&e.Button==MouseButtons.Left)quick.Location=SafePoint(new Point(Cursor.Position.X-offset.X,Cursor.Position.Y-offset.Y));};
c.MouseUp+=delegate{slide=false;RememberQuick();};}
var inputFace=ChatFont(11f);quick.Disposed+=delegate{inputFace.Dispose();};
quickText=Place(quick,new TextBox{BorderStyle=BorderStyle.None,Font=inputFace,MaxLength=512},71,12,159,25);
quickText.Top=(48-quickText.Height)/2;
StickerButton(quick,234,7);MoreChat(quick,296,7,34);
quickText.KeyDown+=PasteChat;quickSend=Place(quick,new Button{Text="전송"},331,7,55,34);
var close=Place(quick,new Button{Text="×",Font=new Font(Face,14)},7,7,34,34);
var history=Place(quick,new Button{Text="≡",Font=new Font(Face,14)},388,7,36,34);history.Click+=delegate{ChatWindow();};
foreach(var b in new[]{quickSend,close,history}){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;b.ForeColor=ForeColor;b.TabStop=false;}
quickSend.Click+=delegate{QuickSubmit();};close.Click+=delegate{quick.Hide();};
quick.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;quick.Hide();}else if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;QuickSubmit();}};
quick.FormClosing+=(s,e)=>{if(!exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;quick.Hide();}};
var area=Screen.FromControl(desk).WorkingArea;Point pos=new Point(area.Left+(area.Width-432)/2,area.Bottom-172);
try{var xy=File.ReadAllLines(Path.Combine(root,"quick.pos"));pos=new Point(int.Parse(xy[0]),int.Parse(xy[1]));}catch{}
quick.Location=SafePoint(pos);}
QuickState();quick.Show();quick.Activate();quickText.Focus();}
}
