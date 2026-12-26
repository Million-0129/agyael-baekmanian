using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Threading;

sealed class Relay:IDisposable{
const string Host="broker.emqx.io";
readonly string rx,tx;
volatile bool stopped;
volatile TcpClient socket;
readonly Queue<byte[]> outgoing=new Queue<byte[]>();
public volatile string error="중계 연결 중";
readonly Queue<byte[]> incoming=new Queue<byte[]>();
public Relay(byte[] key,bool owner){
string topic;
using(var h=new HMACSHA256(key))topic="agyael/v1/"+BitConverter.ToString(h.ComputeHash(Encoding.ASCII.GetBytes("room"))).Replace("-","").ToLowerInvariant();
rx=topic+(owner?"/in":"/out");tx=topic+(owner?"/out":"/in");
new Thread(Loop){IsBackground=true}.Start();}
public bool Busy{get{lock(outgoing)return outgoing.Count>=9;}}
public void Finish(byte[] last){lock(outgoing){outgoing.Clear();outgoing.Enqueue(last);}new Thread(delegate(){Thread.Sleep(750);Dispose();}){IsBackground=true}.Start();}
public void Send(byte[] b){lock(outgoing){if(outgoing.Count>=16)outgoing.Dequeue();outgoing.Enqueue(b);}}
public byte[] Receive(){lock(incoming)return incoming.Count==0?null:incoming.Dequeue();}
public void Dispose(){stopped=true;try{if(socket!=null)socket.Close();}catch{}}
static byte[] Str(string s){var b=Encoding.UTF8.GetBytes(s);return new byte[]{(byte)(b.Length>>8),(byte)b.Length}.Concat(b).ToArray();}
static void Write(Stream s,byte type,params byte[][] parts){
var bytes=parts.SelectMany(b=>b).ToArray();int n=bytes.Length;
using(var m=new MemoryStream()){m.WriteByte(type);do{int d=n%128;n/=128;m.WriteByte((byte)(d+(n>0?128:0)));}while(n!=0);
m.Write(bytes,0,bytes.Length);s.Write(m.GetBuffer(),0,(int)m.Length);s.Flush();}}
static int Next(Stream s){int n=s.ReadByte();if(n<0)throw new EndOfStreamException();return n;}
static byte[] Read(Stream s,out int kind){
kind=Next(s);int n=0,k=1,d;
do{d=Next(s);n+=(d&127)*k;k*=128;if(k>2097152||n>32768)throw new InvalidDataException();}while(d>127);
var b=new byte[n];int i=0;while(i<n){int r=s.Read(b,i,n-i);if(r==0)throw new EndOfStreamException();i+=r;}return b;}
void Session(Stream s,TcpClient c){
Write(s,16,Str("MQTT"),new byte[]{4,2,0,30},Str("ag"+Guid.NewGuid().ToString("N").Substring(0,20)));
int kind;var res=Read(s,out kind);if(kind!=32||res.Length!=2||res[1]!=0)throw new IOException();
Write(s,130,new byte[]{0,1},Str(rx),new byte[]{0});
res=Read(s,out kind);if(kind!=144||res.Length!=3||res[2]!=0)throw new IOException();
error="";var header=Str(rx);var last=DateTime.UtcNow;var ping=last;
while(!stopped){
for(int q=0;q<8;q++){byte[] next;lock(outgoing){next=outgoing.Count==0?null:outgoing.Dequeue();}if(next==null)break;Write(s,48,Str(tx),next);}
if((DateTime.UtcNow-ping).TotalSeconds>10){Write(s,192,new byte[0]);ping=DateTime.UtcNow;}
if((DateTime.UtcNow-last).TotalSeconds>26)throw new IOException();
if(!c.Client.Poll(40000,SelectMode.SelectRead))continue;
var data=Read(s,out kind);last=DateTime.UtcNow;
if(kind!=48||data.Length<=header.Length||!header.SequenceEqual(data.Take(header.Length)))continue;
lock(incoming){if(incoming.Count>=128)incoming.Dequeue();incoming.Enqueue(data.Skip(header.Length).ToArray());}
}}
void Loop(){while(!stopped){
try{using(var c=new TcpClient()){socket=c;c.NoDelay=true;c.ReceiveTimeout=10000;c.SendTimeout=10000;
#if LOCAL_TEST
c.Connect("127.0.0.1",18983);Session(c.GetStream(),c);
#else
var op=c.BeginConnect(Host,8883,null,null);using(var w=op.AsyncWaitHandle){if(!w.WaitOne(10000))throw new IOException();}c.EndConnect(op);
using(var tls=new SslStream(c.GetStream(),false)){tls.AuthenticateAsClient(Host,null,SslProtocols.Tls12,false);Session(tls,c);}
#endif
}}catch(Exception){error="중계 연결 실패 · 재시도 중";}finally{socket=null;}
for(int i=0;i<50&&!stopped;i++)Thread.Sleep(100);
}}
}

