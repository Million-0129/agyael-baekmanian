using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
partial class Oshi{
static string DropPath(IDataObject data){
if(data==null||!data.GetDataPresent(DataFormats.FileDrop,false))return null;
var files=data.GetData(DataFormats.FileDrop,false) as string[];
if(files==null||files.Length!=1)return null;
switch(Path.GetExtension(files[0]).ToLowerInvariant()){
case ".jpg":case ".jpeg":case ".png":case ".gif":case ".bmp":return files[0];}
return null;}
void EnableImageDrop(Form owner){
owner.AllowDrop=true;
owner.DragEnter+=(s,e)=>{
e.Effect=DragDropEffects.None;
try{if(!selectingChat&&DropPath(e.Data)!=null)e.Effect=e.AllowedEffect&DragDropEffects.Copy;}catch(Exception ex){Report(ex);}};
owner.DragDrop+=(s,e)=>{
if(selectingChat)return;
try{
var file=DropPath(e.Data);if(file==null)return;
var target=group;
owner.BeginInvoke((Action)delegate{
if(owner.IsDisposed||!owner.Visible)return;
if(target==null||group!=target){MessageBox.Show(owner,"참여 중인 그룹을 확인해 주세요.");return;}
try{
byte[] data=OriginalFile(file);
ConfirmImage(owner,target,data);
}catch(Exception ex){Report(ex);MessageBox.Show(owner,"파일을 확인하세요. 최대 20MB예요.");}});
}catch(Exception ex){Report(ex);}};}
sealed class HoverZoom{
readonly Control anchor;readonly Oshi app;
readonly Timer wait=new Timer{Interval=320};
Form popup;object current;int sticker;Bitmap picture;
public HoverZoom(Oshi o,Control c){
app=o;anchor=c;
wait.Tick+=delegate{wait.Stop();Open();};
c.MouseLeave+=delegate{Hide();};c.MouseDown+=delegate{Hide();};c.MouseWheel+=delegate{Hide();};
c.VisibleChanged+=delegate{if(!c.Visible)Hide();};
c.Disposed+=delegate{Hide();wait.Dispose();};}
public void Show(object id,int index,Bitmap image){
if(Control.MouseButtons!=MouseButtons.None||!anchor.Visible){Hide();return;}
if(current==id)return;
Hide();current=id;sticker=index;picture=image;wait.Start();}
public void Hide(){
wait.Stop();current=null;picture=null;
if(popup!=null){popup.Dispose();popup=null;}}
void Open(){
if(current==null||anchor.IsDisposed||!anchor.Visible||Control.MouseButtons!=MouseButtons.None)return;
var pos=Cursor.Position;
if(!anchor.ClientRectangle.Contains(anchor.PointToClient(pos)))return;
var area=Screen.FromPoint(pos).WorkingArea;
int width=Math.Min(sticker>=0?216:512,Math.Min(area.Width-20,Math.Max(pos.X-area.Left,area.Right-pos.X)-28));
if(width<64)return;
int height=sticker>=0?width:width*3/4;
int left=pos.X+width+26<=area.Right?pos.X+14:pos.X-width-26;
int top=Math.Max(area.Top,Math.Min(pos.Y-height/2,area.Bottom-height-12));
popup=new PetWindow{Passive=true,BackColor=Color.White,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(left,top,width+12,height+12)};
popup.Paint+=(s,e)=>{e.Graphics.DrawRectangle(Pens.LightGray,0,0,width+11,height+11);};
if(sticker>=0)app.StickerPicture(popup,sticker,6,6,width);
else if(current is byte[]||current is ChatLine&&((ChatLine)current).original!=null){
try{PictureIn(popup,current as byte[]??((ChatLine)current).original.Read(),new Rectangle(6,6,width,height));}
catch(Exception ex){Report(ex);Hide();return;}}
else{
if(picture==null||current is ChatLine&&((ChatLine)current).drawing==null){Hide();return;}
var copy=new Bitmap(picture);
popup.Paint+=(s,e)=>DrawPixels(e.Graphics,copy,new Rectangle(6,6,width,height));
popup.Disposed+=delegate{copy.Dispose();};}
popup.Show();}}
void HistoryHover(Form owner,ListBox list){
var zoom=new HoverZoom(this,list);
owner.Deactivate+=delegate{zoom.Hide();};owner.Move+=delegate{zoom.Hide();};
list.MouseMove+=(s,e)=>{
int i=list.IndexFromPoint(e.Location);
if(!selectingChat&&i>=0&&i<list.Items.Count){
var row=list.GetItemRectangle(i);var line=(ChatLine)list.Items[i];
var box=line.mediaBox;box.Offset(0,row.Top);
if(row.Contains(e.Location)&&box.Contains(e.Location)){zoom.Show(line,line.sticker,line.drawing);return;}}
zoom.Hide();};}
}
