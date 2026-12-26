using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Drawing.Imaging;
partial class Oshi{
bool selectingChat;ChatLine captureStart;
Action<Graphics,Rectangle,ChatLine,bool> paintChat;
void MoreChat(Form owner,int x,int y,int width){
var b=Place(owner,new Button{Text="⋯",AccessibleName="더보기",FlatStyle=FlatStyle.Flat,BackColor=Color.White,Cursor=Cursors.Hand,TabStop=false},x,y,width,34);
b.FlatAppearance.BorderColor=Color.LightGray;
var menu=new ContextMenuStrip();
menu.Items.Add("그림판 열기",null,delegate{EndRange();OpenPad();});
menu.Items.Add("대화 범위 캡처",null,delegate{BeginRange();});
b.Disposed+=delegate{menu.Dispose();};
b.Click+=delegate{menu.Show(b,new Point(0,0),ToolStripDropDownDirection.AboveRight);};}
static void SavePng(Form owner,Bitmap image,string title){
using(var dialog=new SaveFileDialog{Title=title+" 저장",FileName=title+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png",Filter="PNG 이미지|*.png",DefaultExt="png",AddExtension=true,OverwritePrompt=true,RestoreDirectory=true}){
if(dialog.ShowDialog(owner)!=DialogResult.OK)return;
try{image.Save(dialog.FileName,ImageFormat.Png);}catch(Exception ex){Report(ex);MessageBox.Show(owner,"저장할 수 없어요. 다른 폴더를 선택해 주세요.");}}}
void DrawingMenu(Form owner,Bitmap image){
var copy=new Bitmap(image);var menu=new ContextMenuStrip();
menu.Items.Add("그림 저장하기 (PNG)",null,delegate{using(var safe=new Bitmap(copy))SavePng(owner,safe,"그림");});
menu.Closed+=delegate{if(!owner.IsDisposed)owner.BeginInvoke((Action)delegate{menu.Dispose();copy.Dispose();});else{menu.Dispose();copy.Dispose();}};
menu.Show(Cursor.Position);}
void BeginRange(){
if(chatLines.Count==0){MessageBox.Show("캡처할 대화가 없어요.");return;}
if(quick!=null&&quick.Visible)quick.Hide();
if(chatWin==null||chatWin.IsDisposed)ChatWindow();else{chatWin.WindowState=FormWindowState.Normal;chatWin.Show();chatWin.Activate();}
selectingChat=true;captureStart=null;chatList.Cursor=Cursors.Cross;chatList.Focus();ChatHeader();chatList.Invalidate();}
void EndRange(){
selectingChat=false;captureStart=null;
if(chatList!=null&&!chatList.IsDisposed){chatList.Cursor=Cursors.Default;chatList.Invalidate();ChatHeader();}}
Bitmap RangeImage(int start,int end){
int from=Math.Min(start,end),to=Math.Max(start,end);
int h=0;for(int i=from;i<=to;i++)h+=chatList.GetItemHeight(i);
if(h>32000)throw new InvalidOperationException();
var bmp=new Bitmap(chatList.ClientSize.Width,h);
try{using(var g=Graphics.FromImage(bmp)){
g.Clear(chatList.BackColor);int y=0;
for(int i=from;i<=to;i++){
int n=chatList.GetItemHeight(i);var row=new Rectangle(0,y,bmp.Width,n);
var state=g.Save();g.SetClip(row);paintChat(g,row,(ChatLine)chatList.Items[i],true);g.Restore(state);y+=n;}}
return bmp;}catch{bmp.Dispose();throw;}}
void ChatPick(object sender,MouseEventArgs e){
if(e.Button==MouseButtons.Right&&selectingChat){EndRange();return;}
int i=chatList.IndexFromPoint(e.Location);if(i<0||i>=chatList.Items.Count||!chatList.GetItemRectangle(i).Contains(e.Location))return;
var line=(ChatLine)chatList.Items[i];
if(e.Button==MouseButtons.Right&&line.original!=null){OriginalMenu(chatWin,line.original.Read());return;}
if(e.Button==MouseButtons.Right&&line.drawing!=null){DrawingMenu(chatWin,line.drawing);return;}
if(e.Button==MouseButtons.Right&&line.sticker<0&&!string.IsNullOrEmpty(line.msg)){CopyMessage(line.msg);return;}
if(!selectingChat){if(e.Button==MouseButtons.Left){var urls=LinkAt(e.Location);if(urls!=null)AskLink(urls);}return;}
if(e.Button!=MouseButtons.Left)return;
if(captureStart==null){captureStart=line;ChatHeader();chatList.Invalidate();return;}
int first=chatList.Items.IndexOf(captureStart);EndRange();
if(first<0){MessageBox.Show(chatWin,"첫 메시지가 내역에서 사라졌어요. 다시 선택해 주세요.");return;}
try{using(var bmp=RangeImage(first,i))SavePng(chatWin,bmp,"대화");}
catch(Exception ex){Report(ex);MessageBox.Show(chatWin,"캡처 범위를 줄여서 다시 시도해 주세요.");}}
}
