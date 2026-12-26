using System.Runtime.InteropServices;
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Collections.Specialized;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
[assembly:System.Reflection.AssemblyTitle("니미하이")]
[assembly:System.Reflection.AssemblyProduct("니미하이")]
[assembly:System.Reflection.AssemblyVersion("2.0.22.0")]
partial class Oshi:Form{
string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OshiPocket_Baekmanian"+Profile),dir;
Font spark=new Font(Face,17);[DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
[DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out RECT r);
[DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int key,out RECT r,int size);
[DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
[StructLayout(LayoutKind.Sequential)]struct RECT{public int l,t,r,b;}
Timer motion=new Timer();bool follow=true,walk=true,held=false;int direction=-1,step,rest,mode;string activity="산책 중";DateTime until;
Bitmap[] frames=new Bitmap[4];Rectangle ledge;
static Rectangle PathFor(Rectangle area,Rectangle frame,int w,int h){
var a=Rectangle.Intersect(area,frame);
if(a.Width<w+80||a.Height<60)a=area;
int y=a.Top-area.Top>=h?a.Top-h:a.Bottom-h;
return new Rectangle(a.Left,Math.Max(area.Top,Math.Min(area.Bottom-h,y)),a.Width-w,0);}
string Category(string p){
switch(p.ToLowerInvariant()){
case "clipstudiopaint":case "photoshop":case "sai":case "sai2":case "krita":case "medibangpaintpro":case "mspaint":return "그림 그리는 중";
case "chrome":case "firefox":case "msedge":case "brave":case "whale":return "웹 서핑 중";
case "discord":return "디스코드 사용 중";
case "kakaotalk":return "카카오톡 사용 중";
case "slack":return "슬랙 사용 중";
case "ffxiv_dx11":case "robloxplayerbeta":case "genshinimpact":return "게임 중";
case "spotify":case "melon":return "음악 듣는 중";
case "winword":case "notepad":case "excel":case "hwp":case "powerpnt":return "문서 작업 중";
case "code":case "devenv":return "코딩 중";
case "explorer":return "둘러보는 중";
default:return "활동 중";}}
// 펫·친구·말풍선 창: 알트탭과 작업표시줄에서 숨김(WS_EX_TOOLWINDOW).
// Passive 창은 포커스를 절대 가져가지 않고(WS_EX_NOACTIVATE) 항상 위(WS_EX_TOPMOST)에 뜬다.
// TopMost 속성을 쓰면 WinForms가 창을 띄울 때 포커스를 빼앗아 입력 중인 채팅이 끊기므로 쓰지 않는다.
class PetWindow:Form{
public bool Passive;
protected override bool ShowWithoutActivation{get{return true;}}
protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80;if(Passive)p.ExStyle|=0x08000008;return p;}}
}
class ToolForm:Form{protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80;return p;}}}
NotifyIcon tray;
bool exiting,showTitle=true;
string custom="",localTitle="";
TextBox manual;CheckBox titles;
ToolStripMenuItem modesMenu,walking;
long pauseUntil;
[DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder text,int max);
void OpenHome(){if(settingsReady&&notice!="")BindKeys();if(options!=null)options.Hide();Show();WindowState=FormWindowState.Normal;Activate();}
void Quit(){exiting=true;Close();}
protected override void OnFormClosing(FormClosingEventArgs e){
if(!exiting&&e.CloseReason==CloseReason.UserClosing){
e.Cancel=true;SaveSettings();Save();Hide();return;}
if(tray!=null){tray.Visible=false;tray.Dispose();}base.OnFormClosing(e);}
void TrayStart(){
if(Environment.OSVersion.Platform!=PlatformID.Win32NT)return;
try{var m=new ContextMenuStrip{Font=Font};m.Items.Add("런처 열기",null,(s,e)=>OpenHome());m.Items.Add("방만들기/참여하기",null,(s,e)=>Settings(0));m.Items.Add("캐릭터 표시 전환",null,(s,e)=>ToggleDesk());Convenience(m);m.Items.Add("종료",null,(s,e)=>Quit());
tray=new NotifyIcon{Icon=Icon??SystemIcons.Application,Text="니미하이",ContextMenuStrip=m,Visible=true};tray.DoubleClick+=delegate{OpenHome();};tray.BalloonTipClicked+=delegate{if(newer!=null)ApplyUpdate();};}catch(Exception ex){Report(ex);}}
void ResumeWalk(){EndMove();Recover();held=drag=false;walk=follow=walking.Checked=anchor.Checked=true;pauseUntil=floorUntil=rest=0;Sense();motion.Start();if(!desk.Visible)ToggleDesk();}
static string BrowserTitle(string title){
if(string.IsNullOrWhiteSpace(title))return "";
foreach(string word in new[]{"시크릿","비공개","InPrivate","Incognito","Private Browsing","개인 정보","로그인","비밀번호","인증 코드","password","https://","http://","@"})
if(title.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0)return "";
foreach(string suffix in new[]{" - Google Chrome"," - Microsoft Edge"," — Mozilla Firefox"," - Brave"," - Whale"," - 웨일"})
if(title.EndsWith(suffix,StringComparison.OrdinalIgnoreCase))title=title.Substring(0,title.Length-suffix.Length);
title=title.Replace("\r"," ").Replace("\n"," ").Trim();
return title.Length>22?title.Substring(0,char.IsHighSurrogate(title[21])?21:22)+"…":title;}
string StatusLine(bool groupView){
if(away!="")return away;if(mode==6)return "";
if(custom!="")return custom;
if(mode!=0)return modes[mode];
if(run)return groupView?"집중 중":"집중 중 · "+Math.Max(0,(int)Math.Ceiling((end-DateTime.Now).TotalMinutes))+"분";
return !groupView&&showTitle&&localTitle!=""?localTitle:activity;}
void SaveActivity(){
StoreOptions(Path.Combine(dir,"activity.txt"),new[]{custom,showTitle?"1":"0",mode.ToString()},ValidActivity);
foreach(ToolStripMenuItem it in modesMenu.DropDownItems)it.Checked=it.Text==modes[mode];if(syncChar!=null)syncChar();
localTitle="";until=DateTime.MinValue;Sense();Status();SharePreview(SharedState());if(share&&group!=null)Network();}
void LoadActivity(){
custom=localTitle="";mode=0;showTitle=true;
try{var a=ReadOptions(Path.Combine(dir,"activity.txt"),ValidActivity);if(a.Length==3){custom=a[0];showTitle=a[1]=="1";int n;if(int.TryParse(a[2],out n)&&n>=0&&n<modes.Length)mode=n;}}catch{}
if(manual!=null){manual.Text=custom;titles.Checked=showTitle;}
foreach(ToolStripMenuItem it in modesMenu.DropDownItems)it.Checked=it.Text==modes[mode];}

