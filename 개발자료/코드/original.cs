using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
partial class Oshi{
static byte[] OriginalFile(string file){
using(var input=File.OpenRead(file)){
if(input.Length<10||input.Length>Party.MaxFile)throw new InvalidDataException();
using(var reader=new BinaryReader(input))return reader.ReadBytes((int)input.Length);}}
static string FormatOf(byte[] b){
if(b==null||b.Length<10||b.Length>Party.MaxFile)throw new InvalidDataException();
if(b[0]==137&&b[1]==80&&b[2]==78&&b[3]==71)return "png";
if(b[0]==255&&b[1]==216&&b[2]==255)return "jpg";
if(b[0]==71&&b[1]==73&&b[2]==70)return "gif";
if(b[0]==66&&b[1]==77)return "bmp";
throw new InvalidDataException();}
static void CheckImage(Image im){
if(im.Width>4096||im.Height>4096||im.Width<1||im.Height<1)throw new InvalidDataException();}
static byte[] AsPng(Image im){
CheckImage(im);
using(var s=new MemoryStream()){im.Save(s,ImageFormat.Png);var bytes=s.ToArray();FormatOf(bytes);return bytes;}}
static bool AllowedFile(string file){
switch(Path.GetExtension(file).ToLowerInvariant()){
case ".jpg":case ".jpeg":case ".png":case ".gif":case ".bmp":return true;}return false;}
static byte[] PastedImage(){
if(Clipboard.ContainsFileDropList()){
var names=Clipboard.GetFileDropList();if(names.Count!=1||!AllowedFile(names[0]))throw new InvalidDataException();
return OriginalFile(names[0]);}
using(var raw=Clipboard.GetData("PNG") as MemoryStream)if(raw!=null)return raw.ToArray();
using(var source=Clipboard.GetImage())return AsPng(source);}
static void PictureIn(Control parent,byte[] bytes,Rectangle area){
FormatOf(bytes);
var stream=new MemoryStream(bytes,false);Image im=null;
try{
im=Image.FromStream(stream,false,false);CheckImage(im);
var pic=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,Bounds=area,Image=im,BackColor=Color.White};
pic.Disposed+=delegate{im.Dispose();stream.Dispose();};
parent.Controls.Add(pic);
}catch{if(im!=null)im.Dispose();stream.Dispose();throw;}}
static void OriginalMenu(Form owner,byte[] bytes){
var menu=new ContextMenuStrip();
menu.Items.Add("원본 저장하기",null,delegate{
string ext=FormatOf(bytes);
using(var dialog=new SaveFileDialog{Title="원본 저장",FileName="이미지_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+"."+ext,Filter=ext.ToUpperInvariant()+"|*."+ext,DefaultExt=ext,RestoreDirectory=true}){
if(dialog.ShowDialog(owner)==DialogResult.OK)try{File.WriteAllBytes(dialog.FileName,bytes);}catch(Exception ex){Report(ex);MessageBox.Show(owner,"저장할 폴더를 확인해 주세요.");}}});
menu.Closed+=delegate{if(!owner.IsDisposed)owner.BeginInvoke((Action)delegate{menu.Dispose();});else menu.Dispose();};
menu.Show(Cursor.Position);}
void OriginalView(byte[] bytes){
var area=Screen.FromControl(chatWin).WorkingArea;
using(var f=MiniDialog("원본 보기 · 우클릭으로 저장",Math.Min(900,area.Width-80),Math.Min(680,area.Height-100))){
PictureIn(f,bytes,f.ClientRectangle);
f.Controls[0].MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right)OriginalMenu(f,bytes);};
f.ShowDialog(chatWin);}}
sealed class Original:IDisposable{
FileStream file;public bool moving;public HistoryGif player;
public Original(byte[] bytes){
file=new FileStream(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".tmp"),FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,4096,FileOptions.DeleteOnClose);
try{file.Write(bytes,0,bytes.Length);}catch{Dispose();throw;}}
public byte[] Read(){
file.Position=0;using(var reader=new BinaryReader(file,System.Text.Encoding.UTF8,true))return reader.ReadBytes((int)file.Length);}
public void Dispose(){if(player!=null)player.Dispose();file.Dispose();}}
void ShowOriginal(string owner,byte[] bytes){
Party.Peer p;if(group==null||!group.members.TryGetValue(owner,out p))return;
try{
FormatOf(bytes);
using(var src=new MemoryStream(bytes,false))
using(var im=Image.FromStream(src,false,false)){
CheckImage(im);
var thumb=new Bitmap(128,96);
using(var g=Graphics.FromImage(thumb)){
double ratio=Math.Min(128.0/im.Width,96.0/im.Height);
int w=Math.Max(1,(int)Math.Round(im.Width*ratio)),h=Math.Max(1,(int)Math.Round(im.Height*ratio));
g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
g.DrawImage(im,new Rectangle((128-w)/2,(96-h)/2,w,h));}
bool mine=owner==group.id;
var original=new Original(bytes);
original.moving=FormatOf(bytes)=="gif"&&ImageAnimator.CanAnimate(im);
AddChat(owner,p.name,"이미지",mine,thumb,-1,original);
if(mine)ChatNotice(p,pet,false,thumb);
else if(friends.ContainsKey(owner))ChatNotice(p,friends[owner].Controls[1],false,thumb);}
}catch(Exception ex){Report(ex);AddNotice("이미지를 열 수 없어요.");}}
void ConfirmImage(Form owner,Party destination,byte[] data){
try{
string ext=FormatOf(data);
using(var f=MiniDialog("원본 이미지 전송 · 미리보기",416,388)){
PictureIn(f,data,new Rectangle(16,12,384,288));
var box=(PictureBox)f.Controls[0];var zoom=new HoverZoom(this,box);
box.MouseMove+=delegate{zoom.Show(data,-1,null);};
f.Deactivate+=delegate{zoom.Hide();};
Place(f,new Label{Text=ext.ToUpperInvariant()+"  "+box.Image.Width+" × "+box.Image.Height+"  ·  원본 및 메타데이터 전송 (2.22 이상)"},16,305,394,30);
DialogButtons(f,342,"그룹에 전송");
if(f.ShowDialog(owner)!=DialogResult.OK)return;}
if(destination!=group){MessageBox.Show(owner,"그룹이 바뀌어 취소했어요.");return;}
destination.SendFile(data);ShowOriginal(destination.id,data);
}catch(InvalidOperationException){MessageBox.Show(owner,"접속 중인 친구와 전송 대기열을 확인해 주세요.");}
catch(Exception ex){Report(ex);MessageBox.Show(owner,"PNG, JPG, GIF, BMP 파일을 확인하세요. 최대 4096 × 4096, 20MB예요.");}}
}
