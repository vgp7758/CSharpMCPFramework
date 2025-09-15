# 使用指南

## 基本用法

### 1. 编译项目

```bash
cd C:\Users\vgp77\CSharpMCPFramework
dotnet build
```

### 2. 运行示例

```bash
dotnet run
```

### 3. 测试工具

启动后，服务将在标准输入输出上监听MCP协议请求。

## 创建自己的MCP服务

### 步骤1: 创建新项目

```bash
dotnet new console -n MyCustomMcpService
cd MyCustomMcpService
```

### 步骤2: 复制核心文件

将 `CSharpMCPFramework/Core/` 目录下的所有文件复制到你的项目中。

### 步骤3: 创建自定义工具

```csharp
// MyTools/DataProcessorTool.cs
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

namespace MyCustomMcpService.MyTools
{
    public class DataProcessorTool : McpToolBase
    {
        public override string Name => "data_processor";
        public override string Description => "处理业务数据";

        public override object InputSchema => new
        {
            type = "object",
            properties = new
            {
                dataSource = new
                {
                    type = "string",
                    description = "数据源名称"
                },
                filter = new
                {
                    type = "object",
                    description = "过滤条件"
                }
            },
            required = new[] { "dataSource" }
        };

        public override Task<object> ExecuteAsync(JObject arguments)
        {
            var dataSource = ParameterHelper.GetRequiredStringParameter(arguments, "dataSource");
            var filter = ParameterHelper.GetObjectParameter(arguments, "filter");

            // 实现你的业务逻辑
            var result = new
            {
                source = dataSource,
                processedCount = 100,
                status = "completed",
                timestamp = DateTime.UtcNow
            };

            return Task.FromResult<object>(result);
        }
    }
}
```

### 步骤4: 配置服务

```csharp
// Program.cs
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Microsoft.Extensions.Logging;
using MyCustomMcpService.MyTools;

class Program
{
    static async Task Main(string[] args)
    {
        var serviceProvider = new McpServiceBuilder()
            .WithServerInfo("MyCustomService", "1.0.0")
            .UseSerilog(config => config
                .MinimumLevel.Information()
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"))
            .RegisterTool<DataProcessorTool>()
            // 添加更多工具...
            .Build();

        var mcpServer = serviceProvider.GetRequiredService<GenericMcpServer>();

        // 处理Ctrl+C
        var cts = new System.Threading.CancellationTokenSource();
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        await mcpServer.StartAsync();
    }
}
```

### 步骤5: 添加项目文件

```xml
<!-- MyCustomMcpService.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
    <PackageReference Include="Microsoft.Extensions.Configuration" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Logging" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Logging.Console" Version="8.0.0" />
    <PackageReference Include="Serilog.Extensions.Logging" Version="8.0.0" />
    <PackageReference Include="Serilog.Sinks.Console" Version="5.0.1" />
  </ItemGroup>
</Project>
```

## 高级用法

### 1. 依赖注入

```csharp
// 注册自定义服务
public class DatabaseService : IDatabaseService
{
    public async Task<object> ExecuteQueryAsync(string query)
    {
        // 数据库查询逻辑
        return new { results = new List<object>() };
    }
}

// 在Program.cs中注册
var serviceProvider = new McpServiceBuilder()
    .WithServerInfo("MyService", "1.0.0")
    .AddService<IDatabaseService, DatabaseService>(ServiceLifetime.Singleton)
    .RegisterTool<DatabaseQueryTool>()
    .Build();

// 工具中使用服务
public class DatabaseQueryTool : McpToolBase
{
    private readonly IDatabaseService _databaseService;

    public DatabaseQueryTool(IDatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public override Task<object> ExecuteAsync(JObject arguments)
    {
        var query = ParameterHelper.GetRequiredStringParameter(arguments, "query");
        return _databaseService.ExecuteQueryAsync(query);
    }
}
```

### 2. 配置管理