void SenseWindows(){
var h=GetForegroundWindow();if(h==desk.Handle||h==IntPtr.Zero||IsIconic(h)){localTitle="";return;}
if(edge==0){
RECT r;var a=Screen.FromHandle(h).WorkingArea;
if(DwmGetWindowAttribute(h,9,out r,16)==0||GetWindowRect(h,out r))
ledge=PathFor(a,Rectangle.FromLTRB(r.l,r.t,r.r,r.b),desk.Width,desk.Height);}
if(!share&&watch.ElapsedMilliseconds>=hoverEnd&&!talk.Visible)return;localTitle="";if(mode!=0||custom!="")return;
activity="활동 중";uint pid;GetWindowThreadProcessId(h,out pid);
try{using(var p=Process.GetProcessById((int)pid)){
var app=p.ProcessName;activity=h==Handle?"니미하이 사용 중":Category(app);
if(activity=="활동 중")activity=app.Substring(0,Math.Min(16,app.Length))+" 사용 중";
if(showTitle&&activity=="웹 서핑 중"){var buf=new StringBuilder(600);if(GetWindowText(h,buf,buf.Capacity)>0)localTitle=BrowserTitle(buf.ToString());}
}}catch{}
}
string[] modes={"자동 감지","연성 중","최애 앓는 중","게임 중","공부 중","자리 비움","활동 숨김"};
void Status(){
if(DateTime.Now<until)return;
string s=StatusLine(false);
string label=(s==""?"":s+"\n")+"●  "+nick.Text+" · 나";if(talk.Text!=label)talk.Text=label;}
int pixels=36;
long hoverEnd;
void FitPet(int n){
Recover();pixels=n;desk.Top+=pet.Width-n;pet.SetBounds((220-n)/2,60,n,n);desk.Height=n+60;floorUntil=0;Sense();
if(follow&&edge==2)desk.Top=ledge.Top;else if(!follow)RestorePoint(desk.Location);}
void ShowInfo(){
var pos=desk.PointToClient(Cursor.Position);
bool over=OverPet(pet,pos)||(talk.Visible&&talk.Bounds.Contains(pos));
if(over){bool entering=watch.ElapsedMilliseconds>=hoverEnd;hoverEnd=watch.ElapsedMilliseconds+320;if(entering){Sense();Status();}}
bool visible=!(group!=null&&(Carrying(group.id)||pops.ContainsKey(group.id)))&&!drag&&!held&&flight==null&&(away!=""||(watch.ElapsedMilliseconds<hoverEnd)||(!quiet&&DateTime.Now<until));
if(talk.Visible!=visible)talk.Visible=visible;if(talk.Image!=null&&DateTime.Now>=until)talk.Image=null;}
long nextStep,lastDragDraw;
Timer sync=new Timer{Interval=100};
void Frame(){
if(away!=""&&DateTime.UtcNow>=awayEnd)SetAway("",0);
long now=watch.ElapsedMilliseconds;
bool fast=held||drag||flight!=null;
if(desk.Visible&&(fast||now>=nextStep)){
MovePet();if(!fast)nextStep=now+30;}
if(desk.Visible&&airborne.Count>0)FlyFriends();if(desk.Visible){WalkFriends();PlaceTower();}
if(pops.Count!=0)UpdatePops();
int interval=!desk.Visible?250:moveKeys!=0?30:(held||drag||flight!=null||airborne.Count>0)?15:(!follow||!walk)?95:33;
if(motion.Interval!=interval)motion.Interval=interval;
}
void MovePet(){
if(!desk.Visible||pet.ContextMenuStrip.Visible)return;
if(drag||held){
if((Control.MouseButtons&MouseButtons.Left)!=0){TrackPointer(Cursor.Position);return;}
drag=held=false;Pose(-1);}
if(flight!=null){Fly();return;}if(movePad!=null){ArrowMove();return;}ShowInfo();if(group!=null&&OnHead(group.id))return;if(updateNote!=null&&updateNote.Visible)return;if(watch.ElapsedMilliseconds<pauseUntil)return;
if(ledge.Width<=0)DefaultPath();
bool moving=false;
if(follow){
bool vertical=edge>=3;if(watch.ElapsedMilliseconds<floorUntil){ledge=floor;vertical=false;}
if(ledge.Width<0)return;
int x=Math.Max(ledge.Left,Math.Min(ledge.Right,vertical?desk.Top:desk.Left));
if(walk&&watch.ElapsedMilliseconds>=hoverEnd&&ledge.Width>0&&rest--<=0){
int dx=Advance(speed,ref subpixel);x+=direction*dx;moving=true;
if((direction<0&&x<=ledge.Left)||(direction>0&&x>=ledge.Right)){direction=-direction;rest=28;x=Math.Max(ledge.Left,Math.Min(ledge.Right,x));}}
var dest=vertical?new Point(ledge.Top,x):new Point(x,ledge.Top);if(desk.Location!=dest)desk.Location=dest;}
if(moving&&walk)walkedSinceTick=true;if(moving)step=(step+Math.Min(8,speed))%48;Pose(moving?(direction==1?2:0)+(step<24?1:0):-1);
pet.Top=58+(moving&&step<24?0:2);}
void SetupPet(ContextMenuStrip m){
for(int i=0;i<4;i++){var b=new Bitmap(cat);if(i%2==1){using(var g=Graphics.FromImage(b)){g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;g.FillRectangle(Brushes.Transparent,8,27,16,5);g.DrawImage(cat,new Rectangle(7,26,7,4),8,27,7,4,GraphicsUnit.Pixel);g.DrawImage(cat,new Rectangle(19,27,7,4),17,27,7,4,GraphicsUnit.Pixel);}}
if(i>=2)b.RotateFlip(RotateFlipType.RotateNoneFlipX);frames[i]=new Bitmap(384,384);using(var g=Graphics.FromImage(frames[i])){g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;g.DrawImage(b,0,0,384,384);}b.Dispose();}
desk.Font=new Font(Face,9);talk.BackColor=Color.White;talk.ForeColor=ForeColor;talk.FlatAppearance.BorderSize=1;talk.SetBounds(20,6,180,48);talk.UseMnemonic=false;
pet.SetBounds(92,60,36,36);desk.Height=96;talk.Visible=false;
var link=anchor=new ToolStripMenuItem("산책 경로 사용"){Checked=true,CheckOnClick=true};link.CheckedChanged+=delegate{follow=link.Checked;if(follow)Sense();SaveSettings(18);if(settingsReady&&syncChar!=null)syncChar();};
var stroll=walking=new ToolStripMenuItem("자동 산책"){Checked=true,CheckOnClick=true};stroll.CheckedChanged+=delegate{walk=stroll.Checked;if(walk)pauseUntil=0;SaveSettings(17);if(settingsReady&&syncChar!=null)syncChar();};
var states=modesMenu=new ToolStripMenuItem("활동 표시");
foreach(string title in modes){var item=new ToolStripMenuItem(title);item.Checked=title==modes[0];states.DropDownItems.Add(item);
item.Click+=delegate{mode=Array.IndexOf(modes,title);custom="";if(manual!=null)manual.Clear();SaveActivity();};}
motion.Interval=33;motion.Tick+=delegate{Frame();};Shown+=delegate{Sense();motion.Start();};FormClosing+=delegate{motion.Stop();};}

