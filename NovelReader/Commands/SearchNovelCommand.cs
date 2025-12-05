using Microsoft.VisualStudio.Shell;
using NovelReader.Views;
using System;
using System.ComponentModel.Design;
using Task = System.Threading.Tasks.Task;

namespace NovelReader.Commands
{
    /// <summary>
    /// 搜索网络小说命令
    /// </summary>
    internal sealed class SearchNovelCommand
    {
        public const int CommandId = 0x0104;
        public static readonly Guid CommandSet = new Guid("b9793cf3-4e21-4f8a-8c5d-1a2b3c4d5e6f");
        
        private readonly AsyncPackage _package;

        private SearchNovelCommand(AsyncPackage package, IMenuCommandService commandService)
        {
            _package = package ?? throw new ArgumentNullException(nameof(package));
            
            var menuCommandID = new CommandID(CommandSet, CommandId);
            var menuItem = new MenuCommand(Execute, menuCommandID);
            commandService.AddCommand(menuItem);
        }

        public static SearchNovelCommand Instance { get; private set; }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            Instance = new SearchNovelCommand(package, commandService);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            try
            {
                var searchWindow = new SearchWindow();
                searchWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"打开搜索窗口失败: {ex.Message}");
            }
        }
    }
}
