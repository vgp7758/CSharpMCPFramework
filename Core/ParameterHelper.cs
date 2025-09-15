using System.Linq;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.Core
{
    /// <summary>
    /// 参数处理助手类
    /// </summary>
    public static class ParameterHelper
    {
        /// <summary>
        /// 智能解析工具参数，处理可能的包装问题
        /// </summary>
        public static JObject SmartParseParameters(JObject? parameters)
        {
            if (parameters == null)
                return new JObject();

            // 检查是否是被包装的参数格式
            // 情况1: 参数被包装在"args"键中
            if (parameters.ContainsKey("args") && parameters["args"] is JObject argsObj
                && parameters.ContainsKey("server_name") && parameters.ContainsKey("tool_name"))
            {
                return SmartParseParameters(argsObj);
            }

            // 情况2: 参数被包装在其他常见键中
            string[] wrapperKeys = { "parameters", "params", "arguments" };
            if (parameters.Count == 1)
            {
                var key = parameters.Properties().First().Name;
                if (wrapperKeys.Contains(key) && parameters[key] is JObject wrappedObj)
                {
                    return wrappedObj;
                }
            }

            // 情况3: 参数是正确的格式，直接返回
            return parameters;
        }

        /// <summary>
        /// 获取字符串参数
        /// </summary>
        public static string? GetStringParameter(JObject parameters, string key, string? defaultValue = null)
        {
            var value = parameters[key]?.ToString();
            return string.IsNullOrEmpty(value) ? defaultValue : value;
        }

        /// <summary>
        /// 获取必需的字符串参数
        /// </summary>
        public static string GetRequiredStringParameter(JObject parameters, string key)
        {
            var value = GetStringParameter(parameters, key);
            if (string.IsNullOrEmpty(value))
            {
                throw new ArgumentException($"参数 '{key}' 不能为空");
            }
            return value;
        }

        /// <summary>
        /// 获取整数参数
        /// </summary>
        public static int? GetIntParameter(JObject parameters, string key, int? defaultValue = null)
        {
            var value = parameters[key]?.ToString();
            if (string.IsNullOrEmpty(value))
                return defaultValue;

            if (int.TryParse(value, out var result))
                return result;

            return defaultValue;
        }

        /// <summary>
        /// 获取布尔参数
        /// </summary>
        public static bool? GetBoolParameter(JObject parameters, string key, bool? defaultValue = null)
        {
            var value = parameters[key]?.ToString();
            if (string.IsNullOrEmpty(value))
                return defaultValue;

            if (bool.TryParse(value, out var result))
                return result;

            return defaultValue;
        }

        /// <summary>
        /// 获取对象参数
        /// </summary>
        public static JObject? GetObjectParameter(JObject parameters, string key)
        {
            return parameters[key] as JObject;
        }
    }
}