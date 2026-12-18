using System;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Linq;
class Nearby:IDisposable{
const int Port=43768;
UdpClient udp;RSACryptoServiceProvider rsa;string nonce=Guid.NewGuid().ToString("N");
public Dictionary<string,IPEndPoint> rooms=new Dictionary<string,IPEndPoint>();
public Dictionary<string,Tuple<IPEndPoint,byte[]>> requests=new Dictionary<string,Tuple<IPEndPoint,byte[]>>();
public string result;IPEndPoint target;
public Nearby(bool host){
udp=new UdpClient(host?Port:0);udp.EnableBroadcast=true;
if(!host){rsa=new RSACryptoServiceProvider(2048);rsa.PersistKeyInCsp=false;}}
void Send(IPEndPoint ep,string text){var b=Encoding.UTF8.GetBytes(text);udp.Send(b,b.Length,ep);}
public void Find(){Find(IPAddress.Broadcast);} public void Find(IPAddress destination){rooms.Clear();target=null;nonce=Guid.NewGuid().ToString("N");Send(new IPEndPoint(destination,Port),"AG4|F|"+nonce);}
static string Safe(string s){return new string(s.Where(c=>!char.IsControl(c)&&c!='|').Take(24).ToArray());}
public void Ask(string room,string nick){target=rooms[room];Send(target,"AG4|J|"+nonce+"|"+Safe(nick)+"|"+Convert.ToBase64String(rsa.ExportParameters(false).Modulus));}
public void Accept(string entry,string code){
var req=requests[entry];using(var r=new RSACryptoServiceProvider(2048)){r.PersistKeyInCsp=false;
r.ImportParameters(new RSAParameters{Modulus=req.Item2,Exponent=new byte[]{1,0,1}});
Send(req.Item1,"AG4|A|"+Convert.ToBase64String(r.Encrypt(Encoding.UTF8.GetBytes(code),true)));}requests.Remove(entry);}
public void Poll(string name){
for(int i=0;i<20&&udp.Available>0;i++)try{
IPEndPoint ep=null;var b=udp.Receive(ref ep);if(b.Length>700||!Party.Local(ep.Address))continue;
var a=Encoding.UTF8.GetString(b).Split('|');if(a.Length<3||a[0]!="AG4")continue;
if(rsa==null){
if(a[1]=="F"&&a[2].Length==32)Send(ep,"AG4|R|"+a[2]+"|"+Safe(name));
if(a[1]=="J"&&a.Length==5&&requests.Count<20){var n=Convert.FromBase64String(a[4]);if(n.Length==256){
var label=Safe(a[3])+"  ·  "+ep.Address+"  ·  "+BitConverter.ToString(SHA256.Create().ComputeHash(n),0,3);requests[label]=Tuple.Create(ep,n);}}}
else if(a[1]=="R"&&a.Length==4&&a[2]==nonce&&rooms.Count<40)rooms[Safe(a[3])+"  ·  "+ep.Address]=ep;
else if(a[1]=="A"&&ep.Equals(target)){result=Encoding.UTF8.GetString(rsa.Decrypt(Convert.FromBase64String(a[2]),true));target=null;}
}catch{}}
public void Dispose(){udp.Close();if(rsa!=null)rsa.Dispose();}
}
