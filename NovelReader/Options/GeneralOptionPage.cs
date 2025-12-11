using Microsoft.VisualStudio.Shell;
using System.ComponentModel;
using System.Drawing;

namespace NovelReader.Options
{
    /// <summary>
    /// 小说阅读器设置页面 (Tools -> Options -> NovelReader)
    /// </summary>
    public class GeneralOptionPage : DialogPage
    {
        #region 小说源设置

        private string _localFilePath = "";

        [Category("1. 小说源")]
        [DisplayName("本地文件路径")]
        [Description("本地TXT小说文件的完整路径")]
        public string LocalFilePath
        {
            get => _localFilePath;
            set => _localFilePath = value;
        }

        [Category("1. 小说源")]
        [DisplayName("默认阅读源")]
        [Description("默认使用的阅读源：Local=本地文件，Web=网络小说")]
        [DefaultValue(ReadingSource.Local)]
        [TypeConverter(typeof(EnumConverter))]
        public ReadingSource DefaultSource { get; set; } = ReadingSource.Local;

        #endregion

        #region 网络小说设置

        [Category("2. 网络小说")]
        [DisplayName("小说站点")]
        [Description("网络小说的站点地址")]
        [DefaultValue("https://www.zigsun.com")]
        public string WebSiteUrl { get; set; } = "https://www.zigsun.com";

        [Category("2. 网络小说")]
        [DisplayName("上次阅读的书籍ID")]
        [Description("上次阅读的网络小说ID，用于恢复阅读进度")]
        public string LastBookId { get; set; } = "";

        [Category("2. 网络小说")]
        [DisplayName("上次阅读的章节")]
        [Description("上次阅读的章节索引")]
        [DefaultValue(0)]
        public int LastChapterIndex { get; set; } = 0;

        #endregion

        #region 解析设置

        private string _chapterRegex = @"^第[零一二三四五六七八九十百千万0-9]+[章节卷集部篇回]";

        [Category("3. 解析设置")]
        [DisplayName("章节正则表达式")]
        [Description("用于识别本地TXT章节标题的正则表达式")]
        public string ChapterRegex
        {
            get => _chapterRegex;
            set => _chapterRegex = value;
        }

        #endregion

        #region 快捷键设置

        [Category("4. 快捷键")]
        [DisplayName("下一章")]
        [Description("下一章快捷键 (默认: Alt+Right)")]
        [DefaultValue("Alt+Right")]
        public string NextChapterKey { get; set; } = "Alt+Right";

        [Category("4. 快捷键")]
        [DisplayName("上一章")]
        [Description("上一章快捷键 (默认: Alt+Left)")]
        [DefaultValue("Alt+Left")]
        public string PrevChapterKey { get; set; } = "Alt+Left";

        [Category("4. 快捷键")]
        [DisplayName("老板键")]
        [Description("紧急隐藏快捷键，显示假的编译日志 (默认: Alt+B)")]
        [DefaultValue("Alt+B")]
        public string BossKey { get; set; } = "Alt+B";

        [Category("4. 快捷键")]
        [DisplayName("目录")]
        [Description("打开目录快捷键 (默认: Alt+T)")]
        [DefaultValue("Alt+T")]
        public string TocKey { get; set; } = "Alt+T";

        #endregion

        #region 显示设置

        [Category("5. 显示设置")]
        [DisplayName("字体名称")]
        [Description("阅读内容的字体名称")]
        [DefaultValue("Consolas")]
        public string FontFamily { get; set; } = "Consolas";

        [Category("5. 显示设置")]
        [DisplayName("字体大小")]
        [Description("阅读内容的字体大小 (8-24)")]
        [DefaultValue(11)]
        public int FontSize { get; set; } = 11;

        [Category("5. 显示设置")]
        [DisplayName("每次显示行数")]
        [Description("每次在输出窗口显示的文本行数（仅在使用固定行数时生效）")]
        [DefaultValue(30)]
        public int LinesPerPage { get; set; } = 30;

        [Category("5. 显示设置")]
        [DisplayName("显示时间戳")]
        [Description("是否在输出内容前显示时间戳（伪装成Build日志）")]
        [DefaultValue(true)]
        public bool ShowTimestamp { get; set; } = true;

        [Category("5. 显示设置")]
        [DisplayName("伪装模式")]
        [Description("是否开启伪装模式（内容格式化为类似编译输出）")]
        [DefaultValue(false)]
        public bool CamouflageMode { get; set; } = false;

        #endregion

        #region 阅读模式设置

        [Category("7. 阅读模式")]
        [DisplayName("阅读模式")]
        [Description("翻页模式：分页显示，按快捷键翻页/章；滚动模式：显示完整章节，按快捷键直接切换章节")]
        [DefaultValue(ReadingModeType.Paging)]
        [TypeConverter(typeof(EnumConverter))]
        public ReadingModeType ReadingMode { get; set; } = ReadingModeType.Paging;

        [Category("7. 阅读模式")]
        [DisplayName("使用固定行数")]
        [Description("开启后使用固定行数，关闭则自动根据输出窗口大小计算")]
        [DefaultValue(false)]
        public bool UseFixedLineCount { get; set; } = false;

        [Category("7. 阅读模式")]
        [DisplayName("固定每页行数")]
        [Description("使用固定行数时，每页显示的行数 (10-100)")]
        [DefaultValue(30)]
        public int FixedLinesPerPage { get; set; } = 30;

        [Category("7. 阅读模式")]
        [DisplayName("顶部偏移行数")]
        [Description("翻页后向下滚动的行数，用于避免标题被遮挡 (0-20)")]
        [DefaultValue(9)]
        public int ScrollOffsetLines { get; set; } = 9;

        #endregion

        #region 阅读进度

        [Category("6. 阅读进度")]
        [DisplayName("自动保存进度")]
        [Description("是否在切换章节时自动保存阅读进度")]
        [DefaultValue(true)]
        public bool AutoSaveProgress { get; set; } = true;

        [Category("6. 阅读进度")]
        [DisplayName("本地书籍当前章节")]
        [Description("本地书籍的当前阅读章节索引")]
        [DefaultValue(0)]
        public int LocalCurrentChapter { get; set; } = 0;

        [Category("6. 阅读进度")]
        [DisplayName("当前阅读位置")]
        [Description("当前章节内的阅读位置（行号）")]
        [DefaultValue(0)]
        public int CurrentLinePosition { get; set; } = 0;

        #endregion
    }

    /// <summary>
    /// 阅读源类型
    /// </summary>
    public enum ReadingSource
    {
        [Description("本地文件")]
        Local,
        
        [Description("网络小说")]
        Web
    }

    /// <summary>
    /// 阅读模式类型
    /// </summary>
    public enum ReadingModeType
    {
        [Description("翻页模式")]
        Paging,
        
        [Description("滚动模式")]
        Scrolling
    }
}
