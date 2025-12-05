using NovelReader.Models;
using NovelReader.Services;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace NovelReader.Views
{
    /// <summary>
    /// 小说目录窗口
    /// </summary>
    public partial class TocWindow : Window
    {
        private List<Chapter> _allChapters;
        public int SelectedChapterIndex { get; private set; } = -1;

        public TocWindow()
        {
            InitializeComponent();
            LoadChapters();
        }

        private void LoadChapters()
        {
            var novel = ReadingSessionManager.Instance.CurrentNovel;
            if (novel == null)
            {
                txtTitle.Text = "未加载小说";
                return;
            }

            txtTitle.Text = $"《{novel.Name}》 共 {novel.TotalChapters} 章";
            _allChapters = novel.ChapterList;
            lstChapters.ItemsSource = _allChapters;
            
            // 滚动到当前章节
            var currentIndex = ReadingSessionManager.Instance.CurrentChapterIndex;
            if (currentIndex >= 0 && currentIndex < _allChapters.Count)
            {
                lstChapters.SelectedIndex = currentIndex;
                lstChapters.ScrollIntoView(lstChapters.SelectedItem);
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_allChapters == null) return;

            var keyword = txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(keyword))
            {
                lstChapters.ItemsSource = _allChapters;
            }
            else
            {
                lstChapters.ItemsSource = _allChapters
                    .Where(c => c.Title.Contains(keyword))
                    .ToList();
            }
        }

        private void LstChapters_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            GotoSelectedChapter();
        }

        private void BtnGoto_Click(object sender, RoutedEventArgs e)
        {
            GotoSelectedChapter();
        }

        private void GotoSelectedChapter()
        {
            var selected = lstChapters.SelectedItem as Chapter;
            if (selected != null)
            {
                SelectedChapterIndex = selected.Index;
                DialogResult = true;
                Close();
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
