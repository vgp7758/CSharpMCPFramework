using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.Core
{
    /// <summary>
    /// MCP工具接口
    /// </summary>
    public interface IMcpTool
    {
        /// <summary>
        /// 工具名称
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 工具描述
        /// </summary>
        string Description { get; }

        /// <summary>
        /// 工具输入模式
        /// </summary>
        object InputSchema { get; }

        /// <summary>
        /// 执行工具
        /// </summary>
        Task<object> ExecuteAsync(JObject arguments);
    }

    /// <summary>
    /// 抽象MCP工具基类
    /// </summary>
    public abstract class McpToolBase : IMcpTool
    {
        public abstract string Name { get; }
        public abstract string Description { get; }
        public abstract object InputSchema { get; }

        public abstract Task<object> ExecuteAsync(JObject arguments);

        /// <summary>
        /// 验证参数
        /// </summary>
        protected virtual void ValidateArguments(JObject arguments)
        {
            // 默认不做验证，子类可以重写
        }
    }
}