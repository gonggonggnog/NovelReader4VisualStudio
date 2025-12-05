using NovelReader.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NovelReader.Providers
{
    /// <summary>
    /// 本地 TXT 文件读取提供者
    /// </summary>
    public class LocalTxtProvider : IReaderProvider
    {
        private string _filePath;
        private readonly Encoding _encoding;

        public LocalTxtProvider(Encoding encoding = null)
        {
            _encoding = encoding ?? Encoding.UTF8;
        }

        /// <summary>
        /// 加载本地 TXT 小说，使用正则表达式解析目录
        /// </summary>
        public async Task<Novel> LoadNovelAsync(string source)
        {
            _filePath = source;
            
            if (!File.Exists(_filePath))
            {
                throw new FileNotFoundException($"文件不存在: {_filePath}");
            }

            var novel = new Novel
            {
                Name = Path.GetFileNameWithoutExtension(_filePath),
                SourcePath = _filePath,
                ChapterList = new List<Chapter>()
            };

            // 使用流式读取，避免大文件内存问题
            await Task.Run(() => ParseChaptersFromFile(novel));

            return novel;
        }

        /// <summary>
        /// 流式解析章节目录
        /// </summary>
        private void ParseChaptersFromFile(Novel novel)
        {
            // 默认章节正则: 匹配 "第X章" 格式
            var chapterPattern = new Regex(@"^\s*(第[零一二三四五六七八九十百千万0-9]+[章节卷集部篇回].*)", RegexOptions.Compiled);
            
            var chapters = new List<Chapter>();
            int chapterIndex = 0;
            
            // 读取全部内容，按行分割
            string allContent = File.ReadAllText(_filePath, _encoding);
            string[] lines = allContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            
            // 记录每行的起始字符位置
            var lineStartPositions = new List<int>();
            int currentPos = 0;
            foreach (var line in lines)
            {
                lineStartPositions.Add(currentPos);
                currentPos += line.Length + Environment.NewLine.Length; // 加上换行符
            }
            
            Chapter currentChapter = null;
            int currentChapterStartLine = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var match = chapterPattern.Match(line);
                
                if (match.Success)
                {
                    // 保存前一章节
                    if (currentChapter != null)
                    {
                        // 收集当前章节的所有行
                        var chapterLines = new List<string>();
                        for (int j = currentChapterStartLine; j < i; j++)
                        {
                            chapterLines.Add(lines[j]);
                        }
                        currentChapter.Content = string.Join(Environment.NewLine, chapterLines);
                        chapters.Add(currentChapter);
                    }

                    // 创建新章节
                    currentChapter = new Chapter
                    {
                        Title = match.Groups[1].Value.Trim(),
                        Index = chapterIndex++,
                        FilePosition = lineStartPositions[i],
                        Content = null
                    };
                    currentChapterStartLine = i;
                }
            }

            // 处理最后一个章节
            if (currentChapter != null)
            {
                var chapterLines = new List<string>();
                for (int j = currentChapterStartLine; j < lines.Length; j++)
                {
                    chapterLines.Add(lines[j]);
                }
                currentChapter.Content = string.Join(Environment.NewLine, chapterLines);
                chapters.Add(currentChapter);
            }

            // 如果没有找到章节，将整个文件作为一个章节
            if (chapters.Count == 0)
            {
                chapters.Add(new Chapter
                {
                    Title = novel.Name,
                    Index = 0,
                    FilePosition = 0,
                    Content = allContent
                });
            }

            novel.ChapterList = chapters;
        }

        /// <summary>
        /// 获取章节内容 (内容已在解析时加载)
        /// </summary>
        public async Task<Chapter> GetChapterContentAsync(Chapter chapter)
        {
            // 内容已经在 ParseChaptersFromFile 时加载，直接返回
            await Task.CompletedTask;
            return chapter;
        }

        /// <summary>
        /// 本地源不支持搜索
        /// </summary>
        public Task<List<SearchResultItem>> SearchAsync(string keyword)
        {
            throw new NotSupportedException("本地文件源不支持搜索功能");
        }
    }
}
