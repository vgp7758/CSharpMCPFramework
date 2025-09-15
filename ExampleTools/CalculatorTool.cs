using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CSharpMCPFramework.Core;
using Newtonsoft.Json.Linq;

namespace CSharpMCPFramework.ExampleTools
{
    /// <summary>
    /// 计算器工具示例
    /// </summary>
    public class CalculatorTool : McpToolBase
    {
        public override string Name => "calculator";
        public override string Description => "执行基本的数学计算";
        public override object InputSchema => new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["operation"] = new
                {
                    type = "string",
                    @enum = new[] { "add", "subtract", "multiply", "divide", "power" },
                    description = "要执行的运算"
                },
                ["a"] = new
                {
                    type = "number",
                    description = "第一个操作数"
                },
                ["b"] = new
                {
                    type = "number",
                    description = "第二个操作数"
                }
            },
            required = new[] { "operation", "a", "b" }
        };

        protected override void ValidateArguments(JObject arguments)
        {
            var operation = ParameterHelper.GetRequiredStringParameter(arguments, "operation");
            var validOperations = new[] { "add", "subtract", "multiply", "divide", "power" };

            if (!validOperations.Contains(operation))
            {
                throw new ArgumentException($"无效的运算: {operation}");
            }
        }

        public override Task<object> ExecuteAsync(JObject arguments)
        {
            var operation = ParameterHelper.GetRequiredStringParameter(arguments, "operation");
            var a = Convert.ToDouble(arguments["a"]);
            var b = Convert.ToDouble(arguments["b"]);

            double result = operation switch
            {
                "add" => a + b,
                "subtract" => a - b,
                "multiply" => a * b,
                "divide" => b != 0 ? a / b : throw new DivideByZeroException("不能除以零"),
                "power" => Math.Pow(a, b),
                _ => throw new ArgumentException($"不支持的运算: {operation}")
            };

            var response = new
            {
                operation,
                a,
                b,
                result,
                formula = $"{a} {GetOperatorSymbol(operation)} {b} = {result}",
                timestamp = DateTime.UtcNow
            };

            return Task.FromResult<object>(response);
        }

        private static string GetOperatorSymbol(string operation)
        {
            return operation switch
            {
                "add" => "+",
                "subtract" => "-",
                "multiply" => "×",
                "divide" => "÷",
                "power" => "^",
                _ => operation
            };
        }
    }
}