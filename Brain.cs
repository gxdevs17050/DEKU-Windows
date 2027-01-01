using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Globalization;
namespace Deku {
class Reply {
 public string Text,Action,Value;
 public int Seconds;
 public Reply(string t,string a="",string v="",int sec=0){Text=t;Action=a;Value=v;Seconds=sec;}
}
class Brain {
 public static readonly Dictionary<string,string> Apps=new Dictionary<string,string>{
 {"documents","documents"},{"downloads","downloads"},{"desktop","desktop"},{"pictures","pictures"},{"spotify","https://open.spotify.com/"},{"wikipedia","https://www.wikipedia.org/"},{"whatsapp","https://web.whatsapp.com/"},{"brave","brave"},{"edge","edge"},{"microsoft edge","edge"},{"notepad","notepad"},{"calculator","calc"},{"file explorer","explorer"},{"paint","mspaint"},
 {"instagram","https://www.instagram.com/"},{"instagram messages","https://www.instagram.com/direct/inbox/"},{"instagram inbox","https://www.instagram.com/direct/inbox/"},{"youtube","https://www.youtube.com/"},{"google","https://www.google.com/"},{"chat gpt","https://chatgpt.com/"},{"chatgpt","https://chatgpt.com/"},{"gmail","https://mail.google.com/"},{"google meet","https://meet.google.com/"}
 };
 public static string[] Commands(){
 var list=new List<string>{"show apps","show routines","open calculator then check battery","help","show commands","check battery","open settings","hello","hello deku","what time is it","what is the time","what is the date","what day is it","show my notes","show timers","cancel timer","read that again","stop speaking","turn on voice","turn off voice","draft a payment reminder","draft a brand reply","draft a negotiation reply","draft an ad rights reply","draft a follow up","try again","in hinglish","in english","open instagram in brave","open instagram in edge","open instagram messages in brave","open instagram messages in edge","start dictation","stop listening"};
 foreach(var app in Apps.Keys)list.Add("open "+app);
 foreach(var n in new[]{"one","two","three","five","ten","fifteen","twenty","twenty five","thirty","forty five","sixty"})list.Add("set a timer for "+n+(n=="one"?" minute":" minutes"));
 return list.ToArray();
 }
 static string help="Try “open calculator then check battery” or “find my invoice in downloads”. For the web, try “search Google for Python examples”. Save steps with “teach study mode = open notepad then set a timer for 25 minutes”. Say “run study mode” to see the plan. Use “show apps” to list recognized apps.\n\nFor general questions, type or enable Dictate text. Local AI answers on this PC once set up.\n\nSay a command\nOpen Spotify • Open Downloads • Open Documents • Check battery • Open Brave • Open Edge • Open calculator • Open Instagram messages in Brave • What time is it • Set a timer for five minutes • Show timers • Cancel timer • Draft a payment reminder • Draft a negotiation reply • In Hinglish • Try again • Start dictation • Read that again • Turn on voice • Turn off voice\n\nType or dictate\nNote buy coffee • Show my notes • Remind me in 10 minutes to call the studio • Calculate 3500 * 3 • Search YouTube for video editing • Draft a reply to: Can we use your reel in paid ads for six months?\n\nPress Ctrl+Alt+Space from any app to open DEKU and listen once. Timers and notes last until you quit. Dictation fills the input for review. The mic listens once in English. Use Esc to stop.";
 Writer model=new Writer();
 string lastKind="",lastScope="",lastDraft="";
 bool hindi;
 List<string> notes=new List<string>();
 public void Clear(){lastDraft=lastKind=lastScope="";hindi=false;}
 public Reply Answer(string raw){
 raw=raw.Trim();var clean=Regex.Replace(raw,@"^(?:(?:hey |ok )?deku[ ,]+|please )+","",RegexOptions.IgnoreCase).Trim();
 clean=Regex.Replace(clean,@"^(?:can you|could you|would you|will you|i want you to|please)\s+(?:please\s+)?(?=open |launch |start |set |check |search |draft |show |calculate )","",RegexOptions.IgnoreCase);
 string q=Regex.Replace(clean.ToLowerInvariant().TrimEnd('.','?','!'),@"\s+"," ").Trim();
 if(q=="hello"||q=="hello deku"||q=="hi"||q=="hey"||q=="deku"||q=="hey deku")return new Reply("Hi, I'm DEKU. I can open apps, take notes, set timers and write creator replies. Try “draft a payment reminder”.");
 if(q=="check battery"||q=="battery"||q=="battery status"){
 var b=System.Windows.Forms.SystemInformation.PowerStatus;
 return new Reply(b.BatteryLifePercent>1||b.BatteryLifePercent<0?"Battery status unavailable.":"Battery at "+b.BatteryLifePercent.ToString("P0")+(b.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online?" • Plugged in":" • On battery"));
 }
 if(q=="open settings")return new Reply("Opening Windows Settings.","open","ms-settings:");
 if(q=="help"||q=="show commands"||q=="commands"||q=="what can you do")return new Reply(help);
 if(Regex.IsMatch(q,@"^(what is the time|what time is it|time|time batao|current time|tell me the time)$"))return new Reply(DateTime.Now.ToString("h:mm tt",CultureInfo.InvariantCulture));
 if(Regex.IsMatch(q,@"^(date|today's date|what is the date|what day is it|today|aaj ki date)$"))return new Reply(DateTime.Now.ToString("dddd, d MMMM yyyy",CultureInfo.InvariantCulture));
 if(q=="stop listening"||q=="stop speaking")return new Reply("Stopped.","stop");
 if(q=="turn on voice"||q=="turn off voice")return new Reply(q.Contains("on")?"Spoken replies on.":"Spoken replies off.",q.Contains("on")?"on":"off");
 if(q=="start dictation")return new Reply("Speak after the mic turns on. Review the text before running it.","dictate");
 if(q=="read that again")return new Reply("","repeat");
 if(q=="show timers"||q=="timers")return new Reply("","timers");
 if(q=="cancel timer")return new Reply("","cancel");
 if(q=="show my notes"||q=="show notes"||q=="notes")return new Reply(notes.Count==0?"No notes in this session. Try “note check the invoice”.":string.Join("\n",notes.Select((v,i)=>(i+1)+". "+v)));
 var m=Regex.Match(clean,@"^(?:take a note|note|remember|save a note)(?:\s+|:\s*)(.+)$",RegexOptions.IgnoreCase|RegexOptions.Singleline);
 if(m.Success){notes.Add(m.Groups[1].Value);return new Reply("Saved for this session. Say “show my notes” to read it.");}
 m=Regex.Match(clean,@"^(?:search(?: (google|youtube))?(?: for)?|google) (.+)$",RegexOptions.IgnoreCase);
 if(m.Success){bool yt=m.Groups[1].Value.ToLowerInvariant()=="youtube";var term=m.Groups[2].Value;return new Reply("Search "+(yt?"YouTube":"Google")+" for “"+term+"”?","search",(yt?"https://www.youtube.com/results?search_query=":"https://www.google.com/search?q=")+Uri.EscapeDataString(term));}
 m=Regex.Match(q,@"^(?:(?:open|launch|start|khol do) (.+?)|(.+?) (?:kholo|khol do))(?: in (brave|edge))?$");
 if(m.Success){
 var name=Regex.Replace(m.Groups[1].Value+m.Groups[2].Value,@"^(?:the )| (?:website|app|site)$","");var browser=m.Groups[3].Value;
 string target;if(Apps.TryGetValue(name,out target)&&(browser==""||target.StartsWith("https://")))return new Reply("Opening "+name+(browser==""?"":" in "+browser)+".","open"+browser,target);
 if(Regex.IsMatch(name,@"^(?:[a-z0-9-]+\.)+[a-z]{2,16}$"))return new Reply("Open https://"+name+"?","search","https://"+name);
 return new Reply("I can look for “"+name+"” on the web. Check the official domain before signing in.","search","https://www.google.com/search?q="+Uri.EscapeDataString(name+" official website"));
 }
 m=Regex.Match(q,@"^(?:calculate |what is |what's )?(-?\d{1,10}(?:\.\d{1,6})?)\s*(plus|minus|times|multiplied by|divided by|[+*/x-])\s*(-?\d{1,10}(?:\.\d{1,6})?)$");
 if(m.Success){
 decimal a=decimal.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture),b=decimal.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture);string op=m.Groups[2].Value;
 if((op=="/"||op=="divided by")&&b==0)return new Reply("Division by zero is undefined.");
 decimal ans=op=="+"||op=="plus"?a+b:op=="-"||op=="minus"?a-b:op=="/"||op=="divided by"?a/b:a*b;
 return new Reply(ans.ToString("0.##########",CultureInfo.InvariantCulture));
 }
 m=Regex.Match(q,@"^(?:(?:set |start )?(?:a )?timer(?: for)?|remind me in) ([a-z0-9 ]+) (seconds?|minutes?|mins?|hours?)(?: (?:to |for )?(.+))?$");
 if(m.Success){
 string number=m.Groups[1].Value;int n;
 if(!int.TryParse(number,out n)){
 int index=Array.IndexOf(new[]{"one","two","three","five","ten","fifteen","twenty","twenty five","thirty","forty five","sixty"},number);if(index>=0)n=new[]{1,2,3,5,10,15,20,25,30,45,60}[index];
 }
 string unit=m.Groups[2].Value;
 long secs=(long)n*(unit.StartsWith("h")?3600:unit.StartsWith("m")?60:1);
 if(secs<1||secs>86400)return new Reply("Use a duration from 1 second to 24 hours.");
 return new Reply("Timer set for "+n+" "+unit+". Keep DEKU open.","timer",m.Groups[3].Success?m.Groups[3].Value:"Time's up!",(int)secs);
 }
 if(Regex.IsMatch(q,@"^(try again|another draft|regenerate|in english|in hinglish)$")){
 if(lastKind=="")return new Reply("Ask for a draft first, such as “draft a brand reply”.");
 if(q.StartsWith("in "))hindi=q.EndsWith("hinglish");
 return Draft();
 }
 if(Regex.IsMatch(q,@"^(draft|reply to|write a reply|write a dm|generate a reply|reply banao)\b")){
 hindi=Regex.IsMatch(q,@"\b(hinglish|kya|kitna|mein|hai|banao)\b");
 lastKind=Regex.IsMatch(q,@"\b(ads?|usage|rights|whitelist|advertising)\b")?"usage":
 Regex.IsMatch(q,@"\b(invoice|payment|money|paise|transfer)\b")?"money":
 Regex.IsMatch(q,@"\b(budget|negotiat\w*|lower|discount|bargain|kam)\b")?"bargain":
 Regex.IsMatch(q,@"\b(rates?|pricing|charges?|quote|cost)\b")?"rates":
 Regex.IsMatch(q,@"\bfollow[- ]?up\b")?"follow":
 Regex.IsMatch(q,@"\b(deadline|timeline|deliver|date)\b")?"timing":
 Regex.IsMatch(q,@"\b(revise|revision|changes)\b")?"revision":"brief";
 var parts=Regex.Matches(q,@"\b\d{1,2} (?:reels?|stories|story|videos?|posts?)\b").Cast<Match>().Select(x=>x.Value).ToArray();
 lastScope=string.Join(" + ",parts);if(parts.Length>0&&lastKind=="brief")lastKind="scope";return Draft();
 }
 return new Reply(raw,"ask");
 }
 Reply Draft(){
 var scope=lastScope==""?(hindi?"is campaign":"the campaign"):lastScope.Replace(" + ",hindi?" aur ":" and ");
 lastDraft=model.Generate(lastKind,hindi,scope,lastDraft);
 return new Reply(lastDraft,"draft",hindi?"Hinglish":"English");
 }
}
}
