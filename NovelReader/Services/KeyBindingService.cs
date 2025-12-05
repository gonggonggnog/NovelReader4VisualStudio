using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;
using System;
using System.Collections.Generic;

namespace NovelReader.Services
{
    /// <summary>
    /// 动态快捷键绑定服务
    /// </summary>
    public class KeyBindingService
    {
        private static KeyBindingService _instance;
        private static readonly object _lock = new object();
        
        private DTE2 _dte;
        private AsyncPackage _package;

        public static KeyBindingService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new KeyBindingService();
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 初始化服务
        /// </summary>
        public void Initialize(AsyncPackage package)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            _package = package;
            _dte = Package.GetGlobalService(typeof(DTE)) as DTE2;
        }

        /// <summary>
        /// 应用用户配置的快捷键
        /// </summary>
        public void ApplyKeyBindings(Options.GeneralOptionPage options)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            if (_dte == null || options == null) return;

            try
            {
                var commands = _dte.Commands;
                
                // 命令名称到用户配置的映射
                var bindings = new Dictionary<string, string>
                {
                    { "NovelReader.NextChapter", options.NextChapterKey },
                    { "NovelReader.PrevChapter", options.PrevChapterKey },
                    { "NovelReader.Toc", options.TocKey },
                    { "NovelReader.BossKey", options.BossKey }
                };

                foreach (var binding in bindings)
                {
                    try
                    {
                        SetCommandKeyBinding(commands, binding.Key, binding.Value);
                    }
                    catch
                    {
                        // 忽略单个命令绑定失败
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ApplyKeyBindings failed: {ex.Message}");
            }
        }

        /// <summary>
        /// 设置单个命令的快捷键
        /// </summary>
        private void SetCommandKeyBinding(EnvDTE.Commands commands, string commandName, string keyBinding)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            if (string.IsNullOrEmpty(keyBinding)) return;

            try
            {
                // 查找命令 - 尝试多种命名格式
                Command cmd = null;
                
                // 尝试完整名称
                foreach (Command c in commands)
                {
                    if (c.Name == commandName || 
                        c.Name.EndsWith("." + commandName.Split('.')[1]) ||
                        c.Name.Contains(commandName.Split('.')[1]))
                    {
                        cmd = c;
                        break;
                    }
                }

                if (cmd == null) return;

                // 转换快捷键格式: "Alt+Right" -> "Global::Alt+Right"
                string vsKeyBinding = ConvertToVSKeyBinding(keyBinding);
                
                // 设置快捷键
                cmd.Bindings = new object[] { vsKeyBinding };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SetCommandKeyBinding failed for {commandName}: {ex.Message}");
            }
        }

        /// <summary>
        /// 将用户友好的快捷键格式转换为 VS 格式
        /// </summary>
        private string ConvertToVSKeyBinding(string keyBinding)
        {
            // 用户输入: "Alt+Right", "Ctrl+Shift+N"
            // VS 格式: "Global::Alt+Right", "Text Editor::Ctrl+Shift+N"
            
            // 替换特殊键名
            keyBinding = keyBinding
                .Replace("Left", "Left Arrow")
                .Replace("Right", "Right Arrow")
                .Replace("Up", "Up Arrow")
                .Replace("Down", "Down Arrow");

            return $"Global::{keyBinding}";
        }

        /// <summary>
        /// 获取用户友好的当前快捷键绑定
        /// </summary>
        public string GetCurrentKeyBinding(string commandName)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            if (_dte == null) return null;

            try
            {
                foreach (Command cmd in _dte.Commands)
                {
                    if (cmd.Name.Contains(commandName.Split('.')[1]))
                    {
                        var bindings = cmd.Bindings as object[];
                        if (bindings != null && bindings.Length > 0)
                        {
                            string binding = bindings[0].ToString();
                            // 移除 "Global::" 前缀
                            if (binding.StartsWith("Global::"))
                                binding = binding.Substring(8);
                            // 恢复简短的键名
                            binding = binding
                                .Replace("Left Arrow", "Left")
                                .Replace("Right Arrow", "Right")
                                .Replace("Up Arrow", "Up")
                                .Replace("Down Arrow", "Down");
                            return binding;
                        }
                    }
                }
            }
            catch
            {
            }

            return null;
        }
    }
}
