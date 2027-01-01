using System;
using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Collections.Generic;
namespace Deku {
partial class Desktop {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 Window win;
 Brain brain=new Brain();
 LocalAI ai=new LocalAI();
 bool busy;
 async void Setup(){
 if(busy)return;
 if(ai.Ready){Say("Local AI is installed. Ask a question here, or use Dictate text. Answers stay on your PC.",false);return;}
 if(MessageBox.Show(win,"Download the Windows CPU build of llama.cpp from GitHub and Qwen 2.5 1.5B from Hugging Face? About 1.2 GB will be saved in your local DEKU folder. The model runs only on this computer. Keep DEKU open during setup.","Set up Local AI",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
 End();busy=true;
 try{
 var button=Get<Button>("AI");
 button.Content="Setting up…";
 await Task.Run(()=>ai.Install(t=>win.Dispatcher.BeginInvoke(new Action(()=>status.Text=t))));
 button.Content="AI ready";
 Say("Local AI installed. Ask me a question to load the model.",false);
 }catch(Exception e){Get<Button>("AI").Content="Retry AI";Say("Setup stopped. "+e.GetBaseException().Message+" Select Retry AI to continue.",false);}
 finally{busy=false;status.Text=ready;}
 }
 async void AnswerLocal(string question){
 if(busy){Say("Local AI is busy. Try again when the current task finishes.",false);return;}
 if(!ai.Ready){Say("Select Local AI above to download the offline model for general questions. You can already run the commands in the Commands menu.",false);return;}
 busy=true;Get<Button>("AI").Content="Thinking…";Get<Button>("Clear").IsEnabled=false;
 status.Text="Thinking on your PC…";
 try{Say(await ai.Answer(question));}
 catch(Exception e){Say("Local AI couldn't answer. "+e.GetBaseException().Message,false);}
 finally{busy=false;Get<Button>("Clear").IsEnabled=true;Get<Button>("AI").Content="AI ready";status.Text=ready;}
 }
 
 TextBox input;
 StackPanel chat;
 ScrollViewer scroll;
 CheckBox speak,dictate;
 Button mic,check;
 TextBlock status;
 SpeechRecognitionEngine listener;
 SpeechSynthesizer speaker;
 DispatcherTimer timeout=new DispatcherTimer(),clock=new DispatcherTimer();
 List<Tuple<DateTime,string>> reminders=new List<Tuple<DateTime,string>>();
 IntPtr handle;
 bool hot,testing,closed;
 string latest="",ready="Ready  ·  Mic off";
 T Get<T>(string key) where T:FrameworkElement{return (T)win.FindName(key);}
 static SolidColorBrush ColorOf(string s){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));}
 [STAThread] public static int Main(string[] args){
 try{
 if(args.Contains("--test"))return Tests.Run();
 var app=new Application();
 var ui=new Desktop();
 app.Run(ui.win);return 0;
 }catch(Exception e){
 if(args.Contains("--test")){Console.Error.WriteLine(e);return 1;}
 MessageBox.Show(e.GetBaseException().Message,"DEKU could not start");return 1;
 }
 }
 public Desktop(){
 win=(Window)XamlReader.Parse(Writer.Resource("Main.xaml"));
 input=Get<TextBox>("Input");chat=Get<StackPanel>("Chat");scroll=Get<ScrollViewer>("Scroll");
 mic=Get<Button>("Mic");check=Get<Button>("Test");speak=Get<CheckBox>("Speak");dictate=Get<CheckBox>("Dictate");status=Get<TextBlock>("Status");
 var wave=Get<Canvas>("Wave");
 for(int i=0;i<51;i++){
 double d=(i-25)/25.0;double h=4+59*Math.Exp(-d*d*3)*(.2+.8*Math.Pow(Math.Cos(i*.59+1),2));
 var bar=new Border{Width=3.4,Height=h,CornerRadius=new CornerRadius(2),Background=ColorOf(i<18?"#9D87FF":i<32?"#AAA1FF":"#76E6D1"),Opacity=1-.56*d*d};
 Canvas.SetLeft(bar,6+i*5.7);Canvas.SetTop(bar,(68-h)/2);wave.Children.Add(bar);
 }
 foreach(var v in new[]{"Show routines","Show apps","Open calculator","Check battery","Show my notes","Draft a payment reminder"}){
 string q=v;Get<WrapPanel>("Suggestions").Children.Add(Chip(q,()=>Ask(q)));
 }
 input.TextChanged+=(s,e)=>Get<TextBlock>("Hint").Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
 win.PreviewKeyDown+=(s,e)=>{
 if(e.Key==Key.Escape){e.Handled=true;End();Quiet();}
 if(e.Key==Key.Space&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;if(!e.IsRepeat)Toggle();}
 if(e.Key==Key.Enter&&input.IsKeyboardFocused&&Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;Submit();}
 };
 Get<Button>("AI").Click+=(s,e)=>Setup();
 if(ai.Ready)Get<Button>("AI").Content="AI ready";
 Get<Button>("Send").Click+=(s,e)=>Submit();
 Get<Button>("Help").Click+=(s,e)=>Ask("show commands");
 Get<Button>("Clear").Click+=(s,e)=>{End();Quiet();brain.Clear();ai.Clear();latest="";input.Clear();while(chat.Children.Count>2)chat.Children.RemoveAt(2);Get<Border>("Welcome").Visibility=Visibility.Visible;Get<StackPanel>("Ideas").Visibility=Visibility.Visible;input.Focus();};
 mic.Click+=(s,e)=>Toggle();check.Click+=(s,e)=>VoiceCheck();
 speak.Unchecked+=(s,e)=>Quiet();
 timeout.Interval=TimeSpan.FromSeconds(22);timeout.Tick+=(s,e)=>{End();Say("Voice input timed out. Tap Mic to try again.",false);};
 clock.Interval=TimeSpan.FromMilliseconds(600);clock.Tick+=(s,e)=>Due();clock.Start();
 win.SourceInitialized+=(s,e)=>{
 handle=new WindowInteropHelper(win).Handle;
 var src=HwndSource.FromHwnd(handle);src.AddHook(HotkeyHandler);
 hot=RegisterHotKey(handle,74,0x4003,0x20);
 ready=hot?"Mic off   ·   Ctrl+Alt+Space from any app":"Mic off   ·   Use Ctrl+Space here";
 status.Text=ready;
 };
 win.Loaded+=(s,e)=>input.Focus();
 win.Closed+=(s,e)=>{closed=true;ai.Dispose();if(hot)UnregisterHotKey(handle,74);clock.Stop();End();Quiet();if(speaker!=null)speaker.Dispose();};
 }
 IntPtr HotkeyHandler(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
 if(msg==0x312&&w.ToInt32()==74){
 handled=true;win.Dispatcher.BeginInvoke(new Action(()=>{if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;win.Activate();Toggle();}));
 }
 return IntPtr.Zero;
 }
 Button Chip(string text,Action action){
 var b=new Button{Content=text};b.Click+=(s,e)=>action();return b;
 }
 void Bubble(string text,bool user,Reply r=null){
 Get<Border>("Welcome").Visibility=Visibility.Collapsed;Get<StackPanel>("Ideas").Visibility=Visibility.Collapsed;
 var block=new StackPanel();block.Children.Add(new TextBlock{Text=user?"YOU":r!=null&&r.Action=="draft"?"DEKU    /    "+r.Value.ToUpperInvariant()+" DRAFT":"DEKU",FontSize=11,FontWeight=FontWeights.Bold,Foreground=ColorOf(user?"#DAD3FF":"#8EE8D4"),Margin=new Thickness(0,0,0,6)});
 block.Children.Add(new TextBox{Text=text,IsReadOnly=true,IsReadOnlyCaretVisible=false,TextWrapping=TextWrapping.Wrap,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=ColorOf("#F4F3FE"),Padding=new Thickness(0),FontSize=15});
 if(!user&&r!=null&&(r.Action=="draft"||r.Action=="search")){
 var row=new WrapPanel{Margin=new Thickness(0,12,0,0)};
 if(r.Action=="draft"){
 row.Children.Add(Chip("Copy draft",()=>{try{Clipboard.SetText(text);status.Text="Draft copied";}catch{status.Text="Select the draft and press Ctrl+C";}}));
 }else row.Children.Add(Chip("Open in browser",()=>Launch("open",r.Value)));
 block.Children.Add(row);
 }
 chat.Children.Add(new Border{Background=ColorOf(user?"#413571":"#202230"),CornerRadius=new CornerRadius(16),Padding=new Thickness(15,12,15,12),Margin=user?new Thickness(55,5,0,5):new Thickness(0,5,36,5),Child=block});
 if(chat.Children.Count>82)chat.Children.RemoveAt(2);
 scroll.ScrollToEnd();
 }
 void Quiet(){try{if(speaker!=null)speaker.SpeakAsyncCancelAll();}catch{}}
 void Speak(string text){
 try{
 if(speaker==null)speaker=new SpeechSynthesizer();
 Quiet();speaker.SpeakAsync(text);
 }catch{ speak.IsChecked=false;status.Text="Speech output unavailable. Text still works."; }
 }
 void Say(string t,bool aloud=true,Reply r=null){
 if(closed)return;latest=t;Bubble(t,false,r);
 if(aloud&&speak.IsChecked==true&&listener==null)Speak(t);
 }
 void Submit(){var raw=input.Text.Trim();if(raw.Length==0)return;input.Clear();Ask(raw);}
 void Ask(string q){
 if(running||busy){Fill(q);return;}
 End();Quiet();Bubble(q,true);
 try{
 if(Route(q))return;
 Reply r=brain.Answer(q);
 switch(r.Action){
 case "ask":AnswerLocal(q);return;
 case "on":speak.IsChecked=true;break;
 case "off":speak.IsChecked=false;break;
 case "stop":Say(r.Text,false);return;
 case "repeat":if(latest=="")Say("Ask me something first.");else Speak(latest);return;
 case "dictate":dictate.IsChecked=true;Say(r.Text,false);Toggle();return;
 case "open":case "openbrave":case "openedge":if(!Launch(r.Action,r.Value))return;break;
 case "timer":reminders.Add(Tuple.Create(DateTime.Now.AddSeconds(r.Seconds),r.Value));break;
 case "timers":r.Text=reminders.Count==0?"No active timers.":string.Join("\n",reminders.OrderBy(x=>x.Item1).Select(x=>x.Item1.ToString("h:mm:ss tt")+"  ·  "+x.Item2));break;
 case "cancel":if(reminders.Count==0)r.Text="No timers to cancel.";else{reminders.RemoveAt(reminders.Count-1);r.Text="Cancelled the most recently added timer.";}break;
 }
 Say(r.Text,true,r);
 }catch(Exception){Say("I couldn't complete that command. Try “show commands”.",false);}
 input.Focus();
 }
 void Due(){
 foreach(var item in reminders.Where(x=>x.Item1<=DateTime.Now).ToList()){
 reminders.Remove(item);End();if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
 win.Activate();System.Media.SystemSounds.Exclamation.Play();Say("Reminder  ·  "+item.Item2);
 }
 }
 bool Launch(string action,string target){
 try{
 string browser=action.Substring(4);
 if(target=="brave"||target=="edge"){browser=target;target="";}
 if(browser!=""){
 string path=browser=="brave"?@"BraveSoftware\Brave-Browser\Application\brave.exe":@"Microsoft\Edge\Application\msedge.exe";
 var executable=new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}.Select(x=>Path.Combine(Environment.GetFolderPath(x),path)).First(File.Exists);
 Process.Start(new ProcessStartInfo(executable,target){UseShellExecute=false});
 }else{
 switch(target){
 case "downloads":target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");break;
 case "documents":target=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);break;
 case "desktop":target=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);break;
 case "pictures":target=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);break;
 case "explorer":target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");break;
 case "notepad":case "calc":case "mspaint":target=Path.Combine(Environment.SystemDirectory,target+".exe");break;
 default:if(!target.StartsWith("https://")&&target!="ms-settings:")throw new ArgumentException();break;
 }
 Process.Start(new ProcessStartInfo(target){UseShellExecute=true});
 }
 return true;
 }catch{Say("I couldn't open that shortcut on this PC.",false);return false;}
 }
 void End(){
 timeout.Stop();var previous=listener;listener=null;
 if(previous!=null){
 try{previous.RecognizeAsyncCancel();}catch{}
 try{previous.Dispose();}catch{}
 }
 Get<TextBlock>("MicLabel").Text="Mic";mic.Background=ColorOf("#34364F");dictate.IsEnabled=true;
 if(!testing&&!busy)status.Text=ready;
 }
 void Toggle(){
 if(testing||closed||busy||running)return;
 if(listener!=null){End();return;}
 Quiet();
 bool free=dictate.IsChecked==true;
 try{
 var engine=Voices.Engine(free,router);listener=engine;
 engine.SetInputToDefaultAudioDevice();
 engine.RecognizeCompleted+=(s,e)=>{
 win.Dispatcher.BeginInvoke(new Action(()=>{
 if(listener!=engine||closed)return;
 End();
 if(e.Cancelled||e.Error!=null||e.Result==null){Say("I didn't catch that. Try a command from the list, or switch on Dictate text.",false);return;}
 var heard=e.Result;
 if(free||heard.Grammar is DictationGrammar||heard.Confidence<.55||input.Text.Length>0){
 input.Text=(input.Text.TrimEnd()+" "+heard.Text).Trim();input.CaretIndex=input.Text.Length;input.Focus();
 status.Text="Mic off   ·   Review the words, then press Enter";
 }else Ask(heard.Text);
 }));
 };
 Get<TextBlock>("MicLabel").Text="Stop";mic.Background=ColorOf("#A34261");dictate.IsEnabled=false;
 status.Text=free?"Listening for text…   ·   Esc to stop":"Listening for a command…   ·   Esc to stop";
 timeout.Start();engine.RecognizeAsync(RecognizeMode.Single);
 }catch(Exception ex){End();Say("I can't start the mic. Check the default input device and Windows microphone access. You can still type here.\n"+ex.GetBaseException().Message,false);}
 }
 async void VoiceCheck(){
 if(testing||running||busy)return;
 End();Quiet();testing=true;mic.IsEnabled=false;check.IsEnabled=false;
 status.Text="Testing synthetic audio…   ·   Mic off";
 try{var report=await Task.Run(()=>Voices.Diagnostic());Say(report,false);}
 catch(Exception e){Say("Speech check unavailable. "+e.GetBaseException().Message,false);}
 finally{testing=false;mic.IsEnabled=check.IsEnabled=true;status.Text=ready;}
 }
}
}

