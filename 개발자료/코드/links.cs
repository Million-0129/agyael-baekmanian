using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.RegularExpressions;
partial class Oshi{
static readonly Regex webAddress=new Regex(@"(?<![\w@:/])(?:https?://|www\.)[^\s<>""']+",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
static string[] ChatLinks(string text){
if(string.IsNullOrEmpty(text))return null;
var links=new List<string>();
foreach(Match m in webAddress.Matches(text)){
string raw=m.Value.TrimEnd('.',',','!',';',':','。','，','”','’','」');
while(raw.EndsWith(")")&&raw.Count(c=>c==')')>raw.Count(c=>c=='('))raw=raw.Substring(0,raw.Length-1);
while(raw.EndsWith("]")&&raw.Count(c=>c==']')>raw.Count(c=>c=='['))raw=raw.Substring(0,raw.Length-1);
if(raw.StartsWith("www.",StringComparison.OrdinalIgnoreCase))raw="https://"+raw;
Uri u;if(raw.Contains("\\")||raw.Any(c=>char.IsControl(c)||char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format)||!Uri.TryCreate(raw,UriKind.Absolute,out u))continue;
if((u.Scheme!="https"&&u.Scheme!="http")||u.Host.Length==0||u.UserInfo.Length!=0||u.HostNameType==UriHostNameType.Basic)continue;
if(u.AbsoluteUri.IndexOf('"')>=0)continue;
if(!links.Contains(u.AbsoluteUri))links.Add(u.AbsoluteUri);}
return links.Count==0?null:links.ToArray();}
static bool CheckChatLength(Form owner,string text){
if(text.Length<=80||text.Length<=512&&ChatLinks(text)!=null)return true;
MessageBox.Show(owner,"일반 메시지는 80자, 링크가 포함된 메시지는 512자까지 보낼 수 있어요.");return false;}
string[] LinkAt(Point p){
int i=chatList.IndexFromPoint(p);if(i<0||i>=chatList.Items.Count)return null;
var l=(ChatLine)chatList.Items[i];if(l.links==null)return null;
var row=chatList.GetItemRectangle(i);return l.linkBox.Contains(p.X,p.Y-row.Top)?l.links:null;}
static string FindChrome(){
foreach(var folder in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}){
var rootPath=Environment.GetFolderPath(folder);if(string.IsNullOrEmpty(rootPath))continue;
string path=Path.Combine(rootPath,@"Google\Chrome\Application\chrome.exe");if(File.Exists(path))return path;}
foreach(string rootKey in new[]{"HKEY_LOCAL_MACHINE","HKEY_CURRENT_USER"}){
string value=Microsoft.Win32.Registry.GetValue(rootKey+@"\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe","",null) as string;
if(string.IsNullOrEmpty(value))continue;string path=value.Trim('"');
if(Path.IsPathRooted(path)&&string.Equals(Path.GetFileName(path),"chrome.exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(path))return path;}
return null;}
void AskLink(string[] urls){
using(var f=new Form{Text="니미하이 · 외부 링크",Font=Font,BackColor=Color.White,ClientSize=new Size(470,298),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
Place(f,new Label{Text="이 링크를 정말 Chrome에서 열까요?"},16,15,438,26);
var address=Place(f,new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White},16,80,438,117);
var host=Place(f,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},16,45,438,30);
for(int i=0;i<urls.Length;i++)host.Items.Add((i+1)+".  "+new Uri(urls[i]).Authority);
host.SelectedIndexChanged+=delegate{address.Text=urls[host.SelectedIndex];address.Select(0,0);};host.SelectedIndex=0;
Place(f,new Label{Text="보낸 사람과 주소를 확인한 뒤 열어 주세요.",ForeColor=Color.DimGray},16,206,438,25);
var cancel=Place(f,new Button{Text="취소",DialogResult=DialogResult.Cancel},195,244,94,36);
Place(f,new Button{Text="Chrome에서 열기",DialogResult=DialogResult.OK},297,244,157,36);
f.AcceptButton=cancel;f.CancelButton=cancel;f.ActiveControl=cancel;
if(f.ShowDialog(chatWin)!=DialogResult.OK)return;
try{string exe=FindChrome();if(exe==null){MessageBox.Show(chatWin,"Chrome을 찾지 못했어요. 설치 여부를 확인해 주세요.");return;}
using(var process=Process.Start(new ProcessStartInfo(exe,"\""+urls[host.SelectedIndex]+"\""){UseShellExecute=false})){}}
catch(Exception ex){Report(ex);MessageBox.Show(chatWin,"Chrome에서 링크를 열지 못했어요.");}}}
}
