using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Runtime.Serialization; using System.Text;
using UnityEngine; using UnityEngine.UI; using AlwasAwakeningZH;
public static unsafe class Test {
 const BindingFlags A=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 static int ids=100; static Color32[] atlas; static float axis; static string dir=Environment.CurrentDirectory;
 static int bad;
 static void P(string s){ Console.WriteLine(s); Console.Out.Flush(); }
 static void Eq(object a,object b,string w){ bool ok=Equals(a,b); if(!ok) bad++; P((ok?"ok   ":"NG   ")+w+(ok?"":"  got="+a+" want="+b)); }
 // ---- 偽のエンジン ----
 public static object New(Type t){ object o=FormatterServices.GetUninitializedObject(t); Init(o); return o; }
 static void Init(object o){ if(o is UnityEngine.Object){ typeof(UnityEngine.Object).GetField("m_CachedPtr",A).SetValue(o,(IntPtr)1); typeof(UnityEngine.Object).GetField("m_InstanceID",A).SetValue(o,ids++);} }
 static void Set(object o,string f,object v){ Type t=o.GetType(); FieldInfo i=null; while(t!=null&&(i=t.GetField(f,A|BindingFlags.DeclaredOnly))==null) t=t.BaseType; if(i==null) throw new Exception("field "+f); i.SetValue(o,v); }
 static object Get(object o,string f){ Type t=o.GetType(); FieldInfo i=null; while(t!=null&&(i=t.GetField(f,A|BindingFlags.DeclaredOnly))==null) t=t.BaseType; if(i==null) throw new Exception("field "+f); return i.GetValue(o); }
 static void J(Type t,string n,string to,params Type[] ps){ MethodInfo m=n=="GetPixels32"||ps.Length>0?t.GetMethod(n,A,null,ps,null):t.GetMethod(n,A); if(m==null) throw new Exception("no "+t+"."+n);
  Hook.Jump((byte*)m.MethodHandle.GetFunctionPointer(),(byte*)typeof(Fake).GetMethod(to).MethodHandle.GetFunctionPointer()); }
 public static Dictionary<object,string> names=new Dictionary<object,string>();
 public static Dictionary<string,UnityEngine.Object> res=new Dictionary<string,UnityEngine.Object>();
 public static Dictionary<char,string[]> fi=new Dictionary<char,string[]>(); static byte[] raw;
 public static Texture last; public static int sets; public static float sc=1.5f, ox=100.3f, oy=200.7f; public static Rect rect;
 public static class Fake {
  public static string name(UnityEngine.Object o){ string s; return names.TryGetValue(o,out s)?s:"?"; }
  public static UnityEngine.Object load(string p,Type t){ UnityEngine.Object o; if(!res.TryGetValue(p,out o)){ o=(UnityEngine.Object)New(p.StartsWith("Export_")?typeof(TextAsset):typeof(Font)); names[o]=p; res[p]=o; } return o; }
  public static void n0(object a){} public static void n1(object a,object b){} public static void ni(object a,int b){} public static void n2(object a,object b,float c){}
  public static void create(Texture2D m,int w,int h,TextureFormat f,bool mm,bool l,IntPtr p){ Init(m); names[m]=w+"x"+h; }
  public static void pixels(Texture2D m,Color32[] c,int mip){ if(c.Length==1024*512) atlas=c; else board=c; }
  public static void apply(Texture2D m,bool a,bool b){}
  public static bool has(Font f,char c){ return fi.ContainsKey(c); }
  public static void req(Font f,string s,int z,FontStyle y){}
  public static Material mat(Font f){ return fmat; } public static Texture mtex(Material m){ return ftex; }
  public static int w(Texture t){ return t==ftex?256:1024; } public static int h(Texture t){ return t==ftex?256:512; }
  public static RenderTexture tmp(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite r){ return (RenderTexture)New(typeof(RenderTexture)); }
  public static RenderTexture act(){ return null; }
  public static void blit(Texture a,RenderTexture b){} public static void read(Texture2D t,Rect r,int x,int y){}
  public static Color32[] get(Texture2D t){ Color32[] c=new Color32[65536]; for(int i=0;i<65536;i++) c[i]=new Color32(0,0,0,raw[i]); return c; }
  public static bool ci(Font f,char c,out CharacterInfo o,int z,FontStyle y){ o=new CharacterInfo(); string[] a; if(!fi.TryGetValue(c,out a)) return false; Func<int,float> g=delegate(int i){return float.Parse(a[i],System.Globalization.CultureInfo.InvariantCulture);};
   o.minX=(int)g(1);o.maxX=(int)g(2);o.minY=(int)g(3);o.maxY=(int)g(4); o.uv=new Rect(g(5),g(6),g(7),g(8)); o.flipped=a[9]=="1"; return true; }
  public static string data(){ return dir; }
  public static float axis_(object p,int i){ return axis; }
  public static void rect_(RectTransform r,out Rect v){ v=rect; }
  public static RenderMode mode(Canvas c){ return RenderMode.ScreenSpaceOverlay; }
  public static int mc(CanvasRenderer r){ return 1; } public static void st(CanvasRenderer r,Texture t){ last=t; sets++; }
  public static void tp(Transform s,ref Vector3 p,out Vector3 v){ v=new Vector3(p.x*sc+ox,p.y*sc+oy,0); }
  public static void itp(Transform s,ref Vector3 p,out Vector3 v){ v=new Vector3((p.x-ox)/sc,(p.y-oy)/sc,0); }
  public static void n1c(Graphic g,Color c){}
  public static bool act2(object o){ return false; }
 }
 static Material fmat; static Texture2D ftex; static Color32[] board;
 public static void Setup(){
  foreach(string l in File.ReadAllLines("font.txt")){ string[] a=l.Split(' '); fi[(char)int.Parse(a[0])]=a; } raw=File.ReadAllBytes("font.raw");
  fmat=(Material)New(typeof(Material)); ftex=(Texture2D)New(typeof(Texture2D));
  Type O=typeof(UnityEngine.Object),T=typeof(Texture2D);
  J(O,"get_name","name"); J(O,"set_hideFlags","ni"); J(O,"DontDestroyOnLoad","n0"); J(O,"DestroyImmediate","n0",O);
  J(typeof(Resources),"Load","load",typeof(string),typeof(Type));
  J(T,"Internal_Create","create"); J(T,"SetAllPixels32","pixels"); J(T,"Apply","apply",typeof(bool),typeof(bool)); J(T,"ReadPixels","read",typeof(Rect),typeof(int),typeof(int)); J(T,"GetPixels32","get",Type.EmptyTypes);
  J(typeof(Texture),"set_filterMode","ni"); J(typeof(Texture),"set_wrapMode","ni"); J(typeof(Texture),"get_width","w"); J(typeof(Texture),"get_height","h");
  J(typeof(Font),"HasCharacter","has"); J(typeof(Font),"RequestCharactersInTexture","req",typeof(string),typeof(int),typeof(FontStyle)); J(typeof(Font),"get_material","mat"); J(typeof(Material),"get_mainTexture","mtex");
  J(typeof(Font),"GetCharacterInfo","ci",typeof(char),typeof(CharacterInfo).MakeByRefType(),typeof(int),typeof(FontStyle));
  J(typeof(RenderTexture),"GetTemporary","tmp",typeof(int),typeof(int),typeof(int),typeof(RenderTextureFormat),typeof(RenderTextureReadWrite)); J(typeof(RenderTexture),"get_active","act"); J(typeof(RenderTexture),"set_active","n0"); J(typeof(RenderTexture),"ReleaseTemporary","n0");
  J(typeof(Graphics),"Blit","blit",typeof(Texture),typeof(RenderTexture));
  J(typeof(Application),"get_persistentDataPath","data"); J(typeof(Rewired.Player),"GetAxisRaw","axis_",typeof(int));
  J(typeof(RectTransform),"INTERNAL_get_rect","rect_"); J(typeof(Canvas),"get_renderMode","mode"); J(typeof(CanvasRenderer),"get_materialCount","mc"); J(typeof(CanvasRenderer),"SetTexture","st");
  J(typeof(Transform),"INTERNAL_CALL_TransformPoint","tp"); J(typeof(Transform),"INTERNAL_CALL_InverseTransformPoint","itp");
  J(typeof(Behaviour),"get_isActiveAndEnabled","act2"); J(typeof(SoundEffectManager),"PlaySound","n2"); J(typeof(MusicManager),"AdjustVolume","ni"); J(typeof(MusicManager),"VolumeAdjustmentMenu","n0"); J(typeof(Debug),"Log","n0",typeof(object));
 }

