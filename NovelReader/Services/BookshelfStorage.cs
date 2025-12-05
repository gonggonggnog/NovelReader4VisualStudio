using Newtonsoft.Json;
using NovelReader.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NovelReader.Services
{
    /// <summary>
    /// 书架持久化存储服务
    /// </summary>
    public class BookshelfStorage
    {
        private static readonly string StorageFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NovelReader");
        
        private static readonly string BookshelfFile = Path.Combine(StorageFolder, "bookshelf.json");
        private static readonly string ProgressFile = Path.Combine(StorageFolder, "progress.json");

        private static BookshelfStorage _instance;
        public static BookshelfStorage Instance => _instance ?? (_instance = new BookshelfStorage());

        public BookshelfStorage()
        {
            // 确保存储目录存在
            if (!Directory.Exists(StorageFolder))
            {
                Directory.CreateDirectory(StorageFolder);
            }
        }

        #region 书架数据

        /// <summary>
        /// 书架数据结构
        /// </summary>
        public class BookshelfData
        {
            public List<BookEntry> Books { get; set; } = new List<BookEntry>();
        }

        /// <summary>
        /// 书籍条目 (精简版用于存储)
        /// </summary>
        public class BookEntry
        {
            public string BookId { get; set; }
            public string Name { get; set; }
            public string Author { get; set; }
            public string SourcePath { get; set; }
            public string CoverUrl { get; set; }
            public bool IsLocal { get; set; }
            public int CurrentChapter { get; set; }
            public int TotalChapters { get; set; }
            public DateTime LastReadTime { get; set; }
            /// <summary>
            /// 编码 CodePage (本地文件用，936=GBK, 65001=UTF8)
            /// </summary>
            public int EncodingCodePage { get; set; } = 65001;
        }

        /// <summary>
        /// 保存书架
        /// </summary>
        public void SaveBookshelf(IEnumerable<Novel> novels)
        {
            try
            {
                var data = new BookshelfData();
                foreach (var novel in novels)
                {
                    data.Books.Add(new BookEntry
                    {
                        BookId = novel.SourcePath,
                        Name = novel.Name,
                        Author = novel.Author,
                        SourcePath = novel.SourcePath,
                        CoverUrl = novel.CoverUrl,
                        IsLocal = !novel.SourcePath.StartsWith("http") && !novel.SourcePath.All(char.IsDigit),
                        CurrentChapter = novel.CurrentChapterIndex,
                        TotalChapters = novel.TotalChapters,
                        LastReadTime = DateTime.Now
                    });
                }

                var json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(BookshelfFile, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存书架失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 加载书架
        /// </summary>
        public BookshelfData LoadBookshelf()
        {
            try
            {
                if (File.Exists(BookshelfFile))
                {
                    var json = File.ReadAllText(BookshelfFile);
                    return JsonConvert.DeserializeObject<BookshelfData>(json) ?? new BookshelfData();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载书架失败: {ex.Message}");
            }
            return new BookshelfData();
        }

        /// <summary>
        /// 添加书籍到书架
        /// </summary>
        public void AddBook(Novel novel, int encodingCodePage = 65001)
        {
            var data = LoadBookshelf();
            
            // 检查是否已存在
            var existing = data.Books.Find(b => b.BookId == novel.SourcePath);
            if (existing != null)
            {
                // 更新
                existing.CurrentChapter = novel.CurrentChapterIndex;
                existing.LastReadTime = DateTime.Now;
                existing.EncodingCodePage = encodingCodePage;
            }
            else
            {
                // 新增
                data.Books.Add(new BookEntry
                {
                    BookId = novel.SourcePath,
                    Name = novel.Name,
                    Author = novel.Author,
                    SourcePath = novel.SourcePath,
                    CoverUrl = novel.CoverUrl,
                    IsLocal = !novel.SourcePath.All(char.IsDigit),
                    CurrentChapter = novel.CurrentChapterIndex,
                    TotalChapters = novel.TotalChapters,
                    LastReadTime = DateTime.Now,
                    EncodingCodePage = encodingCodePage
                });
            }

            var json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(BookshelfFile, json);
        }

        /// <summary>
        /// 从书架移除书籍
        /// </summary>
        public void RemoveBook(string bookId)
        {
            var data = LoadBookshelf();
            data.Books.RemoveAll(b => b.BookId == bookId);
            
            var json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(BookshelfFile, json);
        }

        /// <summary>
        /// 更新阅读进度
        /// </summary>
        public void UpdateProgress(string bookId, int chapterIndex)
        {
            var data = LoadBookshelf();
            var book = data.Books.Find(b => b.BookId == bookId);
            if (book != null)
            {
                book.CurrentChapter = chapterIndex;
                book.LastReadTime = DateTime.Now;
                
                var json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(BookshelfFile, json);
            }
        }

        #endregion
    }
}
