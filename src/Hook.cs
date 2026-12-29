// ゲームのメソッドの先頭を書き換えて、こちらのメソッドへ飛ばす（メモリの中だけ。ファイルは変えない）。
using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AlwasAwakeningZH
{
    public static unsafe class Hook
    {
        [DllImport("kernel32")] static extern bool VirtualProtect(IntPtr p, UIntPtr n, uint prot, out uint old);
        [DllImport("kernel32")] static extern IntPtr VirtualAlloc(IntPtr p, UIntPtr n, uint type, uint prot);
        [DllImport("kernel32")] static extern bool FlushInstructionCache(IntPtr proc, IntPtr p, UIntPtr n);

        const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static MethodInfo Find(Type t, string name)
        {
            MethodInfo m = t.GetMethod(name, All);
            if (m == null) throw new Exception(t.Name + "." + name + " not found");
            return m;
        }

        // 检查所有目标方法的可跳转前导指令；任何一个不兼容都在修改前终止。
#if X86
        const int JumpSize = 5;
#else
        const int JumpSize = 12;
#endif
        public static int Check(MethodInfo from) { return Prolog((byte*)from.MethodHandle.GetFunctionPointer(), JumpSize); }

        // from を to へ。original には「元の処理」を呼ぶための空のメソッドを渡す（中身は元の処理へのジャンプに変わる）。
        public static void Install(MethodInfo from, MethodInfo to, MethodInfo original)
        {
            byte* s = (byte*)from.MethodHandle.GetFunctionPointer();
            byte* d = (byte*)to.MethodHandle.GetFunctionPointer();
            int n = Prolog(s, JumpSize);
            byte* t = (byte*)VirtualAlloc(IntPtr.Zero, (UIntPtr)64, 0x3000, 0x40);
            if (t == null) throw new Exception("VirtualAlloc");
            for (int i = 0; i < n; i++) t[i] = s[i];
#if X86
            t[n] = 0xE9; *(int*)(t + n + 1) = (int)((s + n) - (t + n + 5));
#else
            t[n] = 0xFF; t[n + 1] = 0x25; *(int*)(t + n + 2) = 0; *(long*)(t + n + 6) = (long)(s + n);
#endif
            if (original != null) Jump((byte*)original.MethodHandle.GetFunctionPointer(), t);
            Jump(s, d);
        }

        public static void Jump(byte* s, byte* d)
        {
            uint old;
#if X86
            if (!VirtualProtect((IntPtr)s, (UIntPtr)JumpSize, 0x40, out old)) throw new Exception("VirtualProtect");
            s[0] = 0xE9; *(int*)(s + 1) = (int)(d - (s + 5));
            FlushInstructionCache((IntPtr)(-1), (IntPtr)s, (UIntPtr)JumpSize);
#else
            if (!VirtualProtect((IntPtr)s, (UIntPtr)JumpSize, 0x40, out old)) throw new Exception("VirtualProtect");
            s[0] = 0x48; s[1] = 0xB8; *(long*)(s + 2) = (long)d; s[10] = 0xFF; s[11] = 0xE0;     // mov rax,d / jmp rax
            FlushInstructionCache((IntPtr)(-1), (IntPtr)s, (UIntPtr)JumpSize);
#endif
        }

        // Mono 代码开头只需识别可整体复制的指令；未知或不安全的序言会拒绝修改。
        public static int Prolog(byte* s, int need)
        {
            int n = 0;
#if X86
            while (n < need)
            {
                byte* p = s + n; int k = 0;
                if (p[0] == 0x55 || p[0] == 0x90 || p[0] == 0x53 || p[0] == 0x56 || p[0] == 0x57) k = 1;
                else if (p[0] == 0x8B && p[1] == 0xEC || p[0] == 0x89 && p[1] == 0xE5) k = 2;
                else if (p[0] == 0x83 && (p[1] == 0xEC || p[1] == 0xC4)) k = 3;
                else if (p[0] == 0x81 && (p[1] == 0xEC || p[1] == 0xC4)) k = 6;
                else if (p[0] == 0x8B || p[0] == 0x89 || p[0] == 0x8D || p[0] == 0x85 || p[0] == 0x33 || p[0] == 0x31)
                {
                    int mod = p[1] >> 6, rm = p[1] & 7; k = 2;
                    if (mod != 3) { if (rm == 4) { k++; if (mod == 0 && (p[2] & 7) == 5) k += 4; } else if (mod == 0 && rm == 5) k += 4; if (mod == 1) k++; else if (mod == 2) k += 4; }
                }
                else { string h = ""; for (int i = 0; i < 16; i++) h += s[i].ToString("X2") + " "; throw new Exception("unknown x86 code: " + h); }
                n += k;
            }
            return n;
#else
            while (n < need)
            {
                byte* p = s + n; int k = 0; byte rex = 0;
                if (p[0] == 0xF2 || p[0] == 0xF3) k++;
                if ((p[k] & 0xF0) == 0x40) rex = p[k++];
                byte o = p[k++];
                if (o >= 0x50 && o <= 0x5F || o == 0x90) { }
                else if (o >= 0xB8 && o <= 0xBF) k += (rex & 8) != 0 ? 8 : 4;
                else if (o == 0x89 || o == 0x8B || o == 0x8D || o == 0x33 || o == 0x31) k += ModRm(p + k);
                else if (o == 0x83) k += ModRm(p + k) + 1;
                else if (o == 0x81 || o == 0xC7) k += ModRm(p + k) + 4;
                else if (o == 0x0F && (p[k] == 0x10 || p[k] == 0x11 || p[k] == 0x28 || p[k] == 0x5A || p[k] == 0x57)) { k++; k += ModRm(p + k); }
                else
                {
                    string h = "";
                    for (int i = 0; i < 24; i++) h += s[i].ToString("X2") + " ";
                    throw new Exception("unknown code: " + h);
                }
                n += k;
            }
            return n;
#endif
        }

        static int ModRm(byte* p)
        {
            int mod = p[0] >> 6, rm = p[0] & 7, k = 1;
            if (mod == 3) return 1;
            if (rm == 4) { if (mod == 0 && (p[1] & 7) == 5) return 6; k++; }
            else if (mod == 0 && rm == 5) throw new Exception("rip relative");
            return k + (mod == 1 ? 1 : mod == 2 ? 4 : 0);
        }
    }
}
