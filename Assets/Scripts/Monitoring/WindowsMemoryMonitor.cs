
using System;
using System.Runtime.InteropServices;

public static class WindowsMemoryMonitor
{
    private const double BytesPerMiB = 1048576.0;

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_MEMORY_COUNTERS_EX
    {
        public uint cb;
        public uint PageFaultCount;

        public UIntPtr PeakWorkingSetSize;
        public UIntPtr WorkingSetSize;

        public UIntPtr QuotaPeakPagedPoolUsage;
        public UIntPtr QuotaPagedPoolUsage;

        public UIntPtr QuotaPeakNonPagedPoolUsage;
        public UIntPtr QuotaNonPagedPoolUsage;

        public UIntPtr PagefileUsage;
        public UIntPtr PeakPagefileUsage;

        public UIntPtr PrivateUsage;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("psapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessMemoryInfo(
        IntPtr process,
        out PROCESS_MEMORY_COUNTERS_EX counters,
        uint size);

    public static bool TryGetMemory(
        out double workingSetMiB,
        out double privateMemoryMiB)
    {
        workingSetMiB = double.NaN;
        privateMemoryMiB = double.NaN;

        uint size = (uint)Marshal.SizeOf(
            typeof(PROCESS_MEMORY_COUNTERS_EX));

        bool success = GetProcessMemoryInfo(
            GetCurrentProcess(),
            out PROCESS_MEMORY_COUNTERS_EX counters,
            size);

        if (!success)
            return false;

        workingSetMiB =
            counters.WorkingSetSize.ToUInt64() /
            BytesPerMiB;

        privateMemoryMiB =
            counters.PrivateUsage.ToUInt64() /
            BytesPerMiB;

        return true;
    }

    public static double GetRAMUsageMiB()
    {
        if (TryGetMemory(out double ram, out _))
            return ram;

        throw new InvalidOperationException(
            "Unable to measure process RAM.");
    }

    public static double GetPrivateMemoryMiB()
    {
        if (TryGetMemory(out _, out double memory))
            return memory;

        throw new InvalidOperationException(
            "Unable to measure private memory.");
    }
}