using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
// 1.01 · 런처(메인 창) 하단 배치
partial class Oshi{
const string Version="2.22";
static readonly Rectangle Card=new Rectangle(20,390,640,258);
WalkPreview preview;Timer previewTimer=new Timer{Interval=140};
int previewX,previewDir=-1,previewStep;

// 소갯말: 저장된 여러 줄 중 첫 줄만, 20자 이내
static string Intro(string[] a){
var s=a.Skip(3).Select(x=>x.Trim()).FirstOrDefault(x=>x!="")??"";
return s.Length>20?s.Substring(0,char.IsHighSurrogate(s[19])?19:20):s;}

void BuildLauncher(){
var small=new Font(Face,9);
Controls.Add(new Label{Text="당신의 이름은...",Font=small,ForeColor=Color.DimGray,Bounds=new Rectangle(32,398,150,20)});
Controls.Add(new Label{Text="당신의 인사말은...",Font=small,ForeColor=Color.DimGray,Bounds=new Rectangle(194,398,220,20)});
nick=new TextBox{Bounds=new Rectangle(32,420,150,28),MaxLength=15};
lines=new TextBox{Bounds=new Rectangle(194,420,232,28),MaxLength=20};
Controls.AddRange(new Control[]{nick,lines});
// 저장 버튼 대신 입력을 마치면 자동 저장. 인사말에서 Enter를 누르면 저장하고 런처 방 안의 캐릭터가 말한다
// 인사말은 그룹에도 전해져서, 내가 방에 들어가면 친구들 화면에 입장 연출로 뜬다
nick.Leave+=delegate{Save();};lines.Leave+=delegate{Save();};
lines.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Save();RoomSay(PickOne(lines.Text));}};
nick.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Save();}};
var big=new Font(Face,12);
foreach(var t in new[]{Tuple.Create("시스템 설정",440,1),Tuple.Create("캐릭터 설정",550,7)}){
int page=t.Item3;var b=B(t.Item1,t.Item2,412,104,()=>Settings(page),Color.White);
b.Font=big;b.Height=38;b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(243,244,246);}
// 왼쪽 열: 놀이
min=new NumericUpDown{Bounds=new Rectangle(32,474,60,28),Minimum=1,Maximum=180,Value=25};Controls.Add(min);
clock=B("분 집중 시작",100,468,240,ToggleFocus,mint);
B("오늘 그릴 장면 뽑기",32,514,308,()=>Say(PickOne("비 오는 날 우산 하나|잠들기 직전의 통화|처음으로 손잡은 날|축제에서 길 잃은 둘|장갑을 벗는 찰나|귀에 꽃을 꽂아 준 오후|등 뒤로 숨긴 선물")),Color.White);
B("메뉴 뽑기",32,560,150,()=>Say(PickOne("돈까스|연어덮밥|마라탕|샌드위치|김치찌개|라멘|쌀국수|떡볶이")+" 먹으러 갈까?"),Color.White);
B("채팅 내역 열기",190,560,150,ChatWindow,Color.White);
// 가운데 열: 이동
foreach(var t in new[]{Tuple.Create("방만들기/참여하기",468,(Action)(()=>Settings(0))),Tuple.Create("혼자 놀기",514,(Action)(()=>{if(!desk.Visible)ToggleDesk();Hide();})),Tuple.Create("종료",560,(Action)Quit)}){
var b=B(t.Item1,356,t.Item2,140,t.Item3,Color.White);b.FlatAppearance.BorderSize=2;b.FlatAppearance.BorderColor=Color.FromArgb(170,175,184);}
// 오른쪽: 걷는 모습 미리보기
homeShare=Place(this,new CheckBox{Text="활동 공유",Checked=share,BackColor=Color.White},518,468,130,36);
homeShare.CheckedChanged+=delegate{SetSharing(homeShare.Checked);};
preview=new WalkPreview{Bounds=new Rectangle(510,510,138,94),Source=PreviewFrame};Controls.Add(preview);
previewTimer.Tick+=delegate{PreviewStep();};
VisibleChanged+=delegate{PreviewRunning();};Resize+=delegate{PreviewRunning();};
FormClosing+=delegate{previewTimer.Dispose();};
versionLabel=new Label{Text=Version+" 버전",Font=small,ForeColor=Color.Gray,TextAlign=ContentAlignment.MiddleRight,Bounds=new Rectangle(500,620,148,20),Cursor=Cursors.Hand};versionLabel.Click+=delegate{ApplyUpdate();};Controls.Add(versionLabel);}

protected override void OnPaint(PaintEventArgs e){
base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
using(var pen=new Pen(Color.FromArgb(196,199,206),2))using(var path=Rounded(Card,12)){g.DrawPath(pen,path);}
g.SmoothingMode=SmoothingMode.None;
using(var pen=new Pen(Color.FromArgb(206,209,215),2))g.DrawLine(pen,32,457,648,457);}
static GraphicsPath Rounded(Rectangle r,int d){
var p=new GraphicsPath();p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}

