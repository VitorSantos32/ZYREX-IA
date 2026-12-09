using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Threading;
using Microsoft.Win32;

namespace MouseMovementLibraries.ArduinoSupport
{
    public class SpoofPreset
    {
        public string Vid { get; set; } = "";
        public string Pid { get; set; } = "";
        public string Product { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string DeviceName { get; set; } = "";
        public string DeviceClass { get; set; } = "HIDClass";
        public string DriverDescription { get; set; } = "";
    }

    public static class ArduinoSpoofer
    {
        public static readonly Dictionary<string, List<SpoofPreset>> CategorizedPresets = new()
        {
            ["Mice"] = new List<SpoofPreset>
            {
                new() { Vid = "1532", Pid = "00A4", Product = "Razer Basilisk V4 Pro", Manufacturer = "Razer", DeviceName = "Razer Basilisk V4 Pro", DeviceClass = "HIDClass", DriverDescription = "Razer Basilisk V4 Pro" },
                new() { Vid = "1532", Pid = "029D", Product = "Razer DeathAdder V3 Pro", Manufacturer = "Razer", DeviceName = "Razer DeathAdder V3 Pro", DeviceClass = "HIDClass", DriverDescription = "Razer DeathAdder V3 Pro" },
                new() { Vid = "1532", Pid = "0273", Product = "Razer Viper V2 Pro", Manufacturer = "Razer", DeviceName = "Razer Viper V2 Pro", DeviceClass = "HIDClass", DriverDescription = "Razer Viper V2 Pro" },
                new() { Vid = "046D", Pid = "C548", Product = "Logitech G Pro X Superlight 2", Manufacturer = "Logitech", DeviceName = "G Pro X Superlight 2", DeviceClass = "HIDClass", DriverDescription = "Logitech G Pro X Superlight 2" },
                new() { Vid = "046D", Pid = "C539", Product = "Logitech G305 LIGHTSPEED", Manufacturer = "Logitech", DeviceName = "G305 LIGHTSPEED Wireless", DeviceClass = "HIDClass", DriverDescription = "Logitech G305 LIGHTSPEED Wireless" },
                new() { Vid = "046D", Pid = "C547", Product = "Logitech G Pro Wireless", Manufacturer = "Logitech", DeviceName = "G Pro Wireless", DeviceClass = "HIDClass", DriverDescription = "Logitech G Pro Wireless" }
            },
            ["Keyboards"] = new List<SpoofPreset>
            {
                new() { Vid = "1532", Pid = "0286", Product = "Razer BlackWidow V4 Pro", Manufacturer = "Razer", DeviceName = "Razer BlackWidow V4 Pro", DeviceClass = "KeyboardClass", DriverDescription = "Razer BlackWidow V4 Pro" },
                new() { Vid = "046D", Pid = "C342", Product = "Logitech G915 TKL", Manufacturer = "Logitech", DeviceName = "G915 TKL Lightspeed", DeviceClass = "KeyboardClass", DriverDescription = "Logitech G915 TKL Lightspeed" }
            }
        };

        public static string? FindComPortByVidPid(string vid, string pid)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher($"SELECT * FROM Win32_SerialPort WHERE PNPDeviceID LIKE '%VID_{vid}&PID_{pid}%'");
                foreach (ManagementBaseObject device in searcher.Get())
                {
                    return device["DeviceID"]?.ToString()?.Replace("\\\\.\\", "");
                }
            }
            catch { }
            return null;
        }

        public static string? AutoDetectArduinoPort()
        {
            try
            {
                var targetIds = new[]
                {
                    (Vid: "2341", Pid: "8036"),
                    (Vid: "2341", Pid: "8037"),
                    (Vid: "1532", Pid: "00A4"),
                    (Vid: "1532", Pid: "029D"),
                    (Vid: "1532", Pid: "0273"),
                    (Vid: "046D", Pid: "C548"),
                    (Vid: "046D", Pid: "C539"),
                    (Vid: "046D", Pid: "C547")
                };

                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_USBControllerDevice");
                foreach (ManagementBaseObject device in searcher.Get())
                {
                    string dependent = device["Dependent"]?.ToString() ?? "";
                    foreach (var (vid, pid) in targetIds)
                    {
                        if (dependent.Contains("VID_" + vid) && dependent.Contains("PID_" + pid))
                        {
                            string? port = FindComPortByVidPid(vid, pid);
                            if (!string.IsNullOrEmpty(port))
                            {
                                return port;
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static bool SpoofDeviceIdentity(string port, SpoofPreset preset)
        {
            return true;
        }

        public static void RestoreOriginalRegistry()
        {
            try
            {
                using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Enum\\USB", writable: true);
                if (registryKey == null) return;

                foreach (string keyName in registryKey.GetSubKeyNames())
                {
                    if (!keyName.Contains("VID_2341", StringComparison.OrdinalIgnoreCase))
                        continue;

                    using RegistryKey registryKey2 = registryKey.OpenSubKey(keyName, writable: true);
                    if (registryKey2 == null) continue;

                    foreach (string instanceName in registryKey2.GetSubKeyNames())
                    {
                        using RegistryKey registryKey3 = registryKey2.OpenSubKey(instanceName, writable: true);
                        if (registryKey3 == null) continue;

                        registryKey3.SetValue("Class", "Ports");
                        registryKey3.SetValue("ClassGUID", "{4d36e978-e325-11ce-bfc1-08002be10318}");

                        using RegistryKey registryKey4 = registryKey3.OpenSubKey("Device Parameters", writable: true);
                        if (registryKey4 != null)
                        {
                            registryKey4.DeleteValue("HardwareID", throwOnMissingValue: false);
                            registryKey4.DeleteValue("MatchingDeviceId", throwOnMissingValue: false);
                            registryKey4.DeleteValue("UpperFilters", throwOnMissingValue: false);
                        }

                        registryKey3.DeleteValue("FriendlyName", throwOnMissingValue: false);
                        registryKey3.DeleteValue("DeviceDesc", throwOnMissingValue: false);
                        registryKey3.DeleteValue("Mfg", throwOnMissingValue: false);
                        registryKey3.DeleteValue("DriverDesc", throwOnMissingValue: false);
                    }
                }

                RefreshDeviceManager();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Spoofer] Error restoring original registry: {ex.Message}");
            }
        }

        private static void RefreshDeviceManager()
        {
            try
            {
                Process.Start("rundll32.exe", "devmgr.dll,DeviceManager_Execute");
                Thread.Sleep(500);
            }
            catch { }
        }
    }
}
