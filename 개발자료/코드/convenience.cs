using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
partial class Oshi{
string away="";
DateTime awayEnd=DateTime.MaxValue;
bool passPets;
[DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int ReadPetStyle(IntPtr h,int n);
[DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int WritePetStyle(IntPtr h,int n,int value);
void PetStyle(Form f){
if(!f.IsHandleCreated||f.IsDisposed||Environment.OSVersion.Platform!=PlatformID.Win32NT)return;
int style=ReadPetStyle(f.Handle,-20);
WritePetStyle(f.Handle,-20,passPets?style|0x80020:style&~0x20);}
void TrackPet(Form f){f.HandleCreated+=delegate{PetStyle(f);};if(passPets)PetStyle(f);}
void TogglePass(){
passPets=!passPets;PetStyle(desk);foreach(var f in friends.Values)PetStyle(f);}
void DoNotDisturb(bool on){
quiet=on;if(on){StopTone();ClearPops();StopBanners();talk.Image=null;}
if(silent!=null&&!silent.IsDisposed&&silent.Checked!=on)silent.Checked=on;
until=DateTime.MinValue;Status();SaveSettings();}
void Convenience(ContextMenuStrip m){
var status=new ToolStripMenuItem("잠수 상태");
status.DropDownItems.Add("해제 · 기존 상태로 복귀",null,delegate{SetAway("",0);});
foreach(string title in new[]{"자리 비움","식사 중","씻는 중","취침 중","집중 중","직접 입력"}){
var item=new ToolStripMenuItem(title);
foreach(int minutes in new[]{15,30,60,0}){
item.DropDownItems.Add(minutes==0?"직접 해제":minutes==60?"1시간":minutes+"분",null,delegate{
if(title!="직접 입력"){SetAway(title,minutes);return;}
using(var f=MiniDialog("잠수 상태 입력",342,104)){
var box=Place(f,new TextBox{MaxLength=20},14,14,314,30);
DialogButtons(f,56,"적용");
if(f.ShowDialog()==DialogResult.OK&&!string.IsNullOrWhiteSpace(box.Text))SetAway(box.Text.Trim().Replace('\t',' '),minutes);}
});}status.DropDownItems.Add(item);}
m.Items.Add(status);
var pass=m.Items.Add("",null,delegate{TogglePass();});
var mute=m.Items.Add("",null,delegate{DoNotDisturb(!quiet);});
m.Opening+=delegate{
status.Text=away==""?"잠수 상태":"잠수 중 · "+away.Replace("&","&&")+(awayEnd==DateTime.MaxValue?"":" ("+awayEnd.ToLocalTime().ToString("HH:mm")+" 해제)");
pass.Text="클릭 통과 "+(passPets?"해제":"설정")+"    Ctrl+Alt+P";
mute.Text="방해금지 "+(quiet?"해제":"설정")+"    Ctrl+Alt+M";};}
void SetAway(string value,int minutes){
away=value;awayEnd=minutes==0?DateTime.MaxValue:DateTime.UtcNow.AddMinutes(minutes);
until=DateTime.MinValue;Status();SharePreview(SharedState());if(group!=null)Network();}
Form MiniDialog(string caption,int w,int h){
return new Form{Text=caption,Font=Font,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(w,h)};}
void DialogButtons(Form f,int y,string label){
f.CancelButton=Place(f,new Button{Text="취소",DialogResult=DialogResult.Cancel},f.ClientSize.Width-216,y,94,34);
f.AcceptButton=Place(f,new Button{Text=label,DialogResult=DialogResult.OK},f.ClientSize.Width-114,y,100,34);}
void CopyMessage(string text){
var menu=new ContextMenuStrip();
menu.Items.Add("메시지 복사",null,delegate{try{Clipboard.SetText(text);}catch(ExternalException){MessageBox.Show(chatWin,"클립보드가 사용 중이에요. 다시 시도하세요.");}});
menu.Closed+=delegate{if(IsDisposed)menu.Dispose();else BeginInvoke((Action)delegate{menu.Dispose();});};menu.Show(Cursor.Position);}
void PasteChat(object sender,KeyEventArgs e){
if(e.KeyData!=(Keys.Control|Keys.V))return;
var owner=((Control)sender).FindForm();var destination=group;
try{
if(!Clipboard.ContainsImage()&&!Clipboard.ContainsFileDropList()&&!Clipboard.ContainsData("PNG"))return;
e.SuppressKeyPress=true;
if(destination==null){MessageBox.Show(owner,"먼저 그룹에 참여하세요.");return;}
byte[] data=PastedImage();
ConfirmImage(owner,destination,data);
}catch(Exception ex){Report(ex);MessageBox.Show(owner,"이미지를 처리할 수 없어요. 다시 복사해 주세요.");}}
}
