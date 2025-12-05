using Microsoft.VisualStudio.Shell;
using NovelReader.Services;
using NovelReader.Views;
using System;
using System.ComponentModel.Design;
using Task = System.Threading.Tasks.Task;

namespace NovelReader.Commands
{
    /// <summary>
    /// 打开目录命令
    /// </summary>
    internal sealed class TocCommand
    {
        public const int CommandId = 0x0107;
        public static readonly Guid CommandSet = new Guid("b9793cf3-4e21-4f8a-8c5d-1a2b3c4d5e6f");
        
        private readonly AsyncPackage _package;

        private TocCommand(AsyncPackage package, IMenuCommandService commandService)
        {
            _package = package ?? throw new ArgumentNullException(nameof(package));
            
            var menuCommandID = new CommandID(CommandSet, CommandId);
            var menuItem = new MenuCommand(Execute, menuCommandID);
            commandService.AddCommand(menuItem);
        }

        public static TocCommand Instance { get; private set; }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            Instance = new TocCommand(package, commandService);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            if (!ReadingSessionManager.Instance.IsLoaded)
            {
                System.Windows.MessageBox.Show("请先加载小说", "提示");
                return;
            }

            var tocWindow = new TocWindow();
            if (tocWindow.ShowDialog() == true && tocWindow.SelectedChapterIndex >= 0)
            {
                _ = ReadingSessionManager.Instance.GoToChapterAsync(tocWindow.SelectedChapterIndex);
            }
        }
    }
}
