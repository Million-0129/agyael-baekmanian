using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
// 1.01 · 친구 캐릭터: 그림 주고받기, 산책, 이름표, 던지기
partial class Oshi{
bool allowThrow,tagsAlways=true;

// ── 내 캐릭터 그림을 작게 줄여 보낼 묶음으로 만든다 ──
string spriteKey,spriteBlob="";
const int SpriteBudget=17000;
string MySprite(){
string key=selected+"|"+(photo==cat)+"|"+(motionSet[0]!=null);
if(key==spriteKey)return spriteBlob;spriteKey=key;
try{
var walkA=motionSet[0]??(photo==cat?frames[0]:null);var walkB=motionSet[1]??(photo==cat?frames[1]:null);
var parts=new List<string>{Png(photo,48)};if(walkA!=null&&walkB!=null){parts.Add(Png(walkA,48));parts.Add(Png(walkB,48));}
if(parts.Sum(x=>x.Length)>SpriteBudget)parts=new List<string>{Png(photo,48)};
if(parts[0].Length>SpriteBudget)parts=new List<string>{Png(photo,32)};
if(parts[0].Length>SpriteBudget){spriteBlob="";return spriteBlob;}
string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(string.Join("|",parts)))).Replace("-","").Substring(0,12).ToLowerInvariant();
spriteBlob=hash+"|"+string.Join("|",parts);}
catch(Exception e){Report(e);spriteBlob="";}
return spriteBlob;}
static string Png(Image src,int max){
var crop=Crop(src);int m=Math.Max(crop.Width,crop.Height),t=Math.Min(max,m);
int w=Math.Max(1,crop.Width*t/m),h=Math.Max(1,crop.Height*t/m);
using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
using(var g=Graphics.FromImage(b)){g.InterpolationMode=m%t==0?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(src,new Rectangle(0,0,w,h),crop,GraphicsUnit.Pixel);}
using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Png);return Convert.ToBase64String(ms.ToArray());}}}
static Bitmap FromPng(string b64){
using(var ms=new MemoryStream(Convert.FromBase64String(b64)))using(var im=Image.FromStream(ms,false,true)){
if(im.Width<1||im.Height<1||im.Width>64||im.Height>64)throw new InvalidDataException();return new Bitmap(im);}}

// ── 친구 캐릭터 창 ──
sealed class FriendWindow:PetWindow{
public Label tag,stateTag;public Font nameFont,stateFont;public PictureBox pic;public string blob;public bool allow,grabbed;
public Image idle;public Image[] left=new Image[2],right=new Image[2];public bool walks,owned;
public double x;public int dir=-1,tickCount,rest;
public void Free(){if(owned){foreach(var im in new[]{idle,left[0],left[1],right[0],right[1]})if(im!=null)im.Dispose();}owned=false;idle=null;left=new Image[2];right=new Image[2];walks=false;}
protected override void Dispose(bool disposing){if(disposing){if(pic!=null)pic.Image=null;Free();}base.Dispose(disposing);
if(disposing){if(nameFont!=null)nameFont.Dispose();if(stateFont!=null)stateFont.Dispose();nameFont=stateFont=null;}}
}
FriendWindow Friend(Party.Peer p){
Form f;if(friends.TryGetValue(p.id,out f))return (FriendWindow)f;
var v=new FriendWindow{Passive=true,Icon=Icon,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,BackColor=MaskColor,TransparencyKey=MaskColor,StartPosition=FormStartPosition.Manual,ClientSize=new Size(148,94),Opacity=desk.Opacity};
TrackPet(v);v.nameFont=new Font(Face,9);v.stateFont=new Font(Face,8);
v.stateTag=new Label{BackColor=Color.White,ForeColor=Color.DimGray,TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false,AutoEllipsis=true,Font=v.stateFont,Visible=false};
v.tag=new Label{BackColor=Color.White,ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle,TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false,AutoEllipsis=true,Font=v.nameFont,Visible=false};
v.pic=new PixelPet{Bounds=new Rectangle(56,58,36,36),SizeMode=PictureBoxSizeMode.Zoom};
v.Controls.Add(v.tag);v.Controls.Add(v.pic);v.Controls.Add(v.stateTag);
DefaultLook(v);
var a=Screen.FromControl(desk).WorkingArea;v.x=a.Left+rng.Next(Math.Max(1,a.Width-v.Width));v.dir=rng.Next(2)==0?-1:1;v.Location=new Point((int)v.x,FriendY(a,v));
string id=p.id;
v.pic.MouseDown+=(s,e)=>GrabFriend(id,e);v.pic.MouseMove+=(s,e)=>PullFriend(id,e);v.pic.MouseUp+=(s,e)=>ReleaseFriend(id,e);
v.pic.Cursor=Cursors.Hand;
friends[p.id]=v;return v;}
void DefaultLook(FriendWindow v){v.Free();v.idle=cat;v.left[0]=frames[0];v.left[1]=frames[1];v.right[0]=frames[2];v.right[1]=frames[3];v.walks=true;v.blob=null;v.pic.Image=cat;}
void ApplySprite(FriendWindow v,string blob){
if(blob==v.blob)return;
if(blob==null){DefaultLook(v);return;}
try{var parts=blob.Split('|');var idle=FromPng(parts[1]);
v.Free();v.owned=true;v.idle=idle;v.blob=blob;
if(parts.Length>=4){for(int i=0;i<2;i++){var l=FromPng(parts[2+i]);v.left[i]=l;var r=new Bitmap(l);r.RotateFlip(RotateFlipType.RotateNoneFlipX);v.right[i]=r;}v.walks=true;}
FitFrames(v.idle,v.left[0],v.left[1],v.right[0],v.right[1]);v.pic.Image=v.idle;}
catch{DefaultLook(v);v.blob=blob;}}
int FriendY(Rectangle a,Form v){return edge==1?a.Top:a.Bottom-v.Height;}

