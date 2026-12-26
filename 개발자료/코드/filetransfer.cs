using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Security.Cryptography;
partial class Party{
public readonly HashSet<string> departed=new HashSet<string>();
bool finishing;
void DropPeer(string who){members.Remove(who);if(sprites.Remove(who))spriteVersion++;}
void Retire(string who){
if(departed.Count>=128)departed.Clear();
departed.Add(who);DropPeer(who);}
public void SayBye(){
try{
string msg="BY2\n"+id;
if(Online){relay.Finish(Pack(DateTime.UtcNow.Ticks+"\n"+msg));finishing=true;}
else for(int j=0;j<2;j++)WriteDrawing(msg,id);
}catch(SocketException){}}
public const int MaxFile=20*1024*1024;
const int Unit=10240;
public sealed class Photo{
public string owner,number,digest;public byte[] bytes;
public bool[] got;public int count,position;
public DateTime expires,next;public HashSet<string> audience;
public Queue<int> retry=new Queue<int>();}
public readonly Queue<Photo> files=new Queue<Photo>();
readonly Dictionary<string,Photo> receiving=new Dictionary<string,Photo>();
readonly Dictionary<string,Photo> sending=new Dictionary<string,Photo>();
readonly Queue<string> completed=new Queue<string>();
public bool FileActive{get{return receiving.Count>0||sending.Values.Any(x=>x.position<x.count||x.retry.Count>0);}}
static string Digest(byte[] data){using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(data));}
public void SendFile(byte[] data){
if(!Together||data.Length<10||data.Length>MaxFile)throw new InvalidOperationException();
var photo=new Photo{owner=id,number=Guid.NewGuid().ToString("N"),bytes=data,digest=Digest(data)};
Offer(photo);PumpFiles();}
void Offer(Photo p){
if(sending.Count>=4)throw new InvalidOperationException();
p.count=(p.bytes.Length+Unit-1)/Unit;p.position=0;
p.audience=new HashSet<string>(members.Keys.Where(k=>k!=id&&k!=p.owner));
if(host&&p.audience.Count==0)return;
p.expires=DateTime.UtcNow.AddMinutes(5);sending.Add(p.number,p);}
void Emit(Photo p,int index){
int start=index*Unit;
string body="F2\n"+p.owner+"\n"+p.number+"\n"+p.digest+"\n"+p.bytes.Length+"\n"+index+"\n"+(index<0?"-":Convert.ToBase64String(p.bytes,start,Math.Min(Unit,p.bytes.Length-start)));
if(!host){WriteDrawing(body,id);return;}
var active=p.audience.Where(k=>members.ContainsKey(k)).ToArray();
if(Online){if(active.Length>0)WriteDrawing(body+"\n"+string.Join(",",active),p.owner);}
else{var buf=Pack(body);foreach(string key in active){var ep=members[key].ep;if(ep!=null)udp.Send(buf,buf.Length,ep);}}}
DateTime nextPump;
void PumpFiles(){
if(receiving.Count==0&&sending.Count==0)return;
var now=DateTime.UtcNow;if(now<nextPump)return;nextPump=now.AddMilliseconds(75);
int budget=4;
foreach(var p in sending.Values.ToArray()){
if(now>p.expires){sending.Remove(p.number);continue;}
if(Online&&(relay.error!=""||relay.Busy))continue;
while(budget>0&&(p.position<p.count||p.retry.Count>0)){
int index=p.retry.Count>0?p.retry.Peek():p.position;
Emit(p,index);if(p.retry.Count>0)p.retry.Dequeue();else p.position++;
budget--;if(p.position==p.count)p.expires=now.AddSeconds(90);p.next=now.AddSeconds(1);if(Online&&relay.Busy)break;}
if(p.position==p.count&&now>=p.next&&budget>0){Emit(p,-1);budget--;p.next=now.AddSeconds(3);}}
foreach(var p in receiving.Values.ToArray()){
if(now>=p.expires){receiving.Remove(p.number);continue;}
if(now<p.next)continue;
var miss=Enumerable.Range(0,p.count).Where(i=>!p.got[i]).Take(24);
WriteDrawing("R2\n"+id+"\n"+p.number+"\n"+p.owner+"\n"+string.Join(",",miss),id);
p.next=now.AddSeconds(2);}}
bool Extra(string[] a,int o,IPEndPoint ep){
string kind=a[o];
if(kind!="F2"&&kind!="R2"&&kind!="BY2"&&kind!="K2")return false;
if(a.Length<o+2)return true;
string who=a[o+1];Peer peer;
if(who==id||!members.TryGetValue(who,out peer)||(host&&!Online&&!object.Equals(peer.ep,ep)))return true;
if(kind=="BY2"){
if(host)WriteDrawing("BY2\n"+who,who);
Retire(who);return true;}
if(a.Length<o+3)return true;
string key=a[o+2];Guid guid;Photo p;
if(!Guid.TryParseExact(key,"N",out guid))return true;
if(kind=="K2"||kind=="R2"){
if(!sending.TryGetValue(key,out p)||host&&!p.audience.Contains(who))return true;
if(kind=="K2"){if(!host||p.audience.Remove(who)&&p.audience.Count==0)sending.Remove(key);return true;}
if(a.Length!=o+5||a[o+3]!=p.owner||a[o+4].Length>160)return true;
foreach(var item in a[o+4].Split(',')){int i;if(p.retry.Count<64&&int.TryParse(item,out i)&&i>=0&&i<p.position&&!p.retry.Contains(i))p.retry.Enqueue(i);}
return true;}
if(a.Length!=o+7&&a.Length!=o+8)return true;
if(Online&&!host&&(a.Length!=o+8||!a[o+7].Split(',').Contains(id)))return true;
int len,index;
if(!int.TryParse(a[o+4],out len)||len<10||len>MaxFile||!int.TryParse(a[o+5],out index)||index< -1||index>=(len+Unit-1)/Unit||a[o+3].Length!=44)return true;
if(completed.Contains(key)){if(index<0)WriteDrawing("K2\n"+id+"\n"+key,id);return true;}
var now=DateTime.UtcNow;
if(!receiving.TryGetValue(key,out p)){
if(receiving.Count>=3||files.Count>=3||host&&sending.Count>=4)return true;
int count=(len+Unit-1)/Unit;
p=new Photo{owner=who,number=key,digest=a[o+3],bytes=new byte[len],count=count,got=new bool[count],expires=now.AddMinutes(5),next=now.AddSeconds(2)};
receiving.Add(key,p);}
if(who!=p.owner||len!=p.bytes.Length||a[o+3]!=p.digest)return true;
if(index<0){if(p.next>now.AddSeconds(1))p.next=now;return true;}
if(p.got[index])return true;
byte[] piece=Convert.FromBase64String(a[o+6]);
if(piece.Length!=Math.Min(Unit,len-index*Unit))return true;
Buffer.BlockCopy(piece,0,p.bytes,index*Unit,piece.Length);p.got[index]=true;p.position++;
p.next=now.AddSeconds(1);
if(p.position==p.count){
receiving.Remove(key);if(Digest(p.bytes)!=p.digest)return true;
if(host&&sending.Count>=4)return true;
if(host)Offer(p);
files.Enqueue(p);completed.Enqueue(key);if(completed.Count>128)completed.Dequeue();
WriteDrawing("K2\n"+id+"\n"+key,id);}
return true;}
}
