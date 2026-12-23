using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
// 방장은 연결 관계만 중계한다. 좌표·해상도는 각 PC에서 처리한다.
partial class Party{
public bool stackOK;string order="";DateTime validUntil;
public readonly Dictionary<string,string> below=new Dictionary<string,string>();
readonly Dictionary<string,string> processed=new Dictionary<string,string>();
public void StackOrder(string rider,string support){
order=Guid.NewGuid().ToString("N")+","+rider+","+support;validUntil=DateTime.UtcNow.AddSeconds(2);
if(host)ResolveStacks();}
bool Stackable(string key){Peer p;return members.TryGetValue(key,out p)&&p.stack;}
public static bool CanLink(Dictionary<string,string> links,string rider,string support){
if(rider==support||links.Any(x=>x.Value==support&&x.Key!=rider))return false;
for(int i=0;i<=12;i++){if(support==rider)return false;if(!links.TryGetValue(support,out support))return true;}return false;}
void Unseat(string rider){
string next;
do{below.Remove(rider);next=below.FirstOrDefault(x=>x.Value==rider).Key;rider=next;}while(next!=null);}
void HandleOrder(string from,string command){
if(string.IsNullOrEmpty(command)||!Stackable(from))return;
var a=command.Split(',');string old;
if(a.Length!=3||a[0].Length!=32||!Stackable(a[1])||(processed.TryGetValue(from,out old)&&old==a[0]))return;
processed[from]=a[0];string rider=a[1],support=a[2];
if(support==""){Unseat(rider);return;}
if(Stackable(support)&&CanLink(below,rider,support))below[rider]=support;}
void ResolveStacks(){
if(!host)return;
if(processed.Count>0)foreach(var k in processed.Keys.Where(k=>!members.ContainsKey(k)).ToArray())processed.Remove(k);
if(below.Count>0)foreach(var k in below.Keys.ToArray())if(below.ContainsKey(k)&&(!Stackable(k)||!Stackable(below[k])))Unseat(k);
foreach(var p in members.Values)HandleOrder(p.id,p.id==id?(DateTime.UtcNow<validUntil?order:""):p.request);
foreach(var p in members.Values){string lower;p.request="";p.support=below.TryGetValue(p.id,out lower)?lower:"";}}
public HashSet<string> firstRoster;
void Snapshot(IEnumerable<string> rows){
if(firstRoster==null&&members.Count>1)firstRoster=new HashSet<string>(members.Keys);
below.Clear();
foreach(string row in rows){
var col=row.Split('\t');if(col.Length!=6||!Stackable(col[0]))continue;
var s=col[5].Split('~');if(s.Length!=2)continue;var ext=s[1].Split('.');
if(ext.Length>7&&Stackable(ext[7])&&CanLink(below,col[0],ext[7]))below[col[0]]=ext[7];}}
}
partial class Oshi{
bool allowStack;long stackWait;string pendingRider;
void ClearTower(){riding.Clear();stackWait=0;pendingRider=null;}
readonly Dictionary<string,string> riding=new Dictionary<string,string>();
bool OnHead(string key){return riding.Count>0&&riding.ContainsKey(key);}
bool Carrying(string key){return riding.Count>0&&riding.ContainsValue(key);}
Control Body(string key){if(group==null)return null;if(key==group.id)return pet;Form v;return friends.TryGetValue(key,out v)&&!v.IsDisposed?((FriendWindow)v).pic:null;}
Rectangle BodyRect(Control b){var r=b is PictureBox?Painted((PictureBox)b):b.ClientRectangle;r.Offset(b.Parent.Left+b.Left,b.Parent.Top+b.Top);return r;}
bool BusyPet(string key){return key==group.id?held||drag||flight!=null:airborne.ContainsKey(key)||(friends.ContainsKey(key)&&((FriendWindow)friends[key]).grabbed);}
bool StackDrop(string key){
if(group==null||!allowStack)return false;
Control body=Body(key);if(body==null)return false;
var r=BodyRect(body);int best=int.MaxValue;string lower="";
foreach(var p in group.members.Values){
if(!p.stack||p.id==key||BusyPet(p.id)||!Party.CanLink(riding,key,p.id))continue;
var b=Body(p.id);if(b==null)continue;var box=BodyRect(b);
int dx=Math.Abs(r.Left+r.Width/2-box.Left-box.Width/2),dy=Math.Abs(r.Bottom-box.Top);
if(dx>Math.Max(18,box.Width/2)||dy>Math.Max(22,box.Height/3)||dx+dy>=best)continue;
best=dx+dy;lower=p.id;}
if(lower==""&&!OnHead(key)&&!Carrying(key))return false;
group.StackOrder(key,lower);if(!group.host){pendingRider=key;stackWait=watch.ElapsedMilliseconds+1100;}
if(lower!=""){riding[key]=lower;PlaceTower();}else BreakTower(key);
return lower!="";}
void BreakTower(string key){
while(key!=null){riding.Remove(key);string up=riding.FirstOrDefault(x=>x.Value==key).Key;
if(up!=null)DropRider(up);key=up;}}
void DropRider(string key){
Control b=Body(key);if(b==null||BusyPet(key)||!desk.Visible)return;
Form v=(Form)b.Parent;var a=Screen.FromControl(v).WorkingArea;var now=watch.ElapsedMilliseconds;
int w=Math.Max(1,a.Width-v.Width),h=Math.Max(1,a.Height-v.Height);
if(key==group.id){normalSize=pixels;previous=now;flight=new Flight{limits=new Rectangle(a.Left,a.Top,w,h),x=v.Left,y=v.Top,vy=30};}
else airborne[key]=new GuestFlight{start=now,last=now,f=new Flight{limits=new Rectangle(0,0,w,h),x=v.Left-a.Left,y=v.Top-a.Top,vy=30}};}
void SyncTower(){
if(group==null)return;
var links=group.below;
if(pendingRider!=null){string mine,remote;riding.TryGetValue(pendingRider,out mine);links.TryGetValue(pendingRider,out remote);
if(allowStack&&mine!=remote&&watch.ElapsedMilliseconds<stackWait)return;pendingRider=null;}
if(riding.Count==0&&links.Count==0)return;
foreach(string key in riding.Keys.ToArray())if(!links.ContainsKey(key)||(!allowStack&&(key==group.id||riding[key]==group.id))){riding.Remove(key);DropRider(key);}
foreach(var pair in links){
if((!allowStack&&(pair.Key==group.id||pair.Value==group.id))||Body(pair.Key)==null||Body(pair.Value)==null)continue;
if(!OnHead(pair.Key)){
if(pair.Key==group.id)Recover();else{airborne.Remove(pair.Key);var pic=(PictureBox)Body(pair.Key);pic.SizeMode=PictureBoxSizeMode.Zoom;pic.SetBounds(56,58,36,36);}
}riding[pair.Key]=pair.Value;}
PlaceTower();}
void PlaceTower(){
if(group==null||riding.Count==0)return;
foreach(var item in riding){
if(Carrying(item.Key))continue;
string root=item.Key;int height=0;Control b;
for(int i=0;i<12&&OnHead(root);i++){b=Body(root);if(b==null)break;height+=BodyRect(b).Height;root=riding[root];}
b=Body(root);if(b==null||OnHead(root))continue;
var area=Screen.FromControl(b.Parent).WorkingArea;
if(BodyRect(b).Top<area.Top+height&&!BusyPet(root))b.Parent.Top+=area.Top+height-BodyRect(b).Top;
string at=root;
for(int i=0;i<12;i++){
string up=null;foreach(var kv in riding)if(kv.Value==at){up=kv.Key;break;}
if(up==null||BusyPet(up))break;
Control c=Body(up);if(c==null)break;
if(up!=group.id){var v=(FriendWindow)c.Parent;if(v.pic.Image!=v.idle)v.pic.Image=v.idle;}
else if(pet.Image!=photo)Pose(-1);
var r=BodyRect(b);var rider=BodyRect(c);var loc=c.Parent.Location;
loc.Offset(r.Left+(r.Width-rider.Width)/2-rider.Left,r.Top-rider.Bottom);
if(c.Parent.Location!=loc)c.Parent.Location=loc;
if(up!=group.id)((FriendWindow)c.Parent).x=loc.X;
at=up;b=c;}}}
}
