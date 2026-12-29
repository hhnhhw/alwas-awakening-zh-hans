# Alwa's Awakening 简体中文补丁

这是面向 **Windows Steam 版《阿尔瓦的觉醒》（Alwa's Awakening）** 的非官方简体中文补丁，包含 200 条翻译和配套像素字库。

## 一键安装（推荐）

1. 退出游戏，从 [GitHub Releases](https://github.com/hhnhhw/alwas-awakening-zh-hans/releases/latest) 下载 `AlwasAwakening_ZH-Hans_Setup_v1.1.0.exe`。
2. 双击安装器。通常会自动找到 Steam 游戏目录；如果没找到，点「浏览…」，选择 `AlwasAwakening.exe` 所在的文件夹。可在 Steam 库中右键游戏，选择「管理 → 浏览本地文件」找到它。
3. 点「安装补丁」，完成后从 Steam 启动游戏。简体中文默认启用。

无需解压或运行 PowerShell。安装器离线工作，校验游戏版本后才写入文件，不覆盖其他模组或修改原版游戏文件。**v1.1.0 只更换安装方式，汉化内容与 v1.0.0 相同**；已经安装 v1.0.0 的玩家无需重装。

安装器没有 Windows 代码签名；请从本仓库的发行页下载，并在需要时比对发行说明中的 SHA-256。

卸载时先退出游戏，再打开同一个安装器点「卸载补丁」。安装器仅卸载能识别的本补丁。如果汉化目录里另有自定义文件，请先移走；如果修改过译文或字库，请先备份修改内容并放回原文件。如果需要脚本安装方式，可从 [v1.0.0](https://github.com/hhnhhw/alwas-awakening-zh-hans/releases/tag/v1.0.0) 下载原版 ZIP。

## 验证范围

在 Windows Steam Build `9019761`（32 位，Unity 5.3.7 / Mono）上实测启动，日志 `AlwasAwakeningZH/log.txt` 记录 `ready`，字形图集加载成功。已检查翻译表及字形覆盖，尚未逐场景验证文字排版，也未验证其他游戏构建或与其他模组合用。

## 从源码构建

需要正版 Windows 游戏安装、.NET Framework 3.5、Windows SDK、Clang/LLVM、MinGW-w64 头文件和 Python 3。构建时从你自己的安装目录读取程序集作为编译引用，不会把原版程序集放进补丁包。

```powershell
.\build_patch.ps1 -GameDirectory "D:\SteamLibrary\steamapps\common\Alwa's Awakening"
py -3 tools/validate_translation.py
py -3 tools/package.py 1.0.0
```

若工具链布局不同，可通过 `-SdkVersion` 和 `-MingwInclude` 指定。构建和打包输出分别在 `build/` 和 `dist/`。

图形安装器在 `installer/`，用 Windows .NET Framework 4 编译。为确保发行版内嵌的是已经实测过的补丁，构建安装器时请传入 v1.0.0 ZIP 解压后的 `payload/version.dll`（脚本会校验 SHA-256）：

```powershell
.\build_installer.ps1 -PatchDll "<v1.0.0 解压目录>\payload\version.dll"
.\test\installer_smoke.ps1 -GameDirectory "<游戏目录>"
```

安装器输出到 `dist/`，测试只在临时副本中安装或卸载补丁。

## 授权与致谢

- 补丁代码改编自 [I-love-rings/AlwasAwakening-JP](https://github.com/I-love-rings/AlwasAwakening-JP/tree/a95ccaa626518d6e1d30cbc0eb57b8a650f51fc9)，保留其 [MIT 许可证](LICENSE)。简体译文参考了该项目的日文翻译，并对照本地 Steam 文本表核对条目。
- 美咲像素字体 © 2002–2021 Num Kadoma，见[字体说明](fonts/misaki.txt)；简体补充字形取自 Noto Sans SC，见 [SIL OFL 1.1](fonts/NOTO-OFL.txt)。
- 项目和发行包均不包含游戏原始程序、Unity 资源、提取的原文表或存档。游戏版权属于 Elden Pixels；本项目与开发商、Steam 和上游项目均无官方关系。
