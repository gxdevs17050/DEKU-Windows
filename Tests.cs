using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
namespace Deku{
static class Tests{
 static int n;
 static void Match(bool condition,string name){if(!condition)throw new Exception(name);n++;}
 public static int Run(){
 var app=new Brain();
 var log=new List<string>();
 try{
 foreach(var s in Brain.Commands()){
 var a=app.Answer(s);Match(!a.Text.StartsWith("I couldn't match")&&!a.Text.StartsWith("I don't have"),s);
 }
 Match(app.Answer("Open Instagram in Edge").Action=="openedge","edge");
 Match(app.Answer("open instagram messages in brave").Action=="openbrave","brave");
 Match(app.Answer("open cmd.exe").Action=="search","bad target");
 Match(app.Answer("open brave & shutdown").Action=="search","bad argument");
 Match(app.Answer("set a timer for twenty five minutes").Seconds==1500,"voice timer");
 Match(app.Answer("Remind me in 10 minutes to call the studio").Value=="call the studio","remind");
 Match(app.Answer("timer for 9999 hours").Action=="","long timer");
 Match(app.Answer("search youtube for a&b").Value.EndsWith("a%26b"),"encoding");
 Match(app.Answer("calculate 1750 * 4").Text=="7000","math");
 Match(app.Answer("what is 3 / 0").Text.Contains("undefined"),"math zero");
 app.Answer("note buy milk");Match(app.Answer("show my notes").Text.Contains("buy milk"),"session");
 foreach(string s in new[]{"draft a payment reminder","draft a reply for 2 reels","draft a negotiation reply","draft a brand reply","draft a reply to can we run paid ads","draft a follow up","draft a revision reply","draft timing","draft my rates"}){
 foreach(string q in new[]{s,"in Hinglish","try again","in English"}){
 var result=app.Answer(q);Match(result.Action=="draft"&&result.Text.EndsWith("?")&&!result.Text.Contains("SCOPE"),q);
 log.Add(q+" -> "+result.Text);
 }
 }
 Match(app.Answer("Can you open Spotify?").Value=="https://open.spotify.com/","spotify");
 Match(app.Answer("open rrb website").Action=="search","unknown site");
 Match(app.Answer("why is the sky blue").Action=="ask","local inference");
 string root=Path.Combine(Environment.CurrentDirectory,"DEKU-check-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(root);
 string file=Path.Combine(root,"routines.json");
 var router=new Router(file);
 log.Add("Windows apps: "+router.apps.Count);
 Match(Intent.Model.n>2000,"missing model");
 Match(Intent.Model.Predict("bring up photoshop")=="app","app classification");
 Match(Intent.Model.Predict("locate my resume")=="files","file classification");
 foreach(string q in new[]{"Can you please open Calculator?","calculator kholo","bring up calculator","launch calculator","fire up calculator","deku calc khol do","open the calculator app","get calculator running"})Match(router.Parse(q).Arg=="calc",q);
 foreach(string q in new[]{"search documents for essays","find my report.pdf","locate my resume","find test.txt in downloads","where is my project","search files for invoice","java file dhundo","find files named science","show files matching maths"})Match(router.Parse(q).Kind=="files",q);
 foreach(string q in new[]{"search for football on youtube","search the web for milk","google flowers","find art online","search google for art","web pe news dhundo","java search karo"})Match(router.Parse(q).Kind=="web",q);
 Match(router.Parse("search documents for essays").Detail=="documents","folder scope");
 Match(router.Parse("open instagram in brave").Detail=="brave","chosen browser");
 Match(router.Parse("search youtube for a&b").Arg.EndsWith("a%26b"),"encode query");
 Match(router.Parse("open cmd.exe").Kind=="unknown","no cmd execution");
 Match(router.Parse("open brave & shutdown").Kind=="unknown","no command injection");
 Match(router.Parse("do not open spotify")==null,"negation");
 Match(router.Parse("how to open calculator")==null,"question");
 Match(router.Plan("open calculator then delete a folder")==null,"unsupported step");
 Match(router.Plan("open calculator then check battery").Count==2,"two steps");
 Match(router.Plan("open calculator and then check battery then show timers").Count==3,"three steps");
 Match(router.Plan("search google for bread and butter").Count==1,"preserve literal conjunction");
 Match(router.Plan(string.Join(" then ",Enumerable.Repeat("time",9)))==null,"step limit");
 router.Store("focus","open calculator then check battery");
 Match(new Router(file).routines["focus"]=="open calculator then check battery","persistence");
 router.Store("focus",null);
 Match(!new Router(file).routines.ContainsKey("focus"),"removal");
 Finder.Folders["test"]=root;
 File.WriteAllText(Path.Combine(root,"mock project report.pdf"),"fake");
 bool limited;
 Match(Finder.Search(new Step("files","project report","","test"),out limited).Count==1&&!limited,"file search");
 if(File.Exists("DEKU-Guide-12.txt")&&Environment.CurrentDirectory.Contains(@"\Documents\")){
 var matches=Finder.Search(router.Parse("find DEKU-Guide-12.txt in documents"),out limited);
 log.Add("Guide search: "+matches.Count);
 }
 File.Delete(Path.Combine(root,"mock project report.pdf"));File.Delete(file);Directory.Delete(root);
 log.Add(n+" checks passed");File.WriteAllLines("check.log",log);return 0;
 }catch(Exception e){File.WriteAllText("check.log",e.ToString());return 1;}
 }
}
}
