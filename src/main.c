/* Alwa's Awakening 简体中文补丁（version.dll）
 * 本物の version.dll へ全部転送しつつ、ゲームが mono の関数を探すところに割り込み、
 * ゲームのスクリプトが動き始める直前に、埋め込んだ C# の DLL を 1 度だけ読み込む。
 * ゲームのファイルは書き換えない。 */
#include <windows.h>
#include <string.h>
#define NAME L"AlwasAwakeningZH"
extern void proxy_init(void);
extern const unsigned char managed_dll[];
extern const unsigned int managed_dll_size;

typedef void *(*invoke_t)(void *, void *, void **, void **);
typedef FARPROC (WINAPI *gpa_t)(HMODULE, LPCSTR);
static invoke_t real_invoke;
static gpa_t real_gpa;
static void *(*real_text)(void *);              /* UnityEngine.TextAsset::get_text の中身 */
static void (*real_add)(const char *, void *);
static void *filter;
static HMODULE mono, self;
static DWORD main_tid;
static volatile LONG done;

#define F(ret, name, args) typedef ret (*name##_t) args; static name##_t name
F(const char *, mono_method_get_name, (void *));
F(void *, mono_method_get_class, (void *));
F(void *, mono_class_get_image, (void *));
F(const char *, mono_image_get_name, (void *));
F(void *, mono_image_open_from_data, (const char *, unsigned, int, int *));
F(void *, mono_assembly_load_from, (void *, const char *, int *));
F(void *, mono_class_from_name, (void *, const char *, const char *));
F(void *, mono_class_get_method_from_name, (void *, const char *, int));
F(void *, mono_domain_get, (void));
F(void *, mono_string_new_utf16, (void *, const WCHAR *, int));

static void folder(WCHAR *p)
{
    DWORD n = GetModuleFileNameW(self, p, MAX_PATH - 40);
    while (n && p[n - 1] != L'\\') n--;
    lstrcpyW(p + n, NAME);
}

static void note(const char *s)
{
    WCHAR p[MAX_PATH + 16]; DWORD w; HANDLE f;
    folder(p); lstrcatW(p, L"\\log.txt");
    f = CreateFileW(p, FILE_APPEND_DATA, FILE_SHARE_READ, NULL, OPEN_ALWAYS, 0, NULL);
    if (f == INVALID_HANDLE_VALUE) return;
    WriteFile(f, s, (DWORD)strlen(s), &w, NULL); WriteFile(f, "\r\n", 2, &w, NULL); CloseHandle(f);
}

static void boot(void)
{
    int st = 0; void *img, *cls, *m, *exc = NULL, *arg[1]; WCHAR dir[MAX_PATH + 16];
#define G(n) if (!(n = (n##_t)real_gpa(mono, #n))) { note("mono function not found: " #n); return; }
    G(mono_image_open_from_data) G(mono_assembly_load_from) G(mono_class_from_name)
    G(mono_class_get_method_from_name) G(mono_domain_get) G(mono_string_new_utf16)
    folder(dir);
    if (GetFileAttributesW(dir) == INVALID_FILE_ATTRIBUTES) return;   /* データのフォルダが無ければ何もしない */
    img = mono_image_open_from_data((const char *)managed_dll, managed_dll_size, 1, &st);
    if (!img || st) { note("image load failed"); return; }
    if (!mono_assembly_load_from(img, "AlwasAwakeningZH", &st) || st) { note("assembly load failed"); return; }
    cls = mono_class_from_name(img, "AlwasAwakeningZH", "Entry");
    m = cls ? mono_class_get_method_from_name(cls, "Init", 1) : NULL;
    if (!m) { note("entry not found"); return; }
    arg[0] = mono_string_new_utf16(mono_domain_get(), dir, lstrlenW(dir));
    real_invoke(m, NULL, arg, &exc);
    if (exc) { note("Init threw an exception"); return; }
    filter = mono_class_get_method_from_name(cls, "Filter", 2);
    if (!filter || !real_text) note("text hook not available");
}

/* TextAsset.text：ゲームが読んだ文章を C# 側に見せ、返ってきた文字列があればそれを渡す */
static void *my_text(void *obj)
{
    void *s = real_text(obj);
    if (filter && s && GetCurrentThreadId() == main_tid) {
        void *arg[2], *exc = NULL, *r; arg[0] = obj; arg[1] = s;
        r = real_invoke(filter, NULL, arg, &exc);
        if (r && !exc) return r;
    }
    return s;
}

