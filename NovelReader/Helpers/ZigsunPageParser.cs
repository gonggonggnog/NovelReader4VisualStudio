using NovelReader.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace NovelReader.Helpers
{
    /// <summary>
    /// 笔趣阁 HTML 页面解析器
    /// </summary>
    public static class ZigsunPageParser
    {
        #region 目录页解析

        /// <summary>
        /// 从目录页 HTML 解析小说信息和章节列表
        /// </summary>
        public static Novel ParseBookPage(string html, string bookId)
        {
            var novel = new Novel
            {
                SourcePath = bookId,
                ChapterList = new List<Chapter>()
            };

            // 解析书名 - <meta property="og:novel:book_name" content="凡人修仙传"/>
            var nameMatch = Regex.Match(html, @"og:novel:book_name""\s*content=""([^""]+)""");
            if (nameMatch.Success)
                novel.Name = WebUtility.HtmlDecode(nameMatch.Groups[1].Value);

            // 解析作者 - <meta property="og:novel:author" content="忘语"/>
            var authorMatch = Regex.Match(html, @"og:novel:author""\s*content=""([^""]+)""");
            if (authorMatch.Success)
                novel.Author = WebUtility.HtmlDecode(authorMatch.Groups[1].Value);

            // 解析封面 - <meta property="og:image" content="..."/>
            var coverMatch = Regex.Match(html, @"og:image""\s*content=""([^""]+)""");
            if (coverMatch.Success)
                novel.CoverUrl = coverMatch.Groups[1].Value;

            // 解析简介 - <meta property="og:description" content="..."/>
            var descMatch = Regex.Match(html, @"og:description""\s*content=""([^""]+)""");
            if (descMatch.Success)
                novel.Description = WebUtility.HtmlDecode(descMatch.Groups[1].Value);

            // 解析章节列表 - <dd><a href="/qb/16621/9185526.html" title="第一章 山边小村">...</a></dd>
            var chapterPattern = @"<dd><a\s+href=""/qb/\d+/(\d+)\.html""\s+title=""([^""]+)""";
            var matches = Regex.Matches(html, chapterPattern);
            
            int index = 0;
            foreach (Match match in matches)
            {
                if (match.Success)
                {
                    novel.ChapterList.Add(new Chapter
                    {
                        Index = index++,
                        Title = WebUtility.HtmlDecode(match.Groups[2].Value),
                        Url = "https://www.zigsun.com/qb/" + bookId + "/" + match.Groups[1].Value + ".html"  // ChapterID, e.g. "9185526"
                    });
                }
            }

            return novel;
        }

        #endregion

        #region 章节内容解析

        /// <summary>
        /// 从章节页 HTML 解析正文内容
        /// </summary>
        public static string ParseChapterContent(string html)
        {
            Match contentMatch;
            
            // 尝试匹配 <div id="htmlContent"><p>...</p></div>
            contentMatch = Regex.Match(html, @"<div[^>]*id=""htmlContent""[^>]*>\s*<p>([\s\S]*?)</p>\s*</div>", RegexOptions.IgnoreCase);
            
            if (!contentMatch.Success)
            {
                // 尝试 <div id="htmlContent">...</div>
                contentMatch = Regex.Match(html, @"<div[^>]*id=""htmlContent""[^>]*>([\s\S]*?)</div>", RegexOptions.IgnoreCase);
            }
            
            if (!contentMatch.Success)
            {
                // 尝试 <div id="content">...</div>
                contentMatch = Regex.Match(html, @"<div[^>]*id=""content""[^>]*>([\s\S]*?)</div>", RegexOptions.IgnoreCase);
            }
            
            if (!contentMatch.Success)
            {
                // 尝试 class="content"
                contentMatch = Regex.Match(html, @"<div[^>]*class=""content""[^>]*>([\s\S]*?)</div>", RegexOptions.IgnoreCase);
            }

            if (!contentMatch.Success)
                return "无法解析章节内容";

            var content = contentMatch.Groups[1].Value;

            // 清理 HTML
            content = CleanHtmlContent(content);

            return content;
        }

        /// <summary>
        /// 清理 HTML 内容，转为纯文本
        /// </summary>
        private static string CleanHtmlContent(string html)
        {
            // 移除 script 标签
            html = Regex.Replace(html, @"<script[^>]*>[\s\S]*?</script>", "", RegexOptions.IgnoreCase);
            
            // 移除 style 标签
            html = Regex.Replace(html, @"<style[^>]*>[\s\S]*?</style>", "", RegexOptions.IgnoreCase);
            
            // 移除广告 div
            html = Regex.Replace(html, @"<div[^>]*class=""[^""]*ad[^""]*""[^>]*>[\s\S]*?</div>", "", RegexOptions.IgnoreCase);
            
            // <br> 和 <p> 转换行
            html = Regex.Replace(html, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"</p>", "\n", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<p[^>]*>", "", RegexOptions.IgnoreCase);
            
            // 移除所有其他 HTML 标签
            html = Regex.Replace(html, @"<[^>]+>", "");
            
            // HTML 实体解码
            html = WebUtility.HtmlDecode(html);
            
            // 清理多余空白
            html = Regex.Replace(html, @"[ \t]+", " ");
            html = Regex.Replace(html, @"\n{3,}", "\n\n");
            
            return html.Trim();
        }

        #endregion

        #region 搜索结果解析 (API JSON)

        /// <summary>
        /// 搜索 API 返回的是 JSON，这里仅做预留
        /// 实际搜索需要 POST 到 /api/search，带上 sign 参数
        /// </summary>
        public static List<SearchResultItem> ParseSearchApiResponse(string json)
        {
            var results = new List<SearchResultItem>();
            
            // TODO: 使用 Newtonsoft.Json 解析
            // var data = JsonConvert.DeserializeObject<SearchResponse>(json);
            // foreach (var item in data.search) { ... }
            
            return results;
        }

        #endregion
    }
}
