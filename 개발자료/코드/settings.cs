using System;
using System.Windows.Forms;
using System.IO;
using System.Net;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;
partial class Oshi{
ComboBox connection;Nearby near;ComboBox choices;Label hint;
void StopNear(){if(near!=null)near.Dispose();near=null;if(choices!=null)choices.Items.Clear();}
void Watch(){StopNear();try{near=new Nearby(true);hint.Text="그룹 검색 허용 중 · 아래 요청자의 닉네임과 IP를 확인하세요.";}catch{hint.Text="검색 포트를 사용할 수 없어요. 코드 복사를 이용하세요.";}}
void SearchRooms(){
if(group!=null){MessageBox.Show("현재 그룹을 먼저 나가 주세요.");return;}
StopNear();near=new Nearby(false);near.Find();hint.Text="같은 네트워크에서 찾는 중 · 안 보이면 다시 검색하거나 코드를 사용하세요.";}
void PollRooms(){
if(near==null)return;
try{
bool hosting=group!=null&&group.host;near.Poll(hosting?group.name:"");
if(near.result!=null){var n=new Party("",near.result,null);StopNear();group=n;hint.Text="승인받았어요. 연결을 확인하고 있어요.";return;}
var items=hosting?near.requests.Keys.ToArray():near.rooms.Keys.ToArray();
if(!items.SequenceEqual(choices.Items.Cast<string>())){choices.Items.Clear();choices.Items.AddRange(items);if(items.Length>0)choices.SelectedIndex=0;}
if(items.Length>0)hint.Text=hosting?"참여 요청 · 아는 친구인지 확인하고 승인하세요.":"그룹 선택 후 참여 요청을 누르세요. 방장에게 닉네임과 내부 IP가 보입니다.";
}catch{StopNear();hint.Text="검색 연결이 끊겼어요. 다시 시도하세요.";}}
Party group;bool share,quiet;int edge=2,screen,seconds=4,volume=30,opacity=100,scale=100;
Label info,optionsTitle;Panel options;TabControl tabs;TabPage[] pages;CheckBox silent;ComboBox side;ToolStripMenuItem anchor;
Dictionary<string,Form> friends=new Dictionary<string,Form>();Dictionary<string,string> seenMsg=new Dictionary<string,string>();
string notice="등록 전";Label hotStatus,shareStatus;IntPtr keyWindow;int keyMask;
void ReleaseKeys(){
if(keyWindow!=IntPtr.Zero)for(int i=0;i<keys.Length;i++)if((keyMask&(1<<i))!=0)UnregisterHotKey(keyWindow,700+i);
keyWindow=IntPtr.Zero;keyMask=0;}
void BindKeys(){
if(!IsHandleCreated||IsDisposed||Disposing)return;
if(keyWindow!=Handle){ReleaseKeys();keyWindow=Handle;}
notice="";
if(basic||Environment.OSVersion.Platform!=PlatformID.Win32NT)notice="안전 모드 또는 Windows 외 환경에서 단축키 사용 불가";
else for(int i=0;i<keys.Length;i++){
if((keyMask&(1<<i))!=0)continue;
if(RegisterHotKey(keyWindow,700+i,0x4003,(uint)keys[i]))keyMask|=1<<i;
else notice+=" "+keys[i];}
if(hotStatus!=null&&!hotStatus.IsDisposed)hotStatus.Text=KeyStatus();}
string KeyStatus(){return notice==""?"단축키 등록 완료":notice.StartsWith(" ")?"등록 실패 "+notice+"  ·  다른 앱이나 중복 실행을 확인하세요.":notice;}
[DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
[DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
Keys[] keys={Keys.H,Keys.M,Keys.Up,Keys.Down,Keys.Left,Keys.Right,Keys.I,Keys.R,Keys.P};
string cfg{get{return Path.Combine(root,"settings.txt");}}
static int Option(string[] a,int i,int lo,int hi,int fallback){
int n;return i<a.Length&&int.TryParse(a[i],out n)&&n>=lo&&n<=hi?n:fallback;}
static bool Flag(string[] a,int i,bool fallback){return Option(a,i,0,1,fallback?1:0)==1;}
bool settingsReady,showDesk=true;int[] lastSettings;
int[] OptionsNow(){return new[]{edge,screen,seconds,volume,opacity,scale,quiet?1:0,pixels,chatBubble?1:0,chatSound?1:0,share?1:0,allowThrow?1:0,tagsAlways?1:0,chatAvatars?1:0,danmaku?1:0,autoUpdate?1:0,bossIntro?1:0,walk?1:0,follow?1:0,showDesk?1:0,desk.Left,desk.Top,allowStack?1:0};}
static bool ValidSettings(string[] a){
if(a.Length<7||a.Length>23||(a.Length>17&&a.Length<22))return false;
int[] lo={0,0,1,0,20,70,0,24},hi={4,999,30,100,100,140,1,160};
for(int i=0;i<a.Length;i++){int n;if(!int.TryParse(a[i],out n))return false;
if(i<8?(n<lo[i]||n>hi[i]):(i<20||i==22)?(n!=0&&n!=1):(n< -1000000||n>1000000))return false;}return true;}
void SaveSettings(int changedOption=-1){
if(!settingsReady||desk.IsDisposed)return;
try{
var current=OptionsNow();
if(changedOption<0&&lastSettings!=null&&current.SequenceEqual(lastSettings))return;
Directory.CreateDirectory(root);
using(var gate=File.Open(cfg+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
string[] old;try{old=ReadOptions(cfg,ValidSettings);}catch(InvalidDataException){old=new string[0];}
var values=current.Select(x=>x.ToString()).ToArray();
if(lastSettings!=null)for(int i=0;i<Math.Min(values.Length,old.Length);i++)
if(i!=changedOption&&current[i]==lastSettings[i]&&(i<20||i==22||(current[20]==lastSettings[20]&&current[21]==lastSettings[21])))values[i]=old[i];
if(!values.SequenceEqual(old))WriteOptions(cfg,values,ValidSettings);
lastSettings=current;}}
catch(Exception ex){Report(ex);MessageBox.Show("설정을 저장하지 못했어요. 폴더 권한과 중복 실행을 확인해 주세요.");}}
void RestorePoint(Point p){
var area=Screen.FromRectangle(new Rectangle(p,desk.Size)).WorkingArea;
int x=Math.Max(area.Left,Math.Min(area.Right-desk.Width,p.X)),y=Math.Max(area.Top,Math.Min(area.Bottom-desk.Height,p.Y));
desk.Location=new Point(x,y);}
void InitSettings(){
ReadStyle();
string[] a=new string[0];try{
try{a=ReadOptions(cfg,ValidSettings);}catch(InvalidDataException ex){Report(ex);if(File.Exists(cfg))a=File.ReadAllLines(cfg);}
if(a.Length>0){
edge=Option(a,0,0,4,edge);if(a.Length==7&&edge==0)edge=2;
screen=Option(a,1,0,Screen.AllScreens.Length,0);seconds=Option(a,2,1,30,seconds);
volume=Option(a,3,0,100,volume);opacity=Option(a,4,20,100,opacity);scale=Option(a,5,70,140,scale);
quiet=Flag(a,6,quiet);pixels=Option(a,7,24,160,pixels);chatBubble=Flag(a,8,chatBubble);chatSound=Flag(a,9,chatSound);
share=Flag(a,10,false);allowThrow=Flag(a,11,false);tagsAlways=Flag(a,12,tagsAlways);
chatAvatars=Flag(a,13,chatAvatars);danmaku=Flag(a,14,danmaku);autoUpdate=Flag(a,15,autoUpdate);bossIntro=Flag(a,16,bossIntro);
}}catch(Exception ex){Report(ex);}
walking.Checked=Flag(a,17,true);anchor.Checked=Flag(a,18,true);showDesk=Flag(a,19,true);allowStack=Flag(a,22,false);
SyncSharing();FitPet(pixels);if(a.Length>=22)RestorePoint(new Point(Option(a,20,-1000000,1000000,desk.Left),Option(a,21,-1000000,1000000,desk.Top)));ApplyLook();lastSettings=OptionsNow();settingsReady=true;
HandleDestroyed+=delegate{ReleaseKeys();};HandleCreated+=delegate{BindKeys();};BindKeys();
FormClosing+=delegate{ReleaseKeys();StopTone();LeaveGroup();if(quick!=null)quick.Dispose();if(options!=null)options.Dispose();};
}
void ApplyLook(){desk.Opacity=opacity/100.0;talk.Font=new Font(Face,9*scale/100f);int w=Math.Min(218,180*scale/100);talk.SetBounds((220-w)/2,2,w,54);foreach(var v in friends.Values)v.Opacity=desk.Opacity;}
void ToggleDesk(){EndMove();showDesk=!desk.Visible;motion.Interval=showDesk?33:250;desk.Visible=showDesk;foreach(var v in friends.Values)v.Visible=showDesk;SaveSettings(19);if(syncChar!=null)syncChar();}
protected override void WndProc(ref Message m){
base.WndProc(ref m);if(m.Msg!=0x312)return;int i=m.WParam.ToInt32()-700;
if(i==0)ToggleDesk();if(i==1)DoNotDisturb(!quiet);if(i==8)TogglePass();
if(i>=2&&i<=5){edge=i-1;if(side!=null)side.SelectedIndex=edge;SaveSettings();Sense();}
if(i==6)Quick();if(i==7)ChatWindow();}
void LeaveGroup(){FlushGroupTime();StopBanners();if(drawingWindow!=null)drawingWindow.Close();sync.Stop();ClearTower();airborne.Clear();lastThrow.Clear();if(quick!=null){quick.Hide();quickText.Clear();}ClearPops();StopNear();if(connection!=null)connection.Enabled=true;if(hint!=null)hint.Text=connection.SelectedIndex==0?"코드가 있는 친구만 입장할 수 있어요.":"같은 공유기에서 그룹 찾기를 눌러 주세요.";if(group!=null)group.Dispose();group=null;foreach(var v in friends.Values)v.Dispose();friends.Clear();seenMsg.Clear();ClearChat();ChatHeader();if(info!=null)info.Text="참여 중인 그룹 없음";}
bool chatBubble=true,chatSound=true;
class Pop:PetWindow{
public long end;public Control actor;public bool testing;
public Size bubble{get;set;}
protected override void SetBoundsCore(int x,int y,int width,int height,BoundsSpecified specified){
if(bubble.Width>0){width=bubble.Width;height=bubble.Height;}
base.SetBoundsCore(x,y,width,height,specified);}
public void TrimExtra(){
if(ClientSize==bubble||Region!=null)return;
Region=new Region(new Rectangle(Point.Empty,bubble));}public Font face,badge;
protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000020;return p;}}
protected override void Dispose(bool disposing){if(disposing&&face!=null){face.Dispose();face=null;if(badge!=null)badge.Dispose();}base.Dispose(disposing);}
}
Dictionary<string,Pop> pops=new Dictionary<string,Pop>();
void ClearPops(){foreach(var pop in pops.Values)pop.Dispose();pops.Clear();}
void ChatNotice(Party.Peer p,Control actor,bool preview=false,Bitmap drawing=null){
if(!preview&&quiet)return;
if(!preview&&chatSound)PlayChat();
if(!preview&&(!chatBubble||!desk.Visible))return;
Pop old;if(pops.TryGetValue(p.id,out old))old.Dispose();
var win=new Pop{Passive=true,testing=preview,AutoScaleMode=AutoScaleMode.None,actor=actor,end=watch.ElapsedMilliseconds+seconds*1000,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,ShowInTaskbar=false,BackColor=palette[0],Opacity=opacity/100.0};
win.face=ChatFont(11f*scale/100f);
win.badge=new Font(Face,Math.Max(8f,8.5f*scale/100f));
string who=string.IsNullOrWhiteSpace(p.name)?"익명":p.name.Trim();
int sticker=preview||drawing!=null?-1:StickerIndex(p);string text=drawing==null&&sticker<0?p.msg:"";
var flags=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl;
var dim=TextRenderer.MeasureText(text,win.face,new Size(260,1000),flags);
if(sticker>=0){dim=new Size(136,136);}
if(drawing!=null)dim=new Size(128,96);
var titleSize=TextRenderer.MeasureText(who,win.badge);
int top=Math.Max(19,titleSize.Height+5);
int width=Math.Min(302,Math.Max(92,Math.Max(dim.Width+28,titleSize.Width+32)));
int kind=shape;var border=palette[1];int height=dim.Height+top+24+(kind==3?9:0);
win.bubble=new Size(width,height);win.ClientSize=win.bubble;
var badge=new Label{Text=who,UseMnemonic=false,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleCenter,Font=win.badge,BackColor=palette[3],ForeColor=palette[4]};
int tagWidth=Math.Min(width-16,Math.Max(36,titleSize.Width+12));
badge.SetBounds((width-tagWidth)/2,7,tagWidth,top);
var l=new Label{Text=text,UseMnemonic=false,TextAlign=ContentAlignment.MiddleCenter,Font=win.face,BackColor=palette[0],ForeColor=palette[2]};
l.SetBounds(8,top+10,width-16,height-top-15-(kind==3?9:0));
if(drawing!=null){var copy=(Bitmap)drawing.Clone();l.Image=copy;l.Disposed+=delegate{copy.Dispose();};}
if(sticker<0)win.Controls.Add(l);else{l.Dispose();var pic=StickerPicture(win,sticker,(width-136)/2,top+10,136);
if(MovingSticker(sticker))win.end=watch.ElapsedMilliseconds+BubbleDuration(pic.Image,seconds);}
win.Controls.Add(badge);
using(var outline=Outline(width+1,height+1,kind))win.Region=new Region(outline);
win.Paint+=(sender,paint)=>{using(var pen=new Pen(border))using(var path=Outline(width,height,kind))paint.Graphics.DrawPath(pen,path);};
pops[p.id]=win;UpdatePops();
}
static int BubbleDuration(Image image,int duration){
int ms=0;
try{var data=image.GetPropertyItem(0x5100).Value;int count=image.GetFrameCount(System.Drawing.Imaging.FrameDimension.Time);if(data.Length<count*4)ms=count*100;else
for(int i=0;i+3<data.Length;i+=4)ms+=Math.Max(50,Math.Min(1000,(BitConverter.ToInt32(data,i)+4)/5*50));}
catch(ArgumentException){ms=image.GetFrameCount(System.Drawing.Imaging.FrameDimension.Time)*100;}
return Math.Max(duration*1000,Math.Max(8000,ms+700));}
void UpdatePops(){
if(pops.Count==0)return;
if(!desk.Visible){ClearPops();return;}
foreach(var pair in pops.ToArray()){
var v=pair.Value;
if((!v.testing&&(quiet||!chatBubble))||v.actor.IsDisposed||v.IsDisposed||watch.ElapsedMilliseconds>=v.end){v.Dispose();pops.Remove(pair.Key);}}
if(pops.Count==0)return;
var busy=new List<Rectangle>();var done=new HashSet<string>();var column=new List<Pop>();
foreach(var pair in pops.ToArray()){
if(done.Contains(pair.Key)||pair.Value.IsDisposed)continue;
var actor=pair.Value.actor;if(actor.Parent==null||actor.Parent.IsDisposed)continue;
string root=pair.Key;bool stack=group!=null&&(OnHead(root)||Carrying(root));
if(stack)for(int j=0;j<12&&OnHead(root)&&!BusyPet(root);j++)root=riding[root];
Control bottom=stack?Body(root):actor;if(bottom==null)continue;
var low=BodyRect(bottom);var head=low;
column.Clear();int height=0,width=0;string at=root;
for(int j=0;j<13;j++){
Pop v;if(pops.TryGetValue(at,out v)&&!v.IsDisposed&&done.Add(at)){
column.Add(v);height+=v.bubble.Height+4;width=Math.Max(width,v.bubble.Width);}
if(!stack)break;
string up=null;foreach(var link in riding)if(link.Value==at){up=link.Key;break;}
if(up==null||BusyPet(up))break;
var body=Body(up);if(body==null)break;head=BodyRect(body);at=up;}
if(column.Count==0)continue;
height-=4;var a=Screen.FromRectangle(head).WorkingArea;
int center=head.Left+head.Width/2;
int x=Math.Max(a.Left,Math.Min(a.Right-width,center-width/2)),y=head.Top-6-height;
if(y<a.Top){y=low.Bottom+6;if(y+height>a.Bottom){
y=Math.Max(a.Top,a.Bottom-height);
x=head.Right+6+width<=a.Right?head.Right+6:Math.Max(a.Left,head.Left-width-6);}}
var box=new Rectangle(x,y,width,height);
foreach(var prev in busy.OrderByDescending(z=>z.Top))if(prev.IntersectsWith(box)&&prev.Top-4-height>=a.Top)box.Y=prev.Top-4-height;
if(busy.Any(z=>z.IntersectsWith(box))){
for(int j=1;j<=busy.Count*2+2;j++){int dx=(width+5)*((j+1)/2)*(j%2==1?1:-1);var next=new Rectangle(x+dx,box.Y,width,height);if(a.Contains(next)&&!busy.Any(z=>z.IntersectsWith(next))){box=next;break;}}}
busy.Add(box);int edgeY=box.Bottom;
foreach(var v in column){
edgeY-=v.bubble.Height;var loc=new Point(box.Left+(width-v.bubble.Width)/2,Math.Max(a.Top,edgeY));
if(v.Location!=loc)v.Location=loc;
if(!v.Visible){v.Show();v.TrimExtra();}edgeY-=4;}
}}

void Sound(){
if(quiet||volume==0)return;using(var m=new MemoryStream())using(var b=new BinaryWriter(m)){
b.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));b.Write(3236);b.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));b.Write(16);b.Write((short)1);b.Write((short)1);b.Write(16000);b.Write(32000);b.Write((short)2);b.Write((short)16);b.Write(System.Text.Encoding.ASCII.GetBytes("data"));b.Write(3200);
for(int i=0;i<1600;i++)b.Write((short)(volume*100*Math.Sin(i*0.34)*(1600-i)/1600));var bytes=m.ToArray();TaskSound(bytes);}}
async void TaskSound(byte[] bytes){try{await System.Threading.Tasks.Task.Run(()=>{using(var p=new System.Media.SoundPlayer(new MemoryStream(bytes)))p.PlaySync();});}catch{}}
CheckBox homeShare,groupShare;
void SyncSharing(){
if(homeShare!=null)homeShare.Checked=share;
if(groupShare!=null)groupShare.Checked=share;}
void SetSharing(bool value){
if(value==share||!settingsReady)return;
share=value;SyncSharing();SaveSettings(10);Sense();SharePreview(SharedState());if(group!=null)Network();}
string SharedState(){
if(!share||mode==6)return "";if(away!="")return away;
if(custom!="")return custom;
string value=StatusLine(true);
return value.EndsWith(" 사용 중")?"앱 사용 중":value;}
void SharePreview(string value){
if(shareStatus==null||!shareStatus.Visible)return;
string line=!share?"내 활동 공유 꺼짐":mode==6?"활동 숨김 · 캐릭터 설정에서 변경하세요.":"내 공유 활동  ·  "+value;
if(shareStatus.Text!=line)shareStatus.Text=line;}
void Network(){PollRooms();
if(group==null)return;
if(group.Online&&!sync.Enabled)sync.Start();
try{group.stackOK=allowStack;group.entryEffect=ActiveEffect;group.allowToss=allowThrow;group.greeting=lines.Text;group.SetSprite(MySprite());string value=SharedState();group.Pulse(nick.Text,value);SharePreview(value);
RememberGroup();ChatHeader();var caption=group.name+"   ·   "+group.status+"   ·   "+group.members.Count+"/12명\n"+string.Join("   ",group.members.Values.Select(p=>p.name+(p.id==group.id?" (나)":"")+(string.IsNullOrEmpty(p.state)?" · 활동 미공유":" · "+p.state)));
if(info!=null&&!info.IsDisposed&&info.Text!=caption)info.Text=caption;
if(pops.Count>0)UpdatePops();
foreach(var k in friends.Keys.Where(k=>!group.members.ContainsKey(k)).ToArray()){friends[k].Dispose();friends.Remove(k);airborne.Remove(k);}
foreach(var p in group.members.Values.ToArray()){
bool fresh=p.seq!=""&&(!seenMsg.ContainsKey(p.id)||seenMsg[p.id]!=p.seq);
if(fresh){seenMsg[p.id]=p.seq;int code=StickerIndex(p);AddChat(p.id,p.name,p.msg,p.id==group.id,null,code);if(code<0)FlyComment(p.msg,p.id==group.id);}
if(p.id==group.id){if(fresh)ChatNotice(p,pet);continue;}
ShowFriend(p,fresh);if(fresh)ChatNotice(p,friends[p.id].Controls[1]);}
while(group.files.Count>0){var file=group.files.Dequeue();ShowOriginal(file.owner,file.bytes);}if(group.FileActive&&!sync.Enabled)sync.Start();
while(group.drawings.Count>0){var d=group.drawings.Dequeue();DisplayDrawing(d.owner,d.pixels);}
SyncTower();Entrances();
}catch{if(info!=null&&!info.IsDisposed)info.Text="연결 오류 · 같은 네트워크인지 확인하세요.";}}
TabPage Page(string s){var p=new TabPage(s){BackColor=BackColor,AutoScroll=true};tabs.TabPages.Add(p);return p;}
T Place<T>(Control p,T c,int x,int y,int w,int h)where T:Control{c.Bounds=new Rectangle(x,y,w,h);p.Controls.Add(c);return c;}
Label L(Control p,string s,int y){return Place(p,new Label{Text=s,UseMnemonic=false},22,y,594,46);}
void Btn(Control p,string s,int x,int y,int w,Action act){var b=Place(p,new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=mint},x,y,w,34);b.FlatAppearance.BorderColor=Color.FromArgb(212,215,221);b.Click+=delegate{try{act();}catch{MessageBox.Show("처리하지 못했어요. 입력값과 연결 상태를 확인하세요.");}};}
CheckBox Check(Control p,string s,int y,bool val,Action<bool> act){var c=Place(p,new CheckBox{Text=s,Checked=val},22,y,560,32);c.CheckedChanged+=delegate{act(c.Checked);};return c;}
void Range(Control p,string s,int y,int lo,int hi,int value,string unit,Action<int> act){
var l=Place(p,new Label{Text=s+"   "+value+unit},22,y,228,36);
var t=Place(p,new TrackBar{Minimum=lo,Maximum=hi,Value=value,TickStyle=TickStyle.None},250,y,342,44);
t.ValueChanged+=delegate{act(t.Value);l.Text=s+"   "+t.Value+unit;SaveSettings();};}
Label GroupNote(FlowLayoutPanel flow,string text){
var line=new Label{Text=text,UseMnemonic=false,AutoSize=true,MaximumSize=new Size(584,0),Margin=new Padding(0,0,0,10),Padding=new Padding(0,2,0,3)};
flow.Controls.Add(line);return line;}
void Settings(int index){
if(options==null){
options=new Panel{Visible=false,Dock=DockStyle.Fill,BackColor=BackColor};Controls.Add(options);options.BringToFront();
Btn(options,"‹  런처",18,14,110,OpenHome);options.VisibleChanged+=delegate{PreviewRunning();};
optionsTitle=Place(options,new Label{Font=new Font(Font,FontStyle.Bold)},150,21,395,30);
tabs=Place(options,new TabControl{DrawMode=TabDrawMode.OwnerDrawFixed,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(89,36)},16,62,648,580);
tabs.DrawItem+=(sender,draw)=>{var r=draw.Bounds;draw.Graphics.FillRectangle(Brushes.White,r);bool active=tabs.SelectedIndex==draw.Index;TextRenderer.DrawText(draw.Graphics,tabs.TabPages[draw.Index].Text.Trim(),Font,r,active?Color.Black:Color.DimGray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);if(active)draw.Graphics.FillRectangle(Brushes.Black,r.Left+12,r.Bottom-3,r.Width-24,2);};
var g=Page("  그룹  ");var membersView=Place(g,new Panel{AutoScroll=true},22,12,594,48);
info=new Label{Text="참여 중인 그룹 없음",AutoSize=true,MaximumSize=new Size(570,0),UseMnemonic=false};membersView.Controls.Add(info);
connection=Place(g,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},22,65,188,32);
connection.Items.Add("인터넷 · 다른 집");
var ip=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
try{
foreach(var a in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(x=>x.GetIPProperties().UnicastAddresses).Select(x=>x.Address))if(Party.Local(a)&&!IPAddress.IsLoopback(a))ip.Items.Add(a.ToString());
}catch{}
foreach(var addr in ip.Items)connection.Items.Add("LAN "+addr);
connection.SelectedIndex=0;
var title=roomTitle=Place(g,new TextBox{MaxLength=24,Text="우리 작업실"},220,65,210,30);
Action create=delegate{if(title.Text.Trim()==""){MessageBox.Show("그룹 이름을 입력해 주세요.");return;}
var n=connection.SelectedIndex==0?Party.Internet(title.Text,null):new Party(title.Text,null,(string)ip.Items[connection.SelectedIndex-1]);LeaveGroup();group=n;connection.Enabled=false;if(!n.Online)Watch();else hint.Text="코드 복사 후 친구에게 보내세요. 앱을 다시 켜도 코드는 유지돼요.";Network();};
Btn(g,"그룹 만들기",441,60,166,()=>{if(group==null)create();else MessageBox.Show("현재 그룹을 먼저 나가 주세요.");});
var code=Place(g,new TextBox{MaxLength=160},22,110,408,30);
Btn(g,"초대 코드로 참여",441,105,166,()=>{if(group!=null){MessageBox.Show("현재 그룹을 먼저 나가 주세요.");return;}try{if(code.Text.Trim().StartsWith("AG1-")){connection.SelectedIndex=0;group=Party.Internet("",code.Text);}else if(code.Text.Contains("#"))group=new Party("",code.Text,null);else throw new FormatException();}catch{MessageBox.Show("친구가 복사한 초대 코드를 끝까지 붙여넣어 주세요.");return;}connection.Enabled=false;StopNear();code.Clear();Network();});
Func<bool> owner=()=>{if(group!=null&&group.host)return true;MessageBox.Show("방장만 사용할 수 있어요.");return false;};
Btn(g,"코드 복사",22,151,127,()=>{if(owner()){Clipboard.SetText(group.code);hint.Text="복사했어요. 초대 코드는 신뢰하는 친구에게만 전달하세요.";}});
Btn(g,"코드 재발급",158,151,140,()=>{if(owner()&&MessageBox.Show("기존 연결이 종료됩니다. 재발급할까요?","니미하이",MessageBoxButtons.YesNo)==DialogResult.Yes)create();});
Btn(g,"이름 변경",307,151,126,()=>{if(owner()&&title.Text.Trim()!=""){group.name=title.Text.Trim();RememberGroup();}});
Btn(g,"그룹 나가기",442,151,165,()=>{if((group!=null||File.Exists(GroupFile))&&MessageBox.Show(group!=null&&group.host?"그룹을 종료하고 저장한 연결도 지울까요?":"저장된 그룹에서 나갈까요? 다음에는 초대 코드가 필요해요.","니미하이",MessageBoxButtons.YesNo)==DialogResult.Yes)ForgetGroup();});
hint=L(g,"그룹 이름을 입력한 뒤 만들기를 누르세요. 친구는 코드만 입력하면 돼요.",194);hint.Height=26;
choices=Place(g,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},22,227,293,28);
Btn(g,"그룹 찾기",323,222,123,SearchRooms);
Btn(g,"참여 요청 / 승인",453,222,154,()=>{if(near==null||choices.SelectedIndex<0){MessageBox.Show("그룹을 검색하거나 친구의 참여 요청을 기다려 주세요.");return;}
if(group!=null&&group.host){if(group.members.Count>=12){MessageBox.Show("정원이 찼어요.");return;}
if(MessageBox.Show(choices.Text+" 님의 입장을 승인할까요?","니미하이",MessageBoxButtons.YesNo)==DialogResult.Yes)near.Accept(choices.Text,group.code);else near.requests.Remove(choices.Text);}
else{near.Ask(choices.Text,nick.Text);hint.Text="요청 완료 · 방장이 승인하면 자동으로 연결됩니다.";}});
var guide=Place(g,new Label{Text="인터넷 연결   ·   공개 중계 서버(EMQX) 사용   /   대화·상태 암호화",BackColor=Color.White},22,222,600,36);
guide.BringToFront();
connection.SelectedIndexChanged+=delegate{StopNear();guide.Visible=connection.SelectedIndex==0;hint.Text=guide.Visible?"친구에게 받은 코드를 붙여넣으세요.":"같은 공유기에서 검색합니다. 방 이름과 내부 IP가 표시됩니다.";};
groupShare=Check(g,"활동 공유  ·  직접 쓴 상태 또는 활동 분류만 공유 (탭 제목 제외)",261,share,SetSharing);
var notes=new FlowLayoutPanel{Location=new Point(22,346),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink};
g.Controls.Add(notes);
shareStatus=GroupNote(notes,share?"내 공유 활동":"내 활동 공유 꺼짐");shareStatus.VisibleChanged+=delegate{SharePreview(SharedState());};
GroupNote(notes,"친구가 활동 공유를 켜야 상태가 보여요. 활동 숨김은 공유되지 않아요.");
Btn(g,"채팅 내역 창 열기",22,299,250,ChatWindow);Btn(g,"채팅창 열기  ·  Ctrl+Alt+I",284,299,323,Quick);
GroupNote(notes,"재실행 시 자동 연결됩니다. 그룹 나가기를 누르면 저장된 연결이 지워져요.\n공개 중계는 연결이 불안정할 수 있어요. 민감한 내용은 보내지 마세요.");
var alerts=new Panel{Size=new Size(586,40),Margin=Padding.Empty};notes.Controls.Add(alerts);
var bubbleOpt=Place(alerts,new CheckBox{Text="채팅 말풍선",Checked=chatBubble},0,4,128,30);
bubbleOpt.CheckedChanged+=delegate{chatBubble=bubbleOpt.Checked;if(!chatBubble)ClearPops();SaveSettings();};
var flyOpt=Place(alerts,new CheckBox{Text="티비플 효과",Checked=danmaku},130,4,124,30);flyOpt.CheckedChanged+=delegate{danmaku=flyOpt.Checked;SaveSettings();if(danmaku)FlyComment("채팅이 화면을 가로질러 흘러가요",false,true);};
var bossOpt=Place(alerts,new CheckBox{Text="입장 연출",Checked=bossIntro},258,4,140,30);bossOpt.CheckedChanged+=delegate{bossIntro=bossOpt.Checked;SaveSettings();if(!bossIntro)StopBanners();else if(!quiet)QueueBoss(OneGreeting(lines.Text,rng),nick.Text,ActiveEffect,null,true);};
Btn(alerts,"알림 미리보기",403,0,182,()=>{if(quiet){MessageBox.Show("시스템 설정 → 표시 탭의 방해금지를 해제하세요.");return;}if(!desk.Visible)ToggleDesk();ChatNotice(new Party.Peer{id=group==null?"preview":group.id,name=nick.Text,msg="지금 뭐 해?"},pet);if(danmaku)FlyComment("지금 뭐 해?",true,true);});
var d=Page("  표시  ");
silent=Check(d,"방해금지  ·  대사, 알림음과 팝업 숨김",14,quiet,b=>{if(quiet!=b)DoNotDisturb(b);});
Range(d,"말풍선 표시 시간",77,1,30,seconds,"초",v=>seconds=v);
Range(d,"말풍선 크기",147,70,140,scale,"%",v=>{scale=v;ApplyLook();});
Btn(d,"말풍선 모양 · 색",22,220,212,()=>Settings(6));
titles=Check(d,"브라우저 탭 제목 표시  ·  내 화면에만 보임",280,showTitle,b=>{showTitle=b;SaveActivity();});
Check(d,"친구 이름표 항상 표시  ·  끄면 마우스를 올렸을 때만 보여요",320,tagsAlways,b=>{tagsAlways=b;SaveSettings();});
Check(d,"채팅 내역에 프로필 사진 표시",360,chatAvatars,b=>{chatAvatars=b;SaveSettings();if(chatList!=null&&!chatList.IsDisposed){var items=chatList.Items.Cast<object>().ToArray();chatList.Items.Clear();chatList.Items.AddRange(items);chatList.TopIndex=Math.Max(0,chatList.Items.Count-1);}});
var pos=Page("  화면 배치  ");L(pos,"모니터",24);
var mon=Place(pos,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},22,74,550,32);mon.Items.Add("주 모니터 (기본)");foreach(var a in Screen.AllScreens)mon.Items.Add(a.DeviceName+"    "+a.Bounds.Size);mon.SelectedIndex=screen;
L(pos,"산책 위치",135);side=Place(pos,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},22,185,550,32);side.Items.AddRange(new object[]{"활성 창 테두리 따라가기","상단","하단 · 작업표시줄 위 (기본)","좌측","우측"});side.SelectedIndex=edge;
mon.SelectedIndexChanged+=delegate{screen=mon.SelectedIndex;if(screen!=0&&edge==0)side.SelectedIndex=2;SaveSettings();Sense();};
side.SelectedIndexChanged+=delegate{edge=side.SelectedIndex;if(edge==0)mon.SelectedIndex=0;SaveSettings();Sense();};
var audio=Page("소리");AudioPage(audio);
var hot=Page("  단축키  ");L(hot,"Ctrl + Alt 와 함께 누르세요.",25);L(hot,"H     캐릭터 표시 전환                 M     방해금지\n방향키     모니터 상하좌우 배치",92);L(hot,"I     채팅창 열기 / 닫기\nR     채팅 내역 열기 / 닫기           P     클릭 통과",168);hotStatus=L(hot,KeyStatus(),240);Btn(hot,"단축키 다시 등록",22,300,212,()=>{ReleaseKeys();BindKeys();});
hot.VisibleChanged+=delegate{if(hot.Visible)BindKeys();};
var gen=Page("  일반 · 정보  ");

