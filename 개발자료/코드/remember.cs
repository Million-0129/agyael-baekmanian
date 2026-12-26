using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Security.Cryptography;
partial class Oshi{
TextBox roomTitle;
string lastSaved;
string GroupFile{get{return Path.Combine(dir,"group.dat");}}
byte[] Entropy(){return Encoding.UTF8.GetBytes("Agyael.Group.1/"+Path.GetFileName(dir));}
void RememberGroup(){
if(group==null||basic)return;
string raw=(group.host?"H":"J")+"\n"+group.code+"\n"+(group.name??"");
if(raw==lastSaved)return;
lastSaved=raw;
try{
var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(raw),Entropy(),DataProtectionScope.CurrentUser);
string file=GroupFile,tmp=file+".tmp";
File.WriteAllBytes(tmp,bytes);
if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
}catch(Exception ex){Report(ex);hint.Text="그룹 저장 실패 · 이번 연결만 유지됩니다.";}}
void ForgetGroup(){
try{File.Delete(GroupFile);if(group!=null)group.SayBye();lastSaved=null;LeaveGroup();}
catch(Exception ex){Report(ex);MessageBox.Show("저장된 그룹을 지우지 못했어요. 다시 시도해 주세요.");}}
void RestoreGroup(){
lastSaved=null;if(basic||!File.Exists(GroupFile))return;
try{
Settings(-1);
var raw=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(GroupFile),Entropy(),DataProtectionScope.CurrentUser));
var a=raw.Split('\n');if(a.Length!=3||(a[0]!="H"&&a[0]!="J"))throw new InvalidDataException();
var online=a[1].StartsWith("AG1-");bool own=a[0]=="H";
int idx=online?0:connection.Items.IndexOf("LAN "+a[1].Split(':')[0]);
if(!online&&idx<1)idx=connection.Items.Count>1?1:0;
connection.SelectedIndex=idx;
group=Party.Restore(a[2],a[1],own);
lastSaved=raw;connection.Enabled=false;
if(own)roomTitle.Text=group.name;
if(own&&!online)Watch();
hint.Text=own?"저장한 그룹을 다시 열었어요. 기존 코드를 그대로 사용하세요.":"저장한 그룹에 자동 연결 중 · 방장이 접속하면 다시 만나요.";
Network();
}catch(Exception ex){Report(ex);LeaveGroup();if(hint!=null)hint.Text="자동 연결 실패 · 네트워크 확인 후 다시 참여하세요.";}}
}