```csharp
// appsettings.json
{
  "Database": {
    "ConnectionString": "Server=localhost;Database=mydb;Integrated Security=True;",
    "Timeout": 30
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  }
}

// 在工具中使用配置
public class ConfigurableTool : McpToolBase
{
    private readonly IConfiguration _configuration;

    public ConfigurableTool(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public override Task<object> ExecuteAsync(JObject arguments)
    {
        var connectionString = _configuration["Database:ConnectionString"];
        var timeout = _configuration.GetValue<int>("Database:Timeout");

        // 使用配置...
        return Task.FromResult<object>(new { success = true });
    }
}
```

### 3. 工具验证

```csharp
public class ValidatedTool : McpToolBase
{
    protected override void ValidateArguments(JObject arguments)
    {
        var email = ParameterHelper.GetStringParameter(arguments, "email");
        if (!string.IsNullOrEmpty(email) && !IsValidEmail(email))
        {
            throw new ArgumentException("无效的邮箱格式");
        }

        var age = ParameterHelper.GetIntParameter(arguments, "age");
        if (age.HasValue && (age < 0 || age > 150))
        {
            throw new ArgumentException("年龄必须在0-150之间");
        }
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}
```

## 测试你的MCP服务

### 1. 手动测试

创建测试脚本 `test_mcp.py`:

```python
import json
import subprocess
import sys

def test_mcp_tool(tool_name, arguments):
    request = {
        "jsonrpc": "2.0",
        "id": 1,
        "method": "tools/call",
        "params": {
            "name": tool_name,
            "arguments": arguments
        }
    }

    process = subprocess.Popen(
        ["dotnet", "run"],
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        text=True
    )

    stdout, stderr = process.communicate(input=json.dumps(request))

    if stderr:
        print(f"Error: {stderr}")

    response = json.loads(stdout)
    return response

# 测试ping工具
response = test_mcp_tool("ping", {"message": "hello"})
print("Ping response:", response)

# 测试计算器工具
response = test_mcp_tool("calculator", {
    "operation": "add",
    "a": 10,
    "b": 20
})
print("Calculator response:", response)
```

### 2. 自动化测试

使用xUnit进行单元测试：

```csharp
using Xunit;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

public class MyToolTests
{
    [Fact]
    public async Task PingTool_ShouldReturnPong()
    {
        var tool = new PingTool();
        var arguments = new JObject { ["message"] = "test" };

        var result = await tool.ExecuteAsync(arguments);

        Assert.NotNull(result);
        Assert.Equal("test", ((dynamic)result).response);
    }
}
```

## 部署到生产环境

### 1. 发布应用

```bash
# 单文件发布
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true

# 或常规发布
dotnet publish -c Release -r win-x64 --self-contained true
```

### 2. Windows服务

创建Windows服务包装器：

```csharp
using System.ServiceProcess;

public class McpWindowsService : ServiceBase
{
    private GenericMcpServer? _server;

    protected override void OnStart(string[] args)
    {
        var serviceProvider = new McpServiceBuilder()
            .WithServerInfo("MyService", "1.0.0")
            .RegisterTool<MyTool>()
            .Build();

        _server = serviceProvider.GetRequiredService<GenericMcpServer>();
        _ = Task.Run(() => _server.StartAsync());
    }

    protected override void OnStop()
    {
        _server?.Stop();
    }
}
```

### 3. Docker容器化

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["MyCustomMcpService.csproj", "."]
RUN dotnet restore "MyCustomMcpService.csproj"
COPY . .
WORKDIR "/src"
RUN dotnet build "MyCustomMcpService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MyCustomMcpService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MyCustomMcpService.dll"]
```

## 性能优化

### 1. 缓存策略

```csharp
public class CachedTool : McpToolBase
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<CachedTool> _logger;

    public CachedTool(IMemoryCache cache, ILogger<CachedTool> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public override async Task<object> ExecuteAsync(JObject arguments)
    {
        var key = arguments.ToString();

        if (_cache.TryGetValue(key, out object? cachedResult))
        {
            _logger.LogInformation("返回缓存结果");
            return cachedResult;
        }

        var result = await ExecuteActualLogic(arguments);

        // 缓存5分钟
        _cache.Set(key, result, TimeSpan.FromMinutes(5));

        return result;
    }

    private async Task<object> ExecuteActualLogic(JObject arguments)
    {
        // 实际的业务逻辑
        await Task.Delay(1000); // 模拟耗时操作
        return new { result = "processed", timestamp = DateTime.UtcNow };
    }
}
```

### 2. 并发处理

```csharp
public class ConcurrentTool : McpToolBase
{
    private readonly SemaphoreSlim _semaphore;

