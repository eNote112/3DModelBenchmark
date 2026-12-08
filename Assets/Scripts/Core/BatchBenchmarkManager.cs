
using System;
using System.IO;

public static class BatchBenchmarkManager
{
    private static string[] modelFiles =
        Array.Empty<string>();

    private static int currentIndex = -1;
    private static int currentRepetition = 1;
    private static int totalRepetitions = 1;

    public static bool IsActive { get; private set; }

    public static string BatchDirectory
    {
        get;
        private set;
    } = "";

    public static int TotalModels =>
        modelFiles.Length;

    public static int CurrentModelNumber =>
        currentIndex + 1;

    public static int CompletedModels =>
        Math.Max(0, currentIndex);

    public static int CurrentRepetition =>
        currentRepetition;

    public static int TotalRepetitions =>
        totalRepetitions;

    public static int TotalExperiments =>
        TotalModels * totalRepetitions;

    public static int CurrentExperimentNumber =>
        (currentRepetition - 1) * TotalModels
        + CurrentModelNumber;

    public static void StartBatch(string[] files)
    {
        Reset();

        if (files == null || files.Length == 0)
            return;

        modelFiles = (string[])files.Clone();

        Array.Sort(
            modelFiles,
            StringComparer.OrdinalIgnoreCase);

        totalRepetitions = Math.Max(
            1,
            Math.Min(10, BenchmarkSettings.BatchRepetitions));

        currentIndex = 0;
        currentRepetition = 1;

        CreateBatchDirectory();

        IsActive = true;

        BenchmarkSettings.ModelPath =
            modelFiles[currentIndex];
    }

    public static bool MoveNext()
    {
        if (!IsActive)
            return false;

        currentIndex++;

        if (currentIndex >= modelFiles.Length)
        {
            currentRepetition++;

            if (currentRepetition > totalRepetitions)
            {
                Reset();
                return false;
            }

            currentIndex = 0;
        }

        BenchmarkSettings.ModelPath =
            modelFiles[currentIndex];

        return true;
    }

    private static void CreateBatchDirectory()
    {
        string root =
            ResultsExporter.GetResultsDirectory();

        Directory.CreateDirectory(root);

        string folderName =
            "Batch_" +
            DateTime.Now.ToString(
                "yyyy-MM-dd_HH-mm-ss");

        string directory =
            Path.Combine(root, folderName);

        int suffix = 1;

        while (Directory.Exists(directory))
        {
            directory = Path.Combine(
                root,
                folderName + "_" + suffix);

            suffix++;
        }

        Directory.CreateDirectory(directory);

        BatchDirectory = directory;
    }

    public static string GetCurrentResultsDirectory()
    {
        if (!IsActive)
        {
            return ResultsExporter.GetResultsDirectory();
        }

        string directory = Path.Combine(
            BatchDirectory,
            $"Repetition_{currentRepetition:D2}");

        Directory.CreateDirectory(directory);

        return directory;
    }

    public static void Reset()
    {
        IsActive = false;

        modelFiles = Array.Empty<string>();

        currentIndex = -1;
        currentRepetition = 1;
        totalRepetitions = 1;

        BatchDirectory = "";
    }
}