// 미리보기는 런처 창이 보일 때만 돈다 (바탕화면 펫은 이와 상관없이 계속 걷는다)
void PreviewRunning(){
bool on=Visible&&WindowState!=FormWindowState.Minimized&&(options==null||!options.Visible);
if(on&&!previewTimer.Enabled){previewTimer.Start();preview.Invalidate();}else if(!on&&previewTimer.Enabled)previewTimer.Stop();}
const int PreviewSize=72;
void PreviewStep(){
int span=preview.Width-PreviewSize;
previewX+=previewDir*3;
if(previewX<=0||previewX>=span){previewDir=-previewDir;previewX=Math.Max(0,Math.Min(span,previewX));}
previewStep=(previewStep+1)%4;preview.Invalidate();}
// 펫과 같은 그림 규칙: 걷기 그림이 있으면 2장 번갈아, 없으면 기본 그림을 살짝 위아래로
Image PreviewFrame(out Rectangle where){
int i=(previewDir>0?2:0)+(previewStep<2?1:0);
Image im=motionSet[i]??(photo==cat?frames[i]:photo);
bool walkFrames=motionSet[i]!=null||photo==cat;
int bob=walkFrames?0:(previewStep<2?0:3);
where=new Rectangle(previewX,preview.Height-PreviewSize-6-bob,PreviewSize,PreviewSize);
return im;}

// 런처 방 안의 캐릭터가 직접 설명하는 말풍선 (칭찬스티커·방 꾸미기)
RoomBubble roomBubble;DateTime roomBubbleUntil;
void RoomSay(string text){
if(roomBubble==null){roomBubble=new RoomBubble{Font=new Font(Face,10),ForeColor=ForeColor};room.Controls.Add(roomBubble);
tick.Tick+=delegate{if(roomBubble.Visible&&DateTime.Now>=roomBubbleUntil)roomBubble.Visible=false;};
roomBubble.Click+=delegate{roomBubble.Visible=false;};}
const int w=400;
var size=TextRenderer.MeasureText(text,roomBubble.Font,new Size(w-32,200),TextFormatFlags.WordBreak);
roomBubble.Text=text;roomBubble.SetBounds(avatar.Left+avatar.Width/2-w/2,4,w,size.Height+34);
roomBubble.Visible=true;roomBubble.BringToFront();roomBubble.Invalidate();
roomBubbleUntil=DateTime.Now.AddSeconds(Math.Max(5,seconds+2));}
sealed class RoomBubble:Control{
public RoomBubble(){SetStyle(ControlStyles.SupportsTransparentBackColor|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint,true);BackColor=Color.Transparent;Cursor=Cursors.Hand;Visible=false;}
protected override void OnPaint(PaintEventArgs e){
var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int h=Height-12,cx=Width/2;
var tail=new[]{new Point(cx-9,h-2),new Point(cx,Height-2),new Point(cx+9,h-2)};
using(var path=Rounded(new Rectangle(1,1,Width-3,h-2),18))using(var fill=new SolidBrush(Color.White))using(var pen=new Pen(Color.FromArgb(171,177,187),2)){
g.FillPath(fill,path);g.DrawPath(pen,path);g.FillPolygon(fill,tail);
g.DrawLine(pen,cx-9,h-1,cx,Height-2);g.DrawLine(pen,cx,Height-2,cx+9,h-1);}
TextRenderer.DrawText(g,Text,Font,new Rectangle(16,10,Width-32,h-18),ForeColor,TextFormatFlags.WordBreak|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);}
}

