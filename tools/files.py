"""Allowlist of files shipped with the Windows Steam patch."""
DATA = 'payload/AlwasAwakeningZH/'
FILES = {
    'payload/version.dll': 'build/version.dll',
    DATA + 'zh-Hans.txt': 'text/zh-Hans.txt',
    DATA + 'misaki_gothic_2nd.bdf': 'fonts/misaki_gothic_2nd.bdf',
    DATA + 'zh-Hans-extra.bdf': 'fonts/zh-Hans-extra.bdf',
    DATA + 'misaki.txt': 'fonts/misaki.txt',
    DATA + 'NOTO-OFL.txt': 'fonts/NOTO-OFL.txt',
    DATA + 'PATCH-LICENSE.txt': 'LICENSE',
    'README.md': 'README.md',
    'install.ps1': 'install.ps1',
    'uninstall.ps1': 'uninstall.ps1',
}
