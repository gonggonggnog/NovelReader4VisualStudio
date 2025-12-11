using NovelReader.Models;
using NovelReader.Providers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NovelReader.Services
{
    /// <summary>
    /// 阅读会话管理器 - 核心控制类
    /// </summary>
    public class ReadingSessionManager
    {
        private static ReadingSessionManager _instance;
        private static readonly object _lock = new object();

        /// <summary>
        /// 当前小说
        /// </summary>
        public Novel CurrentNovel { get; private set; }

        /// <summary>
        /// 当前章节索引
        /// </summary>
        public int CurrentChapterIndex
        {
            get => CurrentNovel?.CurrentChapterIndex ?? 0;
            private set
            {
                if (CurrentNovel != null)
                {
                    CurrentNovel.CurrentChapterIndex = value;
                }
            }
        }

        /// <summary>
        /// 当前页码 (0-based)
        /// </summary>
        public int CurrentPage { get; private set; } = 0;

        /// <summary>
        /// 当前章节总页数
        /// </summary>
        public int TotalPages { get; private set; } = 1;

        /// <summary>
        /// 每页显示行数 (默认30行)
        /// </summary>
        public int LinesPerPage { get; set; } = 30;

        /// <summary>
        /// 当前章节内容按行分割的缓存
        /// </summary>
        private string[] _currentChapterLines;

        /// <summary>
        /// 章节缓存 (Index -> Chapter with Content)
        /// </summary>
        private readonly Dictionary<int, Chapter> _chapterCache = new Dictionary<int, Chapter>();

        /// <summary>
        /// 当前使用的 Provider
        /// </summary>
        private IReaderProvider _provider;

        /// <summary>
        /// 内容更新事件
        /// </summary>
        public event Action<string> OnContentChanged;

        /// <summary>
        /// 状态更新事件
        /// </summary>
        public event Action<string> OnStatusChanged;

        public static ReadingSessionManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ReadingSessionManager();
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 是否已加载小说
        /// </summary>
        public bool IsLoaded => CurrentNovel != null && CurrentNovel.TotalChapters > 0;

        /// <summary>
        /// 直接设置小说 (用于网络小说已加载的情况)
        /// </summary>
        public void SetNovel(Novel novel, IReaderProvider provider = null)
        {
            CurrentNovel = novel;
            _provider = provider;
            _chapterCache.Clear();
            CurrentChapterIndex = 0;
            CurrentPage = 0;
            _currentChapterLines = null;
            OnStatusChanged?.Invoke($"已加载: {novel.Name} ({novel.TotalChapters} 章)");
        }

        /// <summary>
        /// 同步跳转到指定章节并刷新显示
        /// </summary>
        public void NavigateToChapter(int index)
        {
            if (!IsLoaded) return;
            if (index >= 0 && index < CurrentNovel.TotalChapters)
            {
                CurrentChapterIndex = index;
                CurrentPage = 0;
                _currentChapterLines = null;
                _ = RefreshDisplayAsync();
            }
        }

        /// <summary>
        /// 加载小说
        /// </summary>
        public async Task LoadNovelAsync(IReaderProvider provider, string source)
        {
            _provider = provider;
            _chapterCache.Clear();
            CurrentPage = 0;
            _currentChapterLines = null;
            
            OnStatusChanged?.Invoke("正在加载小说...");
            
            CurrentNovel = await provider.LoadNovelAsync(source);
            CurrentChapterIndex = 0;
            
            OnStatusChanged?.Invoke($"已加载: {CurrentNovel.Name} ({CurrentNovel.TotalChapters} 章)");
            
            // 预加载前几章
            await PreloadChaptersAsync();
            
            // 显示第一章
            await RefreshDisplayAsync();
        }

        /// <summary>
        /// 下一页/下一章
        /// 翻页模式：如果当前不是最后一页，则翻到下一页；如果已经是最后一页，则跳转下一章
        /// 滚动模式：直接跳转下一章
        /// </summary>
        public async Task MoveToNextAsync()
        {
            if (!IsLoaded) return;
            
            // 滚动模式：直接切换章节
            if (!IsPagingMode())
            {
                if (CurrentChapterIndex < CurrentNovel.TotalChapters - 1)
                {
                    CurrentChapterIndex++;
                    CurrentPage = 0;
                    _currentChapterLines = null;
                    await PreloadChaptersAsync();
                    await RefreshDisplayAsync();
                    SaveProgress();
                }
                else
                {
                    OnStatusChanged?.Invoke("已经是最后一章了");
                }
                return;
            }
            
            // 翻页模式：确保当前章节内容已加载并分页
            await EnsureChapterPagesAsync();
            
            // 如果不是最后一页，翻到下一页
            if (CurrentPage < TotalPages - 1)
            {
                CurrentPage++;
                await RefreshDisplayAsync();
            }
            // 如果是最后一页，跳转下一章
            else if (CurrentChapterIndex < CurrentNovel.TotalChapters - 1)
            {
                CurrentChapterIndex++;
                CurrentPage = 0;
                _currentChapterLines = null;
                await PreloadChaptersAsync();
                await RefreshDisplayAsync();
                
                // 保存阅读进度
                SaveProgress();
            }
            else
            {
                OnStatusChanged?.Invoke("已经是最后一章了");
            }
        }

        /// <summary>
        /// 上一页/上一章
        /// 翻页模式：如果当前不是第一页，则翻到上一页；如果已经是第一页，则跳转上一章的最后一页
        /// 滚动模式：直接跳转上一章
        /// </summary>
        public async Task MoveToPrevAsync()
        {
            if (!IsLoaded) return;
            
            // 滚动模式：直接切换章节
            if (!IsPagingMode())
            {
                if (CurrentChapterIndex > 0)
                {
                    CurrentChapterIndex--;
                    CurrentPage = 0;
                    _currentChapterLines = null;
                    await PreloadChaptersAsync();
                    await RefreshDisplayAsync();
                    SaveProgress();
                }
                else
                {
                    OnStatusChanged?.Invoke("已经是第一章了");
                }
                return;
            }
            
            // 翻页模式：确保当前章节内容已加载并分页
            await EnsureChapterPagesAsync();
            
            // 如果不是第一页，翻到上一页
            if (CurrentPage > 0)
            {
                CurrentPage--;
                await RefreshDisplayAsync();
            }
            // 如果是第一页，跳转上一章的最后一页
            else if (CurrentChapterIndex > 0)
            {
                CurrentChapterIndex--;
                _currentChapterLines = null;
                await PreloadChaptersAsync();
                
                // 加载上一章内容并计算页数，跳到最后一页
                await EnsureChapterPagesAsync();
                CurrentPage = TotalPages - 1;
                
                await RefreshDisplayAsync();
                
                // 保存阅读进度
                SaveProgress();
            }
            else
            {
                OnStatusChanged?.Invoke("已经是第一章了");
            }
        }

        /// <summary>
        /// 跳转到指定章节
        /// </summary>
        public async Task GoToChapterAsync(int index)
        {
            if (!IsLoaded) return;
            
            if (index >= 0 && index < CurrentNovel.TotalChapters)
            {
                CurrentChapterIndex = index;
                CurrentPage = 0;
                _currentChapterLines = null;
                await PreloadChaptersAsync();
                await RefreshDisplayAsync();
                
                // 保存阅读进度
                SaveProgress();
            }
        }

        /// <summary>
        /// 确保当前章节内容已分页
        /// </summary>
        private async Task EnsureChapterPagesAsync()
        {
            // 获取每页行数
            int visibleLines = GetConfiguredLinesPerPage();
            
            // 如果可见行数变化了，需要重新分页
            if (LinesPerPage != visibleLines)
            {
                LinesPerPage = visibleLines;
                _currentChapterLines = null;
            }
            
            if (_currentChapterLines != null) return;
            
            var currentChapter = CurrentNovel.ChapterList[CurrentChapterIndex];
            
            // 确保内容已加载
            if (string.IsNullOrEmpty(currentChapter.Content))
            {
                if (_chapterCache.TryGetValue(CurrentChapterIndex, out var cached))
                {
                    currentChapter = cached;
                }
                else if (_provider != null)
                {
                    await _provider.GetChapterContentAsync(currentChapter);
                }
            }
            
            // 按行分割内容
            _currentChapterLines = (currentChapter.Content ?? "")
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            
            // 计算总页数
            TotalPages = Math.Max(1, (int)Math.Ceiling((double)_currentChapterLines.Length / LinesPerPage));
            
            // 确保当前页码在有效范围内
            if (CurrentPage >= TotalPages)
            {
                CurrentPage = TotalPages - 1;
            }
        }

        /// <summary>
        /// 获取配置的每页行数
        /// </summary>
        private int GetConfiguredLinesPerPage()
        {
            try
            {
                var package = NovelReaderPackage.Instance;
                if (package?.Options != null)
                {
                    if (package.Options.UseFixedLineCount)
                    {
                        // 使用固定行数
                        return Math.Max(10, Math.Min(100, package.Options.FixedLinesPerPage));
                    }
                }
            }
            catch { }
            
            // 使用动态计算的行数
            return OutputWindowService.Instance.GetVisibleLineCount();
        }

        /// <summary>
        /// 检查是否为翻页模式
        /// </summary>
        private bool IsPagingMode()
        {
            try
            {
                var package = NovelReaderPackage.Instance;
                if (package?.Options != null)
                {
                    return package.Options.ReadingMode == Options.ReadingModeType.Paging;
                }
            }
            catch { }
            
            return true; // 默认翻页模式
        }

        /// <summary>
        /// 预加载章节 (当前、前一章、后一章)
        /// </summary>
        private async Task PreloadChaptersAsync()
        {
            if (!IsLoaded || _provider == null) return;

            var indicesToLoad = new List<int>();
            
            // 需要缓存的章节: Index-1, Index, Index+1
            for (int i = CurrentChapterIndex - 1; i <= CurrentChapterIndex + 1; i++)
            {
                if (i >= 0 && i < CurrentNovel.TotalChapters && !_chapterCache.ContainsKey(i))
                {
                    indicesToLoad.Add(i);
                }
            }

            // 并行加载
            foreach (var index in indicesToLoad)
            {
                try
                {
                    var chapter = CurrentNovel.ChapterList[index];
                    if (string.IsNullOrEmpty(chapter.Content))
                    {
                        await _provider.GetChapterContentAsync(chapter);
                    }
                    _chapterCache[index] = chapter;
                }
                catch (Exception ex)
                {
                    OnStatusChanged?.Invoke($"加载章节 {index} 失败: {ex.Message}");
                }
            }

            // 清理远离当前位置的缓存
            CleanupCache();
        }

        /// <summary>
        /// 清理远离当前位置的缓存 (保留前后5章)
        /// </summary>
        private void CleanupCache()
        {
            var keysToRemove = new List<int>();
            foreach (var key in _chapterCache.Keys)
            {
                if (Math.Abs(key - CurrentChapterIndex) > 5)
                {
                    keysToRemove.Add(key);
                }
            }
            foreach (var key in keysToRemove)
            {
                _chapterCache.Remove(key);
            }
        }

        /// <summary>
        /// 刷新显示内容
        /// </summary>
        private async Task RefreshDisplayAsync()
        {
            if (!IsLoaded) return;

            var content = await GetDisplayContentAsync();
            OnContentChanged?.Invoke(content);
        }

        /// <summary>
        /// 获取当前显示内容 (支持翻页和滚动两种模式)
        /// </summary>
        public async Task<string> GetDisplayContentAsync()
        {
            if (!IsLoaded) return "请先加载小说";

            var currentChapter = CurrentNovel.ChapterList[CurrentChapterIndex];
            
            // 确保内容已加载
            if (string.IsNullOrEmpty(currentChapter.Content))
            {
                if (_chapterCache.TryGetValue(CurrentChapterIndex, out var cached))
                {
                    currentChapter = cached;
                }
                else if (_provider != null)
                {
                    await _provider.GetChapterContentAsync(currentChapter);
                }
            }
            
            var sb = new System.Text.StringBuilder();
            
            // 滚动模式：显示完整章节
            if (!IsPagingMode())
            {
                sb.AppendLine($"═══════════════════════════════════════════════════════════════");
                sb.AppendLine($"  [{CurrentChapterIndex + 1}/{CurrentNovel.TotalChapters}] {currentChapter.Title}");
                sb.AppendLine($"═══════════════════════════════════════════════════════════════");
                sb.AppendLine();
                
                sb.AppendLine(currentChapter.Content);
                
                sb.AppendLine();
                sb.AppendLine($"───────────────────────────────────────────────────────────────");
                sb.AppendLine($"  [Alt+[] 上一章  |  [Alt+]] 下一章  |  [Alt+B] 老板键");
                sb.AppendLine($"───────────────────────────────────────────────────────────────");
                
                return sb.ToString();
            }
            
            // 翻页模式：确保分页数据已准备
            await EnsureChapterPagesAsync();

            // 获取当前页的内容
            int startLine = CurrentPage * LinesPerPage;
            int endLine = Math.Min(startLine + LinesPerPage, _currentChapterLines.Length);
            
            var pageLines = _currentChapterLines.Skip(startLine).Take(endLine - startLine);
            string pageContent = string.Join(Environment.NewLine, pageLines);
            
            // 章节信息头（包含页码）
            sb.AppendLine($"═══════════════════════════════════════════════════════════════");
            sb.AppendLine($"  [{CurrentChapterIndex + 1}/{CurrentNovel.TotalChapters}] {currentChapter.Title}  (第 {CurrentPage + 1}/{TotalPages} 页)");
            sb.AppendLine($"═══════════════════════════════════════════════════════════════");
            sb.AppendLine();
            
            // 当前页正文
            sb.AppendLine(pageContent);
            
            sb.AppendLine();
            sb.AppendLine($"───────────────────────────────────────────────────────────────");
            sb.AppendLine($"  [Alt+[] 上一页  |  [Alt+]] 下一页  |  [Alt+B] 老板键");
            sb.AppendLine($"───────────────────────────────────────────────────────────────");

            return sb.ToString();
        }

        /// <summary>
        /// 获取当前阅读进度信息
        /// </summary>
        public string GetProgressInfo()
        {
            if (!IsLoaded) return "未加载";
            return $"{CurrentNovel.Name} - 第{CurrentChapterIndex + 1}章 ({CurrentPage + 1}/{TotalPages}页)";
        }

        /// <summary>
        /// 保存阅读进度到书架
        /// </summary>
        public void SaveProgress()
        {
            if (!IsLoaded || CurrentNovel == null) return;
            
            try
            {
                // 使用 SourcePath 作为 BookId，与书架添加时保持一致
                string bookId = CurrentNovel.SourcePath;
                if (!string.IsNullOrEmpty(bookId))
                {
                    BookshelfStorage.Instance.UpdateProgress(bookId, CurrentChapterIndex);
                }
            }
            catch
            {
                // 忽略保存失败
            }
        }
    }
}
