using Newtonsoft.Json;
using System.Collections.Generic;

namespace NovelReader.Models
{
    /// <summary>
    /// 搜索 API 响应
    /// </summary>
    public class SearchApiResponse
    {
        [JsonProperty("code")]
        public int Code { get; set; }

        [JsonProperty("msg")]
        public string Message { get; set; }

        [JsonProperty("data")]
        public SearchData Data { get; set; }
    }

    /// <summary>
    /// 搜索数据
    /// </summary>
    public class SearchData
    {
        [JsonProperty("search")]
        public List<SearchResultItem> Search { get; set; }
    }

    /// <summary>
    /// 网络搜索结果项
    /// </summary>
    public class SearchResultItem
    {
        /// <summary>
        /// 书名
        /// </summary>
        [JsonProperty("book_name")]
        public string BookName { get; set; }

        /// <summary>
        /// 作者
        /// </summary>
        [JsonProperty("author")]
        public string Author { get; set; }

        /// <summary>
        /// 分类
        /// </summary>
        [JsonProperty("cate_name")]
        public string Category { get; set; }

        /// <summary>
        /// 连载状态
        /// </summary>
        [JsonProperty("status_str")]
        public string Status { get; set; }

        /// <summary>
        /// 简介
        /// </summary>
        [JsonProperty("intro")]
        public string Intro { get; set; }

        /// <summary>
        /// 目录页URL (如 /qb/16621/)
        /// </summary>
        [JsonProperty("book_list_url")]
        public string BookListUrl { get; set; }

        /// <summary>
        /// 详情页URL
        /// </summary>
        [JsonProperty("book_detail_url")]
        public string BookDetailUrl { get; set; }

        /// <summary>
        /// 封面相对路径 (如 /img/16/16621.jpg)
        /// </summary>
        [JsonProperty("cover")]
        public string Cover { get; set; }

        /// <summary>
        /// 最新章节名
        /// </summary>
        [JsonProperty("latest_chapter_name")]
        public string LatestChapter { get; set; }

        /// <summary>
        /// 最新章节URL
        /// </summary>
        [JsonProperty("latest_chapter_url")]
        public string LatestChapterUrl { get; set; }

        /// <summary>
        /// 带高亮的标题
        /// </summary>
        [JsonProperty("title")]
        public string Title { get; set; }

        /// <summary>
        /// 更新时间
        /// </summary>
        [JsonProperty("uptime")]
        public string UpdateTime { get; set; }

        #region 计算属性

        /// <summary>
        /// 从 URL 提取书籍ID (如从 /qb/16621/ 提取 16621)
        /// </summary>
        public string BookId
        {
            get
            {
                if (string.IsNullOrEmpty(BookListUrl)) return "";
                // /qb/16621/ -> 16621
                var parts = BookListUrl.Trim('/').Split('/');
                return parts.Length > 1 ? parts[1] : "";
            }
        }

        /// <summary>
        /// 完整封面URL
        /// </summary>
        public string CoverUrl => string.IsNullOrEmpty(Cover) ? "" : $"https://www.zigsun.com{Cover}";

        #endregion
    }
}
