using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Net;
partial class Oshi{
static bool basic,noTracking;
static string Face="Malgun Gothic";
[System.Runtime.InteropServices.DllImport("gdi32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern int AddFontResourceEx(string path,uint flags,IntPtr reserved);
static void LoadFont(){
try{
if(Environment.OSVersion.Platform==PlatformID.Win32NT){
string file=Path.Combine(Application.StartupPath,"글꼴","ChosunGu.TTF");
if(File.Exists(file))AddFontResourceEx(file,16,IntPtr.Zero);}
using(var test=new Font("조선굴림체",10))if(test.Name=="조선굴림체"||test.Name.ToLowerInvariant().Contains("chosun"))Face=test.Name;
}catch{}}

// 테스트용: --profile=이름 으로 켜면 프로필 폴더를 따로 쓴다 (한 PC에서 두 개 띄워 그룹 시험)
static string Profile="";
const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run",RunName="Agyael_Baekmanian";
bool StartupEnabled(){
try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))return k!=null&&k.GetValue(RunName)!=null;}
catch(Exception ex){Report(ex);return false;}}
void SetStartup(bool on){
if(Profile!=""||basic)return;
try{using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)){
if(on)k.SetValue(RunName,"\""+Application.ExecutablePath+"\"");else k.DeleteValue(RunName,false);}}
catch(Exception ex){Report(ex);MessageBox.Show("자동 실행 설정을 변경할 수 없어요.");}}
void RepairStartup(){
if(Profile!=""||basic||Environment.OSVersion.Platform!=PlatformID.Win32NT)return;
try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)){
var old=k==null?null:k.GetValue(RunName) as string;
if(old!=null&&!string.Equals(old,"\""+Application.ExecutablePath+"\"",StringComparison.OrdinalIgnoreCase)&&(!File.Exists(old.Trim('"'))||justUpdated))SetStartup(true);}}
catch(Exception ex){Report(ex);}}
static string Report(Exception ex){
string t=DateTime.Now+"   v"+Version+"\r\n"+ex+"\r\n";
foreach(string dir in new[]{Path.Combine(Application.StartupPath,"진단"),Path.Combine(Path.GetTempPath(),"Agyael_Baekmanian")})try{Directory.CreateDirectory(dir);string f=Path.Combine(dir,"error.txt");File.AppendAllText(f,t);return f;}catch{}
return ex.Message;}
[STAThread]static void Main(string[] args){
basic=Array.IndexOf(args,"--safe")>=0;justUpdated=Array.IndexOf(args,"--updated")>=0;CleanOldExe();
foreach(var x in args)if(x.StartsWith("--profile=")){var n=new System.Text.StringBuilder();foreach(char c in x.Substring(10))if(char.IsLetterOrDigit(c)&&n.Length<16)n.Append(c);if(n.Length>0)Profile="_"+n;}noTracking=basic||Environment.OSVersion.Platform!=PlatformID.Win32NT;
try{Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
Application.ThreadException+=(s,e)=>{if(!basic){basic=true;noTracking=true;MessageBox.Show("일부 기능을 중지했어요. 오류 기록\n"+Report(e.Exception));}else Report(e.Exception);};
if(!basic){try{PreparePacks();}catch(Exception e){Report(e);}LoadFont();}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
Oshi app;try{app=new Oshi();}catch(Exception ex){Report(ex);if(basic)throw;basic=noTracking=true;app=new Oshi();}
Application.Run(app);}catch(Exception ex){MessageBox.Show("아갤 뭐해 시작 오류\n"+ex.Message+"\n"+Report(ex));}}
static string packPath=Path.Combine(Application.StartupPath,"캐릭터");
static string PackRoot{get{return packPath;}}
static void WriteDefault(string folder,string name,string resource){
string path=Path.Combine(folder,name);
if(File.Exists(path))return;
using(var input=typeof(Oshi).Assembly.GetManifestResourceStream(resource)){
if(input==null)throw new IOException(resource);
using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))input.CopyTo(output);}}
static void FillPacks(string folder){
var dir=Path.Combine(folder,"기본고양이");
Directory.CreateDirectory(dir);
foreach(string name in new[]{"idle","left_1","left_2","right_1","right_2","grab","fall","land"})
WriteDefault(dir,name+".png","motion."+name+".png");
WriteDefault(folder,"그림_추가방법.txt","pack-help.txt");}
static void PreparePacks(){
try{FillPacks(PackRoot);}
catch{if(!Directory.Exists(PackRoot)){
string fallback=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OshiPocket_Baekmanian","캐릭터");
FillPacks(fallback);packPath=fallback;}else throw;}}
void OpenPacks(){
try{if(!Directory.Exists(PackRoot))PreparePacks();
System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(PackRoot){UseShellExecute=true});}
catch(Exception ex){MessageBox.Show("폴더를 열 수 없어요.\n"+PackRoot+"\n"+ex.Message);}}

static string PackDir(string k){return Path.Combine(PackRoot,k==""?"기본고양이":Path.GetFileNameWithoutExtension(k));}
static Bitmap DiskImage(string file){
using(var src=Image.FromStream(new MemoryStream(File.ReadAllBytes(file)),true,true)){
if(src.Width>4096||src.Height>4096)throw new InvalidDataException();return new Bitmap(src);}}
static Image SmallFrame(string path){
var im=DiskImage(path);if(Math.Max(im.Width,im.Height)<=256)return im;
using(im){double z=256.0/Math.Max(im.Width,im.Height);return new Bitmap(im,Math.Max(1,(int)(im.Width*z)),Math.Max(1,(int)(im.Height*z)));}}
Image[] motionSet=new Image[7];string[] motions={"left_1","left_2","right_1","right_2","grab","fall","land"};
void ReadSet(string key){
for(int i=0;i<7;i++){
if(motionSet[i]!=null)motionSet[i].Dispose();motionSet[i]=null;
if(basic||key.EndsWith(".pet"))continue;
try{string file=Path.Combine(PackDir(key),motions[i]+".png");if(File.Exists(file))motionSet[i]=SmallFrame(file);}catch{} }}
void Pose(int i){Image next=i<0?photo:motionSet[i]??(photo==cat&&i<4?frames[i]:photo);if(pet.Image!=next)pet.Image=next;}
void DefaultPath(){var a=Screen.FromControl(desk).WorkingArea;ledge=new Rectangle(a.Left,a.Bottom-desk.Height,Math.Max(0,a.Width-desk.Width),0);}
long senseRetry;
void Sense(){
if(edge!=0){
var a0=(screen>0&&screen<=Screen.AllScreens.Length?Screen.AllScreens[screen-1]:Screen.PrimaryScreen).WorkingArea;
ledge=edge<3?new Rectangle(a0.Left,edge==1?a0.Top:a0.Bottom-desk.Height,a0.Width-desk.Width,0):new Rectangle(a0.Top,edge==3?a0.Left:a0.Right-desk.Width,a0.Height-desk.Height,0);}
else if(ledge.Width<=0)DefaultPath();
if(!noTracking&&watch.ElapsedMilliseconds>=senseRetry)try{SenseWindows();return;}catch(Exception e){if(senseRetry==0)Report(e);senseRetry=watch.ElapsedMilliseconds+3000;}
if(edge==0)DefaultPath();
activity="산책 중";}
}