 // ---- 試験 ----
 static byte[] img; static int IW=1200,IH=720;
 static Text NewText(string str,int anchor,int wrap,bool rich){ Text t=(Text)New(typeof(Text)); FontData d=new FontData(); d.font=(Font)Resources.Load("AlwasAwakening1"); d.fontSize=32; d.alignment=(TextAnchor)anchor; d.horizontalOverflow=(HorizontalWrapMode)wrap; d.richText=rich; d.lineSpacing=1;
  Set(t,"m_FontData",d); Set(t,"m_Text",str); Set(t,"m_Color",Color.white); Set(t,"m_RectTransform",New(typeof(RectTransform))); Set(t,"m_CanvasRender",New(typeof(CanvasRenderer))); Set(t,"m_Canvas",New(typeof(Canvas))); return t; }
 static VertexHelper Draw(Text t){ VertexHelper v=new VertexHelper(); typeof(Text).GetMethod("OnPopulateMesh",A,null,new Type[]{typeof(VertexHelper)},null).Invoke(t,new object[]{v}); return v; }
 static void Raster(VertexHelper v){ List<Vector3> p=(List<Vector3>)Get(v,"m_Positions"); List<Vector2> u=(List<Vector2>)Get(v,"m_Uv0S"); List<Color32> c=(List<Color32>)Get(v,"m_Colors"); int frac=0;
  for(int q=0;q<p.Count;q+=4){ float x0=p[q].x*sc+ox,y0=p[q].y*sc+oy,x1=p[q+2].x*sc+ox,y1=p[q+2].y*sc+oy;
   if(Math.Abs(x0-Math.Round(x0))>.01||Math.Abs(y0-Math.Round(y0))>.01||Math.Abs(x1-Math.Round(x1))>.01||Math.Abs(y1-Math.Round(y1))>.01) frac++;
   for(int y=(int)Math.Round(y0);y<Math.Round(y1);y++) for(int x=(int)Math.Round(x0);x<Math.Round(x1);x++){ float fx=(x+.5f-x0)/(x1-x0),fy=(y+.5f-y0)/(y1-y0);
    int tx=(int)((u[q].x+(u[q+2].x-u[q].x)*fx)*1024),ty=(int)((u[q].y+(u[q+2].y-u[q].y)*fy)*512); if(atlas[ty*1024+tx].a<128||x<0||y<0||x>=IW||y>=IH) continue; int o=((IH-1-y)*IW+x)*3; img[o]=c[q].r; img[o+1]=c[q].g; img[o+2]=c[q].b; } }
  Eq(frac,0,"quads on whole pixels ("+p.Count/4+")"); }
 static void Save(string f){ using(FileStream s=File.Create(f)){ byte[] h=Encoding.ASCII.GetBytes("P6 "+IW+" "+IH+" 255\n"); s.Write(h,0,h.Length); s.Write(img,0,img.Length);} img=new byte[IW*IH*3]; }
 static string Settings(){ return File.Exists("AlwasAwakeningZH/language.txt")?File.ReadAllText("AlwasAwakeningZH/language.txt"):"none"; }
 static void Fields(object m){ foreach(FieldInfo f in m.GetType().GetFields(A)){ if(f.IsStatic||f.GetValue(m)!=null||f.FieldType.IsValueType) continue; if(typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType)&&!f.FieldType.IsAbstract) f.SetValue(m,f.FieldType==typeof(Text)?NewText("",0,0,false):New(f.FieldType)); else if(f.FieldType.IsArray) f.SetValue(m,Array.CreateInstance(f.FieldType.GetElementType(),0)); } }
 public static void Run(){
  img=new byte[IW*IH*3];
  foreach(string l in File.ReadAllLines("AlwasAwakeningZH/log.txt")) P("log: "+l);
  Eq(File.ReadAllText("AlwasAwakeningZH/log.txt").Contains("ready"),true,"patch installed");
  // 写し取った英字が元のフォントと同じ向きか
  // 文章の差し替え
  string ja=((TextAsset)Resources.Load("Export_English")).text; Eq(ja.Contains("menu_langLang,语言\r\n")||ja.Contains("menu_langLang,"),true,"table"); P(ja.Substring(ja.IndexOf("menu_langLang"),40).Replace("\r","\\r").Replace("\n","\\n"));
  Eq(((TextAsset)Resources.Load("Export_Swedish")).text.Contains("menu_langLang,Language"),true,"other table untouched");
  // 描画
  rect=new Rect(-300,-60,600,120); ox=600;oy=560.4f; Raster(Draw(NewText("ここはどこ？ アルワの王国。\n看板：「Bで戻る」 BAG 123!\nqQjgLR'(5/100)",4,0,true)));
  rect=new Rect(0,-32,200,32); ox=20.3f; oy=420.7f; Raster(Draw(NewText("左上そろえの折り返しは、十二字です。",0,0,true)));
  rect=new Rect(-400,-300,800,300); ox=600; oy=360; Raster(Draw(NewText("<color=#00ff00ff>ゲームデザイン</color>\nÅsa Öberg\n\n<color=#ff0000>赤</color>い石",1,1,true)));
  Eq(last==(Texture)Core("Atlas","Tex"),true,"texture = atlas"); Save("draw.ppm");
  Text tt=NewText("あ",0,1,false); int s0=sets; Draw(tt); Draw(tt); Eq(sets-s0,1,"texture set once"); Eq(tt.mainTexture==(Texture)Core("Atlas","Tex"),true,"mainTexture ja");
  Set(tt,"m_Text","ABC"); Eq(tt.mainTexture==(Texture)ftex,true,"mainTexture en (original)");
  try{ Draw(tt); P("?? original drew"); } catch(TargetInvocationException e){ P("original OnPopulateMesh reached: "+e.InnerException.GetType().Name+" "+e.InnerException.StackTrace.Split('\n')[0].Trim()); }
  // 言語の切り替え
  SettingsSave ss=(SettingsSave)New(typeof(SettingsSave)); SettingsSave.settSave=ss; ss.sfxVolume=7; ss.musicVolume=6;
  SoundEffectManager.sndMng=(SoundEffectManager)New(typeof(SoundEffectManager)); MusicManager.msMng=(MusicManager)New(typeof(MusicManager));
  MainMenuScript m=(MainMenuScript)New(typeof(MainMenuScript)); Fields(m); m.optionArrowValues=new Image[]{(Image)New(typeof(Image)),(Image)New(typeof(Image))}; m.sfxValue=7; m.musicValue=6;
  LabelLocalization ll=(LabelLocalization)New(typeof(LabelLocalization)); Text lt=NewText("",0,0,false); Set(ll,"id","menu_langLang"); Set(ll,"myText",lt); Set(ll,"translateTextByDefault",true); Set(m,"translationsInScene",new LabelLocalization[]{ll}); Set(m,"rewiredPlayer",FormatterServices.GetUninitializedObject(typeof(Rewired.Player)));
  Set(m,"optionsInt",1); m.languageValue=0; Set(ss,"languageInt",0);
  FieldInfo menu=Patch("Mine").GetField("menu",A); menu.SetValue(null,m);
  Patch("Mine").GetMethod("Show",A).Invoke(null,new object[]{m});
  MethodInfo step=typeof(MainMenuScript).GetMethod("ManageAudioValues",A); string seq="";
  foreach(float a in new float[]{0,1,1,1,-1,-1,-1,-1,-1,1,1,-1}){ axis=a; Set(m,"inputDelay",0.5f); step.Invoke(m,null); if(m.languageValue!=8) m.languageText.text="#"+m.languageValue; seq+=(a>0?" →":a<0?" ←":" ・")+m.languageValue+"/"+ss.languageInt+"/"+lt.text.Trim()+"/"+Settings(); }
  P(seq);
  axis=1; Set(m,"inputDelay",0.1f); int lv=m.languageValue; step.Invoke(m,null); Eq(m.languageValue,lv,"no move while delay");
  Eq(ReadLang(),0,"settings.dat language");
  // 終わりまで右へ
  axis=1; for(int i=0;i<12;i++){ Set(m,"inputDelay",0.5f); step.Invoke(m,null);} Eq(m.languageValue,7,"right end = russian"); Eq(ReadLang(),7,"settings.dat russian"); Eq(Settings(),"off","language.txt off");
  axis=-1; for(int i=0;i<7;i++){ Set(m,"inputDelay",0.5f); step.Invoke(m,null);} Eq(m.languageValue,8,"back to Simplified Chinese"); Eq(Settings(),"zh-Hans","language.txt zh-Hans"); Eq(m.languageText.text,"简体中文","label");
  // 初期設定に戻す（ゲームの処理をまねる）
  m.languageValue=0; ss.languageInt=0; ss.SaveSettings(); Eq((bool)Core("Core","ZH"),false,"reset -> english"); Eq(Settings(),"off","reset saved"); Eq(((TextAsset)Resources.Load("Export_English")).text.Contains("menu_langLang,Language"),true,"english table");
  // 読み込み
  Patch("Core").GetField("ZH",A).SetValue(null,true); ss.languageInt=5; m.languageValue=8; typeof(SettingsSave).GetMethod("LoadSettings",A).Invoke(ss,null); Eq(ss.languageInt,0,"load zh-Hans -> 0");
  // スタッフロール
  string csv=(string)Core("Core","English"); List<string> miss=new List<string>(); string roll=File.ReadAllText("credits.txt"); string r=Layout.Credits(roll,csv,(Dictionary<string,string>)Core("Core","Ja"),miss); File.WriteAllText("credits_ja.txt",r); P("credits missing: "+string.Join(" / ",miss.ToArray()));
  Set(ss,"languageInt",0);
  // 落書き
  object bd=Patch("Atlas").GetMethod("Board",A).Invoke(null,new object[]{((Dictionary<string,string>)Core("Core","Ja"))["secret_graffiti"],128,112}); IW=128;IH=112; img=new byte[IW*IH*3]; for(int i=0;i<board.Length;i++){ int o=((111-i/128)*128+i%128)*3; byte b=board[i].a>0?(byte)0:(byte)120; img[o]=img[o+1]=img[o+2]=b; } Save("board.ppm");
  P("NG count: "+bad); if(bad>0) throw new Exception("NG "+bad);
 }
 static int ReadLang(){ using(FileStream f=File.OpenRead("settings.dat")){ object o=new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter().Deserialize(f); return (int)Get(o,"languageInt"); } }
 static Type Patch(string n){ foreach(Assembly a in AppDomain.CurrentDomain.GetAssemblies()){ if(a.GetName().Name=="AlwasAwakeningZH") return a.GetType("AlwasAwakeningZH."+n,true); } throw new Exception("not loaded"); }
 static object Core(string t,string f){ return Patch(t).GetField(f,A).GetValue(null); }
}
