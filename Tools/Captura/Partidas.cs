using System; using System.IO; using System.IO.Compression; using System.Linq; using System.Collections.Generic; using System.Text.Json; using CubyCuby.Core;
public static class S {
 class Data { public Progress progress; public string[] faces; }
 static string Z(byte[] d){ using var m=new MemoryStream(); using(var z=new DeflateStream(m,CompressionLevel.Optimal,true)) z.Write(d,0,d.Length); return Convert.ToBase64String(m.ToArray()); }
 static void Save(Game g,string name,int face,string power,string special){ var p=g.Save; int f0=p.Face; string pw=p.Power, sp=p.Special; int h=p.Hints, t=p.Tutorial; p.Hints=15; p.Tutorial=3; p.Face=face; p.DemoSeen=true;
  int lv=pw.Length>0?g.PowerLevel(pw):0; int at=-1,old=0; if(power!=null){ at=p.Powers.IndexOf(power); if(at<0){p.Powers.Add(power);p.PowerLevels.Add(0);at=p.Powers.Count-1;} old=p.PowerLevels[at]; p.PowerLevels[at]=Math.Max(old,lv); p.Power=power; } if(special!=null) p.Special=special;
  File.WriteAllText("saves/"+name+".json",JsonSerializer.Serialize(new Data{progress=p,faces=g.Faces.Select(f=>f.Health.All(x=>x>=f.Hardness)?"":Z(f.Pack())).ToArray()},new JsonSerializerOptions{IncludeFields=true}));
  Console.WriteLine($"{name}: min {p.Seconds/60:0} sello {g.StampId}+{p.StampLevel} lado {g.BaseSide} copias {g.Upgrade("copias")} fuerza {g.Strength:0.0}/{g.Faces[face].Hardness} aire {p.Air:0} tono {g.Faces[face].Next()?.Index} {g.Faces[face].Next()?.Width}x{g.Faces[face].Next()?.Height}");
  if(at>=0)p.PowerLevels[at]=old; p.Power=pw;p.Special=sp;p.Face=f0;p.Hints=h; p.Tutorial=t; }
 public static void Main(){ string D="/home/claude/cubycuby/Assets/CubyCuby/Resources/Balance/"; Sheet.Load(File.ReadAllText(D+"balance.txt")); Shape.Load(File.ReadAllText(D+"shapes.txt"));
  var want=new List<(string n,int f,int t,string p,string s)>{("a0",0,0,null,null),("a4",0,4,"cruz",""),("a10",0,10,"giro",""),("a13",0,13,"cruz",""),("o8",1,8,"domino",""),("r7",2,7,"pelota",""),("r10",2,10,"rayos",""),("m9",3,9,"rodillo",""),("m11",3,11,"giro",""),("z9",4,9,"rodillo",""),("z11",4,11,"pelota",""),("v7",5,7,"rodillo",""),("v10",5,10,"lluvia",""),("v11",5,11,"giro",""),("n1",6,1,"giro","")};
  var g=new Game(new Progress(),2){Full=true}; var r=new Random(5); int step=0; bool b1=false,b2=false,b3=false,b4=false;
  while(g.Left>0){ var f=g.Faces.First(x=>!x.Done); var t=f.Next(); for(int i=want.Count-1;i>=0;i--) if(want[i].f==f.Index&&want[i].t<=t.Index){ Save(g,want[i].n,f.Index,want[i].p,want[i].s); want.RemoveAt(i);} 
   var m=g.Stamp(out _); var free=new List<int>(); for(int y=t.Y;y<t.Y+t.Height;y++)for(int x=t.X;x<t.X+t.Width;x++) if(f.Health[y*f.Side+x]>0) free.Add(y*f.Side+x);
   int best=-1,bx=0,by=0; for(int i=0;i<8;i++){ int c=free[r.Next(free.Count)],x=c%f.Side+r.Next(-m.Side/2,m.Side/2+1),y=c/f.Side+r.Next(-m.Side/2,m.Side/2+1),n=0; foreach(var(l,b) in g.Places(f,x,y,m.Side)) for(int q=0;q<m.Side;q++)for(int w=0;w<m.Side;w++) if(l+w<f.Side&&b+q<f.Side&&l+w>=0&&b+q>=0&&m.At(w,q)&&f.Health[(b+q)*f.Side+l+w]>0)n++; if(n>best){best=n;bx=x;by=y;} }
   double nd=Math.Max(Sheet.Setting("Reventon.Minimo"),g.Upgrade("reventon"));
   if(!b1&&f.Index==0&&t.Index==12&&t.Progress>=nd-0.004){b1=true;Save(g,"b_a12",0,"cruz","");}
   if(!b2&&f.Index==1&&t.Index==9&&t.Progress>=nd-0.002){b2=true;Save(g,"b_o9",1,"domino","");}
   if(!b3&&f.Index==4&&t.Index==11&&t.Progress>=nd-0.006){b3=true;Save(g,"b_z11",4,"rayos","");}
   if(!b4&&g.StampId=="cuadrado"&&g.Save.StampLevel==2&&g.Save.Air>=g.NextStampCost*.97&&f.Index==0){b4=true; double a=g.Save.Air; g.Save.Air=Math.Max(a,g.NextStampCost); Save(g,"s_circ",0,"cruz",""); g.Save.Air=a;}
   g.Press(f,bx,by); g.Tick(g.LastWait/.8);
   if(++step%40==0){ double bv=0;string pk=""; foreach(var id in new[]{""}.Concat(g.Save.Specials)){ g.Equip(id); double v=g.Stamp(out _).Count/Math.Ceiling(f.Hardness/g.Strength-1e-9)/g.Wait; if(v>bv){bv=v;pk=id;} } g.Equip(pk);} 
   while(true){ var o=new List<(double,Func<bool>)>{(g.StampLevelCost,g.BuyStampLevel),(g.NextStampCost,g.BuyNextStamp)}; double need=g.Faces[Math.Min(f.Index+1,6)].Hardness; foreach(var id in Sheet.Rows("Mejoras")) if(id!="fuerza"||g.Strength<need) o.Add((g.UpgradeCost(id),()=>g.BuyUpgrade(id))); if(g.Save.Power.Length>0)o.Add((g.PowerCost(g.Save.Power),()=>g.BuyPower(g.Save.Power))); var z=o.Where(x=>x.Item1>=0).OrderBy(x=>x.Item1).ToList(); if(z.Count==0||!z[0].Item2()) break; } }
 }}
