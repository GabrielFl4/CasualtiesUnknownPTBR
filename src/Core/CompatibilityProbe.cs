using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Confiro os métodos e campos do mod antes do primeiro Harmony.Patch do módulo.</summary>
    internal sealed class CompatibilityProbe
    {
        private readonly Assembly _assembly;
        private readonly List<string> _available = new List<string>();
        private readonly List<string> _missing = new List<string>();

        public CompatibilityProbe(Assembly assembly)
        {
            _assembly = assembly ?? throw new ArgumentNullException(nameof(assembly));
        }

        public bool IsCompatible => _missing.Count == 0;

        public IReadOnlyList<string> AvailableCapabilities => _available;

        public IReadOnlyList<string> MissingCapabilities => _missing;

        public Type? Type(string fullName, string? capability = null)
        {
            Type? type = _assembly.GetType(fullName, throwOnError: false, ignoreCase: false);
            Record(type != null, capability ?? fullName);
            return type;
        }

        public MethodInfo? Method(
            Type? type,
            string name,
            Type[] argumentTypes,
            string? capability = null)
        {
            if (type == null)
            {
                return null;
            }

            MethodInfo? method = AccessTools.Method(type, name, argumentTypes);
            Record(method != null, capability ?? DescribeMethod(type, name, argumentTypes));
            return method;
        }

        public ConstructorInfo? Constructor(
            Type? type,
            Type[] argumentTypes,
            string? capability = null)
        {
            if (type == null)
            {
                return null;
            }

            ConstructorInfo? constructor = AccessTools.Constructor(type, argumentTypes);
            Record(
                constructor != null,
                capability ?? DescribeMethod(type, ".ctor", argumentTypes));
            return constructor;
        }

        public FieldInfo? Field(Type? type, string name, string? capability = null)
        {
            if (type == null)
            {
                return null;
            }

            FieldInfo? field = AccessTools.Field(type, name);
            Record(field != null, capability ?? type.FullName + "." + name);
            return field;
        }

        public MethodInfo? PatchMethod(Type patchType, string name)
        {
            MethodInfo? method = AccessTools.Method(patchType, name);
            Record(method != null, patchType.FullName + "." + name);
            return method;
        }

        /// <summary>
        /// Comparo os nomes completos dos tipos pra distinguir as sobrecargas sem carregar outra DLL.
        /// </summary>
        internal MethodBase? Producer(OptionalPatchTarget target)
        {
            Type? type = Type(target.TypeName);
            if (type == null) return null;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            IEnumerable<MethodBase> candidates = target.MethodName == ".ctor"
                ? type.GetConstructors(flags).Cast<MethodBase>()
                : type.GetMethods(flags).Where(method => method.Name == target.MethodName);
            MethodBase? method = candidates.SingleOrDefault(candidate =>
                candidate.GetParameters().Select(parameter => SignatureTypeName(parameter.ParameterType))
                    .SequenceEqual(target.ParameterTypeNames) &&
                (candidate is MethodInfo info ? SignatureTypeName(info.ReturnType) : "System.Void") == target.ReturnTypeName);
            Record(method != null && method.GetMethodBody() != null, target.Capability);
            return method;
        }

        internal void Require(bool available, string capability)
        {
            Record(available, capability);
        }

        internal static string SignatureTypeName(Type type)
        {
            if (type.IsByRef) return SignatureTypeName(type.GetElementType()!) + "&";
            if (type.IsPointer) return SignatureTypeName(type.GetElementType()!) + "*";
            if (type.IsArray) return SignatureTypeName(type.GetElementType()!) +
                "[" + new string(',', type.GetArrayRank() - 1) + "]";
            if (type.IsGenericType) return type.GetGenericTypeDefinition().FullName + "<" +
                string.Join(",", type.GetGenericArguments().Select(SignatureTypeName)) + ">";
            return type.FullName ?? type.Name;
        }

        private void Record(bool available, string capability)
        {
            List<string> target = available ? _available : _missing;
            if (!target.Contains(capability))
            {
                target.Add(capability);
            }
        }

        private static string DescribeMethod(Type type, string name, Type[] arguments)
        {
            return type.FullName + "." + name + "(" +
                string.Join(",", Array.ConvertAll(arguments, item => FriendlyName(item))) + ")";
        }

        private static string FriendlyName(Type type)
        {
            if (type.IsByRef)
            {
                return FriendlyName(type.GetElementType() ?? type) + "&";
            }

            return type == typeof(string) ? "String" :
                type == typeof(bool) ? "Boolean" :
                type == typeof(int) ? "Int32" :
                type == typeof(float) ? "Single" :
                type.Name;
        }
    }
}
