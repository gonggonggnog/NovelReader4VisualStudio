using Microsoft.VisualStudio.Shell;
using Microsoft.Win32;
using NovelReader.Providers;
using NovelReader.Services;
using System;
using System.ComponentModel.Design;
using Task = System.Threading.Tasks.Task;

namespace NovelReader.Commands
{
    /// <summary>
    /// 打开小说命令
    /// </summary>
    internal sealed class OpenNovelCommand
    {
        public const int CommandId = 0x0103;
        public static readonly Guid CommandSet = new Guid("b9793cf3-4e21-4f8a-8c5d-1a2b3c4d5e6f");
        
        private readonly AsyncPackage _package;

        private OpenNovelCommand(AsyncPackage package, IMenuCommandService commandService)
        {
            _package = package ?? throw new ArgumentNullException(nameof(package));
            
            if (commandService == null)
                throw new ArgumentNullException(nameof(commandService));

            var menuCommandID = new CommandID(CommandSet, CommandId);
            var menuItem = new MenuCommand(Execute, menuCommandID);
            commandService.AddCommand(menuItem);
        }

        public static OpenNovelCommand Instance { get; private set; }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            Instance = new OpenNovelCommand(package, commandService);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            // 打开文件选择对话框
            var dialog = new OpenFileDialog
            {
                Title = "选择小说文件",
                Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
                FilterIndex = 1
            };

            if (dialog.ShowDialog() == true)
            {
                _ = LoadNovelAsync(dialog.FileName);
            }
        }

        private async Task LoadNovelAsync(string filePath)
        {
            try
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                OutputWindowService.Instance.PrintLoading();
                
                var provider = new LocalTxtProvider();
                await ReadingSessionManager.Instance.LoadNovelAsync(provider, filePath);
                
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                var content = await ReadingSessionManager.Instance.GetDisplayContentAsync();
                OutputWindowService.Instance.ClearAndPrint(content);
            }
            catch (Exception ex)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                OutputWindowService.Instance.ClearAndPrint($"加载失败: {ex.Message}");
            }
        }
    }
}