    public ConcurrentTool()
    {
        _semaphore = new SemaphoreSlim(5, 5); // 最多5个并发请求
    }

    public override async Task<object> ExecuteAsync(JObject arguments)
    {
        await _semaphore.WaitAsync();

        try
        {
            // 处理请求
            return await ProcessRequestAsync(arguments);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<object> ProcessRequestAsync(JObject arguments)
    {
        // 业务逻辑
        await Task.Delay(1000);
        return new { processed = true };
    }
}
```

## 监控和日志

### 1. 结构化日志

```csharp
public class MonitoredTool : McpToolBase
{
    private readonly ILogger<MonitoredTool> _logger;

    public MonitoredTool(ILogger<MonitoredTool> logger)
    {
        _logger = logger;
    }

    public override async Task<object> ExecuteAsync(JObject arguments)
    {
        var startTime = DateTime.UtcNow;
        var requestId = Guid.NewGuid().ToString();

        _logger.LogInformation("工具执行开始", new
        {
            ToolName = Name,
            RequestId = requestId,
            Arguments = arguments.ToString()
        });

        try
        {
            var result = await ExecuteCoreAsync(arguments);

            var duration = DateTime.UtcNow - startTime;
            _logger.LogInformation("工具执行完成", new
            {
                ToolName = Name,
                RequestId = requestId,
                DurationMs = duration.TotalMilliseconds,
                Success = true
            });

            return result;
        }
        catch (Exception ex)
        {
            var duration = DateTime.UtcNow - startTime;
            _logger.LogError(ex, "工具执行失败", new
            {
                ToolName = Name,
                RequestId = requestId,
                DurationMs = duration.TotalMilliseconds,
                Success = false
            });

            throw;
        }
    }

    private async Task<object> ExecuteCoreAsync(JObject arguments)
    {
        // 实际的业务逻辑
        await Task.Delay(100);
        return new { success = true };
    }
}
```

### 2. 性能指标

```csharp
public class MetricsTool : McpToolBase
{
    private static readonly ConcurrentDictionary<string, List<double>> _executionTimes = new();

    public override async Task<object> ExecuteAsync(JObject arguments)
    {
        var startTime = DateTime.UtcNow;
        var toolName = ParameterHelper.GetStringParameter(arguments, "tool_name", "unknown");

        try
        {
            var result = await ExecuteBusinessLogic(arguments);

            var executionTime = (DateTime.UtcNow - startTime).TotalMilliseconds;
            RecordExecutionTime(toolName, executionTime);

            return result;
        }
        finally
        {
            // 清理旧数据
            CleanupOldMetrics();
        }
    }

    private void RecordExecutionTime(string toolName, double executionTime)
    {
        _executionTimes.AddOrUpdate(toolName,
            new List<double> { executionTime },
            (key, list) =>
            {
                list.Add(executionTime);
                // 保持最近1000次记录
                if (list.Count > 1000)
                    list.RemoveAt(0);
                return list;
            });
    }

    private void CleanupOldMetrics()
    {
        // 定期清理超过1小时的数据
        foreach (var kvp in _executionTimes)
        {
            if (kvp.Value.Count > 1000)
            {
                kvp.Value.RemoveRange(0, kvp.Value.Count - 1000);
            }
        }
    }
}
```

这个使用指南提供了详细的步骤和示例，帮助你快速上手和扩展这个C# MCP框架。