using System;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Guardo as assinaturas por nome. Assim o Aqua carrega mesmo quando falta a DLL do mod.
    /// </summary>
    internal sealed class OptionalPatchTarget
    {
        public OptionalPatchTarget(
            string moduleId,
            string typeName,
            string methodName,
            string[] parameterTypeNames,
            string returnTypeName = "System.Void",
            string? prefix = null,
            string? postfix = null,
            string? transpiler = null)
        {
            ModuleId = moduleId;
            TypeName = typeName;
            MethodName = methodName;
            ParameterTypeNames = parameterTypeNames;
            ReturnTypeName = returnTypeName;
            Prefix = prefix;
            Postfix = postfix;
            Transpiler = transpiler;
        }

        public string ModuleId { get; }
        public string TypeName { get; }
        public string MethodName { get; }
        public string[] ParameterTypeNames { get; }
        public string ReturnTypeName { get; }
        public string? Prefix { get; }
        public string? Postfix { get; }
        public string? Transpiler { get; }
        public string Capability => TypeName + "." + MethodName + "(" +
            string.Join(",", ParameterTypeNames) + "):" + ReturnTypeName;
    }
}
