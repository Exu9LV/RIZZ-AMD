using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace RizzAmd
{
    /// <summary>Lightweight hardware probe (registry + Win32, no WMI).</summary>
    internal sealed class Hardware
    {
        public string GpuName = "Unknown GPU";
        public string CpuName = "Unknown CPU";
        public string OsName = "Windows";
        public string Pagefile = "system managed";
        public double VramGb;
        public double RamGb;
        public double FreeVirtualGb;
        public int PagefileMaxMb;
        public int PhysicalCores;
        public int LogicalCores = Environment.ProcessorCount;
        public string Warning = "";
        public Color WarningColor = Theme.Success;
        public bool IsAmd;
        public bool IsIntegrated;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetLogicalProcessorInformationEx(int relationshipType, IntPtr buffer, ref uint length);

        public static Hardware Probe()
        {
            Hardware h = new Hardware();
            List<string> gpuNames = new List<string>();
            ulong maxVram = 0;
            bool rdna1OrOlder = false;

            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\ControlSet001\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (k != null)
                    {
                        foreach (string sub in k.GetSubKeyNames())
                        {
                            if (!Regex.IsMatch(sub, "^0[0-9]*$")) continue;
                            using (RegistryKey g = k.OpenSubKey(sub))
                            {
                                if (g == null) continue;
                                string desc = g.GetValue("DriverDesc") as string;
                                if (string.IsNullOrEmpty(desc)) continue;
                                gpuNames.Add(desc);
                                if (Regex.IsMatch(desc, "AMD|Radeon"))
                                {
                                    h.IsAmd = true;
                                    if (Regex.IsMatch(desc, @"RX\s*5[0-9]{3}|RX\s*[45][0-9]{2}|Vega|R9\s|R7\s")) rdna1OrOlder = true;
                                }
                                object mem = g.GetValue("HardwareInformation.qwMemorySize");
                                if (mem == null) mem = g.GetValue("HardwareInformation.MemorySize");
                                ulong v = 0;
                                if (mem is long && (long)mem > 0) v = (ulong)(long)mem;
                                else if (mem is int && (int)mem > 0) v = (ulong)(int)mem;
                                else if (mem is byte[])
                                {
                                    byte[] b = (byte[])mem;
                                    if (b.Length >= 4) v = BitConverter.ToUInt32(b, 0);
                                }
                                if (v > maxVram) maxVram = v;
                            }
                        }
                    }
                }
            }
            catch { }

            if (gpuNames.Count > 0) h.GpuName = gpuNames[0];
            h.VramGb = maxVram > 0 ? Math.Round((double)maxVram / (1024.0 * 1024.0 * 1024.0), 1) : 0;

            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    string name = k == null ? null : k.GetValue("ProcessorNameString") as string;
                    if (!string.IsNullOrEmpty(name)) h.CpuName = Regex.Replace(name.Trim(), @"\s+", " ");
                }
            }
            catch { }

            try
            {
                MEMORYSTATUSEX m = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(m))
                {
                    h.RamGb = Math.Round((double)m.ullTotalPhys / (1024.0 * 1024.0 * 1024.0), 1);
                    h.FreeVirtualGb = Math.Round((double)m.ullAvailPageFile / (1024.0 * 1024.0 * 1024.0), 1);
                }
            }
            catch { }

            h.PhysicalCores = CountPhysicalCores();
            if (h.PhysicalCores <= 0) h.PhysicalCores = Math.Max(1, h.LogicalCores / 2);

            h.OsName = DetectOs();
            h.Pagefile = DetectPagefile(h);
            h.IsIntegrated = h.IsAmd && h.VramGb > 0 && h.VramGb < 4.5 &&
                             !Regex.IsMatch(h.GpuName, @"RX\s|Radeon Pro|R9\s|R7\s");

            bool veryLow = h.VramGb > 0 && h.VramGb < 5.5;
            bool six = h.VramGb >= 5.5 && h.VramGb <= 6.5;
            bool low = h.VramGb > 0 && h.VramGb <= 8.5;

            if (gpuNames.Count > 0 && !h.IsAmd)
            {
                h.Warning = "Non-AMD GPU: RIZZ AMD targets RDNA2+. NVIDIA users need the VIctory-NVIDIA build.";
                h.WarningColor = Theme.Warn;
            }
            else if (rdna1OrOlder && h.VramGb <= 8.5)
            {
                h.Warning = "Older AMD GPU: DX12 Ultimate mesh shaders (RX 6000+) are required.";
                h.WarningColor = Theme.Warn;
            }
            else if (veryLow)
            {
                h.Warning = h.VramGb + " GB VRAM is below the 8 GB minimum; expect OOM or a black screen.";
                h.WarningColor = Theme.Danger;
            }
            else if (six)
            {
                h.Warning = h.VramGb + " GB VRAM: experimental. Use Safe Mode with frame generation off.";
                h.WarningColor = Theme.Warn;
            }
            else if (low)
            {
                h.Warning = h.VramGb + " GB VRAM: Safe Mode is recommended for smooth play.";
                h.WarningColor = Theme.Warn;
            }
            else if (h.FreeVirtualGb > 0 && h.FreeVirtualGb < 12.0)
            {
                h.Warning = "Low free virtual memory (" + h.FreeVirtualGb.ToString("0.0") + " GB). Consider the 16 GB pagefile helper.";
                h.WarningColor = Theme.Warn;
            }
            return h;
        }

        private static int CountPhysicalCores()
        {
            try
            {
                uint length = 0;
                GetLogicalProcessorInformationEx(0, IntPtr.Zero, ref length);
                if (length == 0) return 0;
                IntPtr buffer = Marshal.AllocHGlobal((int)length);
                try
                {
                    if (!GetLogicalProcessorInformationEx(0, buffer, ref length)) return 0;
                    int offset = 0;
                    int cores = 0;
                    while (offset + 8 <= length)
                    {
                        int relationship = Marshal.ReadInt32(buffer, offset);
                        int size = Marshal.ReadInt32(buffer, offset + 4);
                        if (size <= 0) break;
                        if (relationship == 0) cores++;
                        offset += size;
                    }
                    return cores;
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            catch { return 0; }
        }

        private static string DetectOs()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k == null) return "Windows";
                    string product = (k.GetValue("ProductName") as string) ?? "Windows";
                    string build = (k.GetValue("CurrentBuild") as string) ?? "";
                    object ubr = k.GetValue("UBR");
                    int buildNo;
                    if (int.TryParse(build, out buildNo) && buildNo >= 22000)
                        product = product.Replace("Windows 10", "Windows 11");
                    string suffix = build.Length > 0 ? " (build " + build + (ubr == null ? "" : "." + ubr) + ")" : "";
                    return product + suffix;
                }
            }
            catch { return "Windows"; }
        }

        private static string DetectPagefile(Hardware h)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management"))
                {
                    if (k == null) return "system managed";
                    string[] entries = k.GetValue("PagingFiles") as string[];
                    if (entries == null || entries.Length == 0) return "system managed";
                    string entry = entries[0];
                    if (string.IsNullOrEmpty(entry) || entry.StartsWith("?")) return "system managed";
                    string[] parts = entry.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        string drive = parts[0].Length >= 2 ? parts[0].Substring(0, 2) : parts[0];
                        int max;
                        if (int.TryParse(parts[2], out max)) h.PagefileMaxMb = max;
                        return drive + " " + parts[1] + "\u2013" + parts[2] + " MB";
                    }
                    return entry;
                }
            }
            catch { return "system managed"; }
        }
    }
}
