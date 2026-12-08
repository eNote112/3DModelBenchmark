public static class BenchmarkSettings
{
    public static string ModelsDirectory = "";
    public static string ModelPath = "";

    public static int ObjectCount = 100;
    public static int TestDuration = 60;
    public static int WarmUpDuration = 10;
    public static int RandomSeed = 42;
	public static int BatchRepetitions = 1;

    public static int RAMBudgetMiB = 4096;

    public const float MinRotationSpeed = 15f;
    public const float MaxRotationSpeed = 45f;	
}
