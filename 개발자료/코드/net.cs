using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Linq;
partial class Party:IDisposable{
public string toss="";public DateTime tossExpiry;
// 1.01 확장: 던지기 허용(allow), 캐릭터 그림 해시(sprite), 던진 대상(target).
// 0.8.0과 호환되도록 6번째 칸(toss) 뒤에 "~확장"으로 붙인다. 0.8.0은 이 칸을 해석하지 못해 무시할 뿐 연결은 유지된다.
// 1.03 확장: 인사말(greet, 20자). 확장 칸의 4번째 자리에 UTF-8 → base64url로 붙인다.
public int entryEffect;
public bool Together{get{return members.Count>1&&(host||(DateTime.Now-last).TotalSeconds<(Online?10:6));}}
public class Peer{public bool stack;public string request="",support="";public int effect;public string toss="";public string id,name,state,msg,seq;public DateTime seen;public IPEndPoint ep;public bool allow;public string sprite="",target="",greet="";}
public Dictionary<string,Peer> members=new Dictionary<string,Peer>();
public string name,code,id=Guid.NewGuid().ToString("N"),message="",seq="",status="연결 대기"; public bool host;
public bool allowToss;public string tossTarget="",greeting="";
static string Encode(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+','-').Replace('/','_');}
static string Decode(string s){try{s=s.Replace('-','+').Replace('_','/');s=s.PadRight(s.Length+(4-s.Length%4)%4,'=');return Encoding.UTF8.GetString(Convert.FromBase64String(s));}catch{return "";}}
// 캐릭터 그림: 내 그림(blob)과 받은 그림(id → blob). blob은 "해시|png64|png64|png64"
public string mySprite="",mySpriteHash="";public Dictionary<string,string> sprites=new Dictionary<string,string>();public int spriteVersion;
DateTime spriteSent=DateTime.MinValue;int spriteMembers;bool spriteDirty=true;
public void SetSprite(string blob){if(blob==mySprite)return;mySprite=blob;mySpriteHash=blob.Split('|')[0];spriteDirty=true;}
UdpClient udp;IPEndPoint server;byte[] key;DateTime last,started=DateTime.Now;
public static bool Local(IPAddress a){byte[] b=a.GetAddressBytes();return b.Length==4&&(b[0]==10||b[0]==127||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31);}
public Party(string title,string invite,string address){
host=invite==null;name=title;
if(host){key=new byte[32];using(var r=RandomNumberGenerator.Create())r.GetBytes(key);
udp=new UdpClient(new IPEndPoint(IPAddress.Parse(address),0));
code=udp.Client.LocalEndPoint+"#"+Convert.ToBase64String(key);}
else{code=invite.Trim();var a=invite.Trim().Split('#');var b=a[0].Split(':');server=new IPEndPoint(IPAddress.Parse(b[0]),int.Parse(b[1]));key=Convert.FromBase64String(a[1]);if(!Local(server.Address)||key.Length!=32)throw new Exception();udp=new UdpClient(0);udp.Connect(server);}
}
byte[] Pack(string text){
using(var aes=Aes.Create())using(var mac=new HMACSHA256(key))using(var sha=SHA256.Create()){
aes.Key=sha.ComputeHash(key);var raw=Encoding.UTF8.GetBytes(text);
using(var t=aes.CreateEncryptor()){var data=aes.IV.Concat(t.TransformFinalBlock(raw,0,raw.Length)).ToArray();return data.Concat(mac.ComputeHash(data)).ToArray();}}}
string Open(byte[] buf){if(buf.Length<64||buf.Length>30000)return null;
using(var aes=Aes.Create())using(var mac=new HMACSHA256(key))using(var sha=SHA256.Create()){
int n=buf.Length-32;var tag=mac.ComputeHash(buf,0,n);int diff=0;for(int i=0;i<32;i++)diff|=tag[i]^buf[n+i];if(diff!=0)return null;
aes.Key=sha.ComputeHash(key);aes.IV=buf.Take(16).ToArray();using(var t=aes.CreateDecryptor())return Encoding.UTF8.GetString(t.TransformFinalBlock(buf,16,n-16));}}
static string Clean(string s,int max){return new string(s.Where(c=>!char.IsControl(c)).Take(max).ToArray());}
static string Row(Peer p){return string.Join("\t",p.id,p.name,p.state,p.seq,p.msg)+"\t"+p.toss+"~"+(p.allow?"1":"0")+"."+p.sprite+"."+p.target+"."+Encode(p.greet)+"."+p.effect+"."+(p.stack?"1":"0")+"."+p.request+"."+p.support;}
void Read(string s,IPEndPoint ep){var a=s.Split('\t');if((a.Length!=5&&a.Length!=6)||a[0]==id||a[0].Length!=32)return;
if(departed.Contains(a[0]))return;Peer p;if(!members.TryGetValue(a[0],out p)){if(members.Count>=12)return;members[a[0]]=p=new Peer{id=a[0]};}
p.name=Clean(a[1],15);p.state=Clean(a[2],30);p.seq=Clean(a[3],32);p.msg=Clean(a[4],512);p.seen=DateTime.Now;p.ep=ep;
p.stack=false;p.request=p.support="";p.effect=0;p.toss="";p.allow=false;p.sprite="";p.target="";p.greet="";
if(a.Length==6){var t=a[5].Split('~');p.toss=Clean(t[0],110);
if(t.Length>1){var x=t[1].Split('.');p.allow=x[0]=="1";
if(x.Length>1)p.sprite=new string(x[1].Where(char.IsLetterOrDigit).Take(16).ToArray());
if(x.Length>2)p.target=new string(x[2].Where(char.IsLetterOrDigit).Take(32).ToArray());
if(x.Length>3&&x[3].Length<=120)p.greet=Clean(Decode(x[3]),20);
int fx;if(x.Length>4&&int.TryParse(x[4],out fx)&&fx>=1&&fx<=14)p.effect=fx;
p.stack=x.Length>5&&x[5]=="1";if(host&&x.Length>6&&x[6].Length<=98)p.request=x[6];}}}
// 그림 메시지: "I\n주인id\nblob" (blob 최대 18000자, 해시가 맞아야 받는다)
const int SpriteMax=18000;
bool TakeSprite(string owner,string blob){
if(owner==id||owner.Length!=32||blob.Length>SpriteMax||!members.ContainsKey(owner))return false;
var parts=blob.Split('|');if(parts.Length<2||parts.Length>4)return false;
string old;if(sprites.TryGetValue(owner,out old)&&old==blob)return false;
sprites[owner]=blob;spriteVersion++;return true;}
bool SpriteDue(DateTime now){
if(mySprite==""||members.Count<2)return false;
bool due=spriteDirty||members.Count>spriteMembers||(now-spriteSent).TotalSeconds>60;
spriteMembers=members.Count;if(due){spriteDirty=false;spriteSent=now;}return due;}
DateTime expires;public void Chat(string s){expires=DateTime.Now.AddSeconds(3);message=Clean(s,512);seq=Guid.NewGuid().ToString("N");}
public void Pulse(string nick,string state){
var now=DateTime.Now;if(now>expires){seq="";message="";}
bool tossing=now<tossExpiry;
members[id]=new Peer{id=id,name=Clean(nick,15),state=Clean(state,30),seq=seq,msg=message,toss=tossing?toss:"",target=tossing?tossTarget:"",stack=stackOK,request=DateTime.UtcNow<validUntil?order:"",effect=entryEffect,allow=allowToss,sprite=mySpriteHash,greet=Clean(greeting,20),seen=now};
PumpFiles();
foreach(var k in members.Where(k=>(now-k.Value.seen).TotalSeconds>(Online?60:30)).Select(k=>k.Key).ToArray())DropPeer(k);
if(Online){Remote(now);return;}
for(int i=0;i<48&&udp.Available>0;i++)try{
IPEndPoint ep=null;var data=udp.Receive(ref ep);if(!Local(ep.Address))continue;
var s=Open(data);if(s==null)continue;var a=s.Split('\n');
if(Extra(a,0,ep))continue;
if(a[0]=="D1"){ReadDrawing(a,0,ep);continue;}
if(host&&a.Length==2&&a[0]=="P")Read(a[1],ep);
if(!host&&a.Length>=3&&a[0]=="G"){last=now;name=Clean(a[1],24);foreach(var row in a.Skip(2))Read(row,ep);Snapshot(a.Skip(2));}
if(a.Length==3&&a[0]=="I"&&TakeSprite(a[1],a[2])&&host){var fwd=Pack(s);foreach(var p in members.Values)if(p.ep!=null&&p.id!=a[1])udp.Send(fwd,fwd.Length,p.ep);}
}catch{}
ResolveStacks();status=host?"방장":(now-last).TotalSeconds<6?"연결됨":(now-started).TotalSeconds<6?"연결 중":"응답 없음 · 코드 / 정원 / 방화벽 확인";
byte[] sprite=SpriteDue(now)?Pack("I\n"+id+"\n"+mySprite):null;
if(host){if(members.Count<2)return;var packet=Pack("G\n"+Clean(name,24)+"\n"+string.Join("\n",members.Values.Select(Row)));
foreach(var p in members.Values)if(p.ep!=null){udp.Send(packet,packet.Length,p.ep);if(sprite!=null)udp.Send(sprite,sprite.Length,p.ep);}}
else{var packet=Pack("P\n"+Row(members[id]));udp.Send(packet,packet.Length);if(sprite!=null)udp.Send(sprite,sprite.Length);}
}
public void Dispose(){if(Online){if(!finishing)relay.Dispose();}else udp.Close();}
}
