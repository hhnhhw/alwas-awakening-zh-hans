// Alwa's Awakening 简体中文补丁：添加简体中文语言选项，并替换已汉化文本与像素字形。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace AlwasAwakeningZH
{
    public static class Entry
    {
        static bool ready;

        public static void Init(string dir)
        {
            Core.Dir = dir;
            try { File.Delete(Path.Combine(dir, "log.txt")); } catch { }
            try
            {
                Core.Load();
                Atlas.Make(Path.Combine(dir, "misaki_gothic_2nd.bdf"));
                KeyValuePair<Type, string>[] a =
                {
                    P(typeof(Text), "OnPopulateMesh"), P(typeof(Text), "get_mainTexture"),
                    P(typeof(SettingsSave), "LoadSettings"), P(typeof(SettingsSave), "SaveSettings"),
                    P(typeof(MainMenuScript), "Start"), P(typeof(MainMenuScript), "ManageAudioValues"),
                    P(typeof(CreditRoll), "Start"), P(typeof(FadeManager), "Start"),
                };
                string[] to = { "Populate", "MainTexture", "LoadSettings", "SaveSettings", "MenuStart", "MenuAudio", "CreditStart", "FadeStart" };
                foreach (KeyValuePair<Type, string> p in a) Hook.Check(Hook.Find(p.Key, p.Value));     // 全部使えると分かってから書き換える
                for (int i = 0; i < a.Length; i++)
                    Hook.Install(Hook.Find(a[i].Key, a[i].Value), Hook.Find(typeof(Mine), to[i]), Hook.Find(typeof(Original), to[i]));
                ready = true;
                Core.Log("ready");
            }
            catch (Exception e) { Core.Log("Init: " + e); }
        }

        static KeyValuePair<Type, string> P(Type t, string n) { return new KeyValuePair<Type, string>(t, n); }

        // TextAsset.text の結果を受け取り、差し替えるときだけ文字列を返す（version.dll から呼ばれる）
        public static string Filter(TextAsset a, string s)
        {
            if (!ready || a.name != "Export_English") return null;
            return Core.Table(s);
        }
    }

    internal static class Core
    {
        internal const int Value = 8;           // 自定义简体中文选项。游戏原生语言为 0〜7
        internal static string Dir;
        internal static bool ZH = true;         // 是否启用简体中文；首次启动默认开启
        internal static Dictionary<string, string> Ja;
        internal static string English;
        static string table;
        static bool saved;

        static string File_ { get { return Path.Combine(Dir, "language.txt"); } }

        internal static void Load()
        {
            Ja = Layout.ReadText(Path.Combine(Dir, "zh-Hans.txt"));
            try { ZH = File.ReadAllText(File_).Trim() != "off"; } catch { }
            saved = ZH;
        }

        internal static void Save()
        {
            if (saved == ZH) return;
            saved = ZH;
            try { File.WriteAllText(File_, ZH ? "zh-Hans" : "off"); } catch (Exception e) { Log("language.txt: " + e.Message); }
        }

        internal static string Table(string csv)
        {
            if (!ZH) return null;
            if (table == null || !string.Equals(English, csv)) { table = Layout.Translate(csv, Ja); English = csv; }
            return table;
        }

        internal static string Get(string id, string def) { string v; return Ja.TryGetValue(id, out v) && v != "" ? v : def; }

        static int logs;
        internal static void Log(string s)
        {
            if (logs++ > 200) return;
            try { File.AppendAllText(Path.Combine(Dir, "log.txt"), DateTime.Now.ToString("HH:mm:ss ") + s + "\r\n", new UTF8Encoding(false)); }
            catch { }
        }
    }

    // 「元の処理」を呼ぶための入れ物。Hook.Install が先頭を元の処理へのジャンプに書き換える。
    internal static class Original
    {
        [MethodImpl(MethodImplOptions.NoInlining)] public static void Populate(Text t, VertexHelper v) { throw new InvalidOperationException("Populate"); }
        [MethodImpl(MethodImplOptions.NoInlining)] public static Texture MainTexture(Text t) { throw new InvalidOperationException("MainTexture"); }
        [MethodImpl(MethodImplOptions.NoInlining)] public static void LoadSettings(SettingsSave s) { throw new InvalidOperationException("LoadSettings"); }
        [MethodImpl(MethodImplOptions.NoInlining)] public static void SaveSettings(SettingsSave s) { throw new InvalidOperationException("SaveSettings"); }
        [MethodImpl(MethodImplOptions.NoInlining)] public static void MenuStart(MainMenuScript m) { throw new InvalidOperationException("MenuStart"); }
        [MethodImpl(MethodImplOptions.NoInlining)] public static void MenuAudio(MainMenuScript m) { throw new InvalidOperationException("MenuAudio"); }
        [MethodImpl(MethodImplOptions.NoInlining)] public static void CreditStart(CreditRoll c) { throw new InvalidOperationException("CreditStart"); }
        [MethodImpl(MethodImplOptions.NoInlining)] public static void FadeStart(FadeManager f) { throw new InvalidOperationException("FadeStart"); }
    }

    internal static class Mine
    {
        static readonly Dictionary<int, bool> drawn = new Dictionary<int, bool>();      // 缓存使用简体像素字体的 UI 文本部件
        static MainMenuScript menu;
        static bool failed;

        // ---- 文字の描画 ----

        static bool Ours(Text t) { return !failed && Layout.IsJa(t.text); }

        public static Texture MainTexture(Text t)
        {
            return Ours(t) ? Atlas.Tex : Original.MainTexture(t);
        }

        public static void Populate(Text t, VertexHelper v)
        {
            int id = t.GetInstanceID();
            if (Ours(t) && t.font != null)
            {
                try
                {
                    if (!drawn.ContainsKey(id)) { drawn[id] = true; SetTexture(t, Atlas.Tex); }
                    Draw(t, v);
                    return;
                }
                catch (Exception e) { failed = true; Core.Log("Draw: " + e); }
            }
            bool back = drawn.Remove(id);
            Original.Populate(t, v);
            if (back) SetTexture(t, Original.MainTexture(t));
        }

        // 文章だけが変わったときは材質が作り直されないので、貼る画像をここで合わせる
        static void SetTexture(Text t, Texture x)
        {
            CanvasRenderer r = t.canvasRenderer;
            if (r.materialCount > 0) r.SetTexture(x);
        }

        static readonly UIVertex[] quad = new UIVertex[4];

        static void Draw(Text t, VertexHelper v)
        {
            v.Clear();
            Rect rc = t.rectTransform.rect;
            float dot = t.fontSize / 16f, cell = dot * 8f;                      // 元のフォントは 16 で 1 ドット = 1
            float pitch = dot * 10.65625f, step = pitch * t.lineSpacing;         // 元のフォントの行送り
            int cols = t.horizontalOverflow == HorizontalWrapMode.Wrap ? Math.Max(1, (int)(rc.width / cell + 0.01f)) : 0;
            List<Line> ls = Layout.Build(t.text, cols, t.supportRichText);
            float h = pitch + step * (ls.Count - 1);
            int an = (int)t.alignment, ax = an % 3, ay = an / 3;
            float top = ay == 0 ? rc.yMax : ay == 1 ? rc.center.y + h / 2 : rc.yMin + h;
            Canvas cv = t.canvas;
            bool snap = cv != null && cv.renderMode != RenderMode.WorldSpace;
            Camera cam = snap && cv.renderMode == RenderMode.ScreenSpaceCamera ? cv.worldCamera : null;     // スタッフロールだけカメラ経由
            Transform tr = t.rectTransform;
            Color32 bc = t.color;
            for (int i = 0; i < 4; i++) quad[i] = UIVertex.simpleVert;
            for (int n = 0; n < ls.Count; n++)
            {
                Line l = ls[n];
                if (l.Cells.Count == 0) continue;
                int wcols = cols > 0 ? Math.Min(l.Cols, cols) : l.Cols;         // はみ出した句読点は幅に数えない
                float w = wcols * cell;
                float x0 = ax == 0 ? rc.xMin : ax == 1 ? rc.center.x - w / 2 : rc.xMax - w;
                float y0 = top - pitch - step * n - dot;                        // マスの下端（ベースラインの 1 ドット下）
                if (snap)
                {
                    Vector3 p = tr.TransformPoint(new Vector3(x0, y0, 0));
                    if (cam != null) p = cam.WorldToScreenPoint(p);
                    p.x = Mathf.Floor(p.x + 0.5f); p.y = Mathf.Floor(p.y + 0.5f);
                    if (cam != null) p = cam.ScreenToWorldPoint(p);
                    p = tr.InverseTransformPoint(p);
                    x0 = p.x; y0 = p.y;
                }
                foreach (Cell c in l.Cells)
                {
                    if (c.C == ' ' || c.C == '\u3000') continue;
                    float u0, v0; Atlas.Uv(c.C, out u0, out v0);
                    float u1 = u0 + 8f / Atlas.W, v1 = v0 + 8f / Atlas.H, x = x0 + c.Col * cell;
                    Color32 k = bc;
                    if (c.Colored) k = new Color32((byte)(c.Rgba >> 24), (byte)(c.Rgba >> 16), (byte)(c.Rgba >> 8), (byte)((c.Rgba & 255) * bc.a / 255));
                    Set(0, x, y0, u0, v0, k); Set(1, x, y0 + cell, u0, v1, k);
                    Set(2, x + cell, y0 + cell, u1, v1, k); Set(3, x + cell, y0, u1, v0, k);
                    v.AddUIVertexQuad(quad);
                }
            }
        }

        static void Set(int i, float x, float y, float u, float v, Color32 c)
        {
            quad[i].position = new Vector3(x, y, 0); quad[i].uv0 = new Vector2(u, v); quad[i].color = c;
        }

        // ---- 言語の選択 ----

        const BindingFlags Pv = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo fOptions = F("optionsInt"), fDelay = F("inputDelay"), fAxis = F("horizontalId"),
            fPlayer = F("rewiredPlayer"), fLabels = F("translationsInScene"), fSfx = F("sfxValueUsed");
        static readonly MethodInfo mFonts = typeof(MainMenuScript).GetMethod("ChangeCustomFonts", Pv);

        static FieldInfo F(string n) { return typeof(MainMenuScript).GetField(n, Pv); }

        // settings.dat 保持英语（0）；中文开关记在独立文件中，移除补丁即可回到英语。
        public static void LoadSettings(SettingsSave s)
        {
            Original.LoadSettings(s);
            if (Core.ZH) s.languageInt = 0;
        }

        public static void SaveSettings(SettingsSave s)
        {
            if (Core.ZH && menu != null && menu.languageValue != Core.Value) Core.ZH = false;      // 「初期設定に戻す」で英語になったとき
            Original.SaveSettings(s);
            Core.Save();
        }

        static void Show(MainMenuScript m)
        {
            m.languageValue = Core.Value;
            m.languageText.text = Core.Get("language_name", "简体中文");
        }

        public static void MenuStart(MainMenuScript m)
        {
            Original.MenuStart(m);
            menu = m;
            if (Core.ZH) Show(m);
        }

        // 原版 ENGLISH の隣に簡体中文を追加。他の言語切替はゲームに任せる。
        public static void MenuAudio(MainMenuScript m)
        {
            try
            {
                if ((int)fOptions.GetValue(m) == 1 && (float)fDelay.GetValue(m) >= 0.2f)
                {
                    float a = ((Rewired.Player)fPlayer.GetValue(m)).GetAxisRaw((int)fAxis.GetValue(m));
                    if (a > 0 && !Core.ZH && m.languageValue == 0 || a < 0 && !Core.ZH && m.languageValue == 1) Enter(m);
                    else if (a != 0 && Core.ZH) { Core.ZH = false; m.languageValue = a > 0 ? 0 : 1; }
                }
            }
            catch (Exception e) { Core.Log("MenuAudio: " + e); }
            Original.MenuAudio(m);
        }

        static void Enter(MainMenuScript m)
        {
            Core.ZH = true;
            Show(m);
            SettingsSave.settSave.languageInt = 0;
            fDelay.SetValue(m, 0f);
            SoundEffectManager.sndMng.PlaySound(m.menuNavBleep, (float)fSfx.GetValue(m));
            foreach (LabelLocalization l in (LabelLocalization[])fLabels.GetValue(m)) l.CustomStart();
            mFonts.Invoke(m, null);
            SettingsSave.settSave.SaveSettings();
        }

        // ---- スタッフロールと隠し部屋の落書き ----

        public static void CreditStart(CreditRoll c)
        {
            Original.CreditStart(c);
            if (!Core.ZH) return;
            try
            {
                string t = ((TextAsset)Resources.Load("Export_English")).text;      // Core.English に英語の表が入る
                List<string> miss = new List<string>();
                if (t != null) c.englishText.text = Layout.Credits(c.englishText.text, Core.English, Core.Ja, miss);
                if (miss.Count > 0) Core.Log("credits: " + string.Join(" / ", miss.ToArray()));
            }
            catch (Exception e) { Core.Log("CreditStart: " + e); }
        }

        static Texture2D board;

        public static void FadeStart(FadeManager f)
        {
            Original.FadeStart(f);
            if (!Core.ZH) return;
            try
            {
                string s = Core.Get("secret_graffiti", null);
                if (s == null) return;
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(SpriteRenderer)))
                {
                    SpriteRenderer r = (SpriteRenderer)o; Sprite p = r.sprite;
                    if (p == null || p.texture == null || p.texture.name != "Testers") continue;
                    if (board == null) board = Atlas.Board(s, p.texture.width, p.texture.height);
                    Rect rc = p.rect; Vector2 pv = p.pivot;
                    r.sprite = Sprite.Create(board, rc, new Vector2(pv.x / rc.width, pv.y / rc.height), p.pixelsPerUnit);
                }
            }
            catch (Exception e) { Core.Log("FadeStart: " + e); }
        }
    }

    // 美咲ゴシック第2と简体补充字形、游戏原字体拉丁字母组成的 8x8 像素字形图集
    internal static class Atlas
    {
        internal const int W = 1024, H = 512;
        internal static Texture2D Tex;
        static Dictionary<char, byte[]> glyphs;
        static readonly Dictionary<char, int> index = new Dictionary<char, int>();

        internal static void Make(string bdf)
        {
            glyphs = Layout.ReadBdf(bdf);
            foreach (KeyValuePair<char, byte[]> g in Layout.ReadBdf(Path.Combine(Path.GetDirectoryName(bdf), "zh-Hans-extra.bdf")))
                if (!glyphs.ContainsKey(g.Key)) glyphs[g.Key] = g.Value;
            string how;
            try { how = "game font, " + Capture() + " letters"; }
            catch (Exception e)
            {
                how = "misaki (" + e.Message + ")";
                for (char c = '!'; c <= '~'; c++) { byte[] g; if (glyphs.TryGetValue((char)(c + 0xFEE0), out g)) glyphs[c] = g; }
            }
            Color32[] px = new Color32[W * H];
            Color32 on = new Color32(255, 255, 255, 255), off = new Color32(255, 255, 255, 0);
            for (int i = 0; i < px.Length; i++) px[i] = off;
            int n = 0;
            foreach (KeyValuePair<char, byte[]> g in glyphs)
            {
                if (n >= W * H / 64) break;
                Stamp(px, W, H, n % (W / 8) * 8, n / (W / 8) * 8, g.Value, on);
                index[g.Key] = n++;
            }
            Tex = New(px, W, H);
            Core.Log("font: " + n + " cells incl. Simplified Chinese glyphs, latin = " + how);
        }

        static Texture2D New(Color32[] px, int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave; t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px); t.Apply(false, false);
            return t;
        }

        static void Stamp(Color32[] px, int w, int h, int x, int y, byte[] g, Color32 c)     // y は下から
        {
            for (int r = 0; r < 8; r++) for (int b = 0; b < 8; b++)
                if ((g[r] & 0x80 >> b) != 0 && x + b < w && y + 7 - r >= 0 && y + 7 - r < h) px[(y + 7 - r) * w + x + b] = c;
        }

        internal static void Uv(char c, out float u, out float v)
        {
            int i;
            if (!index.TryGetValue(c, out i) && !index.TryGetValue('〓', out i)) i = 0;
            u = i % (W / 8) * 8f / W; v = i / (W / 8) * 8f / H;
        }

        // 隠し部屋の壁の落書き（黒一色）
        internal static Texture2D Board(string s, int w, int h)
        {
            Color32[] px = new Color32[w * h];
            string[] a = s.Split('*');
            int pitch = Math.Min(18, (h - 8) / a.Length), y = h - 13;
            foreach (string l in a)
            {
                for (int i = 0; i < l.Length; i++) { byte[] g; if (glyphs.TryGetValue(l[i], out g)) Stamp(px, w, h, 4 + i * 9, y, g, new Color32(0, 0, 0, 255)); }
                y -= pitch;
            }
            return New(px, w, h);
        }

        // ゲームのフォントの英数字を、実行中の画面から 1 ドット単位で写し取る
        static int Capture()
        {
            Font f = (Font)Resources.Load("AlwasAwakening1");
            if (f == null) throw new Exception("no font");
            StringBuilder sb = new StringBuilder();
            for (int c = 0x21; c < 0x100; c++) if ((c < 0x7F || c > 0xA0) && f.HasCharacter((char)c)) sb.Append((char)c);
            string s = sb.ToString();
            f.RequestCharactersInTexture(s, 16, FontStyle.Normal);
            Texture t = f.material.mainTexture;
            int w = t.width, h = t.height;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear), old = RenderTexture.active;
            Texture2D r = new Texture2D(w, h, TextureFormat.ARGB32, false);
            Color32[] px;
            try { Graphics.Blit(t, rt); RenderTexture.active = rt; r.ReadPixels(new Rect(0, 0, w, h), 0, 0); px = r.GetPixels32(); }
            finally { RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(r); }
            byte[] l = Glyph(f, 'L', px, w, h, false);
            bool flip = l == null || !IsL(l);
            if (flip && ((l = Glyph(f, 'L', px, w, h, true)) == null || !IsL(l))) throw new Exception("cannot read the game font " + w + "x" + h);
            Dictionary<char, byte[]> got = new Dictionary<char, byte[]>();
            foreach (char c in s) { byte[] g = Glyph(f, c, px, w, h, flip); if (g != null) got[c] = g; }
            if (got.Count < 80) throw new Exception("only " + got.Count + " letters");
            foreach (KeyValuePair<char, byte[]> g in got) glyphs[g.Key] = g.Value;
            return got.Count;
        }

        static int Bits(byte b) { int n = 0; while (b != 0) { n += b & 1; b >>= 1; } return n; }

        // L らしい形か：いちばん下の行が横棒で、上の行より長い
        static bool IsL(byte[] g)
        {
            int a = 0, b = 7;
            while (a < 7 && g[a] == 0) a++;
            while (b > 0 && g[b] == 0) b--;
            return b - a >= 3 && Bits(g[b]) >= 3 && Bits(g[b]) > Bits(g[a]);
        }

        static byte[] Glyph(Font f, char c, Color32[] px, int w, int h, bool flip)
        {
            CharacterInfo ci;
            if (!f.GetCharacterInfo(c, out ci, 16, FontStyle.Normal)) return null;
            int gw = ci.maxX - ci.minX, gh = ci.maxY - ci.minY; bool any = false;
            if (gw <= 0 || gh <= 0) return null;
            byte[] g = new byte[8];
            Vector2 o = ci.uvBottomLeft, ux = ci.uvBottomRight - o, uy = ci.uvTopLeft - o;
            for (int y = 0; y < gh; y++) for (int x = 0; x < gw; x++)
            {
                Vector2 p = o + ux * ((x + 0.5f) / gw) + uy * ((y + 0.5f) / gh);
                int tx = (int)(p.x * w), ty = (int)(p.y * h);
                if (flip) ty = h - 1 - ty;
                if (tx < 0 || ty < 0 || tx >= w || ty >= h || px[ty * w + tx].a < 128) continue;
                int row = 6 - (ci.minY + y), col = ci.minX + x;                 // 行 6 がベースラインのすぐ上
                if (row < 0 || row > 7 || col < 0 || col > 7) continue;
                g[row] |= (byte)(0x80 >> col); any = true;
            }
            return any ? g : null;
        }
    }
}
