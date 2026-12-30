using System;
using System.Reflection;
using HarmonyLib;
using PclHarmony;

namespace Hopper235
{
    // The bundled features use normal application references. Third-party
    // plugins still use the unmodified PCL-Harmony loader and its plugins folder.
    public sealed class Entry : PclHarmony.Entry
    {
        public override void InitializeNewDomain(AppDomainSetup setup)
        {
            base.InitializeNewDomain(setup);
            var disabled = Environment.GetEnvironmentVariable("PCLHARMONY_DISABLE");
            if (disabled == "1" || string.Equals(disabled, "true", StringComparison.OrdinalIgnoreCase)) return;
            AppDomain.CurrentDomain.AssemblyLoad += OnHostLoaded;
        }

        private static void OnHostLoaded(object sender, AssemblyLoadEventArgs args)
        {
            var target = args.LoadedAssembly;
            if (target.GetName().Name != "Plain Craft Launcher 2") return;
            AppDomain.CurrentDomain.AssemblyLoad -= OnHostLoaded;
            if (target.GetName().Version != new Version(2, 99, 2, 0))
            {
                PluginApi.Log("[Hopper235] Unsupported PCL version. Bundled features disabled.");
                return;
            }
            try
            {
                var adapter = new VanillaDownload.Plugin();
                if (!Harmony.HasAnyPatches(adapter.Name))
                    adapter.Load(PluginApi.GetHarmony(adapter.Name), target);
            }
            catch (Exception ex) { PluginApi.Log("[VanillaDownload] " + ex); }

            try { InstallMods(); }
            catch (Exception ex) { PluginApi.Log("[HopperMods] " + ex); }

            try
            {
                HopperMods.GlassTheme.Install(PluginApi.GetHarmony("Hopper235.Glass"));
                PluginApi.Log("[Glass] WPF theme ready");
            }
            catch (Exception ex) { PluginApi.Log("[Glass] " + ex); }
        }

        private static void InstallMods()
        {
            HopperMods.ModAddon.Install(PluginApi.GetHarmony("Hopper235.ModTools"));
            PluginApi.Log("[HopperMods] Favorites and rollback ready");
        }
    }
}
