using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
namespace Deku {
class Writer {
 string[] vocab,tags;
 int H,N;
 float[] E,W,B;
 Random rand=new Random();
 public static string Resource(string name){using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))return reader.ReadToEnd();}
 public Writer(){
 var d=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Resource("model.json"));
 var v=(System.Collections.IEnumerable)d["vocab"];vocab=v.Cast<string>().ToArray();
 tags=((System.Collections.IEnumerable)d["tags"]).Cast<string>().ToArray();
 H=(int)d["width"];N=vocab.Length;
 var m=((System.Collections.IEnumerable)d["matrices"]).Cast<System.Collections.IList>().ToArray();
 E=Decode(m[0]);W=Decode(m[1]);B=Decode(m[2]);
 }
 static float[] Decode(System.Collections.IList x){
 float scale=Convert.ToSingle(x[0]);return Convert.FromBase64String((string)x[1]).Select(b=>unchecked((sbyte)b)*scale).ToArray();
 }
 void Plus(float[] a,int i){for(int j=0;j<H;j++)a[j]+=E[i*H+j];}
 int Sample(float[] cond,int[] past,bool start){
 var a=(float[])cond.Clone();var z=(float[])B.Clone();
 for(int i=0;i<5;i++)Plus(a,tags.Length+i*N+past[i]);
 for(int j=0;j<H;j++){float v=(float)Math.Tanh(a[j]);for(int k=0;k<N;k++)z[k]+=v*W[j*N+k];}
 var top=z.Max();double sum=0;
 for(int i=0;i<N;i++){z[i]=i==1||z[i]<top-(start?4.1:2.6)?0:(float)Math.Exp((z[i]-top)/(start?1.06:.83));sum+=z[i];}
 double r=rand.NextDouble()*sum;
 for(int i=0;i<N;i++)if((r-=z[i])<=0)return i;return 0;
 }
 public string Generate(string kind,bool hi,string scope,string avoid){
 string lang=hi?"hi":"en";
 var cond=new float[H];foreach(string key in new[]{kind,lang,kind+"_"+lang,"direct"})Plus(cond,Array.IndexOf(tags,key));
 string candidate=null;
 for(int trial=0;trial<20;trial++){
 int[] past={1,1,1,1,1};var words=new List<string>();int token=0;
 for(int i=0;i<42;i++){
 token=Sample(cond,past,i<4);if(token==0)break;
 words.Add(vocab[token]);Array.Copy(past,1,past,0,4);past[4]=token;
 }
 if(token!=0||words.Count<5)continue;
 var line=Regex.Replace(string.Join(" ",words)," ([.,!?])","$1");
 if(!Regex.IsMatch(line,@"^[A-Z].*[.?!]$")||Regex.IsMatch(line,@"\b(\w+)\s+\1\b|SCOPE.*SCOPE|^(Hi|Hello|Hey)\b|please (mind|like)\b"))continue;
 if(kind!="stop"&&(!line.EndsWith("?")||line.Count(x=>x=='?')>1))continue;
 line=line.Replace("SCOPE",scope);
 candidate=line;if(line!=avoid)return line;
 }
 return candidate??"Please try that draft again.";
 }
}
}