static void my_add(const char *name, void *fn)
{
    if (name && fn && !strcmp(name, "UnityEngine.TextAsset::get_text")) { real_text = (void *(*)(void *))fn; fn = (void *)my_text; }
    real_add(name, fn);
}

static void *my_invoke(void *method, void *obj, void **params, void **exc)
{
    if (!done && method && GetCurrentThreadId() == main_tid) {
        const char *n = mono_method_get_name(method);
        if (n && (!strcmp(n, "Awake") || !strcmp(n, "OnEnable") || !strcmp(n, "Start") || !strcmp(n, "Update"))) {
            const char *i = mono_image_get_name(mono_class_get_image(mono_method_get_class(method)));
            if (i && !strcmp(i, "Assembly-CSharp") && !InterlockedExchange(&done, 1)) boot();
        }
    }
    return real_invoke(method, obj, params, exc);
}

static FARPROC WINAPI my_gpa(HMODULE h, LPCSTR name)
{
    FARPROC p = real_gpa(h, name);
    if (p && (ULONG_PTR)name > 0xFFFF && !real_add && !strcmp(name, "mono_add_internal_call")) {
        real_add = (void (*)(const char *, void *))p;
        return (FARPROC)my_add;
    }
    if (p && (ULONG_PTR)name > 0xFFFF && !real_invoke && !strcmp(name, "mono_runtime_invoke")) {
        mono = h;
        mono_method_get_name = (mono_method_get_name_t)real_gpa(h, "mono_method_get_name");
        mono_method_get_class = (mono_method_get_class_t)real_gpa(h, "mono_method_get_class");
        mono_class_get_image = (mono_class_get_image_t)real_gpa(h, "mono_class_get_image");
        mono_image_get_name = (mono_image_get_name_t)real_gpa(h, "mono_image_get_name");
        if (mono_method_get_name && mono_method_get_class && mono_class_get_image && mono_image_get_name) {
            real_invoke = (invoke_t)p;
            return (FARPROC)my_invoke;
        }
    }
    return p;
}

static void hook(BYTE *b)
{
    IMAGE_DOS_HEADER *dos = (IMAGE_DOS_HEADER *)b;
    IMAGE_NT_HEADERS *nt = (IMAGE_NT_HEADERS *)(b + dos->e_lfanew);
    IMAGE_DATA_DIRECTORY d = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
    IMAGE_IMPORT_DESCRIPTOR *im; DWORD old; WORD width;
    if (!d.VirtualAddress) return;
    im = (IMAGE_IMPORT_DESCRIPTOR *)(b + d.VirtualAddress);
    width = nt->OptionalHeader.Magic == IMAGE_NT_OPTIONAL_HDR64_MAGIC ? 8 : 4;
    for (; im->Name; im++) {
        BYTE *o, *t; BOOL is64 = width == 8;
        if (lstrcmpiA((char *)b + im->Name, "KERNEL32.dll") || !im->OriginalFirstThunk) continue;
        o = b + im->OriginalFirstThunk; t = b + im->FirstThunk;
        for (;; o += width, t += width) {
            ULONG_PTR thunk = is64 ? (ULONG_PTR)*(ULONGLONG *)o : (ULONG_PTR)*(DWORD *)o;
            if (!thunk) break;
            if (thunk & (is64 ? IMAGE_ORDINAL_FLAG64 : IMAGE_ORDINAL_FLAG32)) continue;
            if (strcmp((char *)((IMAGE_IMPORT_BY_NAME *)(b + thunk))->Name, "GetProcAddress")) continue;
            if (!VirtualProtect(t, width, PAGE_READWRITE, &old)) return;
            real_gpa = (gpa_t)GetProcAddress(GetModuleHandleW(L"kernel32.dll"), "GetProcAddress");
            if (is64) *(ULONGLONG *)t = (ULONGLONG)(ULONG_PTR)my_gpa; else *(DWORD *)t = (DWORD)(ULONG_PTR)my_gpa;
            VirtualProtect(t, width, old, &old);
            return;
        }
    }
}

BOOL WINAPI DllMain(HINSTANCE h, DWORD why, LPVOID r)
{
    (void)r;
    if (why == DLL_PROCESS_ATTACH) {
        WCHAR p[MAX_PATH]; DWORD n;
        self = h; main_tid = GetCurrentThreadId();
        DisableThreadLibraryCalls(h); proxy_init();
        n = GetModuleFileNameW(NULL, p, MAX_PATH);
        while (n && p[n - 1] != L'\\') n--;
        if (!lstrcmpiW(p + n, L"AlwasAwakening.exe")) hook((BYTE *)GetModuleHandleW(NULL));
    }
    return TRUE;
}
