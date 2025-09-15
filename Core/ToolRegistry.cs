using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.Core
{
    /// <summary>
    /// MCP工具注册表
    /// </summary>
    public class ToolRegistry
    {
        private readonly Dictionary<string, IMcpTool> _tools = new();
        private readonly ILogger<ToolRegistry> _logger;

        public ToolRegistry(ILogger<ToolRegistry> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 注册工具
        /// </summary>
        public void RegisterTool(IMcpTool tool)
        {
            if (tool == null)
                throw new ArgumentNullException(nameof(tool));

            if (_tools.ContainsKey(tool.Name))
            {
                _logger.LogWarning("工具 {ToolName} 已存在，将被覆盖", tool.Name);
            }

            _tools[tool.Name] = tool;
            _logger.LogInformation("工具 {ToolName} 注册成功", tool.Name);
        }

        /// <summary>
        /// 注册多个工具
        /// </summary>
        public void RegisterTools(IEnumerable<IMcpTool> tools)
        {
            foreach (var tool in tools)
            {
                RegisterTool(tool);
            }
        }

        /// <summary>
        /// 获取工具
        /// </summary>
        public IMcpTool? GetTool(string name)
        {
            _tools.TryGetValue(name, out var tool);
            return tool;
        }

        /// <summary>
        /// 获取所有工具
        /// </summary>
        public IEnumerable<IMcpTool> GetAllTools()
        {
            return _tools.Values;
        }

        /// <summary>
        /// 检查工具是否存在
        /// </summary>
        public bool HasTool(string name)
        {
            return _tools.ContainsKey(name);
        }

        /// <summary>
        /// 移除工具
        /// </summary>
        public bool RemoveTool(string name)
        {
            if (_tools.Remove(name))
            {
                _logger.LogInformation("工具 {ToolName} 已移除", name);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 获取工具定义列表
        /// </summary>
        public async Task<object[]> GetToolDefinitionsAsync()
        {
            return _tools.Values.Select(tool => new
            {
                name = tool.Name,
                description = tool.Description,
                inputSchema = tool.InputSchema
            }).ToArray();
        }

        /// <summary>
        /// 执行工具
        /// </summary>
        public async Task<object> ExecuteToolAsync(string name, JObject arguments)
        {
            var tool = GetTool(name);
            if (tool == null)
            {
                throw new KeyNotFoundException($"工具 '{name}' 不存在");
            }

            try
            {
                _logger.LogInformation("开始执行工具: {ToolName}", name);
                var result = await tool.ExecuteAsync(arguments);
                _logger.LogInformation("工具 {ToolName} 执行成功", name);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "工具 {ToolName} 执行失败", name);
                throw;
            }
        }
    }
}