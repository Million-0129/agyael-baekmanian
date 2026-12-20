using System;
using System.IO;
using System.Linq;
partial class Oshi{
static bool ValidPet(string[] a){int n;return (a.Length==1||a.Length==2)&&int.TryParse(a[0],out n)&&n>=1&&n<=12;}
static bool ValidStyle(string[] a){int n;return a.Length==7&&int.TryParse(a[0],out n)&&n>=0&&n<=3&&a.Skip(2).All(x=>{int color;return int.TryParse(x,out color);});}
bool ValidActivity(string[] a){int n;return a.Length==3&&(a[1]=="0"||a[1]=="1")&&int.TryParse(a[2],out n)&&n>=0&&n<modes.Length;}
static bool ValidWallet(string[] a){try{Wallet.Read(a);return (a[5]=="0"||a[5]=="1")&&(a[6]=="0"||a[6]=="1");}catch{return false;}}
static string[] ReadOptions(string file,Func<string[],bool> valid){
bool found=false;
foreach(var path in new[]{file,file+".bak"}){
if(!File.Exists(path))continue;found=true;
var lines=File.ReadAllLines(path);if(valid(lines))return lines;}
if(found)throw new InvalidDataException("설정 파일을 읽을 수 없어요. "+Path.GetFileName(file));
return new string[0];}
static void WriteOptions(string file,string[] values,Func<string[],bool> valid){
if(!valid(values))throw new InvalidDataException(Path.GetFileName(file));
string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp",backup=file+".bak";
try{
bool exists=File.Exists(file),good=exists&&valid(File.ReadAllLines(file));
File.WriteAllLines(temp,values);
if(exists)File.Replace(temp,file,good?backup:file+".damaged");else File.Move(temp,file);
if(!File.Exists(backup))try{File.Copy(file,backup);}catch(IOException ex){Report(ex);}
}finally{try{File.Delete(temp);}catch{}}}
static void StoreOptions(string file,string[] values,Func<string[],bool> valid){
try{WriteOptions(file,values,valid);}catch(Exception ex){Report(ex);System.Windows.Forms.MessageBox.Show("설정을 저장하지 못했어요. "+Path.GetFileName(file));}}
}
