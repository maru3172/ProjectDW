// 효과음 미리 합성(백그라운드)이 예전 코드(HEAD 1fecb0b의 Tone/PaintSound/배경음)와 같은 표본을 만드는지 해시로 확인하고,
// 메인 스레드에서 빠지는 합성 시간을 잰다(5회).
using System;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using ProjectDW.Combat;
const int rate=22050;
float[] OldTone(float frequency,float seconds,float endFrequency){int count=(int)(seconds*rate);var s=new float[count];double phase=0;for(int i=0;i<count;i++){float t=i/(float)rate;float f=Mathf.Lerp(frequency,endFrequency>0?endFrequency:frequency,i/(float)count);phase+=f/rate*Math.PI*2;float edge=Mathf.Min(1,Mathf.Min(t/.005f,(seconds-t)/.012f));s[i]=(float)Math.Sin(phase)*edge*Mathf.Exp(-t*6)*.22f;}return s;}
float[] OldPaint(float duration,int seed,float weight,bool dense=false){var s=new float[Mathf.CeilToInt(duration*rate)];var random=new System.Random(4927+seed*173);float filtered=0;double phase=0;for(int i=0;i<s.Length;i++){float t=i/(float)rate,u=t/duration,white=(float)random.NextDouble()*2-1;filtered=Mathf.Lerp(filtered,white,dense?.25f:.32f);phase+=Mathf.Lerp(dense?110:155,dense?32:48,u)/rate*Math.PI*2;float thud=(float)Math.Sin(phase)*Mathf.Exp(-t*(dense?24:35))*(dense?.27f:.19f);float wet=filtered*Mathf.Exp(-t*19)*(.26f+.06f*Mathf.Sin(t*130));float bristle=white*Mathf.Exp(-t*11)*.045f;float edge=Mathf.Clamp01(Mathf.Min(t/.005f,(duration-t)/.012f));s[i]=Mathf.Clamp((thud+wet+bristle)*edge*weight,-.32f,.32f);}return s;}
float[] OldBed(){var s=new float[rate*8];var random=new System.Random(47);float noise=0;for(int i=0;i<s.Length;i++){noise=Mathf.Clamp(noise+((float)random.NextDouble()*2-1)*.035f,-1,1)*.995f;float edge=Mathf.Min(1,Mathf.Min(i/(rate*.005f),(s.Length-1-i)/(rate*.005f)));s[i]=noise*edge*.4f;}return s;}
var old=new (string,float[])[]{("Pigment selected",OldTone(880,.07f,1120)),("Wet brush slap",OldPaint(.12f,1,1)),("Diary complete",OldTone(523,.55f,1046)),("Heavy paint slap",OldPaint(.17f,2,1.15f)),("Wet pigment burst",OldPaint(.23f,3,1.35f)),("Concentrated pigment rupture",OldPaint(.29f,10,1.3f,true)),("Critical wet paint crack",OldPaint(.25f,7,1.4f)),("Shield paint splash",OldPaint(.14f,4,.8f)),("Shield paint rupture",OldPaint(.21f,5,1.1f)),("Ink contact",OldPaint(.18f,6,1)),("Brush parry",OldTone(1050,.16f,565)),("Paint deflection tap",OldPaint(.14f,8,.8f)),("Wet brush rebound",OldPaint(.16f,9,1.05f)),("Brush snap",OldPaint(.07f,11,.7f)),("Forest wind",OldBed())};
var samples=typeof(CombatController).GetMethod("Samples",BindingFlags.Static|BindingFlags.NonPublic);
string Hash(float[] a){var b=new byte[a.Length*4];Buffer.BlockCopy(a,0,b,0,b.Length);using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","").Substring(0,16);}
int same=0;var diffs=new System.Collections.Generic.List<string>();
foreach(var (label,data) in old){var now=(float[])samples.Invoke(null,new object[]{label});if(Hash(now)==Hash(data))same++;else diffs.Add(label);}
var bank=(Array)typeof(CombatController).GetField("SoundBank",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
var times=new System.Collections.Generic.List<double>();
for(int r=0;r<5;r++){var sw=System.Diagnostics.Stopwatch.StartNew();foreach(var item in bank){var make=(Func<float[]>)item.GetType().GetField("Item2").GetValue(item);make();}times.Add(sw.Elapsed.TotalMilliseconds);}
var task=(System.Threading.Tasks.Task)typeof(CombatController).GetField("audioPrewarm",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
return $"identical={same}/{old.Length} diffs={string.Join(",",diffs)} bankSize={bank.Length} prewarmTask={(task==null ? "none" : task.Status.ToString())} fullBankSynthMs(5 runs)={string.Join("/",times.Select(t=>t.ToString("0.0")))}";
