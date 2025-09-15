using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.Core
{
    /// <summary>
    /// 基础MCP服务器抽象类，提供通用的MCP协议处理能力
    /// </summary>
    public abstract class McpServerBase : IDisposable
    {
        protected readonly ILogger<McpServerBase> _logger;
        protected readonly StreamReader _input;
        protected readonly StreamWriter _output;
        protected bool _isRunning = false;
        protected readonly CancellationTokenSource _cancellationTokenSource = new();

        protected McpServerBase(Stream input, Stream output, ILogger<McpServerBase> logger)
        {
            _input = new StreamReader(input, new UTF8Encoding(false));
            _output = new StreamWriter(output, new UTF8Encoding(false)) { AutoFlush = true };
            _logger = logger;
        }

        /// <summary>
        /// 启动MCP服务器
        /// </summary>
        public virtual async Task StartAsync()
        {
            _isRunning = true;
            _logger.LogInformation("MCP服务器启动");

            try
            {
                while (_isRunning && !_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        var requestLine = await _input.ReadLineAsync(_cancellationTokenSource.Token);
                        if (string.IsNullOrEmpty(requestLine))
                        {
                            await Task.Delay(100, _cancellationTokenSource.Token);
                            continue;
                        }

                        requestLine = RemoveBOM(requestLine);
                        var request = JObject.Parse(requestLine);
                        var response = await ProcessRequestAsync(request);

                        var responseJson = JsonConvert.SerializeObject(response, Formatting.None);
                        responseJson = RemoveBOM(responseJson);
                        await _output.WriteLineAsync(responseJson);
                        await _output.FlushAsync();
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "处理请求时发生错误");
                        await SendErrorResponseAsync(-32603, "Internal error", ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MCP服务器运行时发生错误");
            }
            finally
            {
                _isRunning = false;
                _logger.LogInformation("MCP服务器停止");
            }
        }

        /// <summary>
        /// 处理MCP请求
        /// </summary>
        protected virtual async Task<object> ProcessRequestAsync(JObject request)
        {
            var method = request["method"]?.ToString();
            var id = request["id"];

            try
            {
                return method switch
                {
                    "initialize" => await HandleInitializeAsync(request, id),
                    "initialized" => new { jsonrpc = "2.0", id, result = (object)null },
                    "shutdown" => await HandleShutdownAsync(id),
                    "list_tools" or "tools/list" => await HandleListToolsAsync(id),
                    "call_tool" or "tools/call" => await HandleCallToolAsync(request, id),
                    _ => new
                    {
                        jsonrpc = "2.0",
                        id,
                        error = new
                        {
                            code = -32601,
                            message = "Method not found",
                            data = $"未知方法: {method}"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理方法 {Method} 时发生错误", method);
                return new
                {
                    jsonrpc = "2.0",
                    id,
                    error = new
                    {
                        code = -32603,
                        message = "Internal error",
                        data = ex.Message
                    }
                };
            }
        }

        /// <summary>
        /// 处理初始化请求
        /// </summary>
        protected virtual Task<object> HandleInitializeAsync(JObject request, object id)
        {
            var protocolVersion = request["params"]?["protocolVersion"]?.ToString();
            var capabilities = request["params"]?["capabilities"]?.ToObject<JObject>();

            var response = new
            {
                jsonrpc = "2.0",
                id,
                result = new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new
                    {
                        tools = new
                        {
                            listChanged = false
                        }
                    },
                    serverInfo = GetServerInfo()
                }
            };

            return Task.FromResult<object>(response);
        }

        /// <summary>
        /// 处理关闭请求
        /// </summary>
        protected virtual Task<object> HandleShutdownAsync(object id)
        {
            _isRunning = false;
            _cancellationTokenSource.Cancel();

            var response = new
            {
                jsonrpc = "2.0",
                id,
                result = (object)null
            };

            return Task.FromResult<object>(response);
        }

        /// <summary>
        /// 处理列出工具请求
        /// </summary>
        protected virtual async Task<object> HandleListToolsAsync(object id)
        {
            var tools = await GetAvailableToolsAsync();

            var response = new
            {
                jsonrpc = "2.0",
                id,
                result = new { tools }
            };

            return response;
        }

        /// <summary>
        /// 处理调用工具请求
        /// </summary>
        protected virtual async Task<object> HandleCallToolAsync(JObject request, object id)
        {
            var name = request["params"]?["name"]?.ToString();
            var arguments = request["params"]?["arguments"] as JObject;

            try
            {
                var parsedArguments = ParameterHelper.SmartParseParameters(arguments);
                var result = await ExecuteToolAsync(name, parsedArguments);

                var response = new
                {
                    jsonrpc = "2.0",
                    id,
                    result = new
                    {
                        content = new[]
                        {
                            new
                            {
                                type = "text",
                                text = JsonConvert.SerializeObject(result, Formatting.Indented)
                            }
                        }
                    }
                };

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "执行工具 {ToolName} 时发生错误", name);
                return new
                {
                    jsonrpc = "2.0",
                    id,
                    error = new
                    {
                        code = -32603,
                        message = "Internal error",
                        data = ex.Message
                    }
                };
            }
        }

        /// <summary>
        /// 获取服务器信息
        /// </summary>
        protected abstract object GetServerInfo();

        /// <summary>
        /// 获取可用工具列表
        /// </summary>
        protected abstract Task<object[]> GetAvailableToolsAsync();

        /// <summary>
        /// 执行工具
        /// </summary>
        protected abstract Task<object> ExecuteToolAsync(string toolName, JObject arguments);

        /// <summary>
        /// 发送错误响应
        /// </summary>
        protected async Task SendErrorResponseAsync(int code, string message, string? data = null)
        {
            var errorResponse = new
            {
                jsonrpc = "2.0",
                id = (object)null,
                error = new
                {
                    code,
                    message,
                    data
                }
            };

            var errorJson = JsonConvert.SerializeObject(errorResponse, Formatting.None);
            errorJson = RemoveBOM(errorJson);
            await _output.WriteLineAsync(errorJson);
            await _output.FlushAsync();
        }

        /// <summary>
        /// 移除字符串中的BOM标记
        /// </summary>
        private static string RemoveBOM(string str)
        {
            if (string.IsNullOrEmpty(str))
                return str;

            return str.Length > 0 && str[0] == '\uFEFF' ? str.Substring(1) : str;
        }

        /// <summary>
        /// 停止服务器
        /// </summary>
        public virtual void Stop()
        {
            _isRunning = false;
            _cancellationTokenSource.Cancel();
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public virtual void Dispose()
        {
            _cancellationTokenSource.Dispose();
            _input.Dispose();
            _output.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}