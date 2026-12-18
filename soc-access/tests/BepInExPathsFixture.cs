using System;
using System.IO;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// Gives BepInEx a game folder before any test constructs a <c>ConfigFile</c>.
    ///
    /// <c>ConfigFile</c> has a static initializer that opens BepInEx's own core config at
    /// <c>Paths.BepInExConfigPath</c>, which is null until the preloader calls
    /// <c>Paths.SetExecutablePath</c>. On .NET Framework the type is <c>beforefieldinit</c> and the
    /// initializer waits for the first STATIC member access, which a test's <c>new ConfigFile(path,
    /// false)</c> never makes, so the null was never noticed on Windows. Mono runs the initializer
    /// on the first use of the type, the instance constructor included, and every settings test
    /// died there on macOS with "Value cannot be null: configPath". The runtimes differ in when a
    /// type initializer runs, not in what it does, so the fix is to give it what it wants on both:
    /// a throwaway game folder deep enough for the macOS bundle rule (four parents up from the
    /// executable), created once per test run.
    /// </summary>
    [TestClass]
    public static class BepInExPathsFixture
    {
        [AssemblyInitialize]
        public static void GiveBepInExAGameFolder(TestContext context)
        {
            string root = Path.Combine(Path.GetTempPath(), "soc-access-tests-" + Path.GetRandomFileName());
            string executable = Path.Combine(root, "Game.app", "Contents", "MacOS", "Game");
            Directory.CreateDirectory(Path.GetDirectoryName(executable));
            MethodInfo set = typeof(BepInEx.Paths).GetMethod(
                "SetExecutablePath",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (set == null)
            {
                throw new InvalidOperationException("BepInEx.Paths.SetExecutablePath is gone; the settings tests need another way to a config path");
            }

            set.Invoke(null, new object[] { executable, null, null, null });

            // The recorded cues read their files from the repository, not the throwaway game folder.
            SongsOfConquestAccess.Audio.Synth.SampleBank.Directory =
                Path.Combine(Lint.LintSources.RepoRoot(), "sounds", "tiles");
        }
    }
}
