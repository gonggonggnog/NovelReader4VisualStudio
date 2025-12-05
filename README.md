# NovelReader - VS 摸鱼阅读器 / VS Stealth Novel Reader

一个伪装成 Build 输出的 Visual Studio 小说阅读器扩展，让你在工作时悄悄看小说。

A Visual Studio extension that disguises novel reading as Build output, allowing you to read novels stealthily at work.

## ✨ 功能 / Features

- 📖 **本地 TXT 阅读** / **Local TXT Reading** - 支持自动章节分割和编码选择
- 🌐 **在线小说** / **Online Novels** - 支持笔趣阁等网络小说源
- 📚 **书架管理** / **Bookshelf** - 自动保存阅读进度
- 🎭 **老板键** / **Boss Key** - 一键切换到伪装的编译日志
- 📑 **目录跳转** / **Table of Contents** - 快速跳转到任意章节

## ⌨️ 快捷键 / Hotkeys

| 功能 / Function | 快捷键 / Hotkey |
|----------------|-----------------|
| 下一章 / Next Chapter | `Alt+]` |
| 上一章 / Prev Chapter | `Alt+[` |
| 目录 / TOC | `Alt+T` |
| 老板键 / Boss Key | `Alt+B` |

## 🚀 安装 / Installation

1. 下载 `NovelReader.vsix` / Download `NovelReader.vsix`
2. 双击安装 / Double-click to install
3. 重启 Visual Studio / Restart Visual Studio

## 📖 使用 / Usage

1. **打开设置** / **Open Settings**: `Tools` → `阅读器设置...`
2. **添加小说** / **Add Novel**: 
   - 点击 "打开本地TXT" 选择本地文件 / Click "Open Local TXT" for local files
   - 点击 "搜索网络小说" 搜索在线小说 / Click "Search Online" for web novels
3. **开始阅读** / **Start Reading**: 从书架点击 "继续阅读" / Click "Continue Reading" from bookshelf
4. **切换章节** / **Navigate**: 使用快捷键或菜单 / Use hotkeys or menu

## 🔧 开发 / Development

```bash
# 克隆仓库 / Clone
git clone https://github.com/yourname/NovelReader.git

# 编译 / Build
msbuild NovelReader.csproj /p:Configuration=Debug /p:Platform=x64

# 调试 / Debug
F5 启动实验实例 / Press F5 to start experimental instance
```

## 📝 注意 / Notes

- 输出窗口伪装为 "Build" 面板 / Output disguised as "Build" pane
- 阅读进度自动保存 / Reading progress auto-saved
- 支持 UTF-8/GBK/GB2312 编码 / Supports UTF-8/GBK/GB2312 encoding

## 📄 License

MIT License

---

**⚠️ 免责声明 / Disclaimer**: 本扩展仅供娱乐，请合理安排工作与休息时间。This extension is for entertainment only. Please balance work and rest responsibly.
