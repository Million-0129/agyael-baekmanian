using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
// 자동 업데이트
// 공개 GitHub 저장소의 최신 릴리스를 확인한다. 토큰·로그인 없음, 보내는 정보 없음(GitHub에는 접속 IP만 보임).
// 새 exe는 서명(RSA-SHA256)을 확인한 뒤에만 교체한다. 비밀 열쇠는 배포자 PC에만 있고 여기에는 공개 열쇠만 있다(UpdateKeys).
// 서명 대상: "agyael-baekmanian\n<버전>\n<exe SHA-256>"  → 예전 버전 파일을 새 버전인 척 올려도 통과하지 못한다.
partial class Oshi{
const string UpdateRepo="Million-0129/agyael-baekmanian";
const string UpdateAsset="Agyael-Baekmanian.exe";
// 믿는 서명 열쇠(공개 열쇠) 목록. 이 중 하나로 서명된 릴리스만 설치한다.
// [0] 1.02~1.05 배포 열쇠(이전 관리자 보관)  [1] 원작자(ebuls) — 1.04부터 원작자가 직접 배포
static readonly string[] UpdateKeys={
"<RSAKeyValue><Modulus>0PhYwnvte7uc+JiS+K/+vbP78/ywt3E2dV4qAEl8m3mTNcw0duEOIK360UeRwNM+dRfIHxyNCFP5EmSDOwmRI1gZTpQrb1NP/vI7I6LVZRK2+jBdnqXVCsv94S6K13FEbN8bJyadtDmgICI0g9CxBnzZ+oHbIJhD0SIDVkOv4zF0RUEQ3ZyFlYojTewaFbl8pa91TZbiWAxWCBpZFwlDrZOEFe3reXPiqnuoeXxDp9KiqQAsNHvnkV5nTvPttRl97+aHA1LYiQFOiticHO+W1lf0tf7AQmxQd+/NHuOvuC7gNGvDFRo05J25ljNnwoGNnnQi/HiaeJwn/qU1tsjruzvAh5uHQ/UbwUX62jDm/HWcT/sMqJrdrjvlqy1QbEaEpb8ETUkJdgWPExaFBNgyDTeddJJW6424l0qxf1g0LpH94cMd+4/jQGCzqqzDgnsloLxkowSca7ohTefoeZepHl0vpzFaShNkX00yXBIhD4NncbAxTCFVC4S6fTW0xuxN</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>",
"<RSAKeyValue><Modulus>te44o16+v2r/8b0cqO3c3IwVkwsf+CzCyVJbiCWCT+/TJO1CKEUSJ4ui9A5eh9Nc2IJDEscyCKFZvq7i3hPvoKgQcPCqvtONKKUsNE4oJ/8/moNw+sT+H6E7X3nb3xAlEi/EypcPm7CJynjNTtYaExsZsnx/gbgz3jCgTUQnC/UlNvTfVnbqBXuasDs8ulBf7sWISIt5cNDMLp9H9XDPlL738IMb/4wr9a1Elmn1ecHq3Bx4LIPh4g7JSIY9hnhLjJ3WIPVyTNHrykBtFWKA+w3kdSM6l0WEiepPEf6DI2RMD6KWFvlWpUQimlG4uaGqUXxgUFGn2I5Mza0CgKXEUfB9Ayw3xA2uzMG/9wFq/EfS4Y8M6ydON8aw3HJcUT/Z96s0aZNHiEg7W0O53CLkuZTIPXs4pTiPXMxgpw8G71yQjx5KwH2rw9ENPiyh04MIsTahsDpuzKYIwg7SrxXuJIzTPtXjbqeabjBor8yvepwTNVx/XzVhu0Yc0BSYunb5</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>"};
bool autoUpdate=true;
static bool justUpdated;
class Release{public string version,exeUrl,sigUrl,page;}
Release newer;string announced="";bool updating,checking,manualPending,confirming;
Panel updateNote;long noteUntil;
string NoticeFile{get{return Path.Combine(root,"update-notice.txt");}}
void DismissUpdate(){
noteUntil=0;if(updateNote!=null){updateNote.Dispose();updateNote=null;}}
void ShowUpdateNote(string number){
DismissUpdate();
if(!desk.Visible||quiet)return;
updateNote=new Panel{Bounds=new Rectangle(2,1,216,57),BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle};
var title=new Label{Text="새 버전 "+number+"  ·  업데이트 가능",TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.Black,Bounds=new Rectangle(0,0,214,23),AutoEllipsis=true};
updateNote.Controls.Add(title);
var now=new Button{Text="지금 업데이트",FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(4,23,126,29),BackColor=Color.FromArgb(230,246,237),ForeColor=Color.Black,Cursor=Cursors.Hand};
var later=new Button{Text="나중에",FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(134,23,76,29),BackColor=Color.White,ForeColor=Color.Black,Cursor=Cursors.Hand};
now.FlatAppearance.BorderColor=later.FlatAppearance.BorderColor=Color.Silver;
now.Click+=delegate{ApplyUpdate();};later.Click+=delegate{UpdateLater();};
updateNote.Controls.Add(now);updateNote.Controls.Add(later);
updateNote.Visible=false;desk.Controls.Add(updateNote);updateNote.BringToFront();RefreshUpdateNote();}
void RefreshUpdateNote(){
if(updateNote==null)return;
long t=watch.ElapsedMilliseconds;
if(quiet||!autoUpdate||!desk.Visible||(noteUntil!=0&&t>=noteUntil)){DismissUpdate();return;}
bool show=!held&&!drag&&flight==null&&(group==null||!pops.ContainsKey(group.id));
if(show&&noteUntil==0)noteUntil=t+20000;
if(updateNote.Visible!=show)updateNote.Visible=show;}
void MarkUpdate(string number){
announced=number;
try{Directory.CreateDirectory(root);File.WriteAllText(NoticeFile,number);}catch(Exception ex){Report(ex);}}
System.Windows.Forms.Timer updateTimer;Label versionLabel;

static void CleanOldExe(){
var old=Application.ExecutablePath+".old";if(!File.Exists(old))return;
new Thread(()=>{for(int i=0;i<20&&File.Exists(old);i++){try{File.Delete(old);}catch{Thread.Sleep(500);}}}){IsBackground=true}.Start();}

void StartUpdates(){
if(basic)return;
try{if(File.Exists(NoticeFile))announced=File.ReadAllText(NoticeFile).Trim();}catch(Exception ex){Report(ex);}
updateTimer=new System.Windows.Forms.Timer{Interval=15000};
updateTimer.Tick+=delegate{updateTimer.Interval=30*60*1000;if(autoUpdate)CheckUpdate(false);};
updateTimer.Start();FormClosing+=delegate{updateTimer.Dispose();};
if(!justUpdated)return;justUpdated=false;
var file=Path.Combine(root,"update-completed.txt");
try{Directory.CreateDirectory(root);if(File.Exists(file)&&File.ReadAllText(file).Trim()==Version)return;
File.WriteAllText(file,Version);}catch(Exception ex){Report(ex);}
MessageBox.Show(this,"니미하이 "+Version+" 업데이트 완료"+UpdateSummary(Version),"이번 버전에서 달라진 점");}
static string UpdateSummary(string version){
if(version=="2.23")return "\n\n• 대화를 가로 1080픽셀 PNG로 캡처해요.\n• 좋아 스티커를 10장에 추가했어요.";
if(version=="2.22")return "\n\n• 재접속 시 입장 알림 반복을 줄였어요.\n• 게임한판 스티커를 10장에 추가했어요.\n• 이미지 원본 전송과 저장, 512×384 그림판을 지원해요.\n• 그림과 스티커에 마우스를 올리면 확대돼요.";
if(version=="2.21")return "\n\n• 채팅 입력창과 내역, 말풍선 글꼴을 바꿨어요.\n• 앑, 뷁처럼 좁게 보이던 글자도 또렷하게 표시해요.";
if(version=="1.21")return "\n\n• 돈벌러가자와 무리야를 각 10장에 추가했어요.\n• 잠수 상태, 클릭 통과, 방해금지를 설정할 수 있어요.\n• 채팅 이미지 붙여넣기와 메시지 복사를 지원해요.";
if(version=="1.20")return "\n\n• 이름이 니미하이로 바뀌었어요.\n• 내 입장과 친구의 새 입장 연출을 표시해요.\n• 채팅 내역에서 링크를 확인하고 Chrome으로 열 수 있어요.\n• 움직이는 스티커의 말풍선 표시 시간을 늘렸어요.";
if(version=="1.19")return "\n\n• 캐릭터 바깥의 투명 여백을 자동으로 제외해요.\n• 쌓인 캐릭터의 말풍선을 머리 위에 순서대로 표시해요.\n• 캐릭터 우클릭으로 방향키 이동을 시작해요.\n• 그림 우클릭 저장과 더보기 메뉴의 대화 범위 캡처를 추가했어요.";
if(version=="1.18")return "\n\n• 일반 스티커 7종 추가 · 침묵, 어서와, 축하, 나가자, 갸웃, 기뻐, 힘내\n• 스티커를 꾹 눌러 옮기면 순서가 저장돼요\n• 스티커 선택창을 한 줄 5개로 정리하고 GIF 배지 추가\n• 채팅 내역 움짤 깜빡임 개선\n• ";
return "";}

static string Fetch(string url,int limit,out byte[] bytes){
ServicePointManager.SecurityProtocol|=(SecurityProtocolType)3072;
var q=(HttpWebRequest)WebRequest.Create(url);q.UserAgent="Agyael-Baekmanian-Updater";q.Accept="application/vnd.github+json, application/octet-stream";q.Timeout=20000;q.ReadWriteTimeout=30000;
using(var r=(HttpWebResponse)q.GetResponse()){
var host=r.ResponseUri.Host.ToLowerInvariant();
if(!(host=="github.com"||host.EndsWith(".github.com")||host.EndsWith(".githubusercontent.com")))throw new Exception("예상하지 못한 주소: "+host);
using(var s=r.GetResponseStream())using(var m=new MemoryStream()){var buf=new byte[65536];int n;
while((n=s.Read(buf,0,buf.Length))>0){m.Write(buf,0,n);if(m.Length>limit)throw new Exception("파일이 너무 커요.");}
bytes=m.ToArray();}}
return Encoding.UTF8.GetString(bytes);}

void CheckUpdate(bool manual){
if(updating||confirming)return;
if(checking){manualPending|=manual;return;}
checking=true;
new Thread(()=>{
Release found=null;string error=null;
try{byte[] b;var json=Fetch("https://api.github.com/repos/"+UpdateRepo+"/releases/latest",1<<20,out b);
var d=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
var tag=((string)d["tag_name"]).TrimStart('v','V');
if(Newer(tag,Version)){var r=new Release{version=tag,page=(string)d["html_url"]};
foreach(var o in (System.Collections.IEnumerable)d["assets"]){var a=(Dictionary<string,object>)o;var name=(string)a["name"];var url=(string)a["browser_download_url"];
if(name==UpdateAsset)r.exeUrl=url;else if(name==UpdateAsset+".sig")r.sigUrl=url;}
if(r.exeUrl!=null&&r.sigUrl!=null)found=r;}}
catch(WebException e){var resp=e.Response as HttpWebResponse;error=resp!=null&&resp.StatusCode==HttpStatusCode.NotFound?"아직 올라온 릴리스가 없어요.":"인터넷 연결을 확인하세요.";}
catch(Exception e){error=e.Message;}
try{BeginInvoke((Action)delegate{checking=false;bool ask=manual||manualPending;manualPending=false;if(ask||autoUpdate)UpdateFound(found,ask,error);});}catch{}
}){IsBackground=true}.Start();}

static bool Newer(string a,string b){Version x,y;return System.Version.TryParse(a,out x)&&System.Version.TryParse(b,out y)&&x>y;}

void UpdateFound(Release r,bool manual,string error){
if(r==null){if(manual)MessageBox.Show(error??("최신 버전("+Version+")을 쓰고 있어요."),"업데이트 확인");return;}
if(updating||confirming)return;
newer=r;
if(versionLabel!=null){versionLabel.Text="업데이트 "+r.version+" ›";versionLabel.ForeColor=Color.FromArgb(19,90,60);versionLabel.BackColor=Color.FromArgb(230,246,237);versionLabel.TextAlign=ContentAlignment.MiddleCenter;versionLabel.SetBounds(484,610,164,30);}
if(manual){if(announced!=r.version)MarkUpdate(r.version);ApplyUpdate();return;}
if(announced==r.version)return;
ShowUpdateNote(r.version);
if(!quiet&&tray!=null)try{tray.ShowBalloonTip(8000,"니미하이 "+r.version+" 업데이트","눌러서 업데이트를 확인하세요. 런처 오른쪽 아래에서도 열 수 있어요.",ToolTipIcon.Info);}catch(Exception ex){Report(ex);}
if(tray!=null||updateNote!=null||Visible)MarkUpdate(r.version);}

void UpdateLater(){DismissUpdate();MessageBox.Show("런처 오른쪽 아래의 버전 표시를 클릭하면 나중에 업데이트할 수 있어요.","업데이트 보류");}
bool ConfirmUpdate(){
using(var f=new Form{Text="니미하이 업데이트",Icon=Icon,Font=Font,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(440,208)}){
var message=new Label{AutoSize=true,MaximumSize=new Size(398,0),Location=new Point(20,18),Text="니미하이 "+Version+" → "+newer.version+"\n\n업데이트하면 현재 채팅 내역과 그림이 사라집니다.\n필요한 내용은 먼저 저장해 주세요.\n앱이 다시 시작되면 그룹에 자동으로 연결됩니다."};
f.Controls.Add(message);
int y=Math.Max(150,message.Bottom+16);f.ClientSize=new Size(440,y+54);
Place(f,new Button{Text="업데이트",DialogResult=DialogResult.OK},186,y,110,36);
var cancel=Place(f,new Button{Text="취소",DialogResult=DialogResult.Cancel},304,y,110,36);
f.CancelButton=cancel;f.ActiveControl=cancel;return f.ShowDialog()==DialogResult.OK;}}
void ApplyUpdate(){
if(newer==null){CheckUpdate(true);return;}
if(updating||confirming)return;
DismissUpdate();confirming=true;
try{if(!ConfirmUpdate()){UpdateLater();return;}}
finally{confirming=false;}
updating=true;var r=newer;if(versionLabel!=null)versionLabel.Text="받는 중...";
new Thread(()=>{
string error=null;string path=Application.ExecutablePath;
try{byte[] exe,sig;Fetch(r.exeUrl,40<<20,out exe);var sigText=Fetch(r.sigUrl,1<<16,out sig).Replace("\r","").Trim().Split('\n');
if(sigText.Length!=2||sigText[0]!=r.version)throw new Exception("서명의 버전이 맞지 않아요.");
string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(exe)).Replace("-","").ToLowerInvariant();
var message=Encoding.UTF8.GetBytes("agyael-baekmanian\n"+r.version+"\n"+hash);
var signature=Convert.FromBase64String(sigText[1]);bool trusted=false;
foreach(var key in UpdateKeys)using(var rsa=new RSACryptoServiceProvider()){rsa.FromXmlString(key);if(rsa.VerifyData(message,CryptoConfig.MapNameToOID("SHA256"),signature)){trusted=true;break;}}
if(!trusted)throw new Exception("서명이 맞지 않아요. 받은 파일을 쓰지 않았어요.");
var fresh=path+".new";File.WriteAllBytes(fresh,exe);
if(File.Exists(path+".old"))File.Delete(path+".old");
File.Move(path,path+".old");
try{File.Move(fresh,path);}catch{File.Move(path+".old",path);throw;}}
catch(UnauthorizedAccessException){error="이 폴더에는 파일을 바꿀 권한이 없어요. 다운로드 페이지를 열게요.";}
catch(Exception e){error=e.Message;}
try{BeginInvoke((Action)delegate{
updating=false;
if(error!=null){if(versionLabel!=null)versionLabel.Text="업데이트 "+r.version+" ›";
if(error.StartsWith("이 폴더")){MessageBox.Show(error,"니미하이 업데이트");try{Process.Start(r.page);}catch{}}
else MessageBox.Show("업데이트하지 못했어요.\n"+error,"니미하이 업데이트");return;}
var args=Environment.GetCommandLineArgs().Skip(1).Where(a=>a!="--updated").Select(a=>"\""+a.Replace("\"","")+"\"").ToList();args.Add("--updated");
SaveSettings();try{Process.Start(new ProcessStartInfo(path,string.Join(" ",args)){WorkingDirectory=Application.StartupPath,UseShellExecute=false});}catch(Exception e){MessageBox.Show("새 버전을 실행하지 못했어요. 직접 다시 실행해 주세요.\n"+e.Message);}
Quit();});}catch{}
}){IsBackground=true}.Start();}
}
