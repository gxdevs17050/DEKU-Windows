using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Diagnostics;
namespace Deku{
static class Finder{
 public static Dictionary<string,string> Folders=new Dictionary<string,string>{
 {"downloads",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")},
 {"desktop",Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)},
 {"documents",Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)},
 {"pictures",Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)},
 {"videos",Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)},
 {"music",Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)}};
 public static List<string> Search(Step step,out bool limited){
 var found=new List<string>();limited=false;
 var query=Regex.Replace(step.Arg,@"^(?:my |files? (?:named |called )?)","",RegexOptions.IgnoreCase).ToLowerInvariant().Trim();
 var words=Regex.Split(query,@"[\s_\-]+").Where(x=>x.Length>0).ToArray();
 if(words.Length==0)return found;
 var roots=Folders.Where(p=>step.Detail==""||p.Key==step.Detail).Select(p=>p.Value).ToList();
 foreach(string name in new[]{"Documents","Desktop","Pictures","Music","Videos"})
 if(step.Detail==""||step.Detail==name.ToLowerInvariant())roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),name));
 var queue=new Queue<string>(roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase));
 var time=Stopwatch.StartNew();int count=0;
 while(queue.Count>0){
 string dir=queue.Dequeue();
 try{
 foreach(var f in new DirectoryInfo(dir).EnumerateFileSystemInfos()){
 if(++count>75000||time.ElapsedMilliseconds>6000||found.Count>=100){limited=true;queue.Clear();break;}
 var attr=f.Attributes;
 if((attr&(FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint))!=0)continue;
 if((attr&FileAttributes.Directory)!=0){
 if(!new[]{"node_modules","venv",".venv","__pycache__"}.Contains(f.Name))queue.Enqueue(f.FullName);
 }else if(words.All(x=>f.Name.IndexOf(x,StringComparison.OrdinalIgnoreCase)>=0))found.Add(f.FullName);
 }
 }catch(UnauthorizedAccessException){limited=true;}catch(IOException){limited=true;}catch(System.Security.SecurityException){limited=true;}
 }
 if(found.Count>8)limited=true;
 return found.OrderByDescending(x=>Path.GetFileName(x).Equals(query,StringComparison.OrdinalIgnoreCase)).ThenBy(x=>x.Length).Take(8).ToList();
 }
 public static void Reveal(string path){
 if(!File.Exists(path)||path.Contains("\""))throw new FileNotFoundException();
 Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+path+"\""){UseShellExecute=false});
 }
}
}
