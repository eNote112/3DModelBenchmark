
using System;
using UnityEngine;
using UnityEngine.Profiling;

public class PerformanceMonitor : MonoBehaviour
{
    private const double BytesPerMiB = 1048576.0;
    private const double MemorySampleInterval = 1.0;

    private bool isRecording;

    private long frameCount;
    private double totalFrameTime;
    private double minFrameTime;
    private double maxFrameTime;

    private double totalRAM;
    private int ramSampleCount;
    private double memoryTimer;

    public double BaselineRAM { get; private set; }
    public double LoadedRAM { get; private set; }
    public double PeakRAM { get; private set; }
    public double PeakPrivateMemory { get; private set; }

    public double BaselineUnityAllocated { get; private set; }
    public double LoadedUnityAllocated { get; private set; }
    public double PeakUnityAllocated { get; private set; }

    public double BaselineUnityReserved { get; private set; }
    public double LoadedUnityReserved { get; private set; }
    public double PeakUnityReserved { get; private set; }

    public bool IsRecording => isRecording;

    public bool MemoryMeasurementFailed { get; private set; }

    // MEMORY MEASUREMENT

    public double GetRAMUsageMiB()
    {
        if (WindowsMemoryMonitor.TryGetMemory(
            out double ram, out _))
        {
            return ram;
        }

        MemoryMeasurementFailed = true;
        return double.NaN;
    }

    public double GetPrivateMemoryMiB()
    {
        if (WindowsMemoryMonitor.TryGetMemory(
            out _, out double memory))
        {
            return memory;
        }

        MemoryMeasurementFailed = true;
        return double.NaN;
    }

    public double GetUnityAllocatedMiB()
    {
        return Profiler.GetTotalAllocatedMemoryLong()
            / BytesPerMiB;
    }

    public double GetUnityReservedMiB()
    {
        return Profiler.GetTotalReservedMemoryLong()
            / BytesPerMiB;
    }

    public void CaptureBaselineRAM()
    {
        BaselineRAM = GetRAMUsageMiB();
        BaselineUnityAllocated = GetUnityAllocatedMiB();
        BaselineUnityReserved = GetUnityReservedMiB();
    }

    public void CaptureLoadedRAM()
    {
        LoadedRAM = GetRAMUsageMiB();
        LoadedUnityAllocated = GetUnityAllocatedMiB();
        LoadedUnityReserved = GetUnityReservedMiB();
    }

    private void RecordMemory()
    {
        if (!WindowsMemoryMonitor.TryGetMemory(
            out double ram,
            out double privateMemory))
        {
            MemoryMeasurementFailed = true;
            return;
        }

        totalRAM += ram;
        ramSampleCount++;

        PeakRAM = Math.Max(PeakRAM, ram);

        PeakPrivateMemory = Math.Max(
            PeakPrivateMemory, privateMemory);

        PeakUnityAllocated = Math.Max(
            PeakUnityAllocated,
            GetUnityAllocatedMiB());

        PeakUnityReserved = Math.Max(
            PeakUnityReserved,
            GetUnityReservedMiB());
    }

    // RECORDING

    public void StartRecording()
    {
        frameCount = 0;
        totalFrameTime = 0;

        minFrameTime = double.MaxValue;
        maxFrameTime = 0;

        totalRAM = 0;
        ramSampleCount = 0;
        memoryTimer = 0;

        PeakRAM = 0;
        PeakPrivateMemory = 0;
        PeakUnityAllocated = 0;
        PeakUnityReserved = 0;

        RecordMemory();

        isRecording = true;
    }

    private void Update()
    {
        if (!isRecording)
            return;

        double deltaTime = Time.unscaledDeltaTime;

        if (deltaTime <= 0)
            return;

        frameCount++;
        totalFrameTime += deltaTime;

        minFrameTime = Math.Min(
            minFrameTime, deltaTime);

        maxFrameTime = Math.Max(
            maxFrameTime, deltaTime);

        memoryTimer += deltaTime;

        if (memoryTimer >= MemorySampleInterval)
        {
            RecordMemory();
            memoryTimer = 0;
        }
    }

    public void StopRecording()
    {
        if (!isRecording)
            return;

        isRecording = false;

        RecordMemory();
    }

    // FPS RESULTS

    public double GetAverageFPS()
    {
        return totalFrameTime > 0
            ? frameCount / totalFrameTime
            : 0;
    }

    public double GetMinimumFPS()
    {
        return maxFrameTime > 0
            ? 1.0 / maxFrameTime
            : 0;
    }

    public double GetMaximumFPS()
    {
        return frameCount > 0 && minFrameTime > 0
            ? 1.0 / minFrameTime
            : 0;
    }

    public double GetAverageFrameTime()
    {
        return frameCount > 0
            ? totalFrameTime / frameCount * 1000.0
            : 0;
    }

    // MEMORY RESULTS

    public double GetAverageRAM()
    {
        return ramSampleCount > 0
            ? totalRAM / ramSampleCount
            : double.NaN;
    }

    public double GetDeltaRAM()
    {
        return LoadedRAM - BaselineRAM;
    }

    public double GetElapsedTime()
    {
        return totalFrameTime;
    }
}
