using System.Collections.Generic;

namespace NovelReader.Models
{
    /// <summary>
    /// 小说数据模型
    /// </summary>
    public class Novel
    {
        /// <summary>
        /// 唯一标识 (网络小说ID或本地文件路径)
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// 小说名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 作者
        /// </summary>
        public string Author { get; set; }

        /// <summary>
        /// 章节目录列表
        /// </summary>
        public List<Chapter> ChapterList { get; set; } = new List<Chapter>();

        /// <summary>
        /// 当前阅读章节索引
        /// </summary>
        public int CurrentChapterIndex { get; set; }

        /// <summary>
        /// 数据源路径 (本地文件路径或网络BookID)
        /// </summary>
        public string SourcePath { get; set; }

        /// <summary>
        /// 总章节数
        /// </summary>
        public int TotalChapters => ChapterList?.Count ?? 0;

        public string CoverUrl { get; internal set; }
        public string Description { get; internal set; }
    }
}
