
public static class BenchmarkResults
{
    private static string latestResult = "";

    public static string LatestFilePath
    {
        get;
        private set;
    } = "";

    public static int TestCount
    {
        get;
        private set;
    }

    public static void AddResult(string result)
    {
        TestCount++;
        latestResult = result;
        LatestFilePath = "";
    }

    public static void SetFilePath(string filePath)
    {
        LatestFilePath = filePath;
    }

    public static string GetResults()
    {
        return latestResult;
    }

    public static void Clear()
    {
        latestResult = "";
        LatestFilePath = "";
    }
}
