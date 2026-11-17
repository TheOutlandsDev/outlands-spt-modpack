using System;
using System.Globalization;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Outlands.ContractInspection
{
    internal static class SemanticBody
    {
        internal static string Normalize(MethodDefinition method)
        {
            var instructions = method.Body.Instructions;
            Func<object, string> operand = value =>
            {
                if (value == null) return "";
                if (value is Instruction branch) return "branch:" + instructions.IndexOf(branch);
                if (value is Instruction[] branches) return "switch:" + String.Join(",", branches.Select(b => instructions.IndexOf(b)));
                if (value is MethodReference called) return "method:" + called.FullName;
                if (value is FieldReference field) return "field:" + field.FullName;
                if (value is TypeReference type) return "type:" + type.FullName;
                if (value is VariableDefinition variable) return "local:" + variable.Index + ":" + variable.VariableType.FullName;
                if (value is ParameterDefinition parameter) return "parameter:" + parameter.Index + ":" + parameter.ParameterType.FullName;
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            };
            return method.Attributes + "|" + method.ReturnType.FullName + "|" +
                String.Join(",", method.Parameters.Select(p => p.ParameterType.FullName)) + "|" + method.Body.InitLocals + "|" +
                String.Join(",", method.Body.Variables.Select(v => v.VariableType.FullName)) + "|" +
                String.Join(";", instructions.Select(i => i.OpCode.Code + ":" + operand(i.Operand))) + "|" +
                String.Join(";", method.Body.ExceptionHandlers.Select(h => h.HandlerType + ":" + operand(h.TryStart) + ":" + operand(h.TryEnd) + ":" + operand(h.HandlerStart) + ":" + operand(h.HandlerEnd) + ":" + operand(h.FilterStart) + ":" + (h.CatchType == null ? "" : h.CatchType.FullName)));
        }
    }
}
