using System;
using System.Net;
using System.Net.Http;
using System.Linq;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Net.Sockets;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
namespace Deku {
class LocalAI : IDisposable{
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DEKU","LocalAI");
 static string model=Path.Combine(home,"qwen-1.5b.gguf"),runtime=Path.Combine(home,"runtime"),exe=Path.Combine(runtime,"llama-server.exe");
 const string modelHash="6a1a2eb6d15622bf3c96857206351ba97e1af16c30d7a74ee38970e434e9407e";
 const string modelUri="https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/main/qwen2.5-1.5b-instruct-q4_k_m.gguf?download=true";
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=10000000};}
 Process server;
 HttpClient chat;
 bool done;
 string baseUrl;
 List<Dictionary<string,string>> history=new List<Dictionary<string,string>>();
 public bool Ready{get{return File.Exists(exe)&&File.Exists(model);}}
 static string Hash(string p){using(var f=File.OpenRead(p))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
 public void Clear(){history.Clear();}
 static async Task Download(HttpClient c,string link,string file,string hash,string label,Action<string> report){
 if(File.Exists(file)&&Hash(file)==hash)return;
 string temp=file+".part";
 long have=File.Exists(temp)?new FileInfo(temp).Length:0;
 var req=new HttpRequestMessage(HttpMethod.Get,link);
 if(have>0)req.Headers.Range=new RangeHeaderValue(have,null);
 report("Connecting for "+label+"…");
 using(var response=await c.SendAsync(req,HttpCompletionOption.ResponseHeadersRead)){
 if(response.StatusCode==HttpStatusCode.RequestedRangeNotSatisfiable){
 if(Hash(temp)==hash){File.Move(temp,file);return;}
 File.Delete(temp);throw new Exception("Partial file reset. Retry Local AI.");
 }
 response.EnsureSuccessStatusCode();
 if(response.RequestMessage.RequestUri.Scheme!="https")throw new Exception("Secure download required.");
 if(response.StatusCode!=HttpStatusCode.PartialContent)have=0;
 var end=(response.Content.Headers.ContentLength??0)+have;
 byte[] bytes=new byte[131072];int n;
 var pace=Stopwatch.StartNew();
 using(var stream=await response.Content.ReadAsStreamAsync())
 using(var dest=new FileStream(temp,have>0?FileMode.Append:FileMode.Create,FileAccess.Write,FileShare.Read)){
 while((n=await stream.ReadAsync(bytes,0,bytes.Length))>0){
 dest.Write(bytes,0,n);have+=n;
 if(pace.ElapsedMilliseconds>350){
 report(label+"   "+(have/1000000)+" MB"+(end>0?" / "+(end/1000000)+" MB":""));pace.Restart();
 }
 }
 }
 }
 report("Checking "+label+"…");
 if(Hash(temp)!=hash){File.Delete(temp);throw new Exception(label+" integrity check failed. Please retry.");}
 File.Move(temp,file);
 }
 public async Task Install(Action<string> report){
 Directory.CreateDirectory(home);
 ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 using(var c=new HttpClient()){
 c.DefaultRequestHeaders.UserAgent.ParseAdd("DEKU-Windows/1.1");
 c.Timeout=TimeSpan.FromMinutes(10);
 if(!File.Exists(exe)){
 report("Checking the llama.cpp release…");
 var feed=Json().DeserializeObject(await c.GetStringAsync("https://api.github.com/repos/ggml-org/llama.cpp/releases?per_page=10")) as object[];
 var asset=feed.Cast<Dictionary<string,object>>().Where(x=>!(bool)x["draft"]).SelectMany(rel=>((IEnumerable)rel["assets"]).Cast<Dictionary<string,object>>()).FirstOrDefault(x=>Regex.IsMatch((string)x["name"],@"^llama-(?:b\d+|v[0-9.]+)-bin-win-cpu-x64\.zip$")&&x.ContainsKey("digest")&&x["digest"]!=null);
 if(asset==null||!asset.ContainsKey("digest")||asset["digest"]==null)throw new Exception("No Windows CPU build with a published digest was found.");
 string digest=asset["digest"].ToString().Replace("sha256:",""),url=(string)asset["browser_download_url"];
 if(!url.StartsWith("https://github.com/ggml-org/llama.cpp/releases/download/")||!Regex.IsMatch(digest,"^[a-f0-9]{64}$"))throw new Exception("Invalid release details.");
 string archive=Path.Combine(home,(string)asset["name"]);
 await Download(c,url,archive,digest,"llama.cpp",report);
 var staging=Path.Combine(home,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);
 using(var zip=ZipFile.OpenRead(archive)){
 foreach(var entry in zip.Entries.Where(x=>x.Name=="llama-server.exe"||x.Name.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)||x.Name.StartsWith("LICENSE"))){
 if(Path.GetFileName(entry.Name)!=entry.Name||entry.Name.Contains(":"))throw new Exception("Invalid archive.");
 entry.ExtractToFile(Path.Combine(staging,entry.Name));
 }
 }
 if(!File.Exists(Path.Combine(staging,"llama-server.exe")))throw new Exception("Server not found in archive.");
 Directory.Move(staging,runtime);
 }
 if(!File.Exists(model))await Download(c,modelUri,model,modelHash,"Qwen 1.5B",report);
 }
 }
 async Task Start(){
 if(server!=null&&!server.HasExited&&chat!=null)return;
 if(done)throw new Exception("Assistant closed.");
 var probe=new TcpListener(IPAddress.Loopback,0);probe.Start();int port=((IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();
 baseUrl="http://127.0.0.1:"+port;
 string token=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
 var psi=new ProcessStartInfo(exe,"-m \""+model+"\" -c 4096 -t 6 -np 1 --host 127.0.0.1 --port "+port+" --api-key "+token+" --no-webui"){CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=runtime};
 server=Process.Start(psi);
 var client=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false});
 client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
 client.Timeout=TimeSpan.FromMinutes(2);
 for(int i=0;i<180;i++){
 if(done||server.HasExited)throw new Exception("Local AI stopped during startup.");
 try{using(var response=await client.GetAsync(baseUrl+"/health"))if(response.IsSuccessStatusCode&&!server.HasExited){chat=client;return;}}catch(HttpRequestException){}
 await Task.Delay(400);
 }
 client.Dispose();Stop();throw new Exception("Model startup timed out. Please retry.");
 }
 static Dictionary<string,string> Msg(string role,string content){return new Dictionary<string,string>{{"role",role},{"content",content}};}
 public async Task<string> Answer(string q){
 await Start();
 var messages=new List<Dictionary<string,string>>{Msg("system","You are DEKU, a friendly local assistant on Windows. Answer the question directly and briefly in the user's language. You cannot browse, run apps, or perform actions yourself. Never claim to have done so. Today is "+DateTime.Now.ToString("yyyy-MM-dd")+".")};
 var user=Msg("user",q);messages.AddRange(history);messages.Add(user);
 var payload=Json().Serialize(new{messages=messages,temperature=.45,max_tokens=400});
 using(var response=await chat.PostAsync(baseUrl+"/v1/chat/completions",new StringContent(payload,Encoding.UTF8,"application/json"))){
 response.EnsureSuccessStatusCode();
 var doc=(Dictionary<string,object>)Json().DeserializeObject(await response.Content.ReadAsStringAsync());
 var first=(Dictionary<string,object>)((object[])doc["choices"])[0];string answer=(string)((Dictionary<string,object>)first["message"])["content"];
 if(String.IsNullOrWhiteSpace(answer))throw new Exception("The model returned an empty answer.");
 history.Add(user);history.Add(Msg("assistant",answer));
 while(history.Count>6||history.Sum(x=>x["content"].Length)>3500)history.RemoveRange(0,2);
 return answer.Trim();
 }
 }
 void Stop(){try{if(server!=null&&!server.HasExited)server.Kill();}catch{} if(chat!=null)chat.Dispose();chat=null;}
 public void Dispose(){done=true;Stop();}
}
}
