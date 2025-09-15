using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.ExampleTools
{
    /// <summary>
    /// 文件系统工具示例
    /// </summary>
    public class FileSystemTool : McpToolBase
    {
        public override string Name => "filesystem";
        public override string Description => "执行基本的文件系统操作";
        public override object InputSchema => new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["action"] = new
                {
                    type = "string",
                    @enum = new[] { "list", "read", "write", "exists", "delete" },
                    description = "文件系统操作类型"
                },
                ["path"] = new
                {
                    type = "string",
                    description = "文件或目录路径"
                },
                ["content"] = new
                {
                    type = "string",
                    description = "要写入的内容（仅用于write操作）"
                },
                ["pattern"] = new
                {
                    type = "string",
                    description = "文件模式（例如：*.txt，仅用于list操作）"
                }
            },
            required = new[] { "action", "path" }
        };

        public override Task<object> ExecuteAsync(JObject arguments)
        {
            var action = ParameterHelper.GetRequiredStringParameter(arguments, "action");
            var path = ParameterHelper.GetRequiredStringParameter(arguments, "path");

            return action switch
            {
                "list" => ListDirectory(arguments),
                "read" => ReadFile(path),
                "write" => WriteFile(arguments),
                "exists" => CheckExists(path),
                "delete" => DeleteFile(path),
                _ => throw new ArgumentException($"不支持的操作: {action}")
            };
        }

        private Task<object> ListDirectory(JObject arguments)
        {
            var path = ParameterHelper.GetRequiredStringParameter(arguments, "path");
            var pattern = ParameterHelper.GetStringParameter(arguments, "pattern", "*");

            if (!Directory.Exists(path))
            {
                throw new DirectoryNotFoundException($"目录不存在: {path}");
            }

            var files = Directory.GetFiles(path, pattern)
                .Select(f => new FileInfo(f))
                .Select(fi => new
                {
                    name = fi.Name,
                    path = fi.FullName,
                    size = fi.Length,
                    lastModified = fi.LastWriteTime,
                    isDirectory = false
                })
                .ToList();

            var directories = Directory.GetDirectories(path)
                .Select(d => new DirectoryInfo(d))
                .Select(di => new
                {
                    name = di.Name,
                    path = di.FullName,
                    size = 0L,
                    lastModified = di.LastWriteTime,
                    isDirectory = true
                })
                .ToList();

            var result = new
            {
                action = "list",
                path,
                pattern,
                files = files.Concat(directories).OrderBy(x => x.name),
                totalCount = files.Count + directories.Count
            };

            return Task.FromResult<object>(result);
        }

        private Task<object> ReadFile(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"文件不存在: {path}");
            }

            var content = File.ReadAllText(path);
            var fileInfo = new FileInfo(path);

            var result = new
            {
                action = "read",
                path,
                content,
                size = fileInfo.Length,
                lastModified = fileInfo.LastWriteTime,
                encoding = "UTF-8"
            };

            return Task.FromResult<object>(result);
        }

        private Task<object> WriteFile(JObject arguments)
        {
            var path = ParameterHelper.GetRequiredStringParameter(arguments, "path");
            var content = ParameterHelper.GetRequiredStringParameter(arguments, "content");

            try
            {
                File.WriteAllText(path, content);
                var fileInfo = new FileInfo(path);

                var result = new
                {
                    action = "write",
                    path,
                    size = fileInfo.Length,
                    lastModified = fileInfo.LastWriteTime,
                    success = true
                };

                return Task.FromResult<object>(result);
            }
            catch (Exception ex)
            {
                var result = new
                {
                    action = "write",
                    path,
                    error = ex.Message,
                    success = false
                };

                return Task.FromResult<object>(result);
            }
        }

        private Task<object> CheckExists(string path)
        {
            var exists = File.Exists(path) || Directory.Exists(path);
            var isFile = File.Exists(path);
            var isDirectory = Directory.Exists(path);

            var result = new
            {
                action = "exists",
                path,
                exists,
                isFile,
                isDirectory,
                type = exists ? (isFile ? "file" : "directory") : "not_found"
            };

            return Task.FromResult<object>(result);
        }

        private Task<object> DeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    var result = new
                    {
                        action = "delete",
                        path,
                        type = "file",
                        success = true
                    };
                    return Task.FromResult<object>(result);
                }
                else if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                    var result = new
                    {
                        action = "delete",
                        path,
                        type = "directory",
                        success = true
                    };
                    return Task.FromResult<object>(result);
                }
                else
                {
                    var result = new
                    {
                        action = "delete",
                        path,
                        type = "not_found",
                        success = false,
                        error = "文件或目录不存在"
                    };
                    return Task.FromResult<object>(result);
                }
            }
            catch (Exception ex)
            {
                var result = new
                {
                    action = "delete",
                    path,
                    success = false,
                    error = ex.Message
                };
                return Task.FromResult<object>(result);
            }
        }
    }
}