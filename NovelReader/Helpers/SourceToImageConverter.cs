using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace NovelReader.Helpers
{
    /// <summary>
    /// 将封面URL或路径转换为ImageSource
    /// </summary>
    public class SourceToImageConverter : IValueConverter
    {
        private static BitmapImage _defaultCover;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (value is string source && !string.IsNullOrWhiteSpace(source))
                {
                    // HTTP/HTTPS URL
                    if (source.StartsWith("http://") || source.StartsWith("https://"))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(source, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        return bitmap;
                    }
                    
                    // 本地文件路径
                    if (File.Exists(source))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(source, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        return bitmap;
                    }
                }
            }
            catch
            {
                // 忽略异常，返回默认封面
            }

            // 返回默认封面
            return GetDefaultCover();
        }

        private static BitmapImage GetDefaultCover()
        {
            if (_defaultCover == null)
            {
                _defaultCover = new BitmapImage();
                _defaultCover.BeginInit();
                // 使用内嵌的默认封面图片
                _defaultCover.UriSource = new Uri("pack://application:,,,/NovelReader;component/Sources/NoCover.png", UriKind.Absolute);
                _defaultCover.CacheOption = BitmapCacheOption.OnLoad;
                _defaultCover.EndInit();
                _defaultCover.Freeze();
            }
            return _defaultCover;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
