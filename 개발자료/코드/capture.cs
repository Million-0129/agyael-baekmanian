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
menu.Items.Add("대화 범위 캡처 · 고화질 PNG",null,delegate{BeginRange();});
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
const int ExportWidth=1080,PageLimit=18000;
static void CapturePicture(Graphics g,Image im,Rectangle box){
var target=StickerFit(im,box);
if(target.Width<1||target.Height<1)return;
using(var attr=new ImageAttributes()){
attr.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
g.DrawImage(im,target,0,0,im.Width,im.Height,GraphicsUnit.Pixel,attr);}}
int CaptureRow(Graphics g,ChatLine l,int y,Font body,Font small,bool paint){
g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
string time=l.time.ToString("HH:mm");
if(l.system){
string note=l.msg+"   "+time;
int nh=(int)Math.Ceiling(g.MeasureString(note,small,990).Height)+44;
if(paint)using(var centered=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
g.DrawString(note,small,Brushes.DimGray,new RectangleF(45,y,990,nh),centered);
return nh;}
bool media=l.sticker>=0||l.drawing!=null,avatar=chatAvatars&&!l.mine;
SizeF size=media?SizeF.Empty:g.MeasureString(l.msg,body,690);
int w=media?(l.sticker>=0?336:432):Math.Min(750,Math.Max(120,(int)Math.Ceiling(size.Width)+70));
int h=media?336:(int)Math.Ceiling(size.Height)+42;
int header=(int)Math.Ceiling(small.GetHeight(g))+29;
int total=header+h+24;
if(!paint)return total;
int x=l.mine?ExportWidth-36-w:36+(avatar?126:0),top=y+header;
if(avatar){
var im=AvatarFor(l);
if(im!=null){var frame=new Rectangle(36,y+14,102,102);
g.FillRectangle(Brushes.White,frame);CapturePicture(g,im,new Rectangle(42,y+20,90,90));
using(var edge=new Pen(palette[1],2))g.DrawRectangle(edge,frame);}}
using(var fmt=new StringFormat{Alignment=l.mine?StringAlignment.Far:StringAlignment.Near,LineAlignment=StringAlignment.Center})
g.DrawString(l.mine?time:l.name+"   "+time,small,Brushes.DimGray,new RectangleF(l.mine?36:x,y,ExportWidth-36-(l.mine?36:x),header),fmt);
using(var path=Rounded(new Rectangle(x,top,w,h),42))
using(var fill=new SolidBrush(l.mine?palette[3]:Color.White))
using(var border=new Pen(palette[1],2)){g.FillPath(fill,path);g.DrawPath(border,path);}
if(media){
var box=new Rectangle(x+24,top+24,w-48,h-48);
if(l.sticker>=0||l.original!=null){
try{
using(var stream=new System.IO.MemoryStream(l.sticker>=0?Convert.FromBase64String(StickerData(l.sticker)):l.original.Read(),false))
using(var im=Image.FromStream(stream))CapturePicture(g,im,box);
}catch(Exception ex){Report(ex);CapturePicture(g,l.sticker>=0?StickerThumb(l.sticker):l.drawing,box);}}
else CapturePicture(g,l.drawing,box);}
else using(var ink=new SolidBrush(l.links!=null?Color.FromArgb(16,100,184):l.mine?palette[4]:palette[2]))
g.DrawString(l.msg,body,ink,new RectangleF(x+30,top+21,Math.Min(690,w-60),h-36));
return total;}
Bitmap CapturePage(ChatLine[] lines,int[] heights,int first,int end,Font body,Font small,Color background){
int height=30;for(int i=first;i<end;i++)height+=heights[i];
var bmp=new Bitmap(ExportWidth,height,PixelFormat.Format24bppRgb);
try{using(var g=Graphics.FromImage(bmp)){
g.Clear(background);int y=15;
for(int i=first;i<end;i++)y+=CaptureRow(g,lines[i],y,body,small,true);}
return bmp;}catch{bmp.Dispose();throw;}}
void SaveRange(int start,int end){
var lines=chatList.Items.Cast<ChatLine>().Skip(Math.Min(start,end)).Take(Math.Abs(end-start)+1).ToArray();
var bg=chatList.BackColor;
using(var face=ChatFont(11f))
using(var body=new Font(face.FontFamily,44,FontStyle.Regular,GraphicsUnit.Pixel))
using(var small=new Font("Malgun Gothic",33,GraphicsUnit.Pixel))
using(var sample=new Bitmap(1,1))
using(var measure=Graphics.FromImage(sample)){
var heights=lines.Select(l=>CaptureRow(measure,l,0,body,small,false)).ToArray();
var pages=new System.Collections.Generic.List<int>{0};int used=30;
for(int i=0;i<lines.Length;i++){
if(used+heights[i]>PageLimit&&i>pages.Last()){pages.Add(i);used=30;}
used+=heights[i];}
pages.Add(lines.Length);
using(var dialog=new SaveFileDialog{Title="고화질 대화 캡처 · PNG "+(pages.Count-1)+"장",FileName="대화_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png",Filter="PNG 이미지|*.png",DefaultExt="png",RestoreDirectory=true,OverwritePrompt=true}){
if(dialog.ShowDialog(chatWin)!=DialogResult.OK)return;
var paths=Enumerable.Range(1,pages.Count-1).Select(i=>pages.Count==2?dialog.FileName:System.IO.Path.Combine(System.IO.Path.GetDirectoryName(dialog.FileName),System.IO.Path.GetFileNameWithoutExtension(dialog.FileName)+"_"+i.ToString("D2")+".png")).ToArray();
if(paths.Length>1&&paths.Any(System.IO.File.Exists)&&MessageBox.Show(chatWin,"같은 이름의 캡처 파일을 덮어쓸까요?","대화 캡처",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
for(int i=0;i<paths.Length;i++)using(var image=CapturePage(lines,heights,pages[i],pages[i+1],body,small,bg))image.Save(paths[i],ImageFormat.Png);}}}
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
try{SaveRange(first,i);}
catch(Exception ex){Report(ex);MessageBox.Show(chatWin,"캡처 범위를 줄여서 다시 시도해 주세요.");}}
}
