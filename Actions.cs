using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace Deku {
partial class Desktop{
 Router router=new Router();
 bool running;
 void Options(string caption,IEnumerable<Button> buttons){
 Say(caption,false);var row=new WrapPanel{Margin=new Thickness(0,5,0,10)};
 foreach(var b in buttons){b.MaxWidth=Math.Max(260,win.ActualWidth-90);row.Children.Add(b);}
 chat.Children.Add(row);scroll.ScrollToEnd();
 }
 void Fill(string text){input.Text=text;input.CaretIndex=text.Length;input.Focus();}
 void Manage(string name,string body){
 try{
 router.Store(name,body);
 Say(body==null?"Forgot “"+name+"”.":"Saved “"+name+"” on this PC. Say or type “run "+name+"”.");
 }catch(Exception){Say("Couldn't save the routine. Your other routines are unchanged.");}
 }
 static string Describe(List<Step> plan){return string.Join("\n",plan.Select((x,i)=>(i+1)+". "+x.Label));}
 bool Route(string q){
 string s=Router.Strip(q),k=s.ToLowerInvariant();
 if(k=="show apps"||k=="list apps"||k=="show installed apps"||k=="refresh apps"){
 router.apps=Installed.Read();Say(router.apps.Count+" available Windows entries\n\n"+string.Join("   •   ",router.apps.Select(a=>a.Name)),false);return true;
 }
 if(k=="show routines"||k=="my routines"||k=="list routines"){
 var actions=router.routines.Keys.Select(n=>Chip("Run "+n,()=>Ask("run "+n))).ToList();
 actions.Add(Chip("New routine",()=>Fill("Teach study mode = open calculator then set a timer for 25 minutes")));
 Options(router.routines.Count==0?"No saved routines yet. Edit this example to get started.":"Saved on this PC. Type “forget” followed by a routine name to remove it.",actions);return true;
 }
 if(k.StartsWith("forget ")){
 var name=k.Substring(7).Trim();
 if(!router.routines.ContainsKey(name))Say("I couldn't find that routine.");
 else Options("Remove “"+name+"” from this PC?",new[]{Chip("Remove routine",()=>Manage(name,null))});
 return true;
 }
 var m=Regex.Match(q.Trim(),@"^(?:teach|learn|save routine)\s+([a-z0-9][a-z0-9 -]{1,39})\s*=\s*(.+)$",RegexOptions.IgnoreCase|RegexOptions.Singleline);
 if(m.Success){
 string name=m.Groups[1].Value.Trim().ToLowerInvariant(),body=m.Groups[2].Value.Trim();
 var steps=router.Plan(body);
 if(steps==null||steps.Any(x=>x.Kind=="unknown"||x.Kind=="choices")){Say("I need 1–8 clear steps. Example: Teach study mode = open calculator then set a timer for 25 minutes");return true;}
 Options((router.routines.ContainsKey(name)?"Replace":"Save")+" “"+name+"” on this PC?\n"+Describe(steps),new[]{Chip("Save routine",()=>Manage(name,body)),Chip("Edit",()=>Fill(q))});return true;
 }
 if(k.StartsWith("teach ")||k.StartsWith("save routine ")){Say("Use an equals sign. Try “Teach focus = open notepad then set a timer for 25 minutes”.");return true;}
 string stored=null;
 bool named=(k.StartsWith("run ")&&router.routines.TryGetValue(k.Substring(4),out stored));
 var plan=router.Plan(named?stored:q);
 if(plan==null){
 if(named||Regex.IsMatch(q,@"(?:;| and then | then | aur phir | and (?:open|start|search|find|launch) )",RegexOptions.IgnoreCase)){
 Say("I couldn't resolve every step, so nothing ran. Try up to eight actions separated by “then”, with an exact app name.");return true;}
 return false;
 }
 var first=plan[0];
 var unknown=plan.FirstOrDefault(x=>x.Kind=="unknown");
 if(unknown!=null){
 Options(unknown.Label+" Nothing ran.",new[]{Chip("Show apps",()=>Ask("show apps")),Chip("Preview web search",()=>Ask("search google for "+unknown.Arg+" official website"))});return true;
 }
 if(first.Kind=="choices"){
 Options(first.Label,first.Candidates.Select(a=>Chip(a.Name,()=>Execute(new List<Step>{Router.AppStep(a)}))));return true;
 }
 if(plan.Count==1&&first.Kind=="local"&&!named)return false;
 if(plan.Count>1||named||first.Kind=="web"||first.Kind=="installed"){
 var options=new List<Button>();
 var run=Chip(first.Kind=="web"&&plan.Count==1?"Open in browser":plan.Count==1?"Open app":"Run "+plan.Count+" steps",()=>Execute(plan));
 options.Add(run);options.Add(Chip("Edit",()=>Fill(named?stored:q)));
 if(!named&&q.Length<2200)options.Add(Chip("Save as routine",()=>Fill("Teach my routine = "+q)));
 Options((named?"Review “"+k.Substring(4)+"”":"Review before running")+"\n"+Describe(plan),options);
 return true;
 }
 Execute(plan);return true;
 }
 async void Execute(List<Step> steps){
 if(running||busy){Say("Please wait for the current task to finish.");return;}
 running=true;Get<Button>("Clear").IsEnabled=false;End();Quiet();
 try{
 foreach(var step in steps){
 if(closed)break;
 if(step.Kind=="files"){
 status.Text="Looking for filenames…";bool limited=false;
 var paths=await Task.Run(()=>Finder.Search(step,out limited));
 if(closed)return;
 if(paths.Count==0){Say("No matching filename found."+(limited?" Some folders were skipped.":""));break;}
 var actions=paths.Select((path,i)=>Chip("Show "+(i+1)+" in Explorer",()=>{try{Finder.Reveal(path);}catch{Say("That file is no longer available.");}}));
 Options("Filename matches"+(limited?" (partial results)":"")+"\n"+string.Join("\n",paths.Select((p,i)=>(i+1)+". "+p)),actions);
 continue;
 }
 if(step.Kind=="local"){
 var r=brain.Answer(step.Arg);
 if(r.Action=="ask"||r.Action.StartsWith("open")||r.Action=="search"||r.Text.StartsWith("Use a duration")||r.Text.Contains("undefined")){Say("Stopped at “"+step.Label+"”. Check this step.");break;}
 if(r.Action=="timer")reminders.Add(Tuple.Create(DateTime.Now.AddSeconds(r.Seconds),r.Value));
 if(r.Action=="timers")r.Text=reminders.Count==0?"No active timers.":string.Join("\n",reminders.Select(x=>x.Item1.ToString("h:mm tt")+"  ·  "+x.Item2));
 Say(r.Text,true,r);continue;
 }
 if(step.Kind=="installed")step.App.Open();
 else if(step.Kind=="web"||step.Kind=="launch"){
 if(!Launch("open"+step.Detail,step.Arg))break;
 }else{Say("Stopped at an unsupported step.");break;}
 if(step.App!=null&&!step.Arg.StartsWith("https:")){
 bool seen=false;
 for(int i=0;i<7&&!closed;i++){await Task.Delay(350);if(await Task.Run(()=>step.App.Visible())){seen=true;break;}}
 Say(seen?step.App.Name+" is open.":"Windows received the request for "+step.App.Name+", but I couldn't confirm a window.");
 if(!seen)break;
 }else Say("Requested • "+step.Label,false);
 }
 }catch{Say("Windows couldn't finish that action. I stopped the sequence.");}
 finally{running=false;Get<Button>("Clear").IsEnabled=true;status.Text=ready;}
 }
}
}
