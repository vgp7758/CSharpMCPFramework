using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.ExampleTools
{
    /// <summary>
    /// Ping工具示例
    /// </summary>
    public class PingTool : McpToolBase
    {
        public override string Name => "ping";
        public override string Description => "检查服务器是否在线并返回 pong 响应";
        public override object InputSchema => new
        {
            type = "object",
            properties = new
            {
                message = new
                {
                    type = "string",
                    description = "可选的自定义消息"
                }
            },
            required = new string[0]
        };

        public override Task<object> ExecuteAsync(JObject arguments)
        {
            var message = ParameterHelper.GetStringParameter(arguments, "message", "pong");
            var result = new
            {
                response = message,
                timestamp = DateTime.UtcNow,
                status = "ok"
            };

            return Task.FromResult<object>(result);
        }
    }
}