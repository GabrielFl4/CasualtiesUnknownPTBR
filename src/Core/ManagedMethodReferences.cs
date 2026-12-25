using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Leio os operandos do método pra encontrar os membros que ele usa sem executar o código.
    /// </summary>
    internal static class ManagedMethodReferences
    {
        private static readonly Dictionary<short, OpCode> Opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(OpCode)).Select(field => (OpCode)field.GetValue(null)!)
            .ToDictionary(opcode => opcode.Value);

        internal static IEnumerable<(OpCode Opcode, MemberInfo Member)> Read(MethodBase method)
            => ReadOperands(method).Where(item => item.Operand is MemberInfo)
                .Select(item => (item.Opcode, (MemberInfo)item.Operand));

        internal static IEnumerable<(OpCode Opcode, object Operand)> ReadOperands(MethodBase method)
        {
            byte[] il = method.GetMethodBody()?.GetILAsByteArray() ?? Array.Empty<byte>();
            int position = 0;
            while (position < il.Length)
            {
                byte first = il[position++];
                short value = first == 0xfe ? (short)(0xfe00 | il[position++]) : first;
                OpCode opcode = Opcodes[value];
                if (opcode.OperandType == OperandType.InlineMethod || opcode.OperandType == OperandType.InlineField)
                {
                    MemberInfo? member = method.Module.ResolveMember(BitConverter.ToInt32(il, position),
                        method.DeclaringType?.GetGenericArguments(), method.IsGenericMethod ? method.GetGenericArguments() : Type.EmptyTypes);
                    if (member != null) yield return (opcode, member);
                }
                else if (opcode.OperandType == OperandType.InlineString)
                    yield return (opcode, method.Module.ResolveString(BitConverter.ToInt32(il, position)));
                else if (opcode.OperandType == OperandType.ShortInlineR)
                    yield return (opcode, BitConverter.ToSingle(il, position));
                position += opcode.OperandType switch
                {
                    OperandType.InlineNone => 0,
                    OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                    OperandType.InlineVar => 2,
                    OperandType.InlineI8 or OperandType.InlineR => 8,
                    OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, position),
                    _ => 4,
                };
            }
        }
    }
}
