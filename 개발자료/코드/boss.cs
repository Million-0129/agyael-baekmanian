using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
// 1.03 · 입장 연출
// 그룹에 누가 새로 들어오면, 그 사람의 인사말을 화면 가운데 어두운 띠 위에 크게 띄운다(보스 등장 느낌).
// 끄면(입장 연출 체크 해제) 그 친구 캐릭터 머리 위 말풍선으로만 알린다. 채팅 내역에는 항상 한 줄 남긴다.
// 띠는 클릭하면 사라지고 포커스를 가져가지 않는다. 전체 화면 앱(게임·영상) 중에는 띄우지 않는다.
partial class Oshi{
bool bossIntro=true;

// ── 입장·퇴장 감지 ─────────────────────────────────
// 참여자는 방장의 최초 명단만 기존 멤버로 처리한다.
Party entryGroup;bool entryBaselined;
readonly Dictionary<string,string> present=new Dictionary<string,string>();
readonly Dictionary<string,DateTime> lost=new Dictionary<string,DateTime>();
void Entrances(){
if(group!=entryGroup){entryGroup=group;present.Clear();lost.Clear();entryBaselined=false;
if(group!=null)AddNotice("「"+group.name+"」 "+(group.host?"방을 열었어요":"방에 들어왔어요"));}
if(group==null)return;
Party.Peer me;
if(!entryBaselined){
if(!group.members.TryGetValue(group.id,out me)||(!group.host&&group.firstRoster==null))return;
entryBaselined=true;
if(!group.host)foreach(var id in group.firstRoster){Party.Peer old;if(id!=group.id&&group.members.TryGetValue(id,out old))present[id]=old.name;}
if(!quiet&&bossIntro&&!FullscreenApp())QueueBoss(OneGreeting(me.greet,rng),me.name,me.effect,me.id,false);}
foreach(var p in group.members.Values.ToArray()){
if(p.id==group.id)continue;
bool known=present.ContainsKey(p.id);present[p.id]=p.name;if(!known){DateTime when;if(!lost.TryGetValue(p.id,out when)||(DateTime.UtcNow-when).TotalMinutes>=3)Entered(p);lost.Remove(p.id);}}
foreach(var id in present.Keys.Where(k=>!group.members.ContainsKey(k)).ToArray()){
var who=present[id];present.Remove(id);if(!group.departed.Contains(id)){if(lost.Count>=64)lost.Clear();lost[id]=DateTime.UtcNow;}
AddNotice((string.IsNullOrWhiteSpace(who)?"익명":who.Trim())+" 님이 나갔어요");}}

static string OneGreeting(string all,Random r){var a=(all??"").Split('|').Select(x=>x.Trim()).Where(x=>x!="").ToArray();return a.Length==0?"":a[r.Next(a.Length)];}

void Entered(Party.Peer p){
string who=string.IsNullOrWhiteSpace(p.name)?"익명":p.name.Trim();
string greet=OneGreeting(p.greet,rng);
AddNotice(who+" 님 입장"+(greet!=""?"  ·  “"+greet+"”":""));
if(quiet)return;
if(bossIntro&&!FullscreenApp()){QueueBoss(greet,who,p.effect,p.id,false);return;}
Form f;if(friends.TryGetValue(p.id,out f))ChatNotice(new Party.Peer{id=p.id,name=p.name,msg=greet!=""?greet:"들어왔어요!"},f.Controls[1]);}

// ── 보스 등장 띠 ───────────────────────────────────
sealed class BossBanner:Form{
public bool demo;public int effect;public Image portrait,source,art;public EntranceArt stage;public System.Media.SoundPlayer sound;public MemoryStream audio;public string peer;
public string big="",line="";public double elapsed;public Font bigFont,lineFont;
public BossBanner(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);}
protected override bool ShowWithoutActivation{get{return true;}}
// 툴 창(알트탭 제외) + 클릭으로 닫기 + 활성화 안 함 + 항상 위
protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80|0x08000008;return p;}}
protected override void OnPaint(PaintEventArgs e){
var g=e.Graphics;g.Clear(Color.Black);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
if(stage!=null){stage.Play(g,(float)elapsed,portrait,art);return;}
if(effect>0){EntranceArt.Paint(g,ClientSize,effect,(float)elapsed,big,line,portrait,Face,art);return;}
// 띠 위아래 가장자리를 살짝 밝은 금색 실선으로
using(var edge=new Pen(Color.FromArgb(70,186,117,23)))
{g.DrawLine(edge,0,0,Width,0);g.DrawLine(edge,0,Height-1,Width,Height-1);}
float grow=(float)(1.07-0.07*Math.Min(1,elapsed/1.8));
var center=new PointF(Width/2f,Height*0.42f);
using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
using(var gold=new SolidBrush(Color.FromArgb(250,238,218))){
var state=g.Save();g.TranslateTransform(center.X,center.Y);g.ScaleTransform(grow,grow);
g.DrawString(big,bigFont,gold,0,0,sf);g.Restore(state);
float w=Math.Min(Width*0.5f,Math.Max(220,g.MeasureString(big,bigFont).Width*0.9f));
float y=Height*0.72f;
using(var pen=new Pen(Color.FromArgb(186,117,23),1))g.DrawLine(pen,Width/2f-w/2,y,Width/2f+w/2,y);
using(var amber=new SolidBrush(Color.FromArgb(250,199,117)))g.DrawString(line,lineFont,amber,Width/2f,y+Height*0.13f,sf);}}
protected override void Dispose(bool d){if(d){if(sound!=null){sound.Stop();sound.Dispose();sound=null;}if(audio!=null)audio.Dispose();if(stage!=null)stage.Release();if(art!=null)art.Dispose();if(portrait!=null)portrait.Dispose();if(bigFont!=null)bigFont.Dispose();if(lineFont!=null)lineFont.Dispose();}base.Dispose(d);}
}
readonly Queue<string[]> bossQueue=new Queue<string[]>();
BossBanner boss;Timer bossTimer;double bossStart;
const double BossLength=5.2;
void StopBanners(){bossQueue.Clear();if(bossTimer!=null)bossTimer.Stop();if(boss!=null)boss.Dispose();boss=null;}
void QueueBoss(string greet,string who,int effect,string peer,bool demo){
if(bossQueue.Count>=12)return;
bossQueue.Enqueue(new[]{greet,string.IsNullOrWhiteSpace(who)?"익명":who,effect.ToString(),peer,demo?"1":"0"});
if(boss==null)NextBoss();}
void Portrait(){
Form f;Image im=(boss.demo||(group!=null&&boss.peer==group.id))?photo:friends.TryGetValue(boss.peer,out f)?((FriendWindow)f).idle:cat;
if(im==null||boss.source==im)return;
var copy=(Image)im.Clone();if(boss.portrait!=null)boss.portrait.Dispose();boss.portrait=copy;boss.source=im;}
static string SerifFace(){using(var fonts=new InstalledFontCollection()){
var all=fonts.Families;try{foreach(var n in new[]{"바탕","Batang","바탕체","궁서"})if(all.Any(f=>f.Name==n))return n;}finally{foreach(var f in all)f.Dispose();}}return Face;}
void NextBoss(){
if(bossQueue.Count==0)return;
var item=bossQueue.Dequeue();string greet=item[0],who=item[1];
var a=Screen.FromControl(desk).Bounds;int h=Math.Max(130,Math.Min(190,a.Height/7));
int fx=int.Parse(item[2]);if(fx==10)fx=7;if(fx==1||fx==5)fx=0;string serif=fx==0?SerifFace():Face;
boss=new BossBanner{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,BackColor=Color.Black,Opacity=0,
Bounds=new Rectangle(a.Left,a.Top+(int)(a.Height*0.40)-h/2,a.Width,h),
big=greet!=""?"“"+greet+"”":who,line=greet!=""?who+" 님이 들어왔다":"님이 들어왔다",
bigFont=new Font(serif,h*0.27f,FontStyle.Regular,GraphicsUnit.Pixel),lineFont=new Font(serif,Math.Max(13,h*0.095f),FontStyle.Regular,GraphicsUnit.Pixel)};
boss.demo=item[4]=="1";boss.effect=fx;boss.peer=item[3];
boss.MouseDown+=delegate{DismissBanner();};if(fx>0){boss.art=BannerAssets.Load(fx);
boss.big=who;if(fx>=11)EntranceArt.StampArena(boss.art,fx-11,who);boss.line=greet==""?"들어왔어요!":greet;if(fx<=9)boss.stage=EntranceArt.Stage(boss.ClientSize,fx,who,boss.line);if(fx!=7&&fx!=8)Portrait();}
bannerButtons=Control.MouseButtons;boss.Show();BossSound(fx);
bossStart=watch.Elapsed.TotalSeconds;
if(bossTimer==null){bossTimer=new Timer{Interval=16};bossTimer.Tick+=delegate{BossStep();};FormClosing+=delegate{bossTimer.Dispose();if(boss!=null)boss.Dispose();};}
bossTimer.Interval=33;bossTimer.Start();}
MouseButtons bannerButtons;
void DismissBanner(){
if(bossTimer!=null)bossTimer.Stop();if(boss!=null)boss.Dispose();boss=null;NextBoss();}
void BossStep(){
if(boss==null||boss.IsDisposed){bossTimer.Stop();boss=null;NextBoss();return;}
var buttons=Control.MouseButtons;
if((buttons&~bannerButtons)!=0&&!boss.Bounds.Contains(Cursor.Position)){DismissBanner();return;}
bannerButtons=buttons;
double e=watch.Elapsed.TotalSeconds-bossStart;
if(!boss.demo&&(quiet||!bossIntro||FullscreenApp())){StopBanners();return;}
if(boss.effect>0){
if(e>=5){boss.Dispose();boss=null;bossTimer.Stop();NextBoss();return;}
if(e<1.5&&boss.effect!=7&&boss.effect!=8)Portrait();
boss.elapsed=e;boss.Opacity=Math.Min(1,Math.Min(e/.14,(5-e)/.65));boss.Invalidate();return;}
double a=e<0.8?e/0.8:e<4.2?1:Math.Max(0,1-(e-4.2)/(BossLength-4.2));
boss.Opacity=0.86*a*a*(3-2*a);boss.elapsed=e;if(e<1.9)boss.Invalidate();
if(e>=BossLength){boss.Dispose();boss=null;bossTimer.Stop();NextBoss();}}

