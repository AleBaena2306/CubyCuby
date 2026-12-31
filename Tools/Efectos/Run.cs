using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Text; using System.Text.Json; using System.Reflection; using UnityEngine; using CubyCuby; using CubyCuby.Core;
static class P { static string F(float v)=>v.ToString("0.####",System.Globalization.CultureInfo.InvariantCulture);
 static void Main(string[] a){ string D="/home/claude/cubycuby/Assets/CubyCuby/Resources/Balance/"; Sheet.Load(File.ReadAllText(D+"balance.txt")); Shape.Load(File.ReadAllText(D+"shapes.txt")); Resources.D=JsonDocument.Parse(File.ReadAllText("mallas.json"));
  int stamp=int.Parse(a[1]), lev=int.Parse(a[2]), pl=int.Parse(a[3]);
  foreach(string id in a[0].Split(',')){ Time.time=0; bool ham=id=="martillos"||id=="reventon"; var g=new Game(new Progress(),5){Full=true}; var s=g.Save; s.Stamp=stamp; s.StampLevel=lev; s.UpgradeLevels[s.Upgrades.IndexOf("copias")]=1; if(id=="martillos") s.UpgradeLevels[s.Upgrades.IndexOf("martillos")]=int.Parse(a[4]);
   if(!ham){ s.Powers.Add(id); s.PowerLevels.Add(pl); s.Power=id; }
   var face=g.Faces[0]; var tone=face.Tones[stamp>1?12:9]; foreach(var t in face.Tones) if(t.Index<tone.Index){ for(int y=t.Y;y<t.Y+t.Height;y++)for(int x=t.X;x<t.X+t.Width;x++) face.Health[y*face.Side+x]=0; face.Left-=t.Left; t.Left=0; t.Rewarded=true; }
   int side=g.Stamp(out _).Side; float W=Math.Max(14,side*8); int cx=tone.X+tone.Width/2, cy=tone.Y+tone.Height/2;
   var go=new GameObject("cara"); var fv=go.AddComponent<FaceView>(); fv.Face=face; var fx=new GameObject("fx").AddComponent<Effects>(); var sv=new GameObject("sv").AddComponent<StampView>();
   var hits=new List<string>(); bool on=false; float t0=0; string own;
   g.Hit+=(f,c,d)=>{ if(on) hits.Add($"[{c},{F(Time.time+d)}]"); };
   g.Stamped+=(f,x,y,sd,sh,d,sp)=>{ if(!on) return; g.Stamp(out own); sv.Add(fv,x,y,sd,sh,sh!=own?sh:g.StampId=="dedo"?"cuadrado":g.StampId,d,sp); if(g.Fever>0&&d<=0&&!sp) fx.Burn(fv,x,y,sd,W); };
   g.Hammered+=(f,c,d)=>{ if(on&&Math.Abs(c%f.Side-cx)<W/2&&Math.Abs(c/f.Side-cy)<W*.8) fx.Hammer(fv,c,d,W); }; g.PowerUsed+=sh=>{ if(on) fx.Power(sh,fv,W); };
   g.Earned+=(air,cl)=>{ if(on&&cl) fx.Clean(fv,new Vector2(cx,cy),side,W); }; g.ToneDone+=t=>{ if(on) fx.Burst(fv,t,new Vector2(cx,cy),(float)Sheet.Setting("Reventon.Segundos")); };
   var rnd=new System.Random(2); double need=ham?0:Sheet.Number("Habilidades",id,"Carga (pulsaciones)");
   for(int i=0;i<need-1;i++){ g.Press(face,cx+rnd.Next(-(int)(W*.3f),(int)(W*.3f)),cy+rnd.Next(-(int)(W*.4f),(int)(W*.4f))); g.Tick(3); }
   if(id=="reventon"){ int left=(int)(1); for(int y=tone.Y;y<tone.Y+tone.Height;y++)for(int x=tone.X;x<tone.X+tone.Width;x++) if(rnd.NextDouble()<.985&&(Math.Abs(x-cx)>side||Math.Abs(y-cy)>side)&&face.Health[y*face.Side+x]>0){face.Health[y*face.Side+x]=0;tone.Left--;face.Left--;} }
   var before=(float[])face.Health.Select(h=>(float)h).ToArray(); on=true; var sb=new StringBuilder("{\"W\":"+F(W)+",\"cx\":"+cx+",\"cy\":"+cy+",\"side\":"+face.Side+",\"frames\":["); int N=id=="fiebre"?75:id=="martillos"?60:42;
   var upF=typeof(Effects).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance); var upS=typeof(StampView).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance);
   for(int n=0;n<N;n++){ Time.deltaTime=1/30f; Time.time=n/30f; if(n==3) g.Press(face,cx,cy); if(id=="fiebre"&&n>8&&g.Cooldown<=0) g.Press(face,cx+rnd.Next(-(int)(W*.3f),(int)(W*.3f)),cy+rnd.Next(-(int)(W*.4f),(int)(W*.4f))); if(n>3||ham) g.Tick(1/30.0); upF.Invoke(fx,null); upS.Invoke(sv,null);
    sb.Append(n==0?"[":",["); bool first=true; foreach(var t in go.transform.kids){ if(!t.gameObject.activeSelf) continue; Dump(sb,t,ref first); } sb.Append("]"); }
   int R=(int)(W*1.3f)+2; var cells=new StringBuilder(); for(int y=cy-R;y<=cy+R;y++)for(int x=cx-R;x<=cx+R;x++) if(x>=0&&y>=0&&x<face.Side&&y<face.Side){ int c=y*face.Side+x; cells.Append((cells.Length>0?",":"")+$"[{c},{(before[c]<=0?1:0)},{face.ToneOf[c]}]"); }
   sb.Append("],\"hits\":["+string.Join(",",hits)+"],\"cells\":["+cells+"],\"tones\":["+string.Join(",",face.Tones.Select(t=>"\""+t.Color+"\""))+"]}"); File.WriteAllText("out_"+id+".json",sb.ToString()); Console.WriteLine(id+" W="+W+" lado="+side+" tono "+tone.Width+"x"+tone.Height+" golpes "+hits.Count); } }
 static void Dump(StringBuilder sb,Transform t,ref bool first){ var mf=t.GetComponent<MeshFilter>(); Transform m=t; if(mf==null&&t.kids.Count>0){ m=t.kids[0]; mf=m.GetComponent<MeshFilter>(); } if(mf==null) return; var mr=m.GetComponent<MeshRenderer>();
  string T(Transform q)=>$"[{F(q.localPosition.x)},{F(q.localPosition.y)},{F(q.localPosition.z)},{F(q.localRotation.x)},{F(q.localRotation.y)},{F(q.localRotation.z)},{F(q.localRotation.w)},{F(q.localScale.x)},{F(q.localScale.y)},{F(q.localScale.z)}]";
  sb.Append((first?"":",")+"{\"m\":\""+mf.sharedMesh.name+"\",\"t\":["+T(t)+(m!=t?","+T(m):"")+"]"); first=false; if(mf.sharedMesh.name=="Luz"){ var x=mr.sharedMaterial; x.f.TryGetValue("_Angle",out float an); sb.Append($",\"c\":[{F(x.color.r)},{F(x.color.g)},{F(x.color.b)},{F(x.color.a)}],\"k\":{x.f["_Kind"]},\"a\":{F(an)}"); } sb.Append("}"); } }
