using System;
using System.Drawing;
using System.Windows.Forms;
partial class Oshi{
Form movePad;int moveKeys;bool movedByKey;
void EndMove(){if(movePad!=null&&!movePad.IsDisposed)movePad.Close();}
void OpenMove(){
if(movePad!=null&&!movePad.IsDisposed){movePad.Activate();return;}
var area=Screen.FromControl(desk).WorkingArea;
var pad=movePad=new ToolForm{Text="내 캐릭터 이동",Font=Font,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedToolWindow,StartPosition=FormStartPosition.Manual,ClientSize=new Size(302,52),KeyPreview=true,ShowInTaskbar=false};
pad.Location=new Point(Math.Max(area.Left,Math.Min(area.Right-pad.Width,desk.Left)),desk.Top>area.Top+120?desk.Top-100:desk.Bottom+8);
Place(pad,new Label{Text="방향키로 이동  ·  Enter 고정  ·  Esc 종료",TextAlign=ContentAlignment.MiddleCenter},0,0,302,52);
pad.PreviewKeyDown+=(s,e)=>{if(ArrowBit(e.KeyCode)!=0)e.IsInputKey=true;};
pad.KeyDown+=(s,e)=>{
if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.Enter){
e.SuppressKeyPress=true;if(e.KeyCode==Keys.Enter&&movedByKey)anchor.Checked=false;pad.Close();return;}
int bit=ArrowBit(e.KeyCode);if(bit==0||e.Modifiers!=Keys.None)return;e.SuppressKeyPress=true;
if((moveKeys&bit)!=0)return;
moveKeys|=bit;if(!held&&!drag&&flight==null){ArrowMove();nextStep=watch.ElapsedMilliseconds+30;}motion.Interval=30;};
pad.KeyUp+=(s,e)=>{moveKeys&=~ArrowBit(e.KeyCode);if(moveKeys==0&&movedByKey)Pose(-1);};
pad.Deactivate+=delegate{moveKeys=0;if(movedByKey&&!held&&!drag&&flight==null)Pose(-1);};
pad.FormClosed+=delegate{movePad=null;moveKeys=0;if(movedByKey){if(!held&&!drag&&flight==null)Pose(-1);SaveSettings();}movedByKey=false;};
pad.Show();pad.Activate();}
static int ArrowBit(Keys key){return key==Keys.Left?1:key==Keys.Right?2:key==Keys.Up?4:key==Keys.Down?8:0;}
void ArrowMove(){
int dx=((moveKeys&2)!=0?1:0)-((moveKeys&1)!=0?1:0),dy=((moveKeys&8)!=0?1:0)-((moveKeys&4)!=0?1:0);
if(dx==0&&dy==0)return;
if(group!=null&&OnHead(group.id)){
group.StackOrder(group.id,"");pendingRider=group.id;stackWait=watch.ElapsedMilliseconds+1100;BreakTower(group.id);}
movedByKey=true;pauseUntil=floorUntil=0;talk.Visible=false;
int distance=dx*dy==0?5:4;
var a=Screen.FromControl(desk).WorkingArea;
desk.Location=new Point(Math.Max(a.Left,Math.Min(a.Right-desk.Width,desk.Left+dx*distance)),Math.Max(a.Top,Math.Min(a.Bottom-desk.Height,desk.Top+dy*distance)));
if(dx!=0)direction=dx;step=(step+6)%48;Pose((direction==1?2:0)+(step<24?1:0));}
}