// ── 효과음: 낮게 울리는 "둥—" (직접 합성, 파일 없음) ──
void BossSound(int effect){
if(!wallet.sound||quiet||!chatSound||volume==0)return;
const int rate=22050;int n=(int)(rate*1.9);
using(var m=new MemoryStream())using(var b=new BinaryWriter(m)){
b.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));b.Write(36+n*2);b.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));b.Write(16);b.Write((short)1);b.Write((short)1);b.Write(rate);b.Write(rate*2);b.Write((short)2);b.Write((short)16);b.Write(System.Text.Encoding.ASCII.GetBytes("data"));b.Write(n*2);
var noise=new Random(7);double peak=Math.Min(30000,volume*260),lp=0;
double key=new double[]{0,440,330,523.25,110,146.83,220,196,196,294,147,740,831,932,1047}[effect];
for(int i=0;i<n;i++){double t=(double)i/rate;
double attack=Math.Min(1,t/0.012),body=Math.Exp(-t*2.1);
double f=46+18*Math.Exp(-t*6);                       // 처음에 살짝 높았다가 가라앉는 저음
double tone=Math.Sin(2*Math.PI*f*t)+0.45*Math.Sin(2*Math.PI*f*1.5*t)+0.18*Math.Sin(2*Math.PI*f*2.02*t)*Math.Exp(-t*4);
lp+=((noise.NextDouble()*2-1)-lp)*0.08;              // 부드럽게 거른 잡음으로 '쿵' 하는 첫 타격감
double hit=lp*3*Math.Exp(-t*28);
if(effect>0){tone*=effect<=3 ? .12:.8;hit*=.65;
for(int j=0;j<4;j++){double u=t-j*.085;if(u>=0)hit+=.16*Math.Min(1,u*80)*Math.Exp(-u*4)*Math.Sin(2*Math.PI*key*u*(j==0?1:j==1?1.5:j==2?2:2.5));}}
if(effect>=11){double u=t-1.16;if(u>0)hit+=.55*Math.Exp(-u*4)*Math.Min(1,u*300)*(Math.Sin(6.283*key*u)+.5*Math.Sin(12.91*key*u));}
b.Write((short)Math.Max(-32000,Math.Min(32000,peak*attack*(body*tone*0.62+hit))));}
boss.audio=new MemoryStream(m.ToArray());boss.sound=new System.Media.SoundPlayer(boss.audio);
try{boss.sound.Play();}catch(Exception ex){Report(ex);}}}

// ── 전체 화면 앱 감지 ──────────────────────────────
[DllImport("user32.dll",EntryPoint="GetClassNameW",CharSet=CharSet.Unicode)]static extern int BossClassName(IntPtr h,System.Text.StringBuilder s,int n);
static readonly uint ownPid=OwnPid();static uint OwnPid(){using(var p=System.Diagnostics.Process.GetCurrentProcess())return (uint)p.Id;}
bool FullscreenApp(){
if(Environment.OSVersion.Platform!=PlatformID.Win32NT)return false;
var h=GetForegroundWindow();if(h==IntPtr.Zero)return false;
uint pid;GetWindowThreadProcessId(h,out pid);if(pid==ownPid)return false;
var c=new System.Text.StringBuilder(64);BossClassName(h,c,64);var cls=c.ToString();if(cls=="Progman"||cls=="WorkerW"||cls=="Shell_TrayWnd")return false;
RECT r;if(!GetWindowRect(h,out r))return false;
var s=Screen.FromHandle(h).Bounds;return r.l<=s.Left&&r.t<=s.Top&&r.r>=s.Right&&r.b>=s.Bottom;}
}
