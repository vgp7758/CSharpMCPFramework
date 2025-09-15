using System;
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace CSharpMCPFramework
{
    class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                // 设置控制台编码为UTF-8
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.InputEncoding = System.Text.Encoding.UTF8;

                // 构建MCP服务
                var serviceProvider = new McpServiceBuilder()
                    .WithServerInfo("GenericMcpServer", "1.0.0")
                    .AddConfigurationFile("appsettings.json")
                    .UseSerilog(config => config
                        .MinimumLevel.Information()
                        .WriteTo.Console())
                    .RegisterTool<ExampleTools.PingTool>()
                    .RegisterTool<ExampleTools.EchoTool>()
                    .RegisterTool<ExampleTools.CalculatorTool>()
                    .RegisterTool<ExampleTools.TimeTool>()
                    .RegisterTool<ExampleTools.FileSystemTool>()
                    .Build();

                // 获取MCP服务器实例
                var mcpServer = serviceProvider.GetRequiredService<GenericMcpServer>();
                var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

                // 处理Ctrl+C
                var cts = new System.Threading.CancellationTokenSource();
                Console.CancelKeyPress += (sender, e) =>
                {
                    e.Cancel = true;
                    cts.Cancel();
                    logger.LogInformation("收到终止信号，正在关闭服务...");
                };

                logger.LogInformation("启动MCP服务器...");
                await mcpServer.StartAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"程序启动失败: {ex.Message}");
                Console.WriteLine($"详细信息: {ex.StackTrace}");
                Environment.Exit(1);
            }
        }
    }
}