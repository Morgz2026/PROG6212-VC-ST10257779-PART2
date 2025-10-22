using System;
using System.IO;

namespace PROG6212_VC_ST10257779.Infrastructure
{
    public static class DataPath
    {
        public static string ResolveWritableDataDir()
        {
            var baseDir = AppContext.BaseDirectory;
            var appData = Path.Combine(baseDir, "App_Data");
            Directory.CreateDirectory(appData);
            if (CanWrite(appData)) return appData;

            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var fallback = Path.Combine(programData, "VCClaims");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        private static bool CanWrite(string path)
        {
            try
            {
                var test = Path.Combine(path, ".write_test");
                File.WriteAllText(test, "ok");
                File.Delete(test);
                return true;
            }
            catch { return false; }
        }
    }
}
