# Alwa's Awakening 简体中文补丁

这是面向 **Windows Steam 版《阿尔瓦的觉醒》（Alwa's Awakening）** 的非官方简体中文补丁，包含 200 条翻译和配套像素字库。

## 下载与安装

1. 从 [GitHub Releases](https://github.com/hhnhhw/alwas-awakening-zh-hans/releases) 下载 `AlwasAwakening_ZH-Hans_v1.0.0.zip`，不要下载 GitHub 自动生成的 `Source code` 压缩包。
2. 退出游戏。将补丁解压到一个单独的文件夹；在 Steam 库中右键游戏，选择「管理 → 浏览本地文件」，找到 `AlwasAwakening.exe` 所在目录。
3. 在解压目录打开 PowerShell，运行以下命令，把示例路径换成实际游戏目录：

```powershell
.\install.ps1 -GameDirectory "D:\SteamLibrary\steamapps\common\Alwa's Awakening"
```

安装脚本只添加 `version.dll` 和 `AlwasAwakeningZH`，不会覆盖已有的同名文件或目录。启动游戏后默认启用简体中文，也可在游戏设置的语言选项中切换。卸载时先退出游戏，再用相同目录参数运行 `uninstall.ps1`；脚本会核对安装记录，不会移除与记录不符的 DLL。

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

## 授权与致谢

- 补丁代码改编自 [I-love-rings/AlwasAwakening-JP](https://github.com/I-love-rings/AlwasAwakening-JP/tree/a95ccaa626518d6e1d30cbc0eb57b8a650f51fc9)，保留其 [MIT 许可证](LICENSE)。简体译文参考了该项目的日文翻译，并对照本地 Steam 文本表核对条目。
- 美咲像素字体 © 2002–2021 Num Kadoma，见[字体说明](fonts/misaki.txt)；简体补充字形取自 Noto Sans SC，见 [SIL OFL 1.1](fonts/NOTO-OFL.txt)。
- 项目和发行包均不包含游戏原始程序、Unity 资源、提取的原文表或存档。游戏版权属于 Elden Pixels；本项目与开发商、Steam 和上游项目均无官方关系。
