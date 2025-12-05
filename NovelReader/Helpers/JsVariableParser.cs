using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NovelReader.Helpers
{
    /// <summary>
    /// JavaScript 变量解析器
    /// 用于从 HTML 中提取混淆的 JS 变量值
    /// </summary>
    public static class JsVariableParser
    {
        // 匹配 var xxx = "yyy" 或 var xxx= "yyy" 或 var xxx  = "yyy" 的模式
        private static readonly Regex VarPattern = new Regex(
            @"var\s+(\w+)\s*=\s*[""']([^""']*)[""']",
            RegexOptions.Compiled);

        /// <summary>
        /// 从 HTML/JS 代码中提取所有变量
        /// </summary>
        /// <param name="html">包含 script 标签的 HTML</param>
        /// <returns>变量名 -> 值 的字典</returns>
        public static Dictionary<string, string> ParseAllVariables(string html)
        {
            var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            
            var matches = VarPattern.Matches(html);
            foreach (Match match in matches)
            {
                if (match.Success && match.Groups.Count >= 3)
                {
                    var name = match.Groups[1].Value;
                    var value = match.Groups[2].Value;
                    variables[name] = value;
                }
            }
            
            return variables;
        }

        /// <summary>
        /// 获取指定变量的值
        /// </summary>
        public static string GetVariable(string html, string varName)
        {
            var pattern = $@"var\s+{Regex.Escape(varName)}\s*=\s*[""']([^""']*)[""']";
            var match = Regex.Match(html, pattern);
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>
        /// 获取 sign 参数 (最重要的反爬参数)
        /// </summary>
        public static string GetSign(string html)
        {
            return GetVariable(html, "sign");
        }

        /// <summary>
        /// 批量获取指定变量
        /// </summary>
        public static Dictionary<string, string> GetVariables(string html, params string[] varNames)
        {
            var result = new Dictionary<string, string>();
            foreach (var name in varNames)
            {
                var value = GetVariable(html, name);
                if (value != null)
                {
                    result[name] = value;
                }
            }
            return result;
        }

        /// <summary>
        /// 打印所有解析到的变量 (调试用)
        /// </summary>
        public static void DebugPrintVariables(string html)
        {
            var vars = ParseAllVariables(html);
            System.Diagnostics.Debug.WriteLine($"=== 解析到 {vars.Count} 个变量 ===");
            foreach (var kv in vars)
            {
                System.Diagnostics.Debug.WriteLine($"  {kv.Key} = \"{kv.Value}\"");
            }
        }
    }
}