Random rng=new Random();
Button talk,login,clock,theme,score;
PictureBox pet=new PixelPet(),avatar=new PetPreview(),room=new PictureBox();
TextBox nick,lines;NumericUpDown min;
Form desk=new PetWindow();Timer tick=new Timer();DateTime end;int stars,style;bool run,drag;Point start;
Image cat,photo;
Color mint=Color.White,pink=Color.FromArgb(245,246,248);
Button B(string s,int x,int y,int w,Action a,Color c){
var b=new Button{Text=s,Bounds=new Rectangle(x,y,w,36),BackColor=c,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,ForeColor=ForeColor};
b.FlatAppearance.BorderColor=Color.FromArgb(212,215,221);b.Click+=delegate{a();};Controls.Add(b);return b;}
Image asset(string s){if(!basic)try{return DiskImage(s=="cat"?Path.Combine(PackDir(""),"idle.png"):Path.Combine(Application.StartupPath,"배경","room.png"));}catch{}return Image.FromStream(typeof(Oshi).Assembly.GetManifestResourceStream(s+".png"));}
Oshi(){
Text="니미하이";try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}ClientSize=new Size(680,659);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
Font=new Font(Face,10);BackColor=Color.White;ForeColor=Color.FromArgb(35,37,42);
Controls.Add(new Label{Text="♥  니미하이",Font=new Font(Font,FontStyle.Bold),Bounds=new Rectangle(20,21,124,29)});
score=B("",144,12,124,OpenShop,Color.White);score.Height=36;score.Image=StickerIcon();score.ImageAlign=ContentAlignment.MiddleCenter;score.TextAlign=ContentAlignment.MiddleCenter;score.TextImageRelation=TextImageRelation.ImageBeforeText;score.Padding=Padding.Empty;score.FlatAppearance.BorderColor=Color.FromArgb(205,212,202);
score.AccessibleName="칭찬스티커 상점";FormClosed+=delegate{score.Image.Dispose();};
theme=B("",276,12,176,Decor,mint);
login=B("Google 로그인",460,12,200,Login,Color.White);
room.Bounds=new Rectangle(20,60,640,320);room.Image=asset("room");Controls.Add(room);
cat=asset("cat");
desk.Icon=Icon;desk.FormBorderStyle=FormBorderStyle.None;desk.TopMost=true;desk.BackColor=desk.TransparencyKey=MaskColor;desk.StartPosition=FormStartPosition.Manual;desk.ClientSize=new Size(220,222);desk.ShowInTaskbar=false;
var area=Screen.PrimaryScreen.WorkingArea;desk.Location=new Point(area.Right-245,area.Bottom-250);
talk=B("",0,0,220,OpenHome,Color.White);talk.Height=56;desk.Controls.Add(talk);
foreach(var pic in new[]{pet,avatar}){
pic.SizeMode=PictureBoxSizeMode.Zoom;pic.BackColor=Color.Transparent;pic.Cursor=Cursors.Hand;}
desk.Controls.Add(pet);pet.Bounds=new Rectangle(30,58,160,160);room.Controls.Add(avatar);avatar.Bounds=new Rectangle(200,32,240,236);
avatar.Click+=delegate{RoomSay(PickOne(lines.Text));};
pet.MouseDown+=Grab;pet.MouseMove+=Pull;pet.MouseUp+=ReleasePet;pet.MouseCaptureChanged+=delegate{if(!pet.Capture)held=false;};
var menu=new ContextMenuStrip{Font=Font};SetupPet(menu);TrackPet(desk);Convenience(menu);menu.Items.Add("내 캐릭터 이동  ·  방향키",null,(s,e)=>OpenMove());menu.Items.Add("런처 열기",null,(s,e)=>OpenHome());menu.Items.Add("채팅창 열기    Ctrl+Alt+I",null,(s,e)=>Quick());menu.Items.Add("채팅 내역    Ctrl+Alt+R",null,(s,e)=>ChatWindow());menu.Items.Add("캐릭터 설정",null,(s,e)=>Settings(7));menu.Items.Add(modesMenu);menu.Items.Add("산책 다시 시작",null,(s,e)=>ResumeWalk());menu.Items.Add("숨기기",null,(s,e)=>ToggleDesk());menu.Items.Add("종료",null,(s,e)=>Quit());pet.ContextMenuStrip=menu;
FormClosing+=delegate{EndMove();};
desk.FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;if(desk.Visible)ToggleDesk();}};
BuildLauncher();
room.Paint+=(s,e)=>{var g=e.Graphics;if(style>0){
for(int i=0;i<7;i++)g.DrawString(style==1?"♥":"★",spark,Brushes.Silver,14+i*97,4+(i%2)*18);}};
sync.Tick+=delegate{if(group!=null&&group.Online)Network();else if(group!=null&&group.FileActive)Network();else sync.Stop();};FormClosing+=delegate{sync.Dispose();};tick.Interval=500;tick.Tick+=(s,e)=>{RewardTick();if(updateNote!=null)RefreshUpdateNote();if((desk.Visible||share)&&!held&&!drag&&flight==null){Sense();Status();}else if(share&&mode==0&&custom==""&&!noTracking&&watch.ElapsedMilliseconds>=senseRetry)Sense();if(group==null||!group.Online)Network();if(Visible&&WindowState!=FormWindowState.Minimized&&avatar.Visible&&photo==cat){avatar.Top=32+DateTime.Now.Second%2*4;}
if(run){var t=end-DateTime.Now;if(t.TotalSeconds<=0){ToggleFocus();Award(10,"집중 완료");Sound();}else clock.Text=t.ToString(@"hh\:mm\:ss")+"  중지";}};

