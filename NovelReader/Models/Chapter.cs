namespace NovelReader.Models
{
    /// <summary>
    /// 章节数据模型
    /// </summary>
    public class Chapter
    {
        /// <summary>
        /// 章节标题
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// 章节正文内容
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// 网络源URL (本地源可为空或文件偏移)
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// 章节序号 (0-based)
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// 文件中的起始位置 (用于本地TXT大文件优化)
        /// </summary>
        public long FilePosition { get; set; }

        /// <summary>
        /// 章节内容长度 (用于本地TXT读取)
        /// </summary>
        public int ContentLength { get; set; }
    }
}
