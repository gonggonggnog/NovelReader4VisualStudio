using Microsoft.Win32;
using NovelReader.Models;
using NovelReader.Providers;
using NovelReader.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace NovelReader.Views
{
    /// <summary>
    /// 设置控件 - 包含书架、快捷键、显示设置
    /// </summary>
    public partial class SettingsControl : UserControl
    {
        public ObservableCollection<BookshelfStorage.BookEntry> Bookshelf { get; } = new ObservableCollection<BookshelfStorage.BookEntry>();
        
        public SettingsControl()
        {
            InitializeComponent();
            lstBookshelf.ItemsSource = Bookshelf;
            LoadSettings();
            RefreshBookshelf();
            
            // 页面可见时刷新书架
            this.IsVisibleChanged += SettingsControl_IsVisibleChanged;
        }

        private void SettingsControl_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue)
            {
                RefreshBookshelf();
                LoadSettings(); // 每次显示时重新加载设置
            }
        }

        #region 书架功能

        private void RefreshBookshelf()
        {
            Bookshelf.Clear();
            
            // 从持久化存储加载书架
            var data = BookshelfStorage.Instance.LoadBookshelf();
            foreach (var book in data.Books.OrderByDescending(b => b.LastReadTime))
            {
                Bookshelf.Add(book);
            }
            
            txtEmptyHint.Visibility = Bookshelf.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnAddLocal_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "文本文件|*.txt|所有文件|*.*",
                Title = "选择小说文件"
            };
            
            if (dialog.ShowDialog() == true)
            {
                // 显示编码选择对话框
                var encodingChoice = MessageBox.Show(
                    "请选择文件编码格式：\n\n" +
                    "【是】UTF-8 编码 (推荐，适用于大多数新文件)\n" +
                    "【否】GB2312/GBK 编码 (适用于老旧中文文件，如果UTF-8乱码请选这个)\n" +
                    "【取消】取消操作",
                    "选择编码",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (encodingChoice == MessageBoxResult.Cancel)
                    return;

                System.Text.Encoding encoding;
                if (encodingChoice == MessageBoxResult.Yes)
                {
                    encoding = System.Text.Encoding.UTF8;
                }
                else
                {
                    // GB2312/GBK 编码 (CodePage 936)
                    encoding = System.Text.Encoding.GetEncoding(936);
                }

                try
                {
                    var provider = new LocalTxtProvider(encoding);
                    _ = LoadLocalNovelAsync(provider, dialog.FileName, encoding.CodePage);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async System.Threading.Tasks.Task LoadLocalNovelAsync(LocalTxtProvider provider, string filePath, int encodingCodePage)
        {
            try
            {
                var novel = await provider.LoadNovelAsync(filePath);
                if (novel != null && novel.ChapterList.Count > 0)
                {
                    // 保存到持久化存储（包含编码信息）
                    BookshelfStorage.Instance.AddBook(novel, encodingCodePage);
                    
                    // 设置到阅读管理器
                    ReadingSessionManager.Instance.SetNovel(novel, provider);
                    
                    // 刷新书架
                    RefreshBookshelf();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            var searchWindow = new SearchWindow();
            if (searchWindow.ShowDialog() == true)
            {
                // 搜索窗口加载成功后，保存到书架
                var currentNovel = ReadingSessionManager.Instance.CurrentNovel;
                if (currentNovel != null)
                {
                    BookshelfStorage.Instance.AddBook(currentNovel);
                }
                RefreshBookshelf();
            }
        }

        private void LstBookshelf_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var entry = lstBookshelf.SelectedItem as BookshelfStorage.BookEntry;
            if (entry != null)
            {
                _ = ContinueReadingAsync(entry);
            }
        }

        private void BtnContinueRead_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var entry = button?.Tag as BookshelfStorage.BookEntry;
            if (entry != null)
            {
                _ = ContinueReadingAsync(entry);
            }
        }

        private async System.Threading.Tasks.Task ContinueReadingAsync(BookshelfStorage.BookEntry entry)
        {
            try
            {
                // 判断是本地还是网络小说
                if (entry.IsLocal)
                {
                    // 使用保存的编码
                    var encoding = System.Text.Encoding.GetEncoding(entry.EncodingCodePage);
                    var provider = new LocalTxtProvider(encoding);
                    var novel = await provider.LoadNovelAsync(entry.SourcePath);
                    if (novel != null)
                    {
                        novel.CurrentChapterIndex = entry.CurrentChapter;
                        ReadingSessionManager.Instance.SetNovel(novel, provider);
                        ReadingSessionManager.Instance.NavigateToChapter(entry.CurrentChapter);
                    }
                }
                else
                {
                    var provider = new WebNovelProvider();
                    var novel = await provider.LoadNovelAsync(entry.BookId);
                    if (novel != null)
                    {
                        novel.CurrentChapterIndex = entry.CurrentChapter;
                        // 加载当前章节内容
                        if (entry.CurrentChapter < novel.ChapterList.Count)
                        {
                            await provider.GetChapterContentAsync(novel.ChapterList[entry.CurrentChapter]);
                        }
                        ReadingSessionManager.Instance.SetNovel(novel, provider);
                        ReadingSessionManager.Instance.NavigateToChapter(entry.CurrentChapter);
                    }
                }

                // 更新最后阅读时间
                BookshelfStorage.Instance.UpdateProgress(entry.BookId, entry.CurrentChapter);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRemoveBook_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var entry = button?.Tag as BookshelfStorage.BookEntry;
            if (entry != null)
            {
                var result = MessageBox.Show($"确定要从书架移除《{entry.Name}》吗？", "确认", 
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    BookshelfStorage.Instance.RemoveBook(entry.BookId);
                    RefreshBookshelf();
                }
            }
        }

        #endregion

        #region 设置加载与保存

        private Options.GeneralOptionPage GetOptionPage()
        {
            return NovelReaderPackage.Instance?.Options;
        }

        private bool _isLoading = false;

        private void LoadSettings()
        {
            _isLoading = true;
            try
            {
                var options = GetOptionPage();
                if (options == null) return;

                // 阅读模式
                rbPagingMode.IsChecked = options.ReadingMode == Options.ReadingModeType.Paging;
                rbScrollingMode.IsChecked = options.ReadingMode == Options.ReadingModeType.Scrolling;
                
                // 固定行数设置
                chkUseFixedLines.IsChecked = options.UseFixedLineCount;
                sliderFixedLines.Value = options.FixedLinesPerPage;
                UpdateFixedLinesVisibility();
                
                // 顶部偏移
                sliderScrollOffset.Value = options.ScrollOffsetLines;
            }
            finally
            {
                _isLoading = false;
            }
        }

        public void SaveSettings()
        {
            var options = GetOptionPage();
            if (options == null) return;
            
            // 检查控件是否已初始化
            if (rbPagingMode == null || chkUseFixedLines == null || sliderFixedLines == null || sliderScrollOffset == null)
                return;

            // 阅读模式
            options.ReadingMode = rbPagingMode.IsChecked == true 
                ? Options.ReadingModeType.Paging 
                : Options.ReadingModeType.Scrolling;
            
            // 固定行数设置
            options.UseFixedLineCount = chkUseFixedLines.IsChecked == true;
            options.FixedLinesPerPage = (int)sliderFixedLines.Value;
            
            // 顶部偏移
            options.ScrollOffsetLines = (int)sliderScrollOffset.Value;
            
            // 持久化保存设置
            options.SaveSettingsToStorage();
        }

        #endregion

        #region 阅读模式设置事件

        private void ReadingMode_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            SaveSettings();
        }

        private void UseFixedLines_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            UpdateFixedLinesVisibility();
            SaveSettings();
        }

        private void UpdateFixedLinesVisibility()
        {
            if (gridFixedLines != null)
            {
                gridFixedLines.Opacity = chkUseFixedLines.IsChecked == true ? 1.0 : 0.5;
                gridFixedLines.IsEnabled = chkUseFixedLines.IsChecked == true;
            }
        }

        private void FixedLines_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isLoading) return;
            SaveSettings();
        }

        private void ScrollOffset_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isLoading) return;
            SaveSettings();
        }

        #endregion
    }
}
