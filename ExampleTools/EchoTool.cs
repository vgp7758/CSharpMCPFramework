using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.ExampleTools
{
    /// <summary>
    /// 回显工具示例
    /// </summary>
    public class EchoTool : McpToolBase
    {
        public override string Name => "echo";
        public override string Description => "返回输入的消息，用于测试和调试";
        public override object InputSchema => new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["message"] = new
                {
                    type = "string",
                    description = "要回显的消息"
                },
                ["repeat"] = new
                {
                    type = "integer",
                    description = "重复次数",
                    @default = 1
                },
                ["uppercase"] = new
                {
                    type = "boolean",
                    description = "是否转换为大写",
                    @default = false
                }
            },
            required = new[] { "message" }
        };

        protected override void ValidateArguments(JObject arguments)
        {
            var message = ParameterHelper.GetStringParameter(arguments, "message");
            if (string.IsNullOrEmpty(message))
            {
                throw new ArgumentException("消息不能为空");
            }
        }

        public override Task<object> ExecuteAsync(JObject arguments)
        {
            var message = ParameterHelper.GetRequiredStringParameter(arguments, "message");
            var repeat = ParameterHelper.GetIntParameter(arguments, "repeat", 1) ?? 1;
            var uppercase = ParameterHelper.GetBoolParameter(arguments, "uppercase", false) ?? false;

            if (repeat < 1 || repeat > 100)
            {
                throw new ArgumentException("重复次数必须在 1-100 之间");
            }

            var processedMessage = uppercase ? message.ToUpper() : message;
            var messages = Enumerable.Repeat(processedMessage, repeat).ToList();

            var result = new
            {
                original = message,
                processed = processedMessage,
                repeat = repeat,
                uppercase = uppercase,
                messages = messages,
                timestamp = DateTime.UtcNow
            };

            return Task.FromResult<object>(result);
        }
    }
}