// 캐릭터 설정: 펫에만 적용되는 것 (그림·크기·불투명도·산책·활동 표시)
Action syncChar;
void CharacterPage(){
var page=Page("  캐릭터  ");bool syncing=false;
var current=Place(page,new Label{AutoEllipsis=true,UseMnemonic=false},22,14,580,30);
Btn(page,"캐릭터 고르기 · 걷는 속도",22,50,262,()=>{Gallery();if(syncChar!=null)syncChar();});
Btn(page,"캐릭터 폴더 열기",294,50,200,OpenPacks);
Place(page,new Label{Text="캐릭터 크기"},22,110,200,30);
var sizes=new[]{24,32,36,48,64,96,128,160};
var size=Place(page,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},250,106,180,32);
foreach(int n in sizes)size.Items.Add(n+" px"+(n==36?"  · 기본":""));
size.SelectedIndexChanged+=delegate{if(syncing||size.SelectedIndex<0)return;FitPet(sizes[size.SelectedIndex]);SaveSettings(7);};
Range(page,"캐릭터 불투명도",156,20,100,opacity,"%",v=>{opacity=v;ApplyLook();});
var shown=Check(page,"캐릭터 표시",212,desk.Visible,b=>{if(!syncing&&b!=desk.Visible)ToggleDesk();});
var stroll=Check(page,"자동 산책",246,walking.Checked,b=>{if(!syncing)walking.Checked=b;if(syncChar!=null)syncChar();});
var path=Check(page,"산책 경로 사용  ·  끄면 그 자리에 멈춰요",280,anchor.Checked,b=>{if(!syncing)anchor.Checked=b;if(syncChar!=null)syncChar();});
var throwOpt=Check(page,"남에게 던져지기 허용  ·  그룹 친구가 내 캐릭터를 잡아 던질 수 있어요",470,allowThrow,b=>{if(syncing)return;allowThrow=b;SaveSettings(11);if(group!=null)Network();});
Check(page,"그룹 캐릭터 쌓기 허용  ·  서로 켜면 머리 위에 올릴 수 있어요",507,allowStack,b=>{allowStack=b;SaveSettings(22);if(group!=null){if(!b)BreakTower(group.id);Network();}});
foreach(var c in new[]{shown,stroll,path})c.Width=370;
Btn(page,"산책 다시 시작",404,246,198,()=>{ResumeWalk();if(syncChar!=null)syncChar();});
Place(page,new Label{Text="활동 표시"},22,334,200,30);
var states=Place(page,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},250,330,220,32);states.Items.AddRange(modes);
states.SelectedIndexChanged+=delegate{if(syncing||states.SelectedIndex<0)return;mode=states.SelectedIndex;custom="";manual.Clear();SaveActivity();};
L(page,"내 활동 문구    ·    비워 두면 현재 사용 중인 앱을 표시해요.",378).Height=30;
manual=Place(page,new TextBox{Text=custom,MaxLength=22},22,414,295,30);
Btn(page,"적용",330,409,108,()=>{custom=manual.Text.Trim();mode=0;SaveActivity();});
Btn(page,"자동 감지로 복귀",447,409,154,()=>{manual.Clear();custom="";mode=0;SaveActivity();});
syncChar=delegate{
if(syncing)return;syncing=true;
try{current.Text="사용 중   ♥   "+(selected==""?"기본 고양이":System.IO.Path.GetFileNameWithoutExtension(selected));
size.SelectedIndex=Array.IndexOf(sizes,pixels);shown.Checked=desk.Visible;stroll.Checked=walking.Checked;path.Checked=anchor.Checked;throwOpt.Checked=allowThrow;states.SelectedIndex=mode;}
finally{syncing=false;}};
page.VisibleChanged+=delegate{if(page.Visible)syncChar();};
syncChar();}

sealed class WalkPreview:Control{
public delegate Image FrameSource(out Rectangle where);
public FrameSource Source;Image animating;
public WalkPreview(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);BackColor=Color.White;}
protected override void OnPaint(PaintEventArgs e){
if(Source==null)return;Rectangle r;var im=Source(out r);if(im==null)return;
if(im!=animating){if(animating!=null)try{ImageAnimator.StopAnimate(animating,Tick);}catch{}animating=null;
if(ImageAnimator.CanAnimate(im)){ImageAnimator.Animate(im,Tick);animating=im;}}
if(animating!=null)ImageAnimator.UpdateFrames(im);
var crop=Crop(im);double z=Math.Min((double)r.Width/crop.Width,(double)r.Height/crop.Height);
int w=Math.Max(1,(int)(crop.Width*z)),h=Math.Max(1,(int)(crop.Height*z));
var g=e.Graphics;var at=new Rectangle(r.Left+(r.Width-w)/2,r.Bottom-h,w,h);
// 움직이는 GIF가 아니면 줄인 그림을 한 번만 만들어 두고 그대로 찍는다 (매번 고품질 축소를 하지 않음)
if(animating==null){Bitmap small;if(!scaled.TryGetValue(im,out small)||small.Width!=w||small.Height!=h){if(small!=null)small.Dispose();
if(scaled.Count>8){foreach(var b in scaled.Values)b.Dispose();scaled.Clear();}
small=new Bitmap(w,h);using(var sg=Graphics.FromImage(small)){sg.InterpolationMode=z>=1?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;sg.PixelOffsetMode=PixelOffsetMode.Half;sg.DrawImage(im,new Rectangle(0,0,w,h),crop,GraphicsUnit.Pixel);}
scaled[im]=small;}g.DrawImageUnscaled(small,at.Location);return;}
g.InterpolationMode=z>=1?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
g.DrawImage(im,at,crop,GraphicsUnit.Pixel);}
readonly System.Collections.Generic.Dictionary<Image,Bitmap> scaled=new System.Collections.Generic.Dictionary<Image,Bitmap>();
void Tick(object s,EventArgs e){}
protected override void Dispose(bool disposing){if(disposing){if(animating!=null){try{ImageAnimator.StopAnimate(animating,Tick);}catch{}animating=null;}foreach(var b in scaled.Values)b.Dispose();scaled.Clear();}base.Dispose(disposing);}
}
}
