English | [简体中文](README.md)

# NovelReader - VS Stealth Novel Reader

A Visual Studio extension that disguises novel reading as Build output, allowing you to read novels stealthily at work.

## ✨ Features

- 📖 **Local TXT Reading** - Auto chapter splitting and encoding detection
- 🌐 **Online Novels** - Support for web novel sources
- 📚 **Bookshelf** - Auto-save reading progress
- 🎭 **Boss Key** - One-click switch to fake build log
- 📑 **Table of Contents** - Quick jump to any chapter
- 📖 **Paging/Scrolling Mode** - Choose your preferred reading style

## ⌨️ Hotkeys

| Function | Hotkey |
|----------|--------|
| Next Page/Chapter | `Alt+]` |
| Prev Page/Chapter | `Alt+[` |
| TOC | `Alt+T` |
| Boss Key | `Alt+B` |

## 🚀 Installation

1. Download `NovelReader.vsix`
2. Double-click to install
3. Restart Visual Studio

## 📖 Usage

1. **Open Settings**: `Tools` → `Reader Settings...`
2. **Add Novel**: 
   - Click "Open Local TXT" for local files
   - Click "Search Online" for web novels
3. **Reading Mode Settings**: Configure in "Reading Mode" tab
   - Paging Mode: Display chapters in pages, navigate with hotkeys
   - Scrolling Mode: Display full chapter, scroll manually
4. **Start Reading**: Click "Continue Reading" from bookshelf
5. **Navigate**: Use hotkeys or menu

## 🔧 Development

```bash
# Clone
git clone https://github.com/gonggonggnog/NovelReader4VisualStudio

# Build
msbuild NovelReader.csproj /p:Configuration=Debug /p:Platform=x64

# Debug
Press F5 to start experimental instance
```

## 📝 Notes

- Output window disguised as "Build" pane
- Reading progress auto-saved
- Supports UTF-8/GBK/GB2312 encoding

## 📋 Changelog

### v1.1.0 (2025-12-11)
- ✨ Added Paging Mode - Display chapters in pages
- ✨ Added Scrolling Mode - Display full chapter content
- ✨ Dynamic Line Count - Auto-calculate lines per page based on window size
- ✨ Reading Mode Settings - New settings tab
  - Choose paging/scrolling mode
  - Enable fixed line count or auto-calculate
  - Adjust top scroll offset

### v1.0.0
- 🎉 Initial release
- 📖 Local TXT reading
- 🌐 Online novel search
- 📚 Bookshelf management
- 🎭 Boss key camouflage

## 📄 License

MIT License

---

**⚠️ Disclaimer**: This extension is for entertainment only. Please balance work and rest responsibly.
