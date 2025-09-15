using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.Core
{
    /// <summary>
    /// 通用MCP服务器实现
    /// </summary>
    public class GenericMcpServer : McpServerBase
    {
        private readonly ToolRegistry _toolRegistry;
        private readonly string _serverName;
        private readonly string _serverVersion;

        public GenericMcpServer(
            string serverName,
            string serverVersion,
            ToolRegistry toolRegistry,
            System.IO.Stream input,
            System.IO.Stream output,
            ILogger<GenericMcpServer> logger) : base(input, output, logger)
        {
            _serverName = serverName;
            _serverVersion = serverVersion;
            _toolRegistry = toolRegistry;
        }

        protected override object GetServerInfo()
        {
            return new
            {
                name = _serverName,
                version = _serverVersion
            };
        }

        protected override async Task<object[]> GetAvailableToolsAsync()
        {
            return await _toolRegistry.GetToolDefinitionsAsync();
        }

        protected override async Task<object> ExecuteToolAsync(string toolName, JObject arguments)
        {
            return await _toolRegistry.ExecuteToolAsync(toolName, arguments);
        }

        /// <summary>
        /// 注册工具
        /// </summary>
        public void RegisterTool(IMcpTool tool)
        {
            _toolRegistry.RegisterTool(tool);
        }

        /// <summary>
        /// 注册多个工具
        /// </summary>
        public void RegisterTools(params IMcpTool[] tools)
        {
            _toolRegistry.RegisterTools(tools);
        }
    }
}