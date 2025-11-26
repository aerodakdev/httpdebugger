using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace httpdebugger
{
    class Program
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetVolumeInformation(string lpRootPathName, IntPtr lpVolumeNameBuffer, uint nVolumeNameSize, out uint lpVolumeSerialNumber, out uint lpMaximumComponentLength, out uint lpFileSystemFlags, IntPtr lpFileSystemNameBuffer, uint nFileSystemNameSize);

        static string GetAppVersion()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\MadeForNet\HTTPDebuggerPro"))
                {
                    if (key == null)
                        throw new Exception("Registry key not found.");

                    string version = key.GetValue("AppVer")?.ToString();
                    if (version == null)
                        throw new Exception("AppVer missing.");

                    var match = Regex.Match(version, "(\\d+.*)");
                    string parsed = match.Value.Replace(".", "");

                    return parsed;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("GetAppVersion Error: " + ex.Message);
            }
        }

        static string GetSerialNumber(string appVersion)
        {
            uint volumeSerial;
            bool ok = GetVolumeInformation(
                "C:\\",
                IntPtr.Zero,
                0,
                out volumeSerial,
                out _,
                out _,
                IntPtr.Zero,
                0
            );

            if (!ok)
                throw new Exception("GetVolumeInformation failed");

            int value = int.Parse(appVersion);

            uint serial = (uint)value ^ ((~volumeSerial >> 1) + 0x2E0) ^ 0x590D4;

            return serial.ToString();
        }

        static string CreateKey()
        {
            string key = "";

            while (key.Length != 16)
            {
                byte v1, v2, v3;
                (v1, v2, v3) = GenerateRandomBytes();

                key = string.Format(
                    "{0:X2}{1:X2}{2:X2}7C{3:X2}{4:X2}{5:X2}{6:X2}",
                    v1,
                    v2 ^ 0x7C,
                    0xFF ^ v1,
                    v2,
                    v3 % 255,
                    (v3 % 255) ^ 7,
                    v1 ^ (0xFF ^ (v3 % 255))
                );
            }

            return key;
        }

        static (byte, byte, byte) GenerateRandomBytes()
        {
            var rng = new System.Security.Cryptography.RNGCryptoServiceProvider();
            byte[] b = new byte[3];
            rng.GetBytes(b);
            return (b[0], b[1], b[2]);
        }

        static void WriteKey(string sn, string key)
        {
            using (var reg = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\MadeForNet\HTTPDebuggerPro"))
            {
                if (reg == null)
                    throw new Exception("Registry write failed");

                reg.SetValue("SN" + sn, key);
            }
        }

        static (string appVersion, string serialNumber, string key) Patch()
        {
            string av = GetAppVersion();
            string sn = GetSerialNumber(av);
            string key = CreateKey();

            Console.WriteLine("App Version: " + av);
            Console.WriteLine("Serial Number: " + sn);
            Console.WriteLine("Key: " + key);

            WriteKey(sn, key);

            return (av, sn, key);
        }

        static void Main()
        {
            Patch();
        }
    }
}