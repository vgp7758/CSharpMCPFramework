# C# MCP Framework

一个通用的本地C# MCP (Model Context Protocol) 服务实现框架，提供最小化配置的MCP服务业务功能开发能力。

## 特性

- 🚀 **快速开发**: 基于最小化配置原则，快速构建MCP服务
- 🔧 **模块化设计**: 插件式工具注册，易于扩展和维护
- 📋 **标准化协议**: 完整支持MCP协议规范
- 🛡️ **异常处理**: 完善的错误处理和日志记录
- 🔒 **类型安全**: 基于C#类型系统的安全工具开发
- 📝 **配置灵活**: 支持多种配置方式和日志系统

## 项目结构

```
CSharpMCPFramework/
├── Core/                          # 核心框架
│   ├── McpServerBase.cs           # MCP服务器基类
│   ├── GenericMcpServer.cs        # 通用MCP服务器实现
│   ├── IMcpTool.cs                # MCP工具接口
│   ├── ToolRegistry.cs            # 工具注册表
│   ├── ParameterHelper.cs         # 参数处理助手
│   └── McpServiceBuilder.cs       # 服务构建器
├── ExampleTools/                  # 示例工具
│   ├── PingTool.cs                # Ping工具
│   ├── EchoTool.cs                # 回显工具
│   ├── CalculatorTool.cs          # 计算器工具
│   ├── TimeTool.cs                # 时间工具
│   └── FileSystemTool.cs          # 文件系统工具
├── Program.cs                     # 程序入口
├── appsettings.json               # 配置文件
└── CSharpMCPFramework.csproj      # 项目文件
```

## 快速开始

### 1. 环境要求

- .NET 8.0 或更高版本
- Visual Studio 2022 或 .NET CLI

### 2. 创建项目

```bash
# 克隆或创建项目
dotnet new console -n MyMcpService
cd MyMcpService

# 添加必要的NuGet包
dotnet add package Newtonsoft.Json
dotnet add package Microsoft.Extensions.DependencyInjection
dotnet add package Microsoft.Extensions.Logging
dotnet add package Serilog.Extensions.Logging
dotnet add package Serilog.Sinks.Console
```

### 3. 基础实现

```csharp
// Program.cs
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Microsoft.Extensions.Logging;

class Program
{
    static async Task Main(string[] args)
    {
        var serviceProvider = new McpServiceBuilder()
            .WithServerInfo("MyMcpService", "1.0.0")
            .UseSerilog(config => config
                .MinimumLevel.Information()
                .WriteTo.Console())
            .RegisterTool<MyCustomTool>()
            .Build();

        var mcpServer = serviceProvider.GetRequiredService<GenericMcpServer>();
        await mcpServer.StartAsync();
    }
}
```

### 4. 创建自定义工具

```csharp
// MyCustomTool.cs
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

public class MyCustomTool : McpToolBase
{
    public override string Name => "my_tool";
    public override string Description => "我的自定义工具";

    public override object InputSchema => new
    {
        type = "object",
        properties = new
        {
            message = new
            {
                type = "string",
                description = "输入消息"
            }
        },
        required = new[] { "message" }
    };

    public override Task<object> ExecuteAsync(JObject arguments)
    {
        var message = ParameterHelper.GetRequiredStringParameter(arguments, "message");

        var result = new
        {
            response = $"处理消息: {message}",
            timestamp = DateTime.UtcNow
        };

        return Task.FromResult<object>(result);
    }
}
```

## 核心组件

### McpServiceBuilder

服务构建器，用于配置和构建MCP服务：

```csharp
var builder = new McpServiceBuilder()
    .WithServerInfo("ServiceName", "1.0.0")
    .AddConfigurationFile("appsettings.json")
    .UseSerilog(config => config.WriteTo.Console())
    .RegisterTool<MyTool1>()
    .RegisterTool<MyTool2>()
    .AddService<IMyService, MyService>();

var serviceProvider = builder.Build();
```

### IMcpTool

工具接口，所有MCP工具都需要实现此接口：

```csharp
public interface IMcpTool
{
    string Name { get; }                    // 工具名称
    string Description { get; }             // 工具描述
    object InputSchema { get; }             // 输入模式
    Task<object> ExecuteAsync(JObject arguments);  // 执行工具
}
```

### ParameterHelper

参数处理助手，提供安全的参数获取方法：

```csharp
// 获取参数
var message = ParameterHelper.GetStringParameter(arguments, "message");
var required = ParameterHelper.GetRequiredStringParameter(arguments, "required");
var number = ParameterHelper.GetIntParameter(arguments, "number", 0);
var flag = ParameterHelper.GetBoolParameter(arguments, "flag", false);
```