var autostart=Check(gen,"Windows 로그인 시 자동 실행",20,StartupEnabled(),SetStartup);
autostart.Enabled=Profile==""&&!basic;
L(gen,"니미하이   "+Version+"    /    한국어\n그룹 대화는 메모리에만 보관하며 그룹을 나가면 지워집니다.",100);
Btn(gen,"대화 기록 지우기",22,181,210,ClearChat);
Btn(gen,"진단 정보 저장",245,181,210,()=>{using(var f=new SaveFileDialog{FileName="Agyael.txt"})if(f.ShowDialog()==DialogResult.OK)File.WriteAllText(f.FileName,Version+"\r\n"+Environment.OSVersion+"\r\nScreens="+Screen.AllScreens.Length+"\r\nHotkey errors="+notice);});
L(gen,"계정 전환은 런처의 Google 버튼에서 할 수 있어요.\n프로필과 캐릭터는 이 PC에 저장됩니다.",260);
Check(gen,"업데이트 자동 확인  ·  시작 후 및 30분마다 GitHub 확인",60,autoUpdate,b=>{autoUpdate=b;SaveSettings();if(!b)DismissUpdate();else if(!basic)CheckUpdate(false);});
Btn(gen,"지금 업데이트 확인",22,330,210,ApplyUpdate);StylePage();CharacterPage();
pages=tabs.TabPages.Cast<TabPage>().ToArray();
}
if(index<0){options.Hide();return;}
// 들어온 메뉴에 맞는 탭만 보여 준다: 0 방만들기/참여하기, 7 캐릭터 설정, 나머지 시스템 설정
var show=index==0?new[]{0}:index==7?new[]{7}:new[]{1,6,2,3,4,5};
optionsTitle.Text=index==0?"방만들기 / 참여하기":index==7?"캐릭터 설정":"시스템 설정";
tabs.SuspendLayout();tabs.TabPages.Clear();foreach(int k in show)tabs.TabPages.Add(pages[k]);tabs.ResumeLayout();
if(index==7&&syncChar!=null)syncChar();
Show();WindowState=FormWindowState.Normal;options.Show();options.BringToFront();tabs.SelectedTab=pages[index];Activate();}
}
