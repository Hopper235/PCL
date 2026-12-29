using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using HarmonyLib;
using PclHarmony;

[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyTitle("VanillaDownload · 原版与整合包下载")]

namespace VanillaDownload
{
    // Third-party data source adapter for PCL 2.99.2.0 by 龙腾猫跃.
    // API reference: https://github.com/Meloong-Git/PCL/tree/7076393
    public sealed class Plugin : IPlugin
    {
        public string Name { get { return "VanillaDownload"; } }

        public void Load(Harmony harmony, Assembly target)
        {
            var page = target.GetType("PCL.PageDownloadInstall", true);
            var init = page.GetMethod("LoaderInit", BindingFlags.Public | BindingFlags.Instance |
                                      BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
            if (init == null) throw new MissingMethodException(page.FullName, "LoaderInit");
            harmony.Patch(init, transpiler: new HarmonyMethod(typeof(Plugin), "SupplyVersionList"));
            var packs = target.GetType("PCL.ModModpack", true);
            var install = packs.GetMethod("ModpackInstall", new[] { typeof(string), typeof(string), typeof(string) });
            if (install == null)
            {
                PluginApi.Log("[VanillaDownload] Unrecognized pack API; vanilla only.");
                return;
            }
            harmony.Patch(install, transpiler: new HarmonyMethod(typeof(Plugin), "RouteFileDrop"));
        }

        // FormMain.FileDrag uses a dedicated worker named 文件拖拽. Only handle
        // the five manifest formats detected by PCL; never start bundled launchers.
        public static bool AcceptDrop(int packType, string file)
        {
            if (Thread.CurrentThread.Name != "文件拖拽" || packType < 0 || packType > 4 ||
                String.IsNullOrEmpty(file)) return false;
            string extension = Path.GetExtension(file);
            if (!String.Equals(extension, ".zip", StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(extension, ".mrpack", StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(extension, ".rar", StringComparison.OrdinalIgnoreCase)) return false;
            PluginApi.Log("[VanillaDownload] dropped archive: native pack type " + packType);
            return true;
        }

        // PCL has already validated the location, opened the archive and detected
        // the manifest. Route recognized drops to its own type switch, keeping
        // the original try/finally, prompts, task queue and all file checks.
        public static IEnumerable<CodeInstruction> RouteFileDrop(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            int msg = code.FindIndex(op => op.opcode == OpCodes.Ldstr &&
                ((string)op.operand).StartsWith("PCL 不再提供 MC 下载功能", StringComparison.Ordinal));
            Label? dispatch;
            if (msg < 1 || msg + 4 >= code.Count ||
                !code[msg - 1].Branches(out dispatch) || !dispatch.HasValue ||
                (code[msg - 1].opcode != OpCodes.Brtrue_S && code[msg - 1].opcode != OpCodes.Brtrue) ||
                code[msg + 1].opcode != OpCodes.Newobj || code[msg + 2].opcode != OpCodes.Throw ||
                !code[msg + 3].IsLdloc() || !code[msg + 3].labels.Contains(dispatch.Value) ||
                code[msg + 4].opcode != OpCodes.Switch)
            {
                PluginApi.Log("[VanillaDownload] Unknown pack dispatcher. File drops unchanged.");
                return code;
            }
            var labels = (Label[])code[msg + 4].operand;
            string[] handlers = { "InstallPackCurseForge", "InstallPackHMCL", "InstallPackMMC",
                                  "InstallPackMCBBS", "InstallPackModrinth" };
            for (int i = 0; i < handlers.Length; ++i)
            {
                int start = i < labels.Length ? code.FindIndex(op => op.labels.Contains(labels[i])) : -1;
                if (start < 0 || !code.Skip(start).TakeWhile(op => op.opcode.FlowControl != FlowControl.Branch)
                    .Any(op => op.operand is MethodInfo && ((MethodInfo)op.operand).Name == handlers[i]))
                {
                    PluginApi.Log("[VanillaDownload] Pack format table changed. File drops unchanged.");
                    return code;
                }
            }
            var type = code[msg + 3];
            code.InsertRange(msg, new[] {
                new CodeInstruction(type.opcode, type.operand),
                new CodeInstruction(OpCodes.Ldarg_0),
                CodeInstruction.Call(typeof(Plugin), "AcceptDrop"),
                new CodeInstruction(OpCodes.Brtrue, dispatch.Value)
            });
            PluginApi.Log("[VanillaDownload] v2.1: native drag-and-drop modpack handlers ready");
            return code;
        }

        // Leave both PageLoaderInit calls and their original callbacks intact. Only
        // replace the placeholder task argument with the same shared task used by
        // LoadMinecraft_OnFinish, the refresh button, and PCL's source preferences.
        public static IEnumerable<CodeInstruction> SupplyVersionList(
            IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = instructions.ToList();
            var source = original.DeclaringType.Assembly.GetType("PCL.ModDownload", true)
                .GetField("DlClientListLoader", BindingFlags.Public | BindingFlags.Static);
            if (source == null || !source.FieldType.IsGenericType ||
                source.FieldType.GetGenericArguments().Last().FullName != "PCL.ModDownload+DlClientListResult")
                throw new MissingFieldException("Unsupported DlClientListLoader type");

            // Require the specific named placeholder and an unambiguous, type-matched
            // constructor. On other versions leave the page unchanged.
            var sites = new List<int>();
            bool placeholder = false;
            for (int i = 0; i < code.Count; i++)
            {
                var op = code[i];
                if (op.opcode == OpCodes.Ldstr) placeholder = Equals(op.operand, "关闭下载");
                if (op.opcode == OpCodes.Newobj && ((ConstructorInfo)op.operand).DeclaringType == source.FieldType)
                {
                    if (placeholder) sites.Add(i);
                    placeholder = false;
                }
            }
            if (sites.Count != 1)
            {
                PluginApi.Log("[VanillaDownload] Unknown or already available page. No source change.");
                return code;
            }
            code.InsertRange(sites[0] + 1, new[] {
                new CodeInstruction(OpCodes.Pop),
                new CodeInstruction(OpCodes.Ldsfld, source)
            });
            PluginApi.Log("[VanillaDownload] native PageDownloadInstall + PCL DlClientListLoader");
            return code;
        }
    }
}
