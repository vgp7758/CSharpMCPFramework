using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.ExampleTools
{
    /// <summary>
    /// 时间工具示例
    /// </summary>
    public class TimeTool : McpToolBase
    {
        public override string Name => "time";
        public override string Description => "获取当前时间或进行时间计算";
        public override object InputSchema => new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["action"] = new
                {
                    type = "string",
                    @enum = new[] { "now", "format", "add", "diff" },
                    description = "时间操作类型"
                },
                ["format"] = new
                {
                    type = "string",
                    description = "时间格式（例如：yyyy-MM-dd HH:mm:ss）"
                },
                ["days"] = new
                {
                    type = "integer",
                    description = "要添加的天数"
                },
                ["hours"] = new
                {
                    type = "integer",
                    description = "要添加的小时数"
                },
                ["startTime"] = new
                {
                    type = "string",
                    description = "开始时间（用于时间差计算）"
                },
                ["endTime"] = new
                {
                    type = "string",
                    description = "结束时间（用于时间差计算）"
                }
            },
            required = new[] { "action" }
        };

        public override Task<object> ExecuteAsync(JObject arguments)
        {
            var action = ParameterHelper.GetRequiredStringParameter(arguments, "action");

            return action switch
            {
                "now" => GetCurrentTime(arguments),
                "format" => FormatTime(arguments),
                "add" => AddTime(arguments),
                "diff" => CalculateTimeDifference(arguments),
                _ => throw new ArgumentException($"不支持的操作: {action}")
            };
        }

        private Task<object> GetCurrentTime(JObject arguments)
        {
            var format = ParameterHelper.GetStringParameter(arguments, "format", "yyyy-MM-dd HH:mm:ss");
            var now = DateTime.Now;

            var result = new
            {
                action = "now",
                timestamp = now,
                formatted = now.ToString(format),
                utc = DateTime.UtcNow,
                timezone = TimeZoneInfo.Local.DisplayName
            };

            return Task.FromResult<object>(result);
        }

        private Task<object> FormatTime(JObject arguments)
        {
            var format = ParameterHelper.GetRequiredStringParameter(arguments, "format");
            var now = DateTime.Now;

            try
            {
                var formatted = now.ToString(format);
                var result = new
                {
                    action = "format",
                    timestamp = now,
                    format = format,
                    formatted = formatted,
                    success = true
                };

                return Task.FromResult<object>(result);
            }
            catch (Exception ex)
            {
                var result = new
                {
                    action = "format",
                    timestamp = now,
                    format = format,
                    error = ex.Message,
                    success = false
                };

                return Task.FromResult<object>(result);
            }
        }

        private Task<object> AddTime(JObject arguments)
        {
            var days = ParameterHelper.GetIntParameter(arguments, "days", 0) ?? 0;
            var hours = ParameterHelper.GetIntParameter(arguments, "hours", 0) ?? 0;

            var now = DateTime.Now;
            var resultTime = now.AddDays(days).AddHours(hours);

            var result = new
            {
                action = "add",
                startTime = now,
                endTime = resultTime,
                daysAdded = days,
                hoursAdded = hours,
                totalHours = days * 24 + hours,
                formattedStart = now.ToString("yyyy-MM-dd HH:mm:ss"),
                formattedEnd = resultTime.ToString("yyyy-MM-dd HH:mm:ss")
            };

            return Task.FromResult<object>(result);
        }

        private Task<object> CalculateTimeDifference(JObject arguments)
        {
            var startTimeStr = ParameterHelper.GetRequiredStringParameter(arguments, "startTime");
            var endTimeStr = ParameterHelper.GetRequiredStringParameter(arguments, "endTime");

            if (!DateTime.TryParse(startTimeStr, out var startTime))
            {
                throw new ArgumentException("无效的开始时间格式");
            }

            if (!DateTime.TryParse(endTimeStr, out var endTime))
            {
                throw new ArgumentException("无效的结束时间格式");
            }

            var difference = endTime - startTime;
            var totalHours = difference.TotalHours;

            var result = new
            {
                action = "diff",
                startTime,
                endTime,
                totalDays = difference.TotalDays,
                totalHours,
                totalMinutes = difference.TotalMinutes,
                totalSeconds = difference.TotalSeconds,
                formatted = $"{(int)totalHours}小时{(int)(difference.TotalMinutes % 60)}分钟",
                isPositive = difference.TotalSeconds >= 0
            };

            return Task.FromResult<object>(result);
        }
    }
}