// Network()에서 친구마다 호출: 그림·이름표·던지기 반영
void ShowFriend(Party.Peer p,bool fresh){
var v=Friend(p);v.allow=p.allow;
string blob;ApplySprite(v,group.sprites.TryGetValue(p.id,out blob)?blob:null);
string state=p.state??"";
if(v.tag.Text!=p.name||v.stateTag.Text!=state){
v.tag.Text=p.name;v.stateTag.Text=state;
var nameSize=TextRenderer.MeasureText(p.name,v.nameFont);var stateSize=TextRenderer.MeasureText(state,v.stateFont);
int w=Math.Min(146,nameSize.Width+14),h=Math.Min(28,nameSize.Height+8);
int sw=Math.Min(146,stateSize.Width+12),sh=Math.Min(55-h,stateSize.Height+4);
v.tag.SetBounds((148-w)/2,56-h,w,h);v.stateTag.SetBounds((148-sw)/2,55-h-sh,sw,sh);}
bool hover=OverPet(v.pic,v.PointToClient(Cursor.Position));
TakeFlight(p);
bool showTag=!Carrying(p.id)&&(!fresh||quiet||!chatBubble)&&!pops.ContainsKey(p.id)&&!v.grabbed&&!airborne.ContainsKey(p.id)&&(tagsAlways||hover);
v.tag.Visible=showTag;v.stateTag.Visible=showTag&&state.Length>0;
if(v.Visible!=desk.Visible)v.Visible=desk.Visible;}

// 친구 산책: 내 화면 작업표시줄(또는 상단) 줄을 따라 각자 걷는다. 초당 약 15번.
long nextFriendStep;
void WalkFriends(){
long now=watch.ElapsedMilliseconds;if(now<nextFriendStep||friends.Count==0)return;nextFriendStep=now+66;
var a=Screen.FromControl(desk).WorkingArea;
foreach(var pair in friends){
var v=pair.Value as FriendWindow;if(OnHead(pair.Key)||v==null||v.IsDisposed||v.grabbed||airborne.ContainsKey(pair.Key))continue;
v.tickCount++;bool moving=false;
if(v.rest>0)v.rest--;
else{v.x+=v.dir*3;moving=true;
if(v.x<=a.Left||v.x>=a.Right-v.Width){v.dir=-v.dir;v.x=Math.Max(a.Left,Math.Min(a.Right-v.Width,v.x));v.rest=15+rng.Next(30);}
else if(rng.Next(300)==0){v.rest=20+rng.Next(60);if(rng.Next(2)==0)v.dir=-v.dir;}}
Image next;int top=58;
if(moving&&v.walks){int f=(v.tickCount/4)%2;next=v.dir<0?v.left[f]:v.right[f];}
else{next=v.idle;if(moving)top=58+((v.tickCount/4)%2)*2;}
if(v.pic.Image!=next)v.pic.Image=next;if(v.pic.Top!=top)v.pic.Top=top;
var dest=new Point((int)v.x,FriendY(a,v));if(v.Location!=dest)v.Location=dest;}}

