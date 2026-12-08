using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

using Stopwatch = System.Diagnostics.Stopwatch;

[RequireComponent(typeof(PerformanceMonitor))]
public class BenchmarkController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Camera benchmarkCamera;
    [SerializeField] private Transform objectsContainer;
    [SerializeField] private Material benchmarkMaterial;

    [Header("Interface")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text performanceText;
    [SerializeField] private Button stopButton;

    private PerformanceMonitor monitor;
    private GameObject sourceModel;

    private readonly HashSet<Mesh> generatedMeshes =
        new HashSet<Mesh>();

    private readonly HashSet<Material> importedMaterials =
        new HashSet<Material>();

    private int spawnedCount;
    private long trianglesPerObject;

    private double fileSizeMiB;

    private double importTimeMs;
    private double creationTimeMs;
    private double totalLoadingTimeMs;

    private double peakLoadingRAM;
    private double peakPrivateMemory;

    private bool baselineCaptured;
    private bool importCompleted;
    private bool creationStarted;
    private bool loadingCompleted;
    private bool measurementStarted;
    private bool finishing;

    private string currentStage = "INITIALIZATION";

private DateTime experimentStart;

private bool loadedMemoryCaptured;
private bool memoryMeasurementFailed;

private double peakLoadingUnityAllocated;
private double peakLoadingUnityReserved;

    private void Start()
    {
        monitor = GetComponent<PerformanceMonitor>();

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        benchmarkMaterial.enableInstancing = false;

        stopButton.onClick.AddListener(StopBenchmark);
	experimentStart = DateTime.Now;
        StartCoroutine(RunBenchmark());
    }


	private IEnumerator StabilizeMemory()
	{
		SetStatus("STABILIZING MEMORY");

		performanceText.text =
			"Waiting for memory stabilization...";

		yield return null;

		yield return Resources.UnloadUnusedAssets();

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		yield return new WaitForSecondsRealtime(2f);

		const double toleranceMiB = 5.0;
		const int requiredStableSamples = 3;
		const int maximumSamples = 15;

		int stableSamples = 0;

		double previousRAM =
			monitor.GetRAMUsageMiB();

		double previousAllocated =
			monitor.GetUnityAllocatedMiB();

		for (int i = 0; i < maximumSamples; i++)
		{
			yield return new WaitForSecondsRealtime(1f);

			double currentRAM =
				monitor.GetRAMUsageMiB();

			double currentAllocated =
				monitor.GetUnityAllocatedMiB();

			if (monitor.MemoryMeasurementFailed ||
				double.IsNaN(currentRAM) ||
				currentRAM <= 0)
			{
				yield break;
			}

			double ramDifference =
				Math.Abs(currentRAM - previousRAM);

			double allocatedDifference =
				Math.Abs(currentAllocated - previousAllocated);

			if (ramDifference <= toleranceMiB &&
				allocatedDifference <= toleranceMiB)
			{
				stableSamples++;
			}
			else
			{
				stableSamples = 0;
			}

			performanceText.text =
				$"RAM: {currentRAM:F2} MiB\n" +
				$"Unity allocated: {currentAllocated:F2} MiB\n" +
				$"Stable samples: {stableSamples}/{requiredStableSamples}";

			previousRAM = currentRAM;
			previousAllocated = currentAllocated;

			if (stableSamples >= requiredStableSamples)
			{
				Debug.Log("Memory stabilization completed.");
				yield break;
			}
		}

		Debug.LogWarning(
			"Memory stabilization timeout.");
	}


    private IEnumerator RunBenchmark()
    {
        // INITIALIZATION

        SetStatus("INITIALIZATION");

        performanceText.text = "";

        yield return null;
        yield return null;

        yield return StabilizeMemory();

        // BASELINE

        SetStatus("BASELINE");

        monitor.CaptureBaselineRAM();
        baselineCaptured = true;

        if (MemoryBudgetExceeded())
        {
            FinishBenchmark("RAM BUDGET EXCEEDED");
            yield break;
        }

        // MODEL IMPORT

        SetStatus("IMPORTING MODEL");

        yield return null;

        Stopwatch timer = new Stopwatch();

        Bounds modelBounds = new Bounds();

        Exception importError = null;

        try
        {
            fileSizeMiB =
                new FileInfo(BenchmarkSettings.ModelPath)
                .Length / 1048576.0;

            timer.Start();

            sourceModel = ModelLoader.LoadModel(
                BenchmarkSettings.ModelPath);

            timer.Stop();

            importTimeMs =
                timer.Elapsed.TotalMilliseconds;

            importCompleted = true;

            RegisterMeshes(sourceModel);
            RegisterImportedMaterials(sourceModel);

            trianglesPerObject =
                CountTriangles(sourceModel);

            modelBounds =
                ObjectSpawner.GetModelBounds(sourceModel);
        }
        catch (Exception exception)
        {
            timer.Stop();

            importTimeMs =
                timer.Elapsed.TotalMilliseconds;

            importError = exception;

            Debug.LogException(exception);
        }

        if (importError != null)
        {
            FinishBenchmark(
                "IMPORT FAILED: " + importError.Message);

            yield break;
        }

        if (MemoryBudgetExceeded())
        {
            FinishBenchmark("RAM BUDGET EXCEEDED");
            yield break;
        }

        // CAMERA CONFIGURATION

        ObjectSpawner.ConfigureCamera(
            benchmarkCamera,
            modelBounds,
            BenchmarkSettings.ObjectCount);

        System.Random random = new System.Random(
            BenchmarkSettings.RandomSeed);

        // OBJECT CREATION

        SetStatus("CREATING OBJECTS");

        performanceText.text =
            $"Requested objects: " +
            $"{BenchmarkSettings.ObjectCount}";

        yield return null;

        objectsContainer.gameObject.SetActive(false);

        creationStarted = true;
        timer.Reset();

        for (int i = 0;
            i < BenchmarkSettings.ObjectCount;
            i++)
        {
            Exception creationError = null;

            timer.Start();

            try
            {
                GameObject instance =
                    ObjectSpawner.SpawnObject(
                        sourceModel,
                        benchmarkMaterial,
                        objectsContainer,
                        modelBounds,
                        i,
                        BenchmarkSettings.ObjectCount,
                        random);

                RegisterMeshes(instance);

                spawnedCount++;
            }
            catch (Exception exception)
            {
                creationError = exception;

                Debug.LogException(exception);
            }

            timer.Stop();

            creationTimeMs =
                timer.Elapsed.TotalMilliseconds;

            if (creationError != null)
            {
                FinishBenchmark(
                    "CREATION FAILED: " +
                    creationError.Message);

                yield break;
            }

            if (MemoryBudgetExceeded())
            {
                FinishBenchmark("RAM BUDGET EXCEEDED");
                yield break;
            }

            // Update interface every 10 objects.
            // Waiting time is excluded from creation time.

            if (spawnedCount % 10 == 0)
            {
                performanceText.text =
                    $"Objects: {spawnedCount} / " +
                    $"{BenchmarkSettings.ObjectCount}";

                yield return null;
            }
        }

        timer.Start();

        objectsContainer.gameObject.SetActive(true);

        timer.Stop();

        creationTimeMs =
            timer.Elapsed.TotalMilliseconds;

        totalLoadingTimeMs =
            importTimeMs + creationTimeMs;

        loadingCompleted = true;

        // Allow the first frames to be processed.

        yield return null;
        yield return null;

        monitor.CaptureLoadedRAM();

if (!double.IsNaN(monitor.LoadedRAM))
{
    peakLoadingRAM = Math.Max(
        peakLoadingRAM,
        monitor.LoadedRAM);
}

peakLoadingUnityAllocated = Math.Max(
    peakLoadingUnityAllocated,
    monitor.LoadedUnityAllocated);

peakLoadingUnityReserved = Math.Max(
    peakLoadingUnityReserved,
    monitor.LoadedUnityReserved);

loadedMemoryCaptured = true;

        if (MemoryBudgetExceeded())
        {
            FinishBenchmark("RAM BUDGET EXCEEDED");
            yield break;
        }

        // WARM-UP

        SetStatus("WARM-UP");

        double warmUpStart =
            Time.realtimeSinceStartupAsDouble;

        double nextUpdate = warmUpStart;

        while (Time.realtimeSinceStartupAsDouble
            - warmUpStart <
            BenchmarkSettings.WarmUpDuration)
        {
            double now =
                Time.realtimeSinceStartupAsDouble;

            if (now >= nextUpdate)
            {
                double remaining = Math.Max(
                    0,
                    BenchmarkSettings.WarmUpDuration
                    - (now - warmUpStart));

                performanceText.text =
                    $"Objects: {spawnedCount}\n" +
                    $"Warm-up: {remaining:F0} s\n" +
                    $"RAM: {monitor.GetRAMUsageMiB():F1} MiB";

                if (MemoryBudgetExceeded())
                {
                    FinishBenchmark(
                        "RAM BUDGET EXCEEDED");

                    yield break;
                }

                nextUpdate = now + 1.0;
            }

            yield return null;
        }

        // PERFORMANCE MEASUREMENT

        SetStatus("BENCHMARK RUNNING");

        yield return null;

        monitor.StartRecording();
        measurementStarted = true;

        double testStart =
            Time.realtimeSinceStartupAsDouble;

        nextUpdate = testStart;

        while (Time.realtimeSinceStartupAsDouble
            - testStart <
            BenchmarkSettings.TestDuration)
        {
            double now =
                Time.realtimeSinceStartupAsDouble;

            if (now >= nextUpdate)
            {
                double elapsed = now - testStart;

                performanceText.text =
                    $"Objects: {spawnedCount}\n" +
                    $"Time: {elapsed:F0} / " +
                    $"{BenchmarkSettings.TestDuration} s\n" +
                    $"Average FPS: " +
                    $"{monitor.GetAverageFPS():F2}\n" +
                    $"RAM: " +
                    $"{monitor.GetRAMUsageMiB():F1} MiB";

                if (MemoryBudgetExceeded())
                {
                    FinishBenchmark(
                        "RAM BUDGET EXCEEDED");

                    yield break;
                }

                nextUpdate = now + 1.0;
            }

            yield return null;
        }

        FinishBenchmark("COMPLETED");
    }

    // MODEL INFORMATION

    private long CountTriangles(GameObject model)
    {
        long count = 0;

        foreach (MeshFilter filter in
            model.GetComponentsInChildren
                <MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;

            if (mesh == null)
                continue;

            for (int i = 0;
                i < mesh.subMeshCount;
                i++)
            {
                if (mesh.GetTopology(i) ==
                    MeshTopology.Triangles)
                {
                    count += mesh.GetIndexCount(i) / 3;
                }
            }
        }

        return count;
    }

    // MEMORY CONTROL

    
private bool MemoryBudgetExceeded()
{
    double ram = monitor.GetRAMUsageMiB();

    double privateMemory =
        monitor.GetPrivateMemoryMiB();

    if (monitor.MemoryMeasurementFailed ||
        double.IsNaN(ram) ||
        double.IsNaN(privateMemory) ||
        ram <= 0 ||
        privateMemory <= 0)
    {
        memoryMeasurementFailed = true;
        return true;
    }

    if (!loadedMemoryCaptured)
    {
        peakLoadingRAM = Math.Max(
            peakLoadingRAM, ram);

        peakLoadingUnityAllocated = Math.Max(
            peakLoadingUnityAllocated,
            monitor.GetUnityAllocatedMiB());

        peakLoadingUnityReserved = Math.Max(
            peakLoadingUnityReserved,
            monitor.GetUnityReservedMiB());
    }

    peakPrivateMemory = Math.Max(
        peakPrivateMemory, privateMemory);

    return privateMemory >=
        BenchmarkSettings.RAMBudgetMiB;
}


    // RESOURCE REGISTRATION

    private void RegisterMeshes(GameObject model)
    {
        foreach (MeshFilter filter in
            model.GetComponentsInChildren
                <MeshFilter>(true))
        {
            if (filter.sharedMesh != null)
            {
                generatedMeshes.Add(
                    filter.sharedMesh);
            }
        }
    }

    private void RegisterImportedMaterials(
        GameObject model)
    {
        foreach (MeshRenderer renderer in
            model.GetComponentsInChildren
                <MeshRenderer>(true))
        {
            foreach (Material material in
                renderer.sharedMaterials)
            {
                if (material != null &&
                    material != benchmarkMaterial)
                {
                    importedMaterials.Add(material);
                }
            }
        }
    }

    // STATUS AND CONTROL

    

private void SetStatus(string status)
{
    currentStage = status;

    if (BatchBenchmarkManager.IsActive)
    {
        string modelName =
            Path.GetFileName(
                BenchmarkSettings.ModelPath);

        statusText.text =
            $"[Run {BatchBenchmarkManager.CurrentRepetition}/" +
            $"{BatchBenchmarkManager.TotalRepetitions}] " +
            $"[Model {BatchBenchmarkManager.CurrentModelNumber}/" +
            $"{BatchBenchmarkManager.TotalModels}]\n" +
            $"{modelName} | {status}";
    }
    else
    {
        statusText.text = status;
    }
}


public void StopBenchmark()
{
    FinishBenchmark("STOPPED BY USER");
}
    
private void FinishBenchmark(string resultStatus)
{
    if (finishing)
        return;

    finishing = true;

    stopButton.interactable = false;

    StopAllCoroutines();

    if (monitor.IsRecording)
    {
        monitor.StopRecording();
    }

    double privateMemory =
        monitor.GetPrivateMemoryMiB();

    if (!double.IsNaN(privateMemory))
    {
        peakPrivateMemory = Math.Max(
            peakPrivateMemory,
            privateMemory);
    }

    if (memoryMeasurementFailed ||
        monitor.MemoryMeasurementFailed ||
        double.IsNaN(privateMemory))
    {
        resultStatus = "MEMORY MEASUREMENT FAILED";
    }
    else if (privateMemory >=
        BenchmarkSettings.RAMBudgetMiB &&
        resultStatus == "COMPLETED")
    {
        resultStatus = "RAM BUDGET EXCEEDED";
    }

    string report = GenerateReport(resultStatus);

    try
    {
        string filePath = ResultsExporter.SaveResult(
            BenchmarkSettings.ModelPath,
            report,
            experimentStart);

        report += "\n";
        report += "Results saved to:\n";
        report += filePath;

        BenchmarkResults.AddResult(report);
        BenchmarkResults.SetFilePath(filePath);
    }
    catch (Exception exception)
    {
        report += "\n";
        report += "LOG SAVE FAILED:\n";
        report += exception.Message;

        BenchmarkResults.AddResult(report);

        Debug.LogException(exception);
    }

Debug.Log(report);

bool continueBatch =
    BatchBenchmarkManager.IsActive &&
    resultStatus != "STOPPED BY USER" &&
    resultStatus != "MEMORY MEASUREMENT FAILED";

StartCoroutine(ReturnToMenu(continueBatch));
}

    // REPORT GENERATION

    private string Format(double value)
    {
        return value.ToString(
            "F2",
            CultureInfo.InvariantCulture);
    }

    private string Metric(double value, bool available)
{
    if (!available ||
        double.IsNaN(value) ||
        double.IsInfinity(value))
    {
        return "N/A";
    }

    return Format(value);
}

    

private string GenerateReport(string resultStatus)
{
    StringBuilder report = new StringBuilder();

    DateTime experimentEnd = DateTime.Now;

    bool hasFrames =
        measurementStarted &&
        monitor.GetElapsedTime() > 0;

    bool memoryValid =
        !memoryMeasurementFailed &&
        !monitor.MemoryMeasurementFailed;

    // EXPERIMENT INFORMATION

    report.AppendLine("EXPERIMENT INFORMATION");

    report.AppendLine($"Start date: {experimentStart:yyyy-MM-dd}");
    report.AppendLine($"Start time: {experimentStart:HH:mm:ss}");
    report.AppendLine($"End date: {experimentEnd:yyyy-MM-dd}");
    report.AppendLine($"End time: {experimentEnd:HH:mm:ss}");

if (BatchBenchmarkManager.IsActive)
{
    report.AppendLine("Test mode: BATCH");
    report.AppendLine($"Batch model number: {BatchBenchmarkManager.CurrentModelNumber}");
    report.AppendLine($"Batch total models: {BatchBenchmarkManager.TotalModels}");
}
else
{
    report.AppendLine("Test mode: SINGLE");
}

    // SYSTEM INFORMATION

    report.AppendLine();
    report.AppendLine("SYSTEM INFORMATION");

    report.AppendLine($"Operating system: {SystemInfo.operatingSystem}");
    report.AppendLine($"CPU: {SystemInfo.processorType}");
    report.AppendLine($"Logical processors: {SystemInfo.processorCount}");
    report.AppendLine($"GPU: {SystemInfo.graphicsDeviceName}");
    report.AppendLine($"System RAM: {SystemInfo.systemMemorySize} MB");
    report.AppendLine($"Total VRAM: {SystemInfo.graphicsMemorySize} MB");
    report.AppendLine($"Unity version: {Application.unityVersion}");
    report.AppendLine($"Graphics API: {SystemInfo.graphicsDeviceType}");
    report.AppendLine($"Graphics device version: {SystemInfo.graphicsDeviceVersion}");
    report.AppendLine($"Resolution: {Screen.width} x {Screen.height}");
    report.AppendLine($"Running in Editor: {Application.isEditor}");

    // MODEL INFORMATION

    report.AppendLine();
    report.AppendLine("MODEL INFORMATION");

    report.AppendLine($"Model: {Path.GetFileName(BenchmarkSettings.ModelPath)}");
    report.AppendLine($"File size: {Format(fileSizeMiB)} MiB");
    report.AppendLine($"Triangles per object: {(importCompleted ? trianglesPerObject.ToString() : "N/A")}");
    report.AppendLine($"Object count: {spawnedCount}");

    // TEST SETTINGS

    report.AppendLine();
    report.AppendLine("TEST SETTINGS");

    report.AppendLine($"Requested objects: {BenchmarkSettings.ObjectCount}");
    report.AppendLine($"Test duration: {BenchmarkSettings.TestDuration} s");
    report.AppendLine($"Actual measurement time: {Metric(monitor.GetElapsedTime(), measurementStarted)} s");
    report.AppendLine($"Warm-up time: {BenchmarkSettings.WarmUpDuration} s");
    report.AppendLine($"Random seed: {BenchmarkSettings.RandomSeed}");
    report.AppendLine($"RAM budget: {BenchmarkSettings.RAMBudgetMiB} MiB");
    report.AppendLine($"Minimum rotation speed: {BenchmarkSettings.MinRotationSpeed} deg/s");
    report.AppendLine($"Maximum rotation speed: {BenchmarkSettings.MaxRotationSpeed} deg/s");

    // LOADING PERFORMANCE

    report.AppendLine();
    report.AppendLine("LOADING PERFORMANCE");

    report.AppendLine($"OBJ import time: {Metric(importTimeMs, importCompleted)} ms");
    report.AppendLine($"Object creation time: {Metric(creationTimeMs, creationStarted)} ms");
    report.AppendLine($"Total loading time: {Metric(totalLoadingTimeMs, loadingCompleted)} ms");

    // RENDERING PERFORMANCE

    report.AppendLine();
    report.AppendLine("RENDERING PERFORMANCE");

    report.AppendLine($"Average FPS: {Metric(monitor.GetAverageFPS(), hasFrames)}");
    report.AppendLine($"Minimum FPS: {Metric(monitor.GetMinimumFPS(), hasFrames)}");
    report.AppendLine($"Maximum FPS: {Metric(monitor.GetMaximumFPS(), hasFrames)}");
    report.AppendLine($"Average frame time: {Metric(monitor.GetAverageFrameTime(), hasFrames)} ms");

    // PHYSICAL MEMORY

    report.AppendLine();
    report.AppendLine("MEMORY USAGE");

    report.AppendLine($"Baseline RAM: {Metric(monitor.BaselineRAM, baselineCaptured && memoryValid)} MiB");
    report.AppendLine($"Loaded RAM: {Metric(monitor.LoadedRAM, loadedMemoryCaptured && memoryValid)} MiB");
    report.AppendLine($"Average RAM: {Metric(monitor.GetAverageRAM(), measurementStarted && memoryValid)} MiB");
    report.AppendLine($"Peak RAM: {Metric(monitor.PeakRAM, measurementStarted && memoryValid)} MiB");
    report.AppendLine($"Delta RAM: {Metric(monitor.GetDeltaRAM(), loadedMemoryCaptured && memoryValid)} MiB");
    report.AppendLine($"Peak loading RAM: {Metric(peakLoadingRAM, baselineCaptured && memoryValid)} MiB");

    double privatePeak = Math.Max(
        peakPrivateMemory,
        monitor.PeakPrivateMemory);

    report.AppendLine($"Peak private memory: {Metric(privatePeak, baselineCaptured && memoryValid)} MiB");

    // UNITY MEMORY

    report.AppendLine();
    report.AppendLine("UNITY MEMORY");

    report.AppendLine($"Baseline allocated: {Metric(monitor.BaselineUnityAllocated, baselineCaptured)} MiB");
    report.AppendLine($"Loaded allocated: {Metric(monitor.LoadedUnityAllocated, loadedMemoryCaptured)} MiB");
    report.AppendLine($"Peak loading allocated: {Metric(peakLoadingUnityAllocated, baselineCaptured)} MiB");
    report.AppendLine($"Peak benchmark allocated: {Metric(monitor.PeakUnityAllocated, measurementStarted)} MiB");

    report.AppendLine();

    report.AppendLine($"Baseline reserved: {Metric(monitor.BaselineUnityReserved, baselineCaptured)} MiB");
    report.AppendLine($"Loaded reserved: {Metric(monitor.LoadedUnityReserved, loadedMemoryCaptured)} MiB");
    report.AppendLine($"Peak loading reserved: {Metric(peakLoadingUnityReserved, baselineCaptured)} MiB");
    report.AppendLine($"Peak benchmark reserved: {Metric(monitor.PeakUnityReserved, measurementStarted)} MiB");

    // EXPERIMENT STATUS

    report.AppendLine();
    report.AppendLine($"Final stage: {currentStage}");
    report.AppendLine($"Status: {resultStatus}");

    return report.ToString();
}



    // RESOURCE CLEANUP


private IEnumerator ReturnToMenu(bool continueBatch)
{
    SetStatus("CLEANING UP");

    performanceText.text =
        "Releasing model resources...";

    yield return null;

    if (sourceModel != null)
    {
        RegisterMeshes(sourceModel);
    }

    RegisterMeshes(objectsContainer.gameObject);

    objectsContainer.gameObject.SetActive(false);

    foreach (Transform child in objectsContainer)
    {
        Destroy(child.gameObject);
    }

    if (sourceModel != null)
    {
        Destroy(sourceModel);
        sourceModel = null;
    }

    foreach (Mesh mesh in generatedMeshes)
    {
        if (mesh != null)
            Destroy(mesh);
    }

    foreach (Material material in importedMaterials)
    {
        if (material != null)
            Destroy(material);
    }

    generatedMeshes.Clear();
    importedMaterials.Clear();

    // Wait for deferred destruction.

    yield return null;
    yield return new WaitForEndOfFrame();
    yield return null;

    // Release unused assets.

    yield return Resources.UnloadUnusedAssets();

    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();

    yield return null;

    // Allow deferred resource release.

    yield return new WaitForSecondsRealtime(2f);

    Debug.Log(
        $"Cleanup RAM: {monitor.GetRAMUsageMiB():F2} MiB");

    Debug.Log(
        $"Cleanup Unity allocated: {monitor.GetUnityAllocatedMiB():F2} MiB");

    Debug.Log(
        $"Cleanup Unity reserved: {monitor.GetUnityReservedMiB():F2} MiB");

    // Continue batch.

    if (continueBatch &&
        BatchBenchmarkManager.MoveNext())
    {
        statusText.text = "NEXT MODEL";

        performanceText.text =
            Path.GetFileName(
                BenchmarkSettings.ModelPath);

        yield return null;

        SceneManager.LoadScene("Benchmark");

        yield break;
    }

    BatchBenchmarkManager.Reset();

    SceneManager.LoadScene("MainMenu");
}
}