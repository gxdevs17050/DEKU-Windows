using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Diagnostics;
namespace Deku{
class Intent {
 public string[] labels{get;set;}
 public Dictionary<string,double[]> weights{get;set;}
 public int n{get;set;}
 public static readonly Intent Model=new JavaScriptSerializer().Deserialize<Intent>(Writer.Resource("intent.json"));
 public string Predict(string query){
 var w=Regex.Matches(query.ToLowerInvariant(),"[a-z0-9]+").Cast<Match>().Select(m=>m.Value).ToArray();
 if(w.Length==0)return "other";
 var features=new HashSet<string>(w);features.Add("^"+w[0]);
 for(int i=1;i<w.Length;i++)features.Add(w[i-1]+" "+w[i]);
 var scores=new double[labels.Length];int count=0;
 foreach(var f in features){
 double[] row;if(!weights.TryGetValue(f,out row))continue;count++;
 for(int i=0;i<row.Length;i++)scores[i]+=row[i];
 }
 double high=scores.Max();double p=1/scores.Sum(t=>Math.Exp((t-high)/Math.Sqrt(Math.Max(count,1))));
 return p<.52?"other":labels[Array.IndexOf(scores,high)];
 }
}
class Installed {
 public string Name,Id;
 public static string Key(string x){return Regex.Replace(x.ToLowerInvariant(),@"[^a-z0-9+#]","");}
 static readonly Regex Skip=new Regex(@"\b(uninstall\w*|setup|repair|remove|installer|install|reset|registry|shell|command prompt|powershell|terminal|administrative|administration|shutdown|reboot|format|recovery|cleanup|script|delete|security|disk management|regedit|cmd|run|credentials?|services|firewall|permissions|defender|configuration|restore|polic\w*|activate|update|tools|driver|control panel|task manager|remote desktop|environment variables|device manager|computer management)\b",RegexOptions.IgnoreCase);
 static dynamic Folder(){dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));return shell.NameSpace("shell:AppsFolder");}
 public static List<Installed> Read(){
 var list=new List<Installed>();
 try{foreach(dynamic item in Folder().Items()){
 try{
 string name=item.Name,id=item.Path;
 if(String.IsNullOrEmpty(name)||String.IsNullOrEmpty(id)||name.Length>85||Skip.IsMatch(name)||Skip.IsMatch(Path.GetFileNameWithoutExtension(id))||Key(name).Length<2)continue;
 list.Add(new Installed{Name=name,Id=id});
 }catch{}
 }}catch{}
 return list.OrderBy(x=>x.Name).ToList();
 }
 public void Open(){
 foreach(dynamic item in Folder().Items()){
 if((string)item.Path==Id&&(string)item.Name==Name){item.InvokeVerb();return;}
 }
 throw new FileNotFoundException();
 }
 public bool Visible(){
 var names=new[]{Name,Path.GetFileNameWithoutExtension(Id)}.Where(t=>!String.IsNullOrEmpty(t)).Select(Key).Where(t=>t.Length>2).ToArray();
 foreach(var p in Process.GetProcesses())using(p){
 try{if(p.MainWindowHandle==IntPtr.Zero)continue;
 if(names.Contains(Key(p.ProcessName))||Key(p.MainWindowTitle).EndsWith(Key(Name)))return true;}catch{}
 }
 return false;
 }
}
class Step {
 public string Kind,Arg,Detail,Label;
 public Installed App;
 public List<Installed> Candidates;
 public Step(string k,string a,string l,string detail=""){Kind=k;Arg=a;Label=l;Detail=detail;}
}
class Router {
 public List<Installed> apps=Installed.Read();
 public Dictionary<string,string> routines=new Dictionary<string,string>();
 string path;
 public Router(string storage=null){
 path=storage??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DEKU","routines.json");
 try{if(File.Exists(path)){
 var entries=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(path));
 if(entries!=null)routines=entries;
 }}catch{path=null;}
 }
 public void Store(string name,string body){
 if(path==null)throw new IOException();
 var copy=new Dictionary<string,string>(routines);
 if(body==null)copy.Remove(name);else copy[name]=body;
 Directory.CreateDirectory(Path.GetDirectoryName(path));
 var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
 File.WriteAllText(temp,new JavaScriptSerializer().Serialize(copy));
 if(File.Exists(path)){
 try{File.Replace(temp,path,null,true);}
 catch(UnauthorizedAccessException){File.Copy(temp,path,true);File.Delete(temp);}
 }else File.Move(temp,path);
 routines=copy;
 }
 public static string Normalize(string s){
 return Regex.Replace(Regex.Replace(s.Trim().TrimEnd('?','!','.'),@"^(?:(?:hey |ok )?deku|please|hey|bhai|zara|can you|could you|would you|will you|i want you to|can u|could u)(?:[, ]+|$)","",RegexOptions.IgnoreCase).Trim(),@"\s+"," ");
 }
 public static string Strip(string s){
 for(int i=0;i<5;i++)s=Normalize(s);
 return Regex.Replace(s,@"(?:,? please| for me| right now)$","",RegexOptions.IgnoreCase);
 }
 public List<Step> Plan(string raw){
 string[] pieces=Regex.Split(raw.Trim(),@"\s*(?:;|\r?\n|\s+(?:and then|then|aur phir|after that)\s+|\s+(?:and|aur)\s+(?=(?:open|start|launch|find|search|set|check|show|calculate|tell me|draft|run|locate|google|remind|what time)\b))\s*",RegexOptions.IgnoreCase);
 if(pieces.Length>8||pieces.Any(String.IsNullOrWhiteSpace))return null;
 var plan=new List<Step>();
 foreach(var part in pieces){
 var s=Parse(part);
 if(s==null||s.Kind=="choices"&&pieces.Length>1)return null;
 plan.Add(s);
 }
 return plan;
 }
 public Step Parse(string input){
 string s=Strip(input),q=s.ToLowerInvariant();
 if(q.Length==0||q.Length>700)return null;
 if(Regex.IsMatch(q,@"^(?:what time is it|time|what is the time|what day is it|what is the date|date|check battery|battery status|show timers|show my notes|what's the time|tell me the time|current time|time batao|aaj ki date)$"))return new Step("local",q=="what's the time"?"time":q,s);
 if(Regex.IsMatch(q,@"^(?:(?:start|set) (?:a )?timer|timer|remind me in|calculate|note |take a note |draft )"))return new Step("local",s,s);
 if(Regex.IsMatch(q,@"^(?:do not|don't|never|cancel|no |please don't|avoid |how |why |explain |tell me about|what |when |who |should )")||Regex.IsMatch(q,@"\b(?:mat kholo|mat karo|don't open|do not open)\b"))return null;
 string intent=Intent.Model.Predict(q);
 Match m=Regex.Match(s,@"^(?:search|look in|find in) (?:my )?(desktop|downloads|documents|pictures|videos|music)(?: folder)? for (.+)$",RegexOptions.IgnoreCase);
 if(m.Success)return FileStep(m.Groups[2].Value,m.Groups[1].Value);
 m=Regex.Match(s,@"^(?:find|locate|look for|search(?: for)?|search files for) (?:my )?(.+?) (?:in|under|on) (?:my )?(desktop|downloads|documents|pictures|music|videos|laptop|pc|computer)(?: folder)?$",RegexOptions.IgnoreCase);
 if(m.Success)return FileStep(m.Groups[1].Value,m.Groups[2].Value);
 m=Regex.Match(s,@"^(?:search (?:my )?(?:files|computer|laptop|pc) for|find (?:my |a )?files?(?: named| called| matching)?|show files matching|locate|where (?:is|are) my|where did i save|look for my|find my) (.+)$",RegexOptions.IgnoreCase);
 if(m.Success)return FileStep(m.Groups[1].Value,"");
 m=Regex.Match(s,@"^(?:meri |mera )?(.+?)(?: file)? (?:dhundo|dhoondo|dhund do|kahan hai)$",RegexOptions.IgnoreCase);
 if(m.Success&&!Regex.IsMatch(q,@"\b(?:youtube|web|google) pe "))return FileStep(m.Groups[1].Value,"");
 m=Regex.Match(s,@"^(?:(?:search(?: for)?|find|look up) )?(.+?) (?:on|using) (youtube|google|bing)$",RegexOptions.IgnoreCase);
 if(m.Success)return Web(m.Groups[1].Value,m.Groups[2].Value);
 m=Regex.Match(s,@"^(?:search )?(?:the )?(youtube|google|bing|web|online)(?: search| pe)?(?: for)? (.+?)(?: search karo| dhundo)?$",RegexOptions.IgnoreCase);
 if(m.Success)return Web(m.Groups[2].Value,m.Groups[1].Value);
 m=Regex.Match(s,@"^(.+?) (?:youtube pe |google pe )?(?:search karo|google karo)$",RegexOptions.IgnoreCase);
 if(m.Success)return Web(m.Groups[1].Value,q.Contains("youtube pe")?"youtube":"google");
 m=Regex.Match(s,@"^(?:search(?: for)?|look up|show me results for|find information about|browse the web for|show me youtube videos about|(?:find|look for)(?= .+ online$)) (.+?)(?: online)?$",RegexOptions.IgnoreCase);
 if(m.Success)return Web(m.Groups[1].Value,intent=="youtube"?"youtube":"google");
 if(q.StartsWith("find ")&&!Regex.IsMatch(q,@"^find (?:the )?(?:value|sum|product|answer|area|roots|derivative|solution|distance|mean|average|square|ratio|probability)\b"))return FileStep(s.Substring(5),"");
 if(intent=="files"&&q.StartsWith("show me my "))return FileStep(s.Substring(11),"");
 m=Regex.Match(q,@"^(?:(?:open up|open|start|launch|switch to|pull up|show me|bring up|fire up|load|run|boot up|go to|take me to|khol do|let me use|i want to use|get me into) (.+?)|(.+?) (?:kholo|khol do|chala do|open karo|start karo|kholna)|get (.+?) running)(?: (?:in|on|using|with) (brave|edge))?$");
 if(!m.Success){
 if(intent=="app"){
 var likely=apps.Where(a=>(" "+q+" ").Contains(" "+a.Name.ToLowerInvariant()+" ")).Take(5).ToList();
 if(likely.Count>0)return new Step("choices",q,"Did you want to open one of these apps?"){Candidates=likely};
 }
 if(intent=="app"&&q.StartsWith("i need "))return Lookup(q.Substring(7),"",true);
 return null;
 }
 string name=Regex.Replace(m.Groups[1].Value+m.Groups[2].Value+m.Groups[3].Value,@"^(?:the |my )| (?:website|site|app|application)$","");
 return Lookup(name,m.Groups[4].Value,false);
 }
 Step Web(string term,string engine){
 engine=engine.ToLowerInvariant();string url=engine=="youtube"?"https://www.youtube.com/results?search_query=":engine=="bing"?"https://www.bing.com/search?q=":"https://www.google.com/search?q=";
 if(engine!="youtube"&&engine!="bing")engine="google";
 return new Step("web",url+Uri.EscapeDataString(term),"Search "+engine+" for “"+term+"”");
 }
 Step FileStep(string term,string root){
 root=root.ToLowerInvariant();if(!Finder.Folders.ContainsKey(root))root="";
 return new Step("files",term.Trim(),"Find “"+term.Trim()+"” in "+(root==""?"personal folders":root),root);
 }
 Step Lookup(string name,string browser,bool preview){
 if(name=="")return null;
 if(name=="vs code"||name=="vscode")name="visual studio code";
 if(name=="calc")name="calculator";
 if(name=="insta")name="instagram";
 if(name=="file manager"||name=="explorer")name="file explorer";
 if(name=="setting"||name=="settings")return new Step("launch","ms-settings:","Open Windows Settings");
 string target;Brain.Apps.TryGetValue(name,out target);
 if(browser!="")return target!=null&&target.StartsWith("https://")?new Step("launch",target,"Open "+name+" in "+browser,browser):null;
 var key=Installed.Key(name);
 var matches=apps.Where(x=>Installed.Key(x.Name)==key).ToList();
 if(matches.Count==0&&key.Length>=3)matches=apps.Where(x=>Installed.Key(x.Name).Contains(key)).Take(8).ToList();
 if(target!=null&&(!new[]{"spotify","whatsapp"}.Contains(name)||matches.Count==0)&&!preview)return new Step("launch",target,"Open "+name){App=matches.FirstOrDefault(x=>Installed.Key(x.Name)==key)};
 if(matches.Count==1&&Installed.Key(matches[0].Name)==key&&!preview)return AppStep(matches[0]);
 if(matches.Count>0)return new Step("choices",name,"Choose the installed app you meant."){Candidates=matches};
 if(Regex.IsMatch(name,@"^(?:[a-z0-9-]+\.)+[a-z]{2,16}$")&&!Regex.IsMatch(name,@"\.(exe|cmd|bat|ps1|msi|lnk|dll|vbs|js|com1)$"))return new Step("web","https://"+name,"Visit https://"+name);
 return new Step("unknown",name,"No installed app matched “"+name+"”.");
 }
 public static Step AppStep(Installed app){return new Step("installed",app.Id,"Open "+app.Name){App=app};}
}
}
