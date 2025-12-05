using Newtonsoft.Json;
using NovelReader.Helpers;
using NovelReader.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace NovelReader.Providers
{
    /// <summary>
    /// 网络小说提供者 (zigsun.com)
    /// </summary>
    public class WebNovelProvider : IReaderProvider
    {
        private const string BaseUrl = "https://www.zigsun.com";
        private const string SearchUrl = BaseUrl + "/user/search.html";
        private const string SearchPostUrl = BaseUrl + "/api/search";
        private const string TocUrlTemplate = BaseUrl + "/qb/{0}/";
        private const string ChapterUrlTemplate = BaseUrl + "/qb/{0}/{1}.html";
        
        private readonly HttpClient _httpClient;
        private readonly CookieContainer _cookieContainer;
        private string _currentBookId;
        private bool _isSessionInitialized;

        public WebNovelProvider()
        {
            _cookieContainer = new CookieContainer();
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                CookieContainer = _cookieContainer,
                UseCookies = true
            };
            
            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            
            // 设置请求头，伪装成浏览器
            _httpClient.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36 Edg/142.0.0.0");
            _httpClient.DefaultRequestHeaders.Add("Accept", 
                "text/html,application/xhtml+xml,application/xml;q=0.9,image/webp,*/*;q=0.8");
            _httpClient.DefaultRequestHeaders.Add("Accept-Language", "zh-CN,zh;q=0.9,en;q=0.8");
            _httpClient.DefaultRequestHeaders.Add("Referer", BaseUrl + "/");
        }
        /// <summary>
        /// 核心：确保 SID 存在的初始化方法
        /// </summary>
        private async Task EnsureSessionAsync()
        {
            if (_isSessionInitialized) return;

            try
            {
                // 1. 访问首页。
                // 服务器会在 Response Header 里返回 Set-Cookie: SID=xxxxxx
                // HttpClient 会自动把它存进 _cookieContainer
                await _httpClient.GetAsync("https://www.zigsun.com/");

                // 检查一下是否拿到 SID (仅用于调试，实际可去掉)
                var cookies = _cookieContainer.GetCookies(new Uri("https://www.zigsun.com"));
                if (cookies["SID"] != null)
                {
                    // 成功拿到 Session
                    _isSessionInitialized = true;
                }
            }
            catch
            {
                // 忽略网络错误，留给后续请求处理
            }
        }
        /// <summary>
        /// 搜索小说
        /// </summary>
        public async Task<List<SearchResultItem>> SearchAsync(string keyword)
        {
            await EnsureSessionAsync();
         
            var results = new List<SearchResultItem>();
            
            try
            {
                // 1. 先访问搜索页面获取 sign 等参数
                var searchPageUrl = $"{SearchUrl}?q={Uri.EscapeDataString(keyword)}";
                var response = await _httpClient.GetAsync(searchPageUrl);
                
                if (response.IsSuccessStatusCode)
                {
                    var html = await response.Content.ReadAsStringAsync();
                    var dic = JsVariableParser.ParseAllVariables(html);
                    dic["q"] = keyword;  // 添加搜索关键词
                    
                    // 2. 发送 POST 请求到 API
                    var postResponse = await _httpClient.PostAsync(SearchPostUrl, new FormUrlEncodedContent(dic));
                    
                    if (postResponse.IsSuccessStatusCode)
                    {
                        var json = await postResponse.Content.ReadAsStringAsync();
                        var apiResponse = JsonConvert.DeserializeObject<SearchApiResponse>(json);
                        
                        if (apiResponse?.Code == 0 && apiResponse.Data?.Search != null)
                        {
                            results = apiResponse.Data.Search;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"搜索失败: {ex.Message}");
            }
            
            return results;
        }

        /// <summary>
        /// 加载小说目录
        /// </summary>
        public async Task<Novel> LoadNovelAsync(string bookId)
        {
            await EnsureSessionAsync();
            _currentBookId = bookId;
            var novel = new Novel
            {
                SourcePath = bookId,
                ChapterList = new List<Chapter>()
            };
            
            try
            {
                var url = string.Format(TocUrlTemplate, bookId);
                var response = await _httpClient.GetAsync(url);
                
                if (response.IsSuccessStatusCode)
                {
                    var htmlStr = await response.Content.ReadAsStringAsync();
                    return ZigsunPageParser.ParseBookPage(htmlStr, bookId);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载目录失败: {ex.Message}");
            }
            
            return novel;
        }

        /// <summary>
        /// 获取章节内容
        /// </summary>
        public async Task<Chapter> GetChapterContentAsync(Chapter chapter)
        {
            await EnsureSessionAsync();
            try
            {
                var url = chapter.Url;
                if (!url.StartsWith("http"))
                {
                    url = BaseUrl + "/qb/" +chapter.Url + ".html";
                }
                
                var html = await _httpClient.GetStringAsync(url);
                chapter.Content = ZigsunPageParser.ParseChapterContent(html);
            }
            catch (Exception ex)
            {
                chapter.Content = $"加载失败: {ex.Message}";
            }
            
            return chapter;
        }
    }
}