## 示例工具

### 1. PingTool

简单的ping工具，用于测试连接：

```json
{
  "name": "ping",
  "description": "检查服务器是否在线并返回 pong 响应",
  "inputSchema": {
    "type": "object",
    "properties": {
      "message": {
        "type": "string",
        "description": "可选的自定义消息"
      }
    },
    "required": []
  }
}
```

### 2. CalculatorTool

数学计算工具：

```json
{
  "name": "calculator",
  "description": "执行基本的数学计算",
  "inputSchema": {
    "type": "object",
    "properties": {
      "operation": {
        "type": "string",
        "enum": ["add", "subtract", "multiply", "divide", "power"]
      },
      "a": { "type": "number" },
      "b": { "type": "number" }
    },
    "required": ["operation", "a", "b"]
  }
}
```

### 3. FileSystemTool

文件系统操作工具：

```json
{
  "name": "filesystem",
  "description": "执行基本的文件系统操作",
  "inputSchema": {
    "type": "object",
    "properties": {
      "action": {
        "type": "string",
        "enum": ["list", "read", "write", "exists", "delete"]
      },
      "path": { "type": "string" },
      "content": { "type": "string" },
      "pattern": { "type": "string" }
    },
    "required": ["action", "path"]
  }
}
```

## 配置

### appsettings.json

```json
{
  "Server": {
    "Name": "MyMcpService",
    "Version": "1.0.0"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "CSharpMCPFramework": "Debug"
    }
  },
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"
        }
      }
    ]
  }
}
```

## 最佳实践

### 1. 工具设计

- 使用描述性的工具名称
- 提供详细的参数描述
- 实现适当的参数验证
- 返回结构化的结果数据

### 2. 错误处理

```csharp
public override Task<object> ExecuteAsync(JObject arguments)
{
    try
    {
        // 参数验证
        var input = ParameterHelper.GetRequiredStringParameter(arguments, "input");

        // 业务逻辑
        var result = ProcessInput(input);

        return Task.FromResult<object>(result);
    }
    catch (Exception ex)
    {
        // 记录错误
        _logger.LogError(ex, "工具执行失败");

        // 返回错误信息
        var errorResult = new
        {
            error = ex.Message,
            success = false
        };

        return Task.FromResult<object>(errorResult);
    }
}
```

### 3. 性能优化

- 使用异步操作
- 避免阻塞调用
- 实现适当的缓存
- 监控资源使用

## 部署

### 1. 发布应用

```bash
dotnet publish -c Release -r win-x64 --self-contained true
```

### 2. 运行服务

```bash
# Windows
MyMcpService.exe

# Linux/macOS
./MyMcpService
```

### 3. 配置MCP客户端

在MCP客户端配置中添加：

```json
{
  "mcpServers": {
    "my-service": {
      "command": "path/to/MyMcpService.exe"
    }
  }
}
```

## 扩展开发

### 1. 添加自定义中间件

```csharp
public class LoggingMiddleware
{
    private readonly IMcpTool _tool;
    private readonly ILogger<LoggingMiddleware> _logger;

    public LoggingMiddleware(IMcpTool tool, ILogger<LoggingMiddleware> logger)
    {
        _tool = tool;
        _logger = logger;
    }

    public async Task<object> ExecuteAsync(JObject arguments)
    {
        _logger.LogInformation("执行工具: {ToolName}", _tool.Name);
        var result = await _tool.ExecuteAsync(arguments);
        _logger.LogInformation("工具执行完成: {ToolName}", _tool.Name);
        return result;
    }
}
```

### 2. 工具依赖注入

```csharp
public class DatabaseTool : McpToolBase
{
    private readonly IDatabaseService _databaseService;

    public DatabaseTool(IDatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public override string Name => "database_query";
    public override string Description => "执行数据库查询";

    public override object InputSchema => new
    {
        type = "object",
        properties = new
        {
            query = new { type = "string" }
        },
        required = new[] { "query" }
    };

    public override async Task<object> ExecuteAsync(JObject arguments)
    {
        var query = ParameterHelper.GetRequiredStringParameter(arguments, "query");
        var result = await _databaseService.ExecuteQueryAsync(query);
        return result;
    }
}
```

## 故障排除

### 1. 常见问题

- **连接失败**: 检查JSON-RPC协议格式
- **工具未找到**: 确认工具已正确注册
- **参数错误**: 检查参数名称和类型
- **权限问题**: 确认文件系统权限

### 2. 调试模式

启用详细日志：

```csharp
.UseSerilog(config => config
    .MinimumLevel.Debug()
    .WriteTo.Console())
```

## 许可证

MIT License

## 贡献

欢迎提交Issue和Pull Request来改进这个框架。