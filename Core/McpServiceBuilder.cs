using System;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

namespace CSharpMCPFramework.Core
{
    /// <summary>
    /// MCP服务构建器
    /// </summary>
    public class McpServiceBuilder
    {
        private readonly IServiceCollection _services = new ServiceCollection();
        private readonly IConfigurationBuilder _configurationBuilder = new ConfigurationBuilder();
        private string? _serverName;
        private string? _serverVersion;

        public McpServiceBuilder()
        {
            // 添加默认配置
            _configurationBuilder.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            _configurationBuilder.AddEnvironmentVariables();

            // 添加默认服务
            _services.AddLogging();
            _services.AddSingleton(_configurationBuilder.Build());
            _services.AddSingleton<ToolRegistry>();
        }

        /// <summary>
        /// 设置服务器名称和版本
        /// </summary>
        public McpServiceBuilder WithServerInfo(string name, string version)
        {
            _serverName = name;
            _serverVersion = version;
            return this;
        }

        /// <summary>
        /// 添加配置文件
        /// </summary>
        public McpServiceBuilder AddConfigurationFile(string path)
        {
            _configurationBuilder.AddJsonFile(path, optional: true, reloadOnChange: true);
            return this;
        }

        /// <summary>
        /// 配置Serilog日志
        /// </summary>
        public McpServiceBuilder UseSerilog(Action<LoggerConfiguration> configureLogger)
        {
            var loggerConfig = new LoggerConfiguration();
            configureLogger(loggerConfig);
            Log.Logger = loggerConfig.CreateLogger();

            _services.AddLogging(builder =>
            {
                builder.AddSerilog();
            });

            return this;
        }

        /// <summary>
        /// 注册工具
        /// </summary>
        public McpServiceBuilder RegisterTool<T>() where T : class, IMcpTool
        {
            _services.AddTransient<T>();
            return this;
        }

        /// <summary>
        /// 注册多个工具
        /// </summary>
        public McpServiceBuilder RegisterTools(params Type[] toolTypes)
        {
            foreach (var toolType in toolTypes)
            {
                if (typeof(IMcpTool).IsAssignableFrom(toolType))
                {
                    _services.AddTransient(toolType);
                }
            }
            return this;
        }

        /// <summary>
        /// 注册自定义服务
        /// </summary>
        public McpServiceBuilder AddService<T>(ServiceLifetime lifetime = ServiceLifetime.Transient) where T : class
        {
            _services.Add(new ServiceDescriptor(typeof(T), typeof(T), lifetime));
            return this;
        }

        /// <summary>
        /// 注册自定义服务
        /// </summary>
        public McpServiceBuilder AddService<TInterface, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Transient)
            where TInterface : class
            where TImplementation : class, TInterface
        {
            _services.Add(new ServiceDescriptor(typeof(TInterface), typeof(TImplementation), lifetime));
            return this;
        }

        /// <summary>
        /// 构建服务
        /// </summary>
        public IServiceProvider Build()
        {
            // 验证必要信息
            var configuration = _configurationBuilder.Build();
            if (string.IsNullOrEmpty(_serverName))
            {
                _serverName = configuration["Server:Name"] ?? "GenericMcpServer";
            }

            if (string.IsNullOrEmpty(_serverVersion))
            {
                _serverVersion = configuration["Server:Version"] ?? "1.0.0";
            }

            // 注册服务器
            _services.AddSingleton(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<GenericMcpServer>>();
                var toolRegistry = sp.GetRequiredService<ToolRegistry>();
                return new GenericMcpServer(
                    _serverName,
                    _serverVersion,
                    toolRegistry,
                    Console.OpenStandardInput(),
                    Console.OpenStandardOutput(),
                    logger);
            });

            // 自动注册工具
            _services.AddSingleton(sp =>
            {
                var toolRegistry = sp.GetRequiredService<ToolRegistry>();
                var toolTypes = sp.GetServices<IMcpTool>();
                toolRegistry.RegisterTools(toolTypes);
                return toolRegistry;
            });

            return _services.BuildServiceProvider();
        }
    }
}