// 친구 던지기 (상대가 "남에게 던져지기 허용"을 켠 경우만)
Point friendOffset;List<KeyValuePair<long,Point>> friendTrail=new List<KeyValuePair<long,Point>>();
void GrabFriend(string id,MouseEventArgs e){
if(e.Button!=MouseButtons.Left)return;Form f;if(!friends.TryGetValue(id,out f))return;var v=(FriendWindow)f;
if(!v.allow&&!(allowStack&&group!=null&&group.members.ContainsKey(id)&&group.members[id].stack)){Say(v.tag.Text+" 님은 던지기를 허용하지 않았어요.");return;}
airborne.Remove(id);v.grabbed=true;v.tag.Visible=false;v.stateTag.Visible=false;v.pic.SizeMode=PictureBoxSizeMode.Zoom;v.pic.SetBounds(56,58,36,36);
var c=Cursor.Position;friendOffset=new Point(c.X-v.Left,c.Y-v.Top);friendTrail.Clear();friendTrail.Add(new KeyValuePair<long,Point>(watch.ElapsedMilliseconds,c));}
void PullFriend(string id,MouseEventArgs e){
Form f;if(!friends.TryGetValue(id,out f))return;var v=(FriendWindow)f;if(!v.grabbed||e.Button!=MouseButtons.Left)return;
var c=Cursor.Position;long now=watch.ElapsedMilliseconds;v.Location=new Point(c.X-friendOffset.X,c.Y-friendOffset.Y);
friendTrail.Add(new KeyValuePair<long,Point>(now,c));friendTrail.RemoveAll(t=>now-t.Key>100&&friendTrail.Count>2);}
void ReleaseFriend(string id,MouseEventArgs e){
Form f;if(!friends.TryGetValue(id,out f))return;var v=(FriendWindow)f;if(!v.grabbed||e.Button!=MouseButtons.Left)return;v.grabbed=false;
if(friendTrail.Count==1&&OnHead(id))return;
if(StackDrop(id))return;
if(!v.allow){v.x=v.Left;DropRider(id);return;}
long now=watch.ElapsedMilliseconds;var c=Cursor.Position;var first=friendTrail.Count>0?friendTrail[0]:new KeyValuePair<long,Point>(now,c);
double span=Math.Max(0.016,(now-first.Key)*0.001),vx=(c.X-first.Value.X)/span,vy=(c.Y-first.Value.Y)/span;
if(now-friendTrail[friendTrail.Count-1].Key>110){vx=0;vy=0;}
var a=Screen.FromControl(desk).WorkingArea;int W=Math.Max(1,a.Width-v.Width),H=Math.Max(1,a.Height-v.Height);
int x=(int)Flight.Clamp(v.Left-a.Left,0,W),y=(int)Flight.Clamp(v.Top-a.Top,0,H);
var fl=new Flight{x=x,y=y,vx=Flight.Clamp(vx,-1950,1950),vy=Flight.Clamp(vy,-1550,1800),limits=new Rectangle(0,0,W,H)};
airborne[id]=new GuestFlight{f=fl,start=now,last=now};
if(group!=null){group.toss=string.Join(",",Guid.NewGuid().ToString("N"),W,H,x,y,(int)fl.vx,(int)fl.vy);group.tossTarget=id;group.tossExpiry=DateTime.Now.AddSeconds(1.6);if(!group.Online)BeginInvoke(new Action(Network));}}

// 누군가 나를 던졌을 때: 내 화면 크기에 맞춰 같은 비율로 날아간다
void ThrownByFriend(int[] d){
if(!allowThrow||held||drag||!desk.Visible)return;
Recover();var a=Screen.FromControl(desk).WorkingArea;
var bounds=new Rectangle(a.Left,a.Top,Math.Max(0,a.Width-desk.Width),Math.Max(0,a.Height-desk.Height));
double sx=(double)bounds.Width/d[0],sy=(double)bounds.Height/d[1];
Pose(5);normalSize=pixels;
flight=new Flight{x=bounds.Left+d[2]*sx,y=bounds.Top+d[3]*sy,limits=bounds,vx=Flight.Clamp(d[4]*sx,-1950,1950),vy=Flight.Clamp(d[5]*sy,-1550,1800)};
desk.Location=new Point((int)flight.x,(int)flight.y);previous=watch.ElapsedMilliseconds;pet.SizeMode=PictureBoxSizeMode.StretchImage;}
}