if(basic)root=Path.Combine(Path.GetTempPath(),"AgyaelSafe_Baekmanian");LoadUser("guest");Shown+=delegate{if(basic)Text+="  (안전 모드)";RepairStartup();try{InitSettings();}catch(Exception e){Report(e);}try{StartUpdates();}catch(Exception e){Report(e);}TrayStart();if(showDesk)desk.Show();Status();tick.Start();RestoreGroup();};FormClosing+=delegate{SaveSettings();FlushGroupTime();Save();tick.Stop();desk.Dispose();};
}
void LoadUser(string id){away="";LeaveGroup();if(run)ToggleFocus();dir=Path.Combine(root,id);Directory.CreateDirectory(dir);string[] a=File.Exists(dir+"/info")?File.ReadAllLines(dir+"/info"):new[]{"모찌","0","0","오늘도 만나러 왔네!","한 컷만 더 그려볼까?","손목 풀고 물 한 잔 ♡"};
if(a.Length<3){File.Copy(dir+"/info",dir+"/info."+DateTime.UtcNow.Ticks+".bak");a=new[]{"모찌","0","0","안녕!"};}nick.Text=a[0];int.TryParse(a[1],out stars);int.TryParse(a[2],out style);if(style<0||style>2)style=0;lines.Text=Intro(a);
RestorePet();LoadActivity();LoadWallet();Save();if(tick.Enabled)RestoreGroup();}
void Save(){File.WriteAllLines(dir+"/info",new[]{nick.Text,stars.ToString(),style.ToString(),lines.Text});RefreshBalance();theme.Text=Themes[style]+"  ·  방 꾸미기 1장";room.Invalidate();}
static readonly string[] Themes={"기본","하트","별빛"};
void Decor(){if(!SpendTheme())return;style=(style+1)%3;Save();RoomSay("스티커 1장으로 "+Themes[style]+" 테마를 적용했어!");}
void SetPic(Image im){if(settingsReady)FitPet(pixels);var old=photo;photo=im;avatar.Image=pet.Image=im;if(old!=null&&old!=cat)old.Dispose();}
int speed=4,subpixel;string selected="";
string Shelf{get{return Path.Combine(dir,"characters");}}
void StorePet(){StoreOptions(dir+"/pet.cfg",new[]{speed.ToString(),selected},ValidPet);}
static int ParseSpeed(string s){int n;return int.TryParse(s,out n)&&n>=1&&n<=12?n:4;}
static int Advance(int units,ref int remainder){remainder+=units;int n=remainder/2;remainder%=2;return n;}
Image ReadPet(string key){if(key.EndsWith(".pack"))return DiskImage(Path.Combine(PackDir(key),"idle.png"));return Image.FromStream(new MemoryStream(File.ReadAllBytes(Path.Combine(Shelf,key))),true,true);}
void Choose(string key,bool save=true){
var im=key==""?cat:ReadPet(key);SetPic(im);ReadSet(key);FitFrames(im,motionSet[0],motionSet[1],motionSet[2],motionSet[3],motionSet[4],motionSet[5],motionSet[6]);spriteKey=null;selected=key;if(save)StorePet();}
void RestorePet(){
Directory.CreateDirectory(Shelf);speed=4;string key="";
string[] a;try{a=ReadOptions(dir+"/pet.cfg",ValidPet);}catch(InvalidDataException ex){Report(ex);a=new string[0];}
if(a.Length>0){speed=ParseSpeed(a[0]);
if(a.Length>1&&Path.GetFileName(a[1])==a[1]&&(a[1].EndsWith(".pet")||a[1].EndsWith(".pack")))key=a[1];}
else if(File.Exists(dir+"/pic")){key="이전 캐릭터.pet";if(!File.Exists(Path.Combine(Shelf,key)))File.Copy(dir+"/pic",Path.Combine(Shelf,key));}
try{Choose(key,false);}catch{Choose("",false);}}
void Gallery(){
if(!login.Enabled)return;
using(var f=new Form{Text="니미하이  ·  내 캐릭터",Icon=Icon,ClientSize=new Size(620,512),StartPosition=FormStartPosition.CenterScreen,Font=Font,BackColor=BackColor,ForeColor=ForeColor,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false})
using(var thumbs=new ImageList{ImageSize=new Size(86,86),ColorDepth=ColorDepth.Depth32Bit}){
Place(f,new Label{Text="도트 권장   32 × 32 px   ·   투명 PNG   ·   모든 동작의 발바닥 높이를 맞춰 주세요.",ForeColor=Color.DimGray},22,468,580,34);
var pool=new List<Bitmap>();
var list=new ListView{Bounds=new Rectangle(20,62,580,228),LargeImageList=thumbs,MultiSelect=false,HideSelection=false,UseCompatibleStateImageBehavior=false,View=View.LargeIcon,BorderStyle=BorderStyle.FixedSingle};
var current=new Label{Bounds=new Rectangle(20,20,580,32),AutoEllipsis=true};
var rate=new Label{Bounds=new Rectangle(20,358,580,26)};
var bar=new TrackBar{Bounds=new Rectangle(12,389,480,46),Minimum=1,Maximum=12,Value=speed,TickFrequency=1,LargeChange=1};
Func<string,int,int,int,Button> button=(s,x,y,w)=>new Button{Text=s,Bounds=new Rectangle(x,y,w,38),FlatStyle=FlatStyle.Flat,BackColor=Color.White,Cursor=Cursors.Hand};
var folder=button("캐릭터 폴더 열기",20,302,163);var reload=button("새로고침",190,302,93);var add=button("그림 추가",290,302,100);add.BackColor=mint;
var del=button("삭제",397,302,84);
var done=button("완료",490,302,110);done.BackColor=mint;
var reset=button("기본 속도",500,387,100);
f.Controls.AddRange(new Control[]{current,list,folder,reload,add,del,done,rate,bar,reset,new Label{Text="느리게                                                        빠르게    ·    변경 즉시 저장",Bounds=new Rectangle(20,432,580,28)}});
Action update=delegate{current.Text="사용 중   ♥   "+(selected==""?"기본 고양이":Path.GetFileNameWithoutExtension(selected))+"      ·      그림을 클릭해 변경하세요";del.Enabled=selected!=""&&!selected.EndsWith(".pack");rate.Text="걷는 속도    "+(speed/4.0).ToString("0.##")+"배     ·     "+(walk&&follow?"산책 중":"산책 꺼짐  |  캐릭터 설정에서 켜기");};
bool loading=false;
Action refresh=delegate{
loading=true;list.BeginUpdate();list.Clear();thumbs.Images.Clear();foreach(var bmp in pool)bmp.Dispose();pool.Clear();
var files=new List<string>(Directory.GetFiles(Shelf,"*.pet"));if(!basic&&Directory.Exists(PackRoot))foreach(string d in Directory.GetDirectories(PackRoot))if(Path.GetFileName(d)!="기본고양이"&&File.Exists(Path.Combine(d,"idle.png")))files.Add(d+".pack");files.Sort();files.Insert(0,"");int index=0;
foreach(var path in files){
string k=path==""?"":Path.GetFileName(path);
try{using(var src=k==""?new Bitmap(cat):ReadPet(k)){
var b=new Bitmap(86,86);pool.Add(b);using(var g=Graphics.FromImage(b)){
var crop=Crop(src);double z=80.0/Math.Max(crop.Width,crop.Height);int w=Math.Max(1,(int)(crop.Width*z)),h=Math.Max(1,(int)(crop.Height*z));
g.InterpolationMode= z>1?System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor:System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;g.DrawImage(src,new Rectangle((86-w)/2,(86-h)/2,w,h),crop,GraphicsUnit.Pixel);}
thumbs.Images.Add(b);var item=new ListViewItem(k==""?"기본 고양이":Path.GetFileNameWithoutExtension(k),thumbs.Images.Count-1){Tag=k};list.Items.Add(item);if(k==selected)index=item.Index;}}catch{}}
list.EndUpdate();if(list.Items.Count>0){list.Items[index].Selected=true;list.EnsureVisible(index);}loading=false;update();};
list.SelectedIndexChanged+=delegate{if(loading||list.SelectedItems.Count==0)return;try{Choose((string)list.SelectedItems[0].Tag);update();}catch{MessageBox.Show("그림을 불러올 수 없어요.");}};
add.Click+=delegate{using(var d=new OpenFileDialog{Title="직접 그린 캐릭터 추가",Filter="PNG · GIF · JPG|*.png;*.gif;*.jpg;*.jpeg",Multiselect=true})if(d.ShowDialog(f)==DialogResult.OK){
var errors=new List<string>();string last="";
foreach(string path in d.FileNames)try{
var bytes=File.ReadAllBytes(path);using(var im=Image.FromStream(new MemoryStream(bytes),true,true)){if((long)im.Width*im.Height>32000000)throw new Exception();}
string stem=Path.GetFileNameWithoutExtension(path);if(stem.Length>64)stem=stem.Substring(0,64);string k=stem+".pet";int n=2;
while(File.Exists(Path.Combine(Shelf,k)))k=stem+" ("+(n++)+").pet";
File.WriteAllBytes(Path.Combine(Shelf,k),bytes);last=k;}catch{errors.Add(Path.GetFileName(path));}
if(last!="")Choose(last);refresh();if(errors.Count>0)MessageBox.Show(f,"추가하지 못한 그림 (최대 3200만 화소)\n"+string.Join("\n",errors));}};
del.Click+=delegate{if(selected==""||MessageBox.Show(f,"선택한 캐릭터를 목록에서 지울까요? 원본은 유지됩니다.","니미하이",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
string old=selected;Choose("");try{File.Delete(Path.Combine(Shelf,old));}catch{MessageBox.Show("앱에 저장된 복사본을 지울 수 없어요.");}refresh();};
bar.ValueChanged+=delegate{speed=bar.Value;StorePet();update();};reset.Click+=delegate{bar.Value=4;};done.Click+=delegate{f.Close();};
bool fromFolder=false;
folder.Click+=delegate{fromFolder=true;OpenPacks();};
Action rescan=delegate{if(loading)return;try{if(selected.EndsWith(".pack")&&File.Exists(Path.Combine(PackDir(selected),"idle.png")))Choose(selected);refresh();}catch{loading=false;list.EndUpdate();MessageBox.Show("그림 파일을 확인한 뒤 새로고침해 주세요.");}};
reload.Click+=delegate{rescan();};
f.Activated+=delegate{if(fromFolder){fromFolder=false;rescan();}};
refresh();f.ShowDialog(this);thumbs.Images.Clear();foreach(var bmp in pool)bmp.Dispose();}}
string PickOne(string s){var a=s.Split(new[]{'|','\r','\n'},StringSplitOptions.RemoveEmptyEntries);return a.Length==0?"안녕!":a[rng.Next(a.Length)];}
void Say(string s){talk.Image=null;if(quiet||away!=""){Status();return;}until=DateTime.Now.AddSeconds(seconds);talk.Text=nick.Text+"  ♡\n"+s;}
void Speak(){Say(PickOne(lines.Text));}
void ToggleFocus(){run=!run;min.Enabled=!run;clock.Text=run?"집중 중 · 중지":"분 집중 시작";if(run){end=DateTime.Now.AddMinutes((int)min.Value);Say("옆에서 기다릴게!");}}
void Game(){
using(var f=new Form{Icon=Icon,Text="같은 그림 찾기 · 칭찬스티커 1장",ClientSize=new Size(320,240),StartPosition=FormStartPosition.CenterParent}){
var pool=new List<char>("♥♥★★♣♣◆◆♀♀♪♪");Button first=null;int pairs=0;bool busy=false;
for(int i=0;i<12;i++){int j=rng.Next(pool.Count);var b=new Button{Text="?",Tag=pool[j].ToString(),Bounds=new Rectangle(i%4*80,i/4*80,78,78),BackColor=mint,Font=new Font(Font.FontFamily,21)};pool.RemoveAt(j);f.Controls.Add(b);
b.Click+=async delegate{if(busy||b==first)return;b.Text=(string)b.Tag;if(first==null){first=b;return;}if(first.Text==b.Text){b.Enabled=first.Enabled=false;b.BackColor=first.BackColor=pink;if(++pairs==6){stars++;Save();Say("다 맞혔다! 칭찬스티커 +1");f.Close();}}else{busy=true;await Task.Delay(620);if(f.IsDisposed)return;first.Text=b.Text="?";busy=false;}first=null;};}f.ShowDialog(this);}}
static string Enc(byte[] b){return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');}
static string RandomKey(){var b=new byte[32];using(var r=RandomNumberGenerator.Create())r.GetBytes(b);return Enc(b);}
async void Login(){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
if(run){MessageBox.Show("집중을 마친 뒤 전환해 주세요.");return;}
if(dir!=Path.Combine(root,"guest")){Save();LoadUser("guest");login.Text="Google 로그인";Speak();return;}
string path=Path.Combine(Application.StartupPath,"client_secret.json");
if(!File.Exists(path)){MessageBox.Show("최초 설정이 필요해요. Google Cloud에서 데스크톱 앱용 OAuth 클라이언트 JSON을 받아 EXE 옆에 client_secret.json으로 저장하세요.\n설정 없이도 게스트로 이용할 수 있어요.");return;}
login.Enabled=clock.Enabled=false;login.Text="브라우저 확인 중…";
var server=new TcpListener(IPAddress.Loopback,0);
try{
var json=new JavaScriptSerializer();var config=json.Deserialize<Dictionary<string,Dictionary<string,object>>>(File.ReadAllText(path))["installed"];
string id=(string)config["client_id"],v=RandomKey(),state=RandomKey();server.Start();
string uri="http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port+"/";
string url="https://accounts.google.com/o/oauth2/v2/auth?response_type=code&scope=openid%20email&prompt=select_account&client_id="+Uri.EscapeDataString(id)+"&redirect_uri="+Uri.EscapeDataString(uri)+"&state="+state+"&code_challenge_method=S256&code_challenge="+Enc(SHA256.Create().ComputeHash(Encoding.ASCII.GetBytes(v)));
Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
var accept=server.AcceptTcpClientAsync();var timeout=Task.Delay(120000);if(await Task.WhenAny(accept,timeout)!=accept)throw new Exception();
string code;
using(var c=await accept)using(var ns=c.GetStream()){
var read=new StreamReader(ns).ReadLineAsync();if(await Task.WhenAny(read,timeout)!=read)throw new Exception();
var req=(await read).Split(' ');var q=new Dictionary<string,string>();foreach(var kv in req[1].Split('?')[1].Split('&')){var parts=kv.Split('=');if(parts.Length==2)q[parts[0]]=Uri.UnescapeDataString(parts[1]);}
var body=Encoding.ASCII.GetBytes("HTTP/1.0 200 OK\r\nContent-Type: text/plain\r\nConnection: close\r\n\r\nReturn to the app to check sign-in.");await ns.WriteAsync(body,0,body.Length);
if(req[0]!="GET"||q["state"]!=state)throw new Exception();code=q["code"];}
server.Stop();
using(var web=new WebClient()){
web.Encoding=Encoding.UTF8;
var data=new NameValueCollection{{"client_id",id},{"client_secret",(string)config["client_secret"]},{"code",code},{"redirect_uri",uri},{"grant_type","authorization_code"},{"code_verifier",v}};
var result=await web.UploadValuesTaskAsync(new Uri("https://oauth2.googleapis.com/token"),data);
var token=json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(result));
web.Headers["Authorization"]="Bearer "+token["access_token"];
var user=json.Deserialize<Dictionary<string,object>>(await web.DownloadStringTaskAsync("https://openidconnect.googleapis.com/v1/userinfo"));
Save();LoadUser("user-"+Enc(SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes((string)user["sub"]))));login.Text=((string)user["email"]).Split('@')[0]+" · 로그아웃";Speak();}
}catch{login.Text="Google 로그인";MessageBox.Show("로그인 미완료 · 데스크톱 OAuth 설정과 테스트 사용자를 확인해 주세요.");}finally{server.Stop();login.Enabled=clock.Enabled=true;}}
}
