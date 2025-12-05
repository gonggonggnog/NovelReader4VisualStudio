using NovelReader.Models;
using NovelReader.Providers;
using NovelReader.Services;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace NovelReader.Views
{
    /// <summary>
    /// 搜索网络小说窗口
    /// </summary>
    public partial class SearchWindow : Window
    {
        private readonly WebNovelProvider _provider;
        public ObservableCollection<SearchResultItem> SearchResults { get; } = new ObservableCollection<SearchResultItem>();
        public string Keyword { get; set; } = "";
        public SearchResultItem SelectedBook { get; private set; }
        
        public SearchWindow()
        {
            InitializeComponent();
            DataContext = this;
            _provider = new WebNovelProvider();
            
            // 回车键搜索
            txtKeyword.KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter)
                    BtnSearch_Click(s, null);
            };
        }

        private async void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            var keyword = txtKeyword.Text?.Trim();
            if (string.IsNullOrEmpty(keyword))
            {
                txtStatus.Text = "请输入搜索关键词";
                return;
            }

            try
            {
                btnSearch.IsEnabled = false;
                txtStatus.Text = "正在搜索...";
                SearchResults.Clear();

                var results = await _provider.SearchAsync(keyword);
                
                foreach (var item in results)
                {
                    SearchResults.Add(item);
                }

                txtStatus.Text = $"找到 {results.Count} 个结果";
            }
            catch (Exception ex)
            {
                txtStatus.Text = $"搜索失败: {ex.Message}";
            }
            finally
            {
                btnSearch.IsEnabled = true;
            }
        }

        private void LstResults_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            BtnRead_Click(sender, null);
        }

        private async void BtnRead_Click(object sender, RoutedEventArgs e)
        {
            var selected = lstResults.SelectedItem as SearchResultItem;
            if (selected == null)
            {
                txtStatus.Text = "请先选择一本书";
                return;
            }

            try
            {
                btnRead.IsEnabled = false;
                txtStatus.Text = $"正在加载《{selected.BookName}》...";

                // 加载小说目录
                var novel = await _provider.LoadNovelAsync(selected.BookId);
                
                if (novel != null && novel.ChapterList.Count > 0)
                {
                    // 加载第一章
                    var firstChapter = novel.ChapterList[0];
                    await _provider.GetChapterContentAsync(firstChapter);
                    
                    // 设置到阅读管理器 (传入 provider 以支持章节导航)
                    ReadingSessionManager.Instance.SetNovel(novel, _provider);
                    ReadingSessionManager.Instance.NavigateToChapter(0);
                    
                    SelectedBook = selected;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    txtStatus.Text = "加载失败：无法获取章节列表";
                }
            }
            catch (Exception ex)
            {
                txtStatus.Text = $"加载失败: {ex.Message}";
            }
            finally
            {
                btnRead.IsEnabled = true;
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
