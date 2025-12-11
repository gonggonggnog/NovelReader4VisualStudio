using Microsoft.VisualStudio.Shell;
using NovelReader.Commands;
using NovelReader.Options;
using NovelReader.Services;
using NovelReader.Views;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Task = System.Threading.Tasks.Task;

namespace NovelReader
{
    /// <summary>
    /// VS 摸鱼阅读器 Package
    /// </summary>
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(NovelReaderPackage.PackageGuidString)]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideOptionPage(typeof(GeneralOptionPage), "NovelReader", "常规设置", 0, 0, true)]
    [ProvideToolWindow(typeof(SettingsToolWindow))]
    public sealed class NovelReaderPackage : AsyncPackage
    {
        public const string PackageGuidString = "a8682ce8-8e18-4fa1-bd9f-d8cb578a57bf";

        /// <summary>
        /// 静态实例，供服务访问
        /// </summary>
        public static NovelReaderPackage Instance { get; private set; }

        /// <summary>
        /// 获取设置页面实例
        /// </summary>
        public GeneralOptionPage Options
        {
            get
            {
                return (GeneralOptionPage)GetDialogPage(typeof(GeneralOptionPage));
            }
        }


        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await this.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            // 设置静态实例
            Instance = this;

            // 初始化 Output Window 服务
            OutputWindowService.Instance.Initialize(this);
            
            // 初始化快捷键服务
            KeyBindingService.Instance.Initialize(this);

            // 初始化命令
            await NextChapterCommand.InitializeAsync(this);
            await PrevChapterCommand.InitializeAsync(this);
            await TocCommand.InitializeAsync(this);
            await BossKeyCommand.InitializeAsync(this);
            await OpenSettingsCommand.InitializeAsync(this);
            
            // 应用用户配置的快捷键
            try
            {
                KeyBindingService.Instance.ApplyKeyBindings(Options);
            }
            catch
            {
                // 忽略快捷键应用失败
            }

            // 设置内容更新回调
            ReadingSessionManager.Instance.OnContentChanged += content =>
            {
                _ = this.JoinableTaskFactory.RunAsync(async () =>
                {
                    await this.JoinableTaskFactory.SwitchToMainThreadAsync();
                    OutputWindowService.Instance.ClearAndPrint(content);
                });
            };
        }
    }
}

