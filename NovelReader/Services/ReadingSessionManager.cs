using NovelReader.Models;
using NovelReader.Providers;
using System;
using System.Collections.Generic;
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
        /// 下一章
        /// </summary>
        public async Task MoveToNextAsync()
        {
            if (!IsLoaded) return;
            
            if (CurrentChapterIndex < CurrentNovel.TotalChapters - 1)
            {
                CurrentChapterIndex++;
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
        /// 上一章
        /// </summary>
        public async Task MoveToPrevAsync()
        {
            if (!IsLoaded) return;
            
            if (CurrentChapterIndex > 0)
            {
                CurrentChapterIndex--;
                await PreloadChaptersAsync();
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
                await PreloadChaptersAsync();
                await RefreshDisplayAsync();
                
                // 保存阅读进度
                SaveProgress();
            }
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
        /// 获取当前显示内容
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
                else
                {
                    await _provider.GetChapterContentAsync(currentChapter);
                }
            }

            // 构建显示内容
            var sb = new System.Text.StringBuilder();
            // 章节信息头
            sb.AppendLine($"═══════════════════════════════════════════════════════════════");
            sb.AppendLine($"  [{CurrentChapterIndex + 1}/{CurrentNovel.TotalChapters}] {currentChapter.Title}");
            sb.AppendLine($"═══════════════════════════════════════════════════════════════");
            sb.AppendLine();
            
            // 章节正文
            sb.AppendLine(currentChapter.Content);
            
            sb.AppendLine();
            sb.AppendLine($"───────────────────────────────────────────────────────────────");
            sb.AppendLine($"  [Alt+[] 上一章  |  [Alt+]] 下一章  |  [Alt+B] 老板键");
            sb.AppendLine($"───────────────────────────────────────────────────────────────");

            return sb.ToString();
        }

        /// <summary>
        /// 获取当前阅读进度信息
        /// </summary>
        public string GetProgressInfo()
        {
            if (!IsLoaded) return "未加载";
            return $"{CurrentNovel.Name} - {CurrentChapterIndex + 1}/{CurrentNovel.TotalChapters}";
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
