using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
partial class Oshi{
static Bitmap StickerIcon(){
using(var stream=new MemoryStream(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAIGNIUk0AAHomAACAhAAA+gAAAIDoAAB1MAAA6mAAADqYAAAXcJy6UTwAAAAGYktHRAD/AP8A/6C9p5MAAAAHdElNRQfqDBQDGCTd3n1cAAABi0lEQVRYw+1WvUrDUBT+DL6Cu5QOXQoFM3WyT9BBkPgC0sWpmXTWqU4iSBfHBsHBJ9DJKQXBxaGU7r5D42Du5d6Tc2/ObRUE8y1pTvL93JOe5AIN/jt2Qm6ejXqF5L6Tuzex7m6IaZLGUl3NqQvjvKiMA0xZZJPcG4Qtzka9IkljTQ7tAMfLJjkbovIITHNqyNU4cw+voCGsE2WusX9tq6/Gsr57eLQT+odlTgUoXEGEPDOEdwr6na51/vrxLmpACC9yrb7f6VaIWphbqcGj5pSXpLGesihkJZugTiMS6vwa/mCA+1sA/B9H17gpKGteXqltwp6C5xawWFeJgXDyFmsALWCwZAKY5hc338fLM3aVTqjrdEqUnhkCOdMBCkVsR1bqWqzGlW66YL8JD46rpFBzE1yIdoRs/uB4Ew6WZXtobUO49OZMB3QXtvz+18H5MZKGmJ6/eA1Orw7F5mwAFQIAhkd7P7Lqp8dPAPyuyLtf2zaIz1gUgAaRhFGmdcZBAVxhOIRsyRs0AIAv89HF+WUA9o4AAAAldEVYdGRhdGU6Y3JlYXRlADIwMjYtMTItMjBUMDM6MjQ6MzYrMDA6MDC6kNauAAAAJXRFWHRkYXRlOm1vZGlmeQAyMDI2LTEyLTIwVDAzOjI0OjM2KzAwOjAwy81uEgAAACh0RVh0ZGF0ZTp0aW1lc3RhbXAAMjAyNi0xMi0yMFQwMzoyNDozNiswMDowMJzYT80AAAAASUVORK5CYII=")))
using(var src=new Bitmap(stream)){var icon=new Bitmap(22,22);using(var g=Graphics.FromImage(icon))DrawPixels(g,src,new Rectangle(0,0,22,22));return icon;}}
static readonly string[] Effects={"기본 입장","별빛 소환","은하 궤도","경고 신호","새벽의 문","심야 컷인","전술 배치","도전자 난입","아르카디아"};
static readonly string[] Details={"","마법진과 별가루 소환","은하 궤도와 캐릭터 정보 카드","경고 배너와 빛나는 헤일로","보스 자막 또는 임무 시작","푸른 유리 파편과 대각선 컷인","전술 지도 위에 캐릭터 배치","네온 난입 또는 각성 배너","아르카디아 · 경기장 조명과 시작 벨"};
static readonly int[] Prices={0,100,300,150,300,200,200,150,500};
sealed class Wallet{
public int balance,owned=1,selected,day,progress,arena;public bool duty,awake,personal,sound=true;
public bool Has(int i){return i>=0&&i<9&&(owned&(1<<i))!=0;}
public bool Equip(int i,bool named){
if(i<0||i>=9)return false;
if(!Has(i)){if(balance<Prices[i])return false;balance-=Prices[i];owned|=1<<i;}
selected=i;if(i==7)personal=named;return true;}
public int Visit(int today){if(today<=day)return 0;day=today;balance+=30;return 30;}
public int Accumulate(int ms){progress+=ms;int amount=20*(progress/3600000);progress%=3600000;balance+=amount;return amount;}
public string[] Lines(){return new[]{balance.ToString(),owned.ToString(),selected.ToString(),day.ToString(),progress.ToString(),personal?"1":"0",sound?"1":"0",duty?"1":"0",awake?"1":"0",arena.ToString()};}
public static Wallet Read(string[] a){
if(a.Length!=7&&a.Length!=9&&a.Length!=10)throw new InvalidDataException();
var w=new Wallet{balance=int.Parse(a[0]),owned=int.Parse(a[1]),selected=int.Parse(a[2]),day=int.Parse(a[3]),progress=int.Parse(a[4]),personal=a[5]=="1",sound=a[6]=="1",duty=a.Length>=9&&a[7]=="1",awake=a.Length>=9&&a[8]=="1",arena=a.Length==10?int.Parse(a[9]):0};
if(w.balance<0||w.owned<1||w.owned>511||w.arena<0||w.arena>3||!w.Has(0)||!w.Has(w.selected)||w.progress<0||w.progress>=3600000)throw new InvalidDataException();return w;}}
Wallet wallet=new Wallet();bool walletReady,walkedSinceTick;long rewardAt,walkLeft;int pendingTime,lastDay;
int ActiveEffect{get{return wallet.selected==8?11+wallet.arena:wallet.selected==4&&wallet.duty?9:wallet.selected==7&&wallet.awake?10:wallet.selected==7&&wallet.personal?8:wallet.selected;}}
string WalletPath{get{return Path.Combine(dir,"stickers.txt");}}
Action refreshShop;
void RefreshBalance(){score.Text=" 상점 "+stars;if(refreshShop!=null)refreshShop();}
bool WalletEdit(Func<Wallet,bool> change){
string file=WalletPath;
try{
using(var gate=File.Open(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
var a=ReadOptions(file,ValidWallet);var w=a.Length>0?Wallet.Read(a):new Wallet{balance=Math.Max(0,stars)};
if(!change(w)){wallet=w;stars=w.balance;RefreshBalance();return false;}
WriteOptions(file,w.Lines(),ValidWallet);
wallet=w;stars=w.balance;walletReady=true;}
RefreshBalance();return true;}
catch(Exception ex){Report(ex);if(walletReady){walletReady=false;MessageBox.Show("스티커 저장 실패 · 중복 실행과 폴더 권한을 확인해 주세요. 기존 기록은 유지됩니다.");}return false;}}
static int TodayCode(){var d=DateTime.Today;return d.Year*10000+d.Month*100+d.Day;}
void LoadWallet(){
walletReady=true;wallet=new Wallet();pendingTime=0;rewardAt=watch.ElapsedMilliseconds;walkLeft=rng.Next(300,901)*1000;walkedSinceTick=false;lastDay=0;
if(!WalletEdit(w=>true))return;
if(tick.Enabled)CheckVisit();}
void CheckVisit(){
int today=TodayCode(),amount=0;
if(wallet.day>=today){lastDay=today;return;}
if(WalletEdit(w=>{amount=w.Visit(today);return true;})){lastDay=today;if(amount>0)Prize("출석",amount);}}
void Prize(string label,int amount){
if(quiet)return;
Say(label+"  +"+amount+"장");talk.Image=score.Image;talk.ImageAlign=ContentAlignment.MiddleLeft;talk.TextImageRelation=TextImageRelation.ImageBeforeText;}
void Award(int amount,string label){if(WalletEdit(w=>{w.balance+=amount;return true;}))Prize(label,amount);}
bool SpendTheme(){
if(WalletEdit(w=>{if(w.balance<1)return false;w.balance--;return true;}))return true;
if(walletReady)RoomSay("스티커가 부족해요. 상점에서 획득 방법을 확인하세요.");return false;}
void FlushGroupTime(){
if(pendingTime<=0||!walletReady)return;
int amount=0;
if(WalletEdit(w=>{amount=w.Accumulate(pendingTime);return true;})){pendingTime=0;if(amount>0)Prize("그룹 1시간",amount);}}
void RewardTick(){
long now=watch.ElapsedMilliseconds,dt=now-rewardAt;rewardAt=now;
bool moved=walkedSinceTick;walkedSinceTick=false;
if(!walletReady||dt<=0||dt>3000)return;
if(lastDay!=TodayCode())CheckVisit();
if(group!=null&&group.Together){pendingTime+=(int)dt;if(pendingTime>=60000||wallet.progress+pendingTime>=3600000)FlushGroupTime();}
else if(pendingTime>0)FlushGroupTime();
if(!moved||!desk.Visible||held||drag||flight!=null)return;
walkLeft-=dt;if(walkLeft>0)return;walkLeft=rng.Next(300,901)*1000;Award(10*rng.Next(1,6),"산책 발견");}
void OpenShop(){
if(!walletReady){MessageBox.Show("스티커 기록을 읽을 수 없어요. 앱을 다시 실행해 주세요.");return;}
using(var f=new Form{Text="아갤 뭐해  ·  칭찬스티커 상점",Font=Font,Icon=Icon,BackColor=Color.White,ForeColor=ForeColor,ClientSize=new Size(640,558),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
Place(f,new Label{Text="입장 연출 상점",TextAlign=ContentAlignment.MiddleCenter},24,8,592,34);
var cash=Place(f,new Label{TextAlign=ContentAlignment.MiddleCenter},0,42,100,32);
var coin=Place(f,new PictureBox{Image=score.Image,SizeMode=PictureBoxSizeMode.CenterImage},0,42,28,32);
var choices=new Button[9];int pick=Math.Max(1,wallet.selected);
var detail=Place(f,new Label{UseMnemonic=false,TextAlign=ContentAlignment.MiddleCenter},24,305,592,35);
var phrase=Place(f,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},93,346,315,32);
phrase.Items.AddRange(new object[]{"HERE COMES NEW CHALLENGER","HERE COMES [닉네임]","각성 · 금속 배너"});phrase.SelectedIndex=wallet.awake?2:wallet.personal?1:0;
var duty=Place(f,new CheckBox{Text="임무 시작으로 표시",Checked=wallet.duty},93,346,315,32);
var arena=Place(f,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},93,346,315,32);
arena.Items.AddRange(new object[]{"라이트헤비급","크루저급","헤비급","챔피언"});arena.SelectedIndex=wallet.arena;
Func<int> choice=()=>pick==8?11+arena.SelectedIndex:pick==4&&duty.Checked?9:pick==7&&phrase.SelectedIndex==2?10:pick==7&&phrase.SelectedIndex==1?8:pick;
var sound=Place(f,new CheckBox{Text="입장 효과음",Checked=wallet.sound},430,344,120,32);
sound.CheckedChanged+=delegate{WalletEdit(w=>{w.sound=sound.Checked;return true;});};
var previewButton=Place(f,new Button{Text="미리보기",FlatStyle=FlatStyle.Flat,BackColor=Color.White},24,391,290,42);
var buy=Place(f,new Button{FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(218,244,227)},326,391,290,42);
Place(f,new Label{Text="매일 출석 +30   ·   친구와 누적 1시간 +20   ·   산책 +10~50   ·   집중 완료 +10\n이 PC의 현재 프로필에 영구 소장돼요. 입장 연출은 방장과 친구가 1.14 이상일 때 보여요.\n입장 소리는 조용히 모드와 소리 설정을 따릅니다.",UseMnemonic=false,TextAlign=ContentAlignment.MiddleCenter},24,445,592,97);
for(int i=0;i<8;i++){int k=i+1;var b=choices[k]=Place(f,new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand},24+i%2*302,86+i/2*55,290,48);
b.Click+=delegate{pick=k;refreshShop();};}
refreshShop=delegate{
cash.Text=stars+"장 보유";cash.Width=TextRenderer.MeasureText(cash.Text,cash.Font).Width+4;coin.Left=(f.ClientSize.Width-cash.Width-coin.Width)/2;cash.Left=coin.Right;
for(int i=1;i<=8;i++){var b=choices[i];b.Text=Effects[i]+"     "+(wallet.selected==i?"장착 중":wallet.Has(i)?"소장":Prices[i]+"장");
b.BackColor=i==pick?Color.FromArgb(232,249,239):Color.White;b.FlatAppearance.BorderColor=i==pick?Color.SeaGreen:Color.Gainsboro;}
detail.Text=Details[pick];arena.Visible=pick==8;sound.Left=pick==4||pick==7||pick==8?430:268;phrase.Visible=pick==7;duty.Visible=pick==4;
bool same=choice()==ActiveEffect;
buy.Enabled=!same&&(wallet.Has(pick)||stars>=Prices[pick]);
buy.Text=same?"장착 중":wallet.Has(pick)?"장착하기":stars<Prices[pick]?(Prices[pick]-stars)+"장 더 필요해요":Prices[pick]+"장으로 구매하고 장착";};
arena.SelectedIndexChanged+=delegate{refreshShop();};duty.CheckedChanged+=delegate{refreshShop();};phrase.SelectedIndexChanged+=delegate{refreshShop();};
previewButton.Click+=delegate{StopBanners();QueueBoss(OneGreeting(lines.Text,rng),nick.Text,choice(),null,true);};
buy.Click+=delegate{
int i=pick;bool named=phrase.SelectedIndex==1;
if(!wallet.Has(i)&&MessageBox.Show(f,Effects[i]+" 연출을 "+Prices[i]+"장으로 구매하고 장착할까요?","구매 확인",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
if(WalletEdit(w=>{if(!w.Equip(i,named))return false;if(i==8)w.arena=arena.SelectedIndex;if(i==4)w.duty=duty.Checked;if(i==7)w.awake=phrase.SelectedIndex==2;return true;})){Save();if(group!=null)Network();}};
try{refreshShop();f.ShowDialog(this);}finally{refreshShop=null;coin.Image=null;if(boss!=null&&boss.demo)StopBanners();}}}
}
