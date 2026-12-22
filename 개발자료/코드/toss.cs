using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
class Flight{
public double x,y,vx,vy;public int hits;public bool done;public Rectangle limits;public double squash;
public static double Clamp(double v,double a,double b){return Math.Max(a,Math.Min(b,v));}
public static bool Throw(double x,double y,double age){return age<0.11&&x*x+y*y>=390*390;}
public void Advance(double dt){
while(dt>0&&!done){double t=Math.Min(dt,0.008);dt-=t;
vy+=2350*t;vx*=Math.Exp(-0.72*t);x+=vx*t;y+=vy*t;
if(x<limits.Left||x>limits.Right){x=Clamp(x,limits.Left,limits.Right);vx*=-0.52;}
if(y<limits.Top){y=limits.Top;vy=Math.Abs(vy)*0.28;}
if(y>=limits.Bottom){y=limits.Bottom;hits++;squash=0.6;
if(hits>=2||vy<340){done=true;}else{vy=-vy*0.29;vx*=0.57;}}
}}
}
partial class Oshi{
class GuestFlight{public Flight f;public long start,last;}
Dictionary<string,GuestFlight> airborne=new Dictionary<string,GuestFlight>();
Dictionary<string,string> lastThrow=new Dictionary<string,string>();
// 친구 행의 toss가 새로 바뀌었으면 비행 시작. target이 비어 있으면 보낸 사람 자신의 캐릭터,
// 있으면 그 사람이 던진 대상(나 또는 다른 친구)의 캐릭터가 날아간다.
void TakeFlight(Party.Peer who){
string s=who.toss,old;
if(string.IsNullOrEmpty(s)||(lastThrow.TryGetValue(who.id,out old)&&old==s))return;
lastThrow[who.id]=s;var a=s.Split(',');int[] d=new int[6];bool good=a.Length==7;
for(int i=0;i<6&&good;i++)good=int.TryParse(a[i+1],out d[i]);
if(!(good&&d[0]>=1&&d[0]<=32768&&d[1]>=1&&d[1]<=32768&&d[2]>=0&&d[2]<=d[0]&&d[3]>=0&&d[3]<=d[1]&&d[4]>=-1950&&d[4]<=1950&&d[5]>=-1550&&d[5]<=1800))return;
string target=string.IsNullOrEmpty(who.target)?who.id:who.target;
if(group!=null&&target==group.id){ThrownByFriend(d);return;}
Form v;if(!friends.TryGetValue(target,out v))return;var fw=v as FriendWindow;if(fw!=null&&fw.grabbed)return;
var f=new Flight{x=d[2],y=d[3],vx=d[4],vy=d[5],limits=new Rectangle(0,0,d[0],d[1])};
airborne[target]=new GuestFlight{f=f,last=watch.ElapsedMilliseconds,start=watch.ElapsedMilliseconds};}
List<string> flyKeys=new List<string>(12);
void FlyFriends(){
if(airborne.Count==0)return;
long now=watch.ElapsedMilliseconds;
var area=Screen.FromControl(desk).WorkingArea;flyKeys.Clear();flyKeys.AddRange(airborne.Keys);foreach(var id in flyKeys){
Form v;if(!friends.TryGetValue(id,out v)||v.IsDisposed){airborne.Remove(id);continue;}
var g=airborne[id];var f=g.f;double dt=Math.Min(.12,(now-g.last)/1000.0);g.last=now;
f.squash=Math.Max(0,f.squash-dt*2.4);f.Advance(dt);
var pic=(PictureBox)v.Controls[1];
if((f.done&&f.squash<=0)||now-g.start>6500){pic.SizeMode=PictureBoxSizeMode.Zoom;pic.SetBounds(56,58,36,36);var fw=v as FriendWindow;if(fw!=null){fw.x=v.Left;fw.rest=20;}airborne.Remove(id);continue;}
var a=area;
v.Location=new Point(a.Left+(int)((a.Width-v.Width)*f.x/f.limits.Width),a.Top+(int)((a.Height-v.Height)*f.y/f.limits.Height));
double k=Math.Max(f.squash,f.done?0:Flight.Clamp(f.vy/1800,0,.36));var crop=Crop(pic.Image);int m=Math.Max(crop.Width,crop.Height);
int w=Math.Max(1,(int)Math.Round(36.0*crop.Width/m*(1+.48*k))),h=Math.Max(1,(int)Math.Round(36.0*crop.Height/m*(1-k)));
pic.SizeMode=PictureBoxSizeMode.StretchImage;pic.SetBounds((148-w)/2,94-h,w,h);
}}

long floorUntil;Rectangle floor;Flight flight;Stopwatch watch=Stopwatch.StartNew();long previous,changed;int normalSize;
struct TracePoint{public long time;public Point pos;}
TracePoint[] trail=new TracePoint[32];int head,count;
void Sample(Point p,long t){
if(count>0&&trail[(head+count-1)%32].pos==p)return;
if(count==32){head=(head+1)%32;count--;}
trail[(head+count)%32]=new TracePoint{time=t,pos=p};count++;
while(count>1&&t-trail[head].time>100){head=(head+1)%32;count--;}
changed=t;}
void Recover(){if(flight==null)return;flight=null;Pose(-1);pet.SizeMode=PictureBoxSizeMode.Zoom;pet.SetBounds((220-pixels)/2,60,pixels,pixels);desk.Height=60+pixels;}
void Grab(object sender,MouseEventArgs e){
Recover();floorUntil=pauseUntil=0;if(e.Button!=MouseButtons.Left)return;
held=true;drag=false;talk.Visible=false;motion.Interval=15;
var p=Cursor.Position;start=new Point(p.X-desk.Left,p.Y-desk.Top);
head=count=0;Sample(p,watch.ElapsedMilliseconds);lastDragDraw=-100;}
void Pull(object sender,MouseEventArgs e){
if(held&&e.Button==MouseButtons.Left)TrackPointer(Cursor.Position);}
void TrackPointer(Point p){
long now=watch.ElapsedMilliseconds;int x=p.X-start.X,y=p.Y-start.Y;
if(!drag){if(Math.Abs(x-desk.Left)+Math.Abs(y-desk.Top)<=4)return;drag=true;Pose(4);}
if(now-lastDragDraw<14||trail[(head+count-1)%32].pos==p)return;
Sample(p,now);lastDragDraw=now;desk.Location=new Point(x,y);if(pops.Count>0)UpdatePops();}
void ReleasePet(object sender,MouseEventArgs e){
if(e.Button!=MouseButtons.Left)return;held=false;if(!drag){Speak();return;}drag=false;
long now=watch.ElapsedMilliseconds;var p=Cursor.Position;var a=Screen.FromPoint(p).WorkingArea;
var bounds=new Rectangle(a.Left,a.Top,Math.Max(0,a.Width-desk.Width),Math.Max(0,a.Height-desk.Height));
var first=trail[head];var span=Math.Max(0.016,(now-first.time)*0.001);
double vx=(p.X-first.pos.X)/span,vy=(p.Y-first.pos.Y)/span;
desk.Location=new Point((int)Flight.Clamp(p.X-start.X,bounds.Left,bounds.Right),(int)Flight.Clamp(p.Y-start.Y,bounds.Top,bounds.Bottom));
if(group!=null&&StackDrop(group.id)){Pose(-1);return;}
if(!Flight.Throw(vx,vy,(now-changed)*0.001)){Pose(-1);pauseUntil=now+1600;rest=0;SaveSettings();return;}
Pose(5);normalSize=pixels;
flight=new Flight{x=desk.Left,y=desk.Top,limits=bounds,vx=Flight.Clamp(vx,-1950,1950),vy=Flight.Clamp(vy,-1550,1800)};
if(Math.Abs(vy)<220)flight.vy=-350;
if(group!=null){group.tossTarget="";group.toss=string.Join(",",Guid.NewGuid().ToString("N"),bounds.Width,bounds.Height,desk.Left-bounds.Left,desk.Top-bounds.Top,(int)flight.vx,(int)flight.vy);group.tossExpiry=DateTime.Now.AddSeconds(1.6);if(!group.Online)BeginInvoke(new Action(Network));}
previous=now;pet.SizeMode=PictureBoxSizeMode.StretchImage;if(pops.Count>0)UpdatePops();}
void Fly(){
long now=watch.ElapsedMilliseconds;double dt=Math.Min(0.07,(now-previous)/1000.0);previous=now;
var f=flight;int before=f.hits;
f.squash=Math.Max(0,f.squash-dt*2.4);f.Advance(dt);Pose(f.squash>0?6:5);
if(f.hits>before&&before==0)Sound();
desk.Location=new Point((int)Math.Round(f.x),(int)Math.Round(f.y));
double k=Math.Max(f.squash,f.done?0:Flight.Clamp(f.vy/1800,0,0.36));
int w=normalSize,h=normalSize;
var crop=Crop(pet.Image);if(crop.Width>crop.Height)h=Math.Max(1,(int)Math.Round((double)h*crop.Height/crop.Width));else w=Math.Max(1,(int)Math.Round((double)w*crop.Width/crop.Height));
int tw=(int)Math.Min(216,Math.Round(w*(1+0.48*k))),th=Math.Max(1,(int)Math.Round(h*(1-k)));
var box=new Rectangle((220-tw)/2,60+normalSize-th,tw,th);if(pet.Bounds!=box)pet.Bounds=box;
if(f.done&&f.squash<=0){Recover();SaveSettings();rest=20;floorUntil=now+3500;floor=new Rectangle(f.limits.Left,f.limits.Bottom,f.limits.Width,0);}}}
