using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net;
using System.Windows.Forms;

// D1은 멤버 행과 별도 전송. 128×96, 픽셀당 4비트, 파일 디코더를 사용하지 않는다.
partial class Party{
public class Drawing{public string owner;public byte[] pixels;}
public Queue<Drawing> drawings=new Queue<Drawing>();
readonly Queue<string> pictureIds=new Queue<string>();
public void SendDrawing(byte[] pixels){
if(pixels.Length!=6144||members.Count<2||!host&&(DateTime.Now-last).TotalSeconds>=(Online?10:6))throw new InvalidOperationException();
string packet="D1\n"+id+"\n"+Guid.NewGuid().ToString("N")+"\n"+Convert.ToBase64String(pixels);
WriteDrawing(packet,id);}
void WriteDrawing(string packet,string owner){
if(Online){relay.Send(Pack(DateTime.UtcNow.Ticks+"\n"+packet));return;}
byte[] data=Pack(packet);
if(!host){udp.Send(data,data.Length);return;}
foreach(var peer in members.Values)if(peer.ep!=null&&peer.id!=owner)udp.Send(data,data.Length,peer.ep);}
void ReadDrawing(string[] a,int offset,IPEndPoint ep){
if(a.Length!=offset+4||drawings.Count>=12)return;
string owner=a[offset+1],number=a[offset+2],raw=a[offset+3];Peer peer;Guid unique;
if(owner==id||!members.TryGetValue(owner,out peer)||(!Online&&host&&!object.Equals(peer.ep,ep)))return;
if(number.Length!=32||!Guid.TryParseExact(number,"N",out unique)||raw.Length!=8192||pictureIds.Contains(owner+number))return;
byte[] data=Convert.FromBase64String(raw);if(data.Length!=6144)return;
pictureIds.Enqueue(owner+number);if(pictureIds.Count>200)pictureIds.Dequeue();
drawings.Enqueue(new Drawing{owner=owner,pixels=data});
if(host)WriteDrawing("D1\n"+owner+"\n"+number+"\n"+raw,owner);}
}
partial class Oshi{
static readonly Color[] inks={Color.White,Color.FromArgb(36,35,42),Color.Gray,Color.SaddleBrown,Color.Crimson,Color.Coral,Color.Gold,Color.YellowGreen,Color.SeaGreen,Color.Teal,Color.SkyBlue,Color.RoyalBlue,Color.MidnightBlue,Color.MediumPurple,Color.HotPink,Color.Pink};
static Bitmap DrawingBitmap(byte[] data){
var b=new Bitmap(128,96);
for(int i=0;i<12288;i++)b.SetPixel(i%128,i/128,inks[(data[i/2]>>(4*(i%2)))&15]);return b;}
static void DrawPixels(Graphics g,Image image,Rectangle box){
var state=g.Save();g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
g.DrawImage(image,box,0,0,image.Width,image.Height,GraphicsUnit.Pixel);g.Restore(state);}
sealed class Pad:Control{
public byte[] data=new byte[6144];public int ink=1,size=2;
readonly Stack<byte[]> undo=new Stack<byte[]>();Point lastPoint;bool down;
public Pad(){DoubleBuffered=true;BackColor=Color.White;Cursor=Cursors.Cross;Size=new Size(512,384);}
void Snapshot(){
if(undo.Count>=32){var items=undo.ToArray();undo.Clear();for(int i=30;i>=0;i--)undo.Push(items[i]);}
undo.Push((byte[])data.Clone());}
public void Undo(){if(undo.Count>0){data=undo.Pop();Invalidate();}}
public void ResetPad(){Snapshot();Array.Clear(data,0,data.Length);Invalidate();}
Point Cell(MouseEventArgs e){return new Point(Math.Min(127,Math.Max(0,e.X/4)),Math.Min(95,Math.Max(0,e.Y/4)));}
void Dot(int x,int y){
for(int v=y-size/2;v<y-size/2+size;v++)for(int u=x-size/2;u<x-size/2+size;u++){
if(u<0||u>=128||v<0||v>=96)continue;int pos=v*64+u/2,shift=(u%2)*4;
data[pos]=(byte)((data[pos]&~(15<<shift))|(ink<<shift));}}
void Stroke(Point end){
int dx=end.X-lastPoint.X,dy=end.Y-lastPoint.Y,count=Math.Max(1,Math.Max(Math.Abs(dx),Math.Abs(dy)));
for(int i=0;i<=count;i++)Dot(lastPoint.X+i*dx/count,lastPoint.Y+i*dy/count);
var a=lastPoint;lastPoint=end;Invalidate(new Rectangle((Math.Min(a.X,end.X)-size)*4,(Math.Min(a.Y,end.Y)-size)*4,(Math.Abs(dx)+2*size+1)*4,(Math.Abs(dy)+2*size+1)*4));}
protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Snapshot();down=Capture=true;lastPoint=Cell(e);Stroke(lastPoint);}
protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(down)Stroke(Cell(e));}
protected override void OnMouseUp(MouseEventArgs e){if(down)Stroke(Cell(e));down=Capture=false;base.OnMouseUp(e);}
protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)down=false;base.OnMouseCaptureChanged(e);}
protected override void OnPaint(PaintEventArgs e){
var r=e.ClipRectangle;
for(int y=Math.Max(0,r.Top/4);y<Math.Min(96,(r.Bottom+3)/4);y++)for(int x=Math.Max(0,r.Left/4);x<Math.Min(128,(r.Right+3)/4);){
int c=(data[y*64+x/2]>>(4*(x%2)))&15,start=x++;
while(x<128&&((data[y*64+x/2]>>(4*(x%2)))&15)==c)x++;
if(c!=0)using(var b=new SolidBrush(inks[c]))e.Graphics.FillRectangle(b,start*4,y*4,(x-start)*4,4);}}
}
Form drawingWindow;
void Pencil(Control parent,int x,int y){
var b=Place(parent,new Button{Text="그림",TextAlign=ContentAlignment.MiddleRight,Padding=new Padding(0),FlatStyle=FlatStyle.Flat,BackColor=Color.White,Cursor=Cursors.Hand},x,y,54,34);
b.Paint+=(s,e)=>{using(var pen=new Pen(Color.DimGray,3)){e.Graphics.DrawLine(pen,6,20,15,11);e.Graphics.FillRectangle(Brushes.DimGray,4,21,2,2);}};
b.FlatAppearance.BorderColor=Color.LightGray;b.Click+=delegate{OpenPad();};}
void OpenPad(){
if(group==null){MessageBox.Show("먼저 그룹에 참여하세요.");return;}
if(quick!=null&&quick.Visible)quick.Hide();
if(drawingWindow!=null&&!drawingWindow.IsDisposed){drawingWindow.WindowState=FormWindowState.Normal;drawingWindow.Activate();return;}
var destination=group;var f=drawingWindow=new Form{Text="아갤 뭐해 · 그림 보내기 · "+group.name,Icon=Icon,Font=Font,BackColor=Color.White,ClientSize=new Size(544,552),MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle,StartPosition=FormStartPosition.CenterScreen,KeyPreview=true};
var pad=Place(f,new Pad(),16,58,512,384);
f.Paint+=(s,e)=>e.Graphics.DrawRectangle(Pens.LightGray,15,57,513,385);
var sample=Place(f,new Panel{BackColor=inks[1],BorderStyle=BorderStyle.FixedSingle},16,15,32,28);
for(int i=0;i<inks.Length;i++){int index=i;var c=Place(f,new Button{FlatStyle=FlatStyle.Flat,BackColor=inks[i],Cursor=Cursors.Hand,AccessibleName=inks[i].Name},56+i*30,16,26,26);
c.FlatAppearance.BorderColor=Color.Silver;c.Click+=delegate{pad.ink=index;sample.BackColor=inks[index];};}
var width=Place(f,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},16,458,96,30);
width.Items.AddRange(new object[]{"1 px","2 px","4 px","8 px"});width.SelectedIndex=1;width.SelectedIndexChanged+=delegate{pad.size=1<<width.SelectedIndex;};
Btn(f,"지우개",120,454,84,()=>{pad.ink=0;sample.BackColor=Color.White;});
Btn(f,"실행 취소",212,454,100,pad.Undo);Btn(f,"전체 지우기",320,454,110,pad.ResetPad);
f.KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.Z){pad.Undo();e.SuppressKeyPress=true;}};
Place(f,new Label{Text="128 × 96 px   ·   그림은 1.10부터 보여요.",TextAlign=ContentAlignment.MiddleLeft},16,502,360,34);
Btn(f,"그룹에 보내기",382,502,146,()=>{
if(group!=destination){MessageBox.Show(f,"그룹이 변경됐어요. 그림판을 다시 열어 주세요.");return;}
if(!Array.Exists(pad.data,b=>b!=0)){MessageBox.Show(f,"그림을 먼저 그려 주세요.");return;}
try{destination.SendDrawing(pad.data);}catch{MessageBox.Show(f,"보내지 못했어요. 친구가 접속했는지 확인하고 다시 시도하세요.");return;}
var data=pad.data;f.Close();DisplayDrawing(destination.id,data);});
f.FormClosed+=delegate{drawingWindow=null;};f.Show();f.Activate();}
void DisplayDrawing(string owner,byte[] data){
Party.Peer p;if(group==null||!group.members.TryGetValue(owner,out p))return;
bool mine=owner==group.id;var bitmap=DrawingBitmap(data);
AddChat(owner,p.name,"그림",mine,bitmap);
if(mine)ChatNotice(p,pet,false,bitmap);
else if(friends.ContainsKey(owner))ChatNotice(p,friends[owner].Controls[1],false,bitmap);}
void EnlargeDrawing(Bitmap image){
using(var copy=new Bitmap(image))using(var view=new Form{Text="그림 크게 보기",BackColor=Color.White,ClientSize=new Size(512,384),StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
view.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right)DrawingMenu(view,copy);};
view.Paint+=(s,e)=>DrawPixels(e.Graphics,copy,view.ClientRectangle);view.ShowDialog(chatWin);}}
}

