using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Oshi{
int shape=1;
Color[] palette={Color.White,Color.FromArgb(185,188,196),Color.FromArgb(24,25,29),Color.FromArgb(236,238,241),Color.FromArgb(76,81,90)};
string tone="";
string StyleFile{get{return Path.Combine(root,"chat-style.txt");}}
void SaveStyle(){StoreOptions(StyleFile,new[]{shape.ToString(),tone}.Concat(palette.Select(c=>c.ToArgb().ToString())).ToArray(),ValidStyle);}
void ReadStyle(){
try{var a=ReadOptions(StyleFile,ValidStyle);var colors=a.Skip(2).Select(s=>Color.FromArgb(int.Parse(s)|unchecked((int)0xff000000))).ToArray();
int n=int.Parse(a[0]);if(n<0||n>3||colors.Length!=5)return;
shape=n;palette=colors;if(Path.GetFileName(a[1])==a[1]&&ValidTone(a[1]))tone=a[1];}catch{}}
static GraphicsPath Outline(int w,int h,int kind){
var p=new GraphicsPath();int x=w-1,y=h-1;
if(kind==0){p.AddRectangle(new Rectangle(0,0,x,y));return p;}
if(kind==2){p.AddPolygon(new Point[]{new Point(8,0),new Point(x-8,0),new Point(x-8,4),new Point(x-4,4),new Point(x-4,8),new Point(x,8),new Point(x,y-8),new Point(x-4,y-8),new Point(x-4,y-4),new Point(x-8,y-4),new Point(x-8,y),new Point(8,y),new Point(8,y-4),new Point(4,y-4),new Point(4,y-8),new Point(0,y-8),new Point(0,8),new Point(4,8),new Point(4,4),new Point(8,4)});return p;}
int d=kind==3?18:28,b=kind==3?y-9:y;
p.AddArc(0,0,d,d,180,90);p.AddArc(x-d,0,d,d,270,90);p.AddArc(x-d,b-d,d,d,0,90);
if(kind==3){p.AddLine(x/2+8,b,x/2,y);p.AddLine(x/2,y,x/2-8,b);}
p.AddArc(0,b-d,d,d,90,90);p.CloseFigure();return p;}
void StylePage(){
var page=Page("말풍선");
var preview=Place(page,new Panel{BackColor=Color.FromArgb(247,248,250)},22,15,582,138);
preview.Paint+=(s,e)=>{
var g=e.Graphics;g.TranslateTransform(181,15);
using(var path=Outline(220,108,shape))using(var paper=new SolidBrush(palette[0]))using(var stroke=new Pen(palette[1]))using(var tag=new SolidBrush(palette[3]))using(var small=new Font(Face,9))using(var big=new Font(Face,12,FontStyle.Bold))using(var c1=new SolidBrush(palette[4]))using(var c2=new SolidBrush(palette[2]))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
g.FillPath(paper,path);g.DrawPath(stroke,path);g.FillRectangle(tag,50,15,120,25);
g.DrawString(nick.Text,small,c1,new RectangleF(50,15,120,25),fmt);g.DrawString("지금 뭐 해?",big,c2,new RectangleF(10,44,200,40),fmt);}};
var shapes=Place(page,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},22,170,582,32);
shapes.Items.AddRange(new object[]{"네모","둥근 네모","픽셀","꼬리 말풍선"});shapes.SelectedIndex=shape;
var buttons=new Button[5];string[] labels={"배경","테두리","채팅 글자","닉네임 배경","닉네임 글자"};
Action redraw=delegate{preview.Invalidate();for(int j=0;j<5;j++){var b=buttons[j];b.BackColor=palette[j];b.ForeColor=palette[j].GetBrightness()>.55f?Color.Black:Color.White;b.Text=labels[j]+"   #"+(palette[j].ToArgb()&0xffffff).ToString("X6");}};
Action commit=delegate{redraw();SaveStyle();};
for(int i=0;i<5;i++){int k=i;var b=Place(page,new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand},22+i%2*296,218+i/2*53,286,42);buttons[i]=b;b.FlatAppearance.BorderColor=Color.Silver;
b.Click+=delegate{using(var c=new ColorDialog{FullOpen=true,Color=palette[k],AnyColor=true})if(c.ShowDialog(this)==DialogResult.OK){palette[k]=c.Color;commit();}};}
shapes.SelectedIndexChanged+=delegate{shape=shapes.SelectedIndex;commit();};
string[] titles={"화이트","딸기 우유","라벤더","민트","밤하늘"};
string[] samples={"FFFFFF B9BCC4 18191D ECEEF1 4C515A","FFF5F8 E7A3BA 54283D FAD4E2 813652","F7F5FF B7AFDC 332B4E E4DFFC 534588","F3FFFB 91BEB1 173D34 D0F2E7 27574C","272A3B 888FAC F8F8FF 424962 E4E8FE"};
for(int i=0;i<5;i++){int k=i;Btn(page,titles[i],22+i*118,390,109,()=>{palette=samples[k].Split(' ').Select(x=>Color.FromArgb(Convert.ToInt32(x,16)|unchecked((int)0xff000000))).ToArray();commit();});}
Btn(page,"기본값 복원",22,445,180,()=>{buttons[0].BackColor=Color.White;palette=samples[0].Split(' ').Select(x=>Color.FromArgb(Convert.ToInt32(x,16)|unchecked((int)0xff000000))).ToArray();shapes.SelectedIndex=1;commit();});
Btn(page,"캐릭터 위에 미리보기",220,445,384,()=>{if(!desk.Visible)ToggleDesk();ChatNotice(new Party.Peer{id=group==null?"preview":group.id,name=nick.Text,msg="지금 뭐 해?"},pet,true);});
L(page,"내 화면에 보이는 채팅 말풍선에 적용됩니다. 변경하면 자동 저장돼요.",495);
redraw();}
[DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern int mciSendString(string cmd,StringBuilder result,int count,IntPtr h);
static bool ValidTone(string file){var ext=Path.GetExtension(file).ToLowerInvariant();return ext==".wav"||ext==".mp3";}
string ToneRoot{get{return Path.Combine(root,"알림음");}}
string loadedTone="";
static int Mci(string cmd){return mciSendString(cmd,null,0,IntPtr.Zero);}
void StopTone(){if(loadedTone!=""){try{Mci("close agtone");}catch{}loadedTone="";}}
void PlayChat(bool test=false){
if(quiet||volume==0){if(test)MessageBox.Show("조용히 모드 또는 음량을 확인하세요.");return;}
if(tone==""){Sound();return;}
try{
string path=Path.Combine(ToneRoot,tone);
if(!File.Exists(path))throw new IOException();
if(path!=loadedTone){
StopTone();if(Mci("open \""+path+"\" type mpegvideo alias agtone")!=0)throw new IOException();
loadedTone=path;}
Mci("stop agtone");
if(Mci("setaudio agtone volume to "+(volume*10))!=0||Mci("play agtone from 0")!=0)throw new IOException();
}catch{StopTone();Sound();if(test)MessageBox.Show("이 파일을 재생할 수 없어 기본음을 사용했어요. 다른 WAV 또는 MP3를 선택하세요.");}}
void AudioPage(TabPage page){
Range(page,"알림 음량",30,0,100,volume,"%",v=>{volume=v;StopTone();});
L(page,"채팅 알림음    ·    WAV / MP3",92);
var box=Place(page,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},22,135,580,32);
bool changing=false;
Action fill=delegate{changing=true;try{Directory.CreateDirectory(ToneRoot);box.Items.Clear();box.Items.Add("기본 알림음");foreach(var path in Directory.GetFiles(ToneRoot).Where(ValidTone).OrderBy(x=>x))box.Items.Add(Path.GetFileName(path));
box.SelectedIndex=Math.Max(0,box.Items.IndexOf(tone));}finally{changing=false;}};
box.SelectedIndexChanged+=delegate{if(changing)return;StopTone();tone=box.SelectedIndex<=0?"":box.Text;SaveStyle();};
Btn(page,"내 파일 추가",22,189,180,()=>{using(var d=new OpenFileDialog{Filter="알림음|*.wav;*.mp3",Multiselect=true})if(d.ShowDialog(this)==DialogResult.OK){
Directory.CreateDirectory(ToneRoot);StopTone();
foreach(var file in d.FileNames){if(!ValidTone(file))continue;string dest=Path.Combine(ToneRoot,Path.GetFileName(file));
if(!string.Equals(file,dest,StringComparison.OrdinalIgnoreCase)){int n=2;while(File.Exists(dest))dest=Path.Combine(ToneRoot,Path.GetFileNameWithoutExtension(file)+" ("+(n++)+")"+Path.GetExtension(file));File.Copy(file,dest);}
tone=Path.GetFileName(dest);}fill();SaveStyle();PlayChat(true);}});
Btn(page,"알림음 폴더 열기",216,189,200,()=>{Directory.CreateDirectory(ToneRoot);System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ToneRoot){UseShellExecute=true});});
Btn(page,"새로고침",430,189,172,fill);
Btn(page,"들어보기",22,247,180,()=>PlayChat(true));Btn(page,"정지",216,247,200,StopTone);
Btn(page,"기본음 복원",430,247,172,()=>{StopTone();tone="";fill();SaveStyle();});
L(page,"추가한 소리는 앱 전용 폴더에 복사됩니다. 원본은 그대로 남아요.\n짧은 효과음을 권장합니다. 새 메시지가 오면 처음부터 다시 재생돼요.",320);
var soundOpt=Place(page,new CheckBox{Text="채팅 알림음 켜기",Checked=chatSound},22,392,300,30);soundOpt.CheckedChanged+=delegate{chatSound=soundOpt.Checked;SaveSettings();};
Btn(page,"말풍선 모양과 색 바꾸기",22,443,295,()=>Settings(6));
fill();}
}
