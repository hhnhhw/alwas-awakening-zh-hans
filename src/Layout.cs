// Unity に依存しない部分（BDF・文字の配置・訳文の差し替え）。ゲームの外でも試験できるように分けてある。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace AlwasAwakeningZH
{
    public struct Cell { public char C; public int Col; public bool Colored; public uint Rgba; }
    public class Line { public List<Cell> Cells = new List<Cell>(); public int Cols; }

    public static class Layout
    {
        // CJK 文字または全角記号を含む文字列は簡体ピクセル字形で描き、英数だけならゲームのフォントを使う。
        public static bool IsJa(string s)
        {
            if (s == null) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= 0x3000 && c <= 0x30FF || c >= 0x4E00 && c <= 0x9FFF || c >= 0xFF01 && c <= 0xFF5E) return true;
            }
            return false;
        }

        // 行頭に置かない文字。1 文字ずつ表示される途中でも行が動かないよう、前の行の右にはみ出させる。
        const string NoStart = "、。，．！？…・ー〜）」』】ぁぃぅぇぉっゃゅょァィゥェォッャュョ!?,.)'";

        // cols：1 行に入るマス数（0 以下なら折り返さない）
        public static List<Line> Build(string s, int cols, bool rich)
        {
            List<Line> r = new List<Line>();
            Line l = new Line(); r.Add(l);
            bool colored = false; uint rgba = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\r') continue;
                if (c == '\n') { l = new Line(); r.Add(l); continue; }
                if (rich && c == '<')
                {
                    int e = s.IndexOf('>', i);
                    if (e > 0)
                    {
                        string tag = s.Substring(i + 1, e - i - 1);
                        uint v;
                        if (tag == "/color") { colored = false; i = e; continue; }
                        if (tag.StartsWith("color=#") && ParseColor(tag.Substring(7), out v)) { colored = true; rgba = v; i = e; continue; }
                    }
                }
                if (cols > 0 && l.Cols >= cols && NoStart.IndexOf(c) < 0)
                {
                    l = new Line(); r.Add(l);
                    if (c == ' ' || c == '\u3000') continue;
                }
                Cell x; x.C = c; x.Col = l.Cols; x.Colored = colored; x.Rgba = rgba;
                l.Cells.Add(x); l.Cols++;
            }
            return r;
        }

        static bool ParseColor(string h, out uint v)
        {
            v = 0;
            if (h.Length != 6 && h.Length != 8) return false;
            if (!uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
            if (h.Length == 6) v = v << 8 | 0xFF;
            return true;
        }

        // BDF の 1 文字 = 8 行。上の行から、左端が最上位ビット。
        public static Dictionary<char, byte[]> ReadBdf(string path)
        {
            Dictionary<char, byte[]> r = new Dictionary<char, byte[]>();
            int enc = -1, h = 0, x = 0, y = 0, row = -1; byte[] g = null;
            foreach (string l in File.ReadAllLines(path))
            {
                if (row >= 0)
                {
                    if (l.StartsWith("ENDCHAR")) { if (enc > 0 && enc < 0x10000) r[(char)enc] = g; row = -1; continue; }
                    int t = 7 - (y + h) + row;          // ベースラインの上に 7 行、下に 1 行
                    if (t >= 0 && t < 8) g[t] |= (byte)(Convert.ToInt32(l.Trim().Substring(0, 2), 16) >> x);
                    row++;
                }
                else if (l.StartsWith("ENCODING ")) enc = int.Parse(l.Substring(9), CultureInfo.InvariantCulture);
                else if (l.StartsWith("BBX "))
                {
                    string[] a = l.Split(' ');
                    h = int.Parse(a[2]); x = int.Parse(a[3]); y = int.Parse(a[4]);
                }
                else if (l.StartsWith("BITMAP")) { row = 0; g = new byte[8]; }
            }
            return r;
        }

        // zh-Hans.txt：「键名=译文」。# 开头的注释与空行会跳过。
        public static Dictionary<string, string> ReadText(string path)
        {
            Dictionary<string, string> r = new Dictionary<string, string>();
            foreach (string l in File.ReadAllLines(path, Encoding.UTF8))
            {
                int p = l.IndexOf('=');
                if (p <= 0 || l[0] == '#') continue;
                r[l.Substring(0, p).Trim()] = l.Substring(p + 1);
            }
            return r;
        }

        // 游戏英语文本表仅替换已翻译的行；保持行数、顺序和行尾回车不变。
        public static string Translate(string csv, Dictionary<string, string> ja)
        {
            string[] a = csv.Split('\n');
            for (int i = 0; i < a.Length; i++)
            {
                int p = a[i].IndexOf(','); string v;
                if (p > 0 && ja.TryGetValue(a[i].Substring(0, p).Trim('\uFEFF', ' '), out v))
                    a[i] = a[i].Substring(0, p + 1) + v + (a[i].EndsWith("\r") ? "\r" : "");
            }
            return string.Join("\n", a);
        }

        // スタッフロールの色つきの見出しだけを訳す（人名はそのまま）。英語の表の credits_* と同じ文面のものを引く。
        public static string Credits(string roll, string csv, Dictionary<string, string> ja, List<string> missing)
        {
            Dictionary<string, string> m = new Dictionary<string, string>();
            foreach (string l in csv.Split('\n'))
            {
                int p = l.IndexOf(','); string v;
                if (p <= 0) continue;
                string k = l.Substring(0, p).Trim('\uFEFF', ' ');
                if (k.StartsWith("credits_") && ja.TryGetValue(k, out v)) m[Norm(l.Substring(p + 1))] = v;
            }
            return Regex.Replace(roll, "(<color=[^>]*>)([^<]*)(</color>)", delegate(Match x)
            {
                string v;
                if (m.TryGetValue(Norm(x.Groups[2].Value), out v)) return x.Groups[1].Value + v + x.Groups[3].Value;
                missing.Add(x.Groups[2].Value);
                return x.Value;
            });
        }

        static string Norm(string s) { return Regex.Replace(s, @"\s+", " ").Trim().ToLowerInvariant(); }
    }
}
