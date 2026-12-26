using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
// 1.01 · 채팅 내역 창
// 대화는 메모리에만 최근 200개 보관한다. 창은 닫으면 바로 해제된다.
partial class Oshi{
class ChatLine{public Original original;public string[] links;public Rectangle mediaBox,linkBox;public int sticker=-1;public Bitmap drawing;public string id,name,msg;public DateTime time;public bool mine,system;}
bool chatAvatars=true;
[DllImport("user32.dll")]static extern bool ReleaseCapture();
[DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
// 프로필 사진: 친구가 보낸 캐릭터 그림(없으면 기본 고양이)
Image AvatarFor(ChatLine l){Form f;if(l.id!=null&&friends.TryGetValue(l.id,out f)){var fw=f as FriendWindow;if(fw!=null&&fw.idle!=null)return fw.idle;}return cat;}
readonly List<ChatLine> chatLines=new List<ChatLine>();
Form chatWin;ListBox chatList;Label chatHead;TextBox chatInput;
void LimitChat(){if(chatLines.Count<=200)return;var old=chatLines[0];chatLines.RemoveAt(0);if(old.original!=null)old.original.Dispose();if(old.drawing!=null){old.drawing.Dispose();old.drawing=null;}}
void AddChat(string id,string name,string msg,bool mine,Bitmap drawing=null,int sticker=-1,Original original=null){
var line=new ChatLine{original=original,links=sticker<0&&drawing==null?ChatLinks(msg):null,sticker=sticker,drawing=drawing,id=id,name=string.IsNullOrWhiteSpace(name)?"익명":name.Trim(),msg=msg,time=DateTime.Now,mine=mine};
chatLines.Add(line);LimitChat();
if(chatList!=null&&!chatList.IsDisposed){chatList.BeginUpdate();chatList.Items.Add(line);while(chatList.Items.Count>200)chatList.Items.RemoveAt(0);chatList.EndUpdate();if(!selectingChat)chatList.TopIndex=chatList.Items.Count-1;}}
// 입장·퇴장 같은 안내 줄: 가운데 회색 글씨
void AddNotice(string text){var line=new ChatLine{name="",msg=text,time=DateTime.Now,system=true};chatLines.Add(line);LimitChat();
if(chatList!=null&&!chatList.IsDisposed){chatList.Items.Add(line);while(chatList.Items.Count>200)chatList.Items.RemoveAt(0);if(!selectingChat)chatList.TopIndex=chatList.Items.Count-1;}}
void ClearChat(){EndRange();foreach(var line in chatLines){if(line.original!=null)line.original.Dispose();if(line.drawing!=null)line.drawing.Dispose();}chatLines.Clear();if(chatList!=null&&!chatList.IsDisposed)chatList.Items.Clear();}
void ChatHeader(){if(chatHead==null||chatHead.IsDisposed)return;string t=selectingChat?(captureStart==null?"첫 메시지 선택  ·  Esc 취소":"끝 메시지 선택  ·  Esc 취소"):group==null?"참여 중인 그룹 없음":group.name+"  ·  "+group.members.Count+"명";if(chatHead.Text!=t)chatHead.Text=t;}
void LatestChat(){
var list=chatList;if(list==null||list.IsDisposed||!list.IsHandleCreated)return;
list.BeginInvoke((Action)delegate{
if(list.IsDisposed||list!=chatList||!list.IsHandleCreated||list.Items.Count==0)return;
int top=list.Items.Count-1,space=list.ClientSize.Height-list.GetItemHeight(top);
while(top>0&&(space-=list.GetItemHeight(top-1))>=0)top--;
list.TopIndex=top;});}
void ChatWindow(){
if(chatWin!=null&&!chatWin.IsDisposed){if(chatWin.Visible&&Form.ActiveForm==chatWin){chatWin.Close();return;}if(chatWin.WindowState==FormWindowState.Minimized)chatWin.WindowState=FormWindowState.Normal;chatWin.Show();chatWin.Activate();chatInput.Focus();LatestChat();return;}
var bubbleFont=ChatFont(11f);var small=new Font(Face,8.5f);
chatWin=new Form{Text="니미하이 · 채팅 내역",Icon=Icon,ClientSize=new Size(380,540),StartPosition=FormStartPosition.Manual,Font=Font,BackColor=Color.White,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=true,Opacity=0.92,KeyPreview=true};
var area=Screen.FromControl(desk).WorkingArea;var at=new Point(area.Left+(area.Width-380)/2,area.Top+(area.Height-540)/2);
try{var xy=File.ReadAllLines(Path.Combine(root,"chat.pos"));at=new Point(int.Parse(xy[0]),int.Parse(xy[1]));}catch{}
var screenArea=Screen.FromPoint(at).WorkingArea;chatWin.Location=new Point(Math.Max(screenArea.Left,Math.Min(screenArea.Right-380,at.X)),Math.Max(screenArea.Top,Math.Min(screenArea.Bottom-540,at.Y)));
chatWin.Paint+=(s,e)=>{using(var pen=new Pen(Color.FromArgb(171,177,187)))e.Graphics.DrawRectangle(pen,0,0,chatWin.Width-1,chatWin.Height-1);};
var head=new Panel{Bounds=new Rectangle(1,1,378,46),BackColor=Color.White};
head.Paint+=(s,e)=>{using(var pen=new Pen(Color.FromArgb(226,228,233)))e.Graphics.DrawLine(pen,0,45,378,45);};
chatHead=new Label{Bounds=new Rectangle(14,13,270,22),Font=new Font(Font,FontStyle.Bold),UseMnemonic=false,AutoEllipsis=true};
var bar=new Font(Face,13,FontStyle.Bold);
Func<string,int,Button> top=(t,x)=>{var b=new Button{Text=t,Font=bar,Bounds=new Rectangle(x,6,38,34),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=Color.FromArgb(24,25,29),Cursor=Cursors.Hand,TabStop=false};b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(240,241,244);return b;};
var minimize=top("—",294);var close=top("✕",336);
minimize.Click+=delegate{chatWin.WindowState=FormWindowState.Minimized;};close.Click+=delegate{chatWin.Close();};
MouseEventHandler move=(s,e)=>{if(e.Button!=MouseButtons.Left)return;ReleaseCapture();SendMessage(chatWin.Handle,0xA1,(IntPtr)2,IntPtr.Zero);};
head.MouseDown+=move;chatHead.MouseDown+=move;
head.Controls.AddRange(new Control[]{chatHead,minimize,close});
chatList=new ListBox{Bounds=new Rectangle(1,47,378,435),DrawMode=DrawMode.OwnerDrawVariable,BorderStyle=BorderStyle.None,BackColor=Color.FromArgb(247,248,250),IntegralHeight=false,SelectionMode=SelectionMode.None};
var historyGif=new HistoryGif[StickerNames.Length];
const int pad=12,maxBubble=250;var flags=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl;
chatList.MeasureItem+=(s,e)=>{var l=(ChatLine)chatList.Items[e.Index];if(l.sticker>=0||l.drawing!=null){e.ItemHeight=144;return;}if(l.system){e.ItemHeight=30;return;}var sz=TextRenderer.MeasureText(l.msg,bubbleFont,new Size(maxBubble-20,1000),flags);e.ItemHeight=Math.Min(255,Math.Max(sz.Height+48,chatAvatars&&!l.mine?60:0));};
paintChat=(g,row,l,snapshot)=>{
using(var bg=new SolidBrush(chatList.BackColor))g.FillRectangle(bg,row);
if(l.system){TextRenderer.DrawText(g,l.msg+"   "+l.time.ToString("HH:mm"),small,new Rectangle(row.Left+pad,row.Top,row.Width-2*pad-SystemInformation.VerticalScrollBarWidth,row.Height),Color.Gray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);return;}
var sz=TextRenderer.MeasureText(l.msg,bubbleFont,new Size(maxBubble-20,1000),flags);int w=Math.Max(40,sz.Width+20),h=Math.Min(row.Height-30,sz.Height+12);
if(l.sticker>=0||l.drawing!=null){w=l.sticker>=0?112:144;h=112;}
int face=chatAvatars&&!l.mine?42:0;
int x=l.mine?row.Right-pad-w-SystemInformation.VerticalScrollBarWidth:row.Left+pad+face,y=row.Top+22;
if(face>0){var im=AvatarFor(l);var box=new Rectangle(row.Left+pad,row.Top+6,34,34);using(var frame=new SolidBrush(Color.White))g.FillRectangle(frame,box);
double z=Math.Min(30.0/im.Width,30.0/im.Height);int aw=Math.Max(1,(int)(im.Width*z)),ah=Math.Max(1,(int)(im.Height*z));
g.InterpolationMode=z>=1?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(im,new Rectangle(box.Left+(34-aw)/2,box.Top+(34-ah)/2,aw,ah));
using(var pen=new Pen(palette[1]))g.DrawRectangle(pen,box);}
string meta=(l.mine?"":l.name+"   ")+l.time.ToString("HH:mm");
var metaBox=l.mine?new Rectangle(row.Left+pad,row.Top+4,x+w-row.Left-pad,16):new Rectangle(x,row.Top+4,row.Width-2*pad,16);
TextRenderer.DrawText(g,meta,small,metaBox,Color.Gray,(l.mine?TextFormatFlags.Right:TextFormatFlags.Left)|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
g.SmoothingMode=SmoothingMode.AntiAlias;
using(var path=Rounded(new Rectangle(x,y,w,h),14))using(var fill=new SolidBrush(l.mine?palette[3]:Color.White))using(var pen=new Pen(palette[1])){g.FillPath(fill,path);g.DrawPath(pen,path);}
if(!snapshot&&(l.sticker>=0||l.drawing!=null))l.mediaBox=new Rectangle(x+8,30,w-16,96);
if(l.sticker>=0){var bounds=new Rectangle(x+8,y+8,96,96);if(!snapshot&&MovingSticker(l.sticker)){int k=l.sticker;if(historyGif[k]==null)historyGif[k]=new HistoryGif(chatList,chatWin,k,this);historyGif[k].Draw(g,bounds);}else PaintSticker(g,l.sticker,bounds);return;}
if(!snapshot&&l.original!=null&&l.original.moving){
if(l.original.player==null)l.original.player=new HistoryGif(chatList,chatWin,-1,this,l.original);
l.original.player.Draw(g,new Rectangle(x+8,y+8,128,96));return;}
if(l.drawing!=null){DrawPixels(g,l.drawing,new Rectangle(x+8,y+8,128,96));return;}
if(!snapshot&&l.links!=null)l.linkBox=new Rectangle(x,22,w,h);
TextRenderer.DrawText(g,l.msg,bubbleFont,new Rectangle(x+10,y+6,w-20,h-10),l.links!=null?Color.FromArgb(16,100,184):l.mine?palette[4]:palette[2],flags|TextFormatFlags.EndEllipsis);};
chatList.DrawItem+=(s,e)=>{if(e.Index<0||e.Index>=chatList.Items.Count)return;
var line=(ChatLine)chatList.Items[e.Index];paintChat(e.Graphics,e.Bounds,line,false);
if(selectingChat&&line==captureStart)using(var pen=new Pen(Color.SeaGreen,2))e.Graphics.DrawRectangle(pen,e.Bounds.Left+1,e.Bounds.Top+1,e.Bounds.Width-3,e.Bounds.Height-3);};
chatList.MouseMove+=(s,e)=>{if(!selectingChat)chatList.Cursor=LinkAt(e.Location)!=null?Cursors.Hand:Cursors.Default;};
EnableImageDrop(chatWin);HistoryHover(chatWin,chatList);
chatList.MouseUp+=ChatPick;
chatList.MouseDoubleClick+=(s,e)=>{if(selectingChat||e.Button!=MouseButtons.Left)return;int i=chatList.IndexFromPoint(e.Location);if(i<0||i>=chatList.Items.Count)return;var l=(ChatLine)chatList.Items[i];if(l.sticker>=0)StickerView(chatWin,l.sticker);else if(l.original!=null)OriginalView(l.original.Read());else if(l.drawing!=null)EnlargeDrawing(l.drawing);};
StickerButton(chatWin,206,493);MoreChat(chatWin,269,493,36);
chatInput=new TextBox{Font=bubbleFont,Bounds=new Rectangle(14,496,186,30),MaxLength=512};
var send=new Button{Text="전송",Bounds=new Rectangle(309,492,57,36),FlatStyle=FlatStyle.Flat,BackColor=Color.White,Cursor=Cursors.Hand};send.FlatAppearance.BorderColor=Color.FromArgb(212,215,221);
Action submit=delegate{if(group==null){MessageBox.Show(chatWin,"먼저 그룹에 참여하세요.");return;}var t=chatInput.Text.Trim();if(t=="")return;if(!CheckChatLength(chatWin,t))return;group.Chat(t);chatInput.Clear();Network();chatInput.Focus();};
send.Click+=delegate{submit();};chatInput.KeyDown+=PasteChat;chatInput.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;submit();}};
chatWin.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;if(selectingChat)EndRange();else chatWin.Close();}};
chatWin.Controls.AddRange(new Control[]{head,chatList,chatInput,send});
chatList.Items.AddRange(chatLines.Cast<object>().ToArray());
ChatHeader();
chatWin.FormClosing+=delegate{try{File.WriteAllLines(Path.Combine(root,"chat.pos"),new[]{chatWin.Left.ToString(),chatWin.Top.ToString()});}catch{}};
chatWin.FormClosed+=delegate{selectingChat=false;captureStart=null;paintChat=null;bubbleFont.Dispose();small.Dispose();bar.Dispose();chatWin.Dispose();chatWin=null;chatList=null;chatHead=null;chatInput=null;};
chatWin.Show();chatWin.Activate();chatInput.Focus();LatestChat();}
}
