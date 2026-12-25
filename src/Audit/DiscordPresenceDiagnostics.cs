using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using CasualtiesUnknownPTBR.Core;
using DiscordRPC;
using HarmonyLib;
using UnityEngine.SceneManagement;

namespace CasualtiesUnknownPTBR.Audit
{
    /// <summary>Quando ativo, registra quem chamou SetPresence sem mexer no que vai pro Discord.</summary>
    internal static class DiscordPresenceDiagnostics
    {
        public static bool Enabled { get; private set; }

        public static void Install(Harmony harmony, bool enabled)
        {
            Enabled = enabled;
            if (!enabled)
            {
                return;
            }

            MethodInfo target = AccessTools.Method(
                typeof(DiscordRpcClient),
                nameof(DiscordRpcClient.SetPresence),
                new[] { typeof(RichPresence) }) ??
                throw new MissingMethodException(typeof(DiscordRpcClient).FullName, "SetPresence(RichPresence)");
            MethodInfo prefix = AccessTools.Method(
                typeof(DiscordPresenceDiagnostics),
                nameof(LogSetPresence)) ??
                throw new MissingMethodException(typeof(DiscordPresenceDiagnostics).FullName, nameof(LogSetPresence));
            harmony.Patch(target, prefix: new HarmonyMethod(prefix));
            Plugin.Log?.LogInfo("[PTBR] Discord SetPresence diagnostics enabled");
        }

        public static void LogRpcManager(
            string beforeDetails,
            string beforeState,
            string afterDetails,
            string afterState)
        {
            if (!Enabled)
            {
                return;
            }

            Plugin.Log?.LogInfo(
                "[PTBR][RPC] RPCManager " +
                $"time={DateTime.Now:O} locale={Locale.currentLangName ?? "<null>"} " +
                $"scene={SceneManager.GetActiveScene().name} " +
                $"beforeDetails={Quote(beforeDetails)} beforeState={Quote(beforeState)} " +
                $"afterDetails={Quote(afterDetails)} afterState={Quote(afterState)}");
        }

        private static void LogSetPresence(
            DiscordRpcClient __instance,
            [HarmonyArgument(0)] RichPresence presence)
        {
            if (!Enabled)
            {
                return;
            }

            StackFrame[] frames = new StackTrace(1, false).GetFrames() ?? Array.Empty<StackFrame>();
            var relevant = new List<MethodBase>();
            foreach (StackFrame frame in frames)
            {
                MethodBase? method = frame.GetMethod();
                Type? declaringType = method?.DeclaringType;
                string assemblyName = declaringType?.Assembly.GetName().Name ?? string.Empty;
                if (method == null || declaringType == typeof(DiscordPresenceDiagnostics) ||
                    assemblyName.StartsWith("0Harmony", StringComparison.OrdinalIgnoreCase) ||
                    assemblyName.StartsWith("MonoMod", StringComparison.OrdinalIgnoreCase) ||
                    declaringType == typeof(DiscordRpcClient))
                {
                    continue;
                }
                relevant.Add(method);
                if (relevant.Count == 6)
                {
                    break;
                }
            }

            MethodBase? caller = relevant.FirstOrDefault();
            string callerAssembly = caller?.DeclaringType?.Assembly.GetName().Name ?? "<unknown>";
            string callerMethod = Describe(caller);
            string stack = relevant.Count == 0
                ? "<unavailable>"
                : string.Join(" <- ", relevant.Select(Describe));

            Plugin.Log?.LogInfo(
                "[PTBR][RPC] SetPresence " +
                $"time={DateTime.Now:O} locale={Locale.currentLangName ?? "<null>"} " +
                $"scene={SceneManager.GetActiveScene().name} " +
                $"client={__instance?.GetType().FullName ?? "<null>"} " +
                $"details={Quote(presence?.Details)} state={Quote(presence?.State)} " +
                $"callerAssembly={callerAssembly} callerMethod={callerMethod} stack={stack}");
        }

        private static string Describe(MethodBase? method)
        {
            return method == null
                ? "<unknown>"
                : $"{method.DeclaringType?.FullName}.{method.Name}";
        }

        private static string Quote(string? value)
        {
            return "\"" + (value ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\"", "\\\"") + "\"";
        }
    }
}
