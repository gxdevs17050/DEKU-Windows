using System;
using System.IO;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Globalization;
namespace Deku{
static class Voices{
 public static SpeechRecognitionEngine Engine(bool dictation,Router router=null){
 var en=SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(x=>x.Culture.Name=="en-US")??SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(x=>x.Culture.TwoLetterISOLanguageName=="en");
 if(en==null)throw new Exception("Install English speech recognition in Windows language settings.");
 var r=new SpeechRecognitionEngine(en);
 try{
 if(dictation)r.LoadGrammar(new DictationGrammar());
 else {
 var commands=Brain.Commands().ToList();
 if(router!=null){
 commands.AddRange(router.apps.Where(a=>System.Text.RegularExpressions.Regex.IsMatch(a.Name,@"^[a-zA-Z][a-zA-Z0-9 ]{1,43}$")).Select(a=>"open "+a.Name.ToLowerInvariant()));
 commands.AddRange(router.routines.Keys.Where(n=>System.Text.RegularExpressions.Regex.IsMatch(n,@"^[a-z0-9 -]+$")).Select(n=>"run "+n));
 }
 var grammar=new Grammar(new GrammarBuilder(new Choices(commands.Distinct().ToArray())){Culture=en.Culture});
 r.LoadGrammar(grammar);
 if(router!=null)try{r.LoadGrammar(new DictationGrammar{Weight=.18f});}catch{}
 }
 r.InitialSilenceTimeout=TimeSpan.FromSeconds(7);
 r.BabbleTimeout=TimeSpan.FromSeconds(8);
 return r;
 }catch{r.Dispose();throw;}
 }
 public static string Diagnostic(){
 using(var engine=Engine(false))
 using(var speaker=new SpeechSynthesizer()){
 string[] tests={"open calculator","what time is it","draft a payment reminder","show my notes"};
 var report="";int ok=0;
 foreach(var text in tests){
 using(var audio=new MemoryStream()){
 speaker.SetOutputToWaveStream(audio);speaker.Speak(text);speaker.SetOutputToNull();audio.Position=0;
 engine.SetInputToWaveStream(audio);
 var result=engine.Recognize();engine.SetInputToNull();
 bool pass=result!=null&&String.Equals(result.Text,text,StringComparison.OrdinalIgnoreCase)&&result.Confidence>=0.45f;
 if(pass)ok++;
 report+="\n"+(pass?"✓  ":"–  ")+text+(pass?"":result==null?"  (no match)":"  →  "+result.Text+" ("+result.Confidence.ToString("P0")+")");
 }
 }
 return "Voice check   "+ok+" / "+tests.Length+report+"\n\nSynthetic speech only. No microphone or commands were used.";
 }
 }
}
}