partial class Party{
Relay relay;long next;string prev="";
public bool Online{get{return relay!=null;}}
public static Party Internet(string title,string invite){return new Party(title,invite);}
public static Party Restore(string title,string invite,bool owner){
if(invite.StartsWith("AG1-"))return new Party(title,invite,owner);
var p=new Party(title,invite,null);
if(owner){p.udp.Close();p.udp=new UdpClient(p.server);p.host=true;}
return p;}
Party(string title,string invite,bool restoreHost=false){
host=invite==null;name=title;
if(host){key=new byte[32];using(var r=RandomNumberGenerator.Create())r.GetBytes(key);
code="AG1-"+Convert.ToBase64String(key).TrimEnd('=').Replace('+','-').Replace('/','_');}
else{code=invite.Trim();if(!code.StartsWith("AG1-")||code.Length!=47)throw new FormatException();
key=Convert.FromBase64String(code.Substring(4).Replace('-','+').Replace('_','/')+"=");if(key.Length!=32)throw new FormatException();}
if(restoreHost)host=true;relay=new Relay(key,host);}
Dictionary<string,long> stamps=new Dictionary<string,long>();
void Remote(DateTime now){
long ticks=DateTime.UtcNow.Ticks;
for(int i=0;i<64;i++){
byte[] buf=relay.Receive();if(buf==null)break;
try{string raw=Open(buf);if(raw==null)continue;var a=raw.Split('\n');long stamp;
if(a.Length<3||!long.TryParse(a[0],out stamp)||Math.Abs((double)ticks-stamp)>TimeSpan.TicksPerMinute*3)continue;
if(Extra(a,1,null))continue;
if(a[1]=="D1"){ReadDrawing(a,1,null);continue;}
if(a.Length==4&&a[1]=="I"){if(TakeSprite(a[2],a[3])&&host)relay.Send(Pack(ticks+"\nI\n"+a[2]+"\n"+a[3]));continue;}
if(host&&a[1]=="P"&&a.Length==3){
var from=a[2].Split('\t')[0];long old;
if(from.Length!=32||from==id||(stamps.TryGetValue(from,out old)&&stamp<=old))continue;
Read(a[2],null);if(members.ContainsKey(from)){stamps[from]=stamp;if(stamps.Count>64)foreach(var k in stamps.Keys.Where(x=>!members.ContainsKey(x)).ToList())stamps.Remove(k);}
}else if(!host&&a[1]=="G"&&a.Length>=4&&a.Length<=15){
long old;if(stamps.TryGetValue("host",out old)&&stamp<=old)continue;stamps["host"]=stamp;
if(!a.Skip(3).Any(row=>row.StartsWith(id+"\t")))continue;
last=now;name=Clean(a[2],24);foreach(var row in a.Skip(3))Read(row,null);Snapshot(a.Skip(3));
}}catch{}}
ResolveStacks();status=relay.error!=""?relay.error:host?"인터넷 방장":(now-last).TotalSeconds<10?"인터넷 연결됨":(now-started).TotalSeconds<12?"방장 응답 대기":"방장 대기 중 · 코드 및 정원 확인";
string payload=host?"G\n"+Clean(name,24)+"\n"+string.Join("\n",members.Values.Select(Row)):"P\n"+Row(members[id]);
if(ticks>=next||payload!=prev){relay.Send(Pack(ticks+"\n"+payload));prev=payload;next=ticks+TimeSpan.TicksPerSecond*2;}
if(SpriteDue(now))relay.Send(Pack(ticks+"\nI\n"+id+"\n"+mySprite));
}
}
