using NovelReader.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NovelReader.Providers
{
    /// <summary>
    /// 阅读器数据源提供者接口
    /// </summary>
    public interface IReaderProvider
    {
        /// <summary>
        /// 加载小说 (解析目录)
        /// </summary>
        /// <param name="source">数据源 (本地文件路径或网络URL/BookID)</param>
        /// <returns>包含目录的小说对象</returns>
        Task<Novel> LoadNovelAsync(string source);

        /// <summary>
        /// 获取章节内容
        /// </summary>
        /// <param name="chapter">章节对象 (需要Index或Url)</param>
        /// <returns>填充了Content的章节对象</returns>
        Task<Chapter> GetChapterContentAsync(Chapter chapter);

        /// <summary>
        /// 搜索小说 (仅网络源使用)
        /// </summary>
        /// <param name="keyword">搜索关键词</param>
        /// <returns>搜索结果列表</returns>
        Task<List<SearchResultItem>> SearchAsync(string keyword);
    }
}
