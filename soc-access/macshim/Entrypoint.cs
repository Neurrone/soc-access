using System;
using System.IO;
using System.Reflection;
using MonoMod.RuntimeDetour;

namespace Doorstop
{
    /// <summary>
    /// THE DOORSTOP TARGET ON A MAC: what run-modded.sh points Doorstop at instead of BepInEx's
    /// preloader, and the one piece of the mod that runs before BepInEx does.
    ///
    /// It exists for one reason. On Apple Silicon, BepInEx 5's preloader dies at its first
    /// Harmony patch: MonoMod 22 picks a native platform that flips code pages to
    /// read-write-execute, macOS refuses that with EACCES, MonoMod's runtime platform never
    /// initialises (its constructor's self-test throws, and its getter answers null from then
    /// on), and the preloader ends with a NullReferenceException in DetourHelper.GetIdentifiable,
    /// written to Contents/MacOS/preloader_*.log while the game carries on without the mod. This
    /// entry point installs <see cref="SongsOfConquestAccess.MacShim.MacDetourPlatform"/> as
    /// MonoMod's native platform before anything asks for one, runs the runtime self-test so a
    /// failure is in this file's log rather than in silence, and then hands over to BepInEx's own
    /// entry point exactly as Doorstop would have. Whatever happens here, BepInEx is called.
    ///
    /// Doorstop names this assembly in DOORSTOP_INVOKE_DLL_PATH; BepInEx derives its root folder
    /// from that path (two parents up), so this DLL lives in BepInEx/core beside the preloader
    /// and the variable is pointed at the preloader before the hand-over so nothing BepInEx reads
    /// differs from a plain launch.
    /// </summary>
    public static class Entrypoint
    {
        public static void Start()
        {
            string core = null;
            string logPath = null;
            try
            {
                core = Path.GetDirectoryName(Path.GetFullPath(Environment.GetEnvironmentVariable("DOORSTOP_INVOKE_DLL_PATH")));
                logPath = Path.Combine(Path.GetDirectoryName(core), "MacShim.log");
                File.WriteAllText(logPath, "Songs of Conquest Access Mac shim: " + DateTime.Now + Environment.NewLine);
            }
            catch (Exception)
            {
                // No log, no shim: the preloader is still owed its call below.
            }

            Action<string> log = line =>
            {
                try
                {
                    if (logPath != null)
                    {
                        File.AppendAllText(logPath, line + Environment.NewLine);
                    }
                }
                catch (Exception)
                {
                }
            };

            try
            {
                InstallDetourPlatform(log);
            }
            catch (Exception exception)
            {
                log("the detour platform could not be installed: " + exception);
            }

            try
            {
                if (core == null)
                {
                    throw new InvalidOperationException("DOORSTOP_INVOKE_DLL_PATH is not set");
                }

                string preloader = Path.Combine(core, "BepInEx.Preloader.dll");
                Environment.SetEnvironmentVariable("DOORSTOP_INVOKE_DLL_PATH", preloader);
                Type entry = Assembly.LoadFrom(preloader).GetType("Doorstop.Entrypoint");
                MethodInfo start = entry == null ? null : entry.GetMethod("Start", BindingFlags.Public | BindingFlags.Static);
                if (start == null)
                {
                    throw new MissingMethodException("BepInEx.Preloader.dll has no Doorstop.Entrypoint.Start");
                }

                log("handing over to BepInEx");
                start.Invoke(null, null);
            }
            catch (Exception exception)
            {
                log("BepInEx's entry point could not be called: " + exception);
            }
        }

        private static void InstallDetourPlatform(Action<string> log)
        {
            if (Environment.OSVersion.Platform != PlatformID.Unix && Environment.OSVersion.Platform != PlatformID.MacOSX)
            {
                log("not a Mac; nothing to do");
                return;
            }

            string core = Path.GetDirectoryName(Path.GetFullPath(Environment.GetEnvironmentVariable("DOORSTOP_INVOKE_DLL_PATH")));
            DetourHelper.Native = new SongsOfConquestAccess.MacShim.MacDetourPlatform(
                Path.Combine(core, "libSongsOfConquest.Access.MacShim.dylib"));
            // The runtime platform's constructor detours a method of its own as a self-test; asked
            // for here so that the answer, either way, is in this log.
            IDetourRuntimePlatform runtime = DetourHelper.Runtime;
            log(runtime == null
                ? "MonoMod's runtime platform did not initialise"
                : "MonoMod ready: " + runtime.GetType().Name + " over " + DetourHelper.Native.GetType().Name);
        }
    }
}
