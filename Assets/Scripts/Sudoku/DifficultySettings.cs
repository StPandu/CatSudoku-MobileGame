public static class DifficultySettings
{
    private struct Tier
    {
        public readonly int startLevel;
        public readonly int blanks;
        public readonly string name;

        public Tier(int startLevel, int blanks, string name)
        {
            this.startLevel = startLevel;
            this.blanks = blanks;
            this.name = name;
        }
    }

    // Must stay sorted by startLevel, and the first row must start at level 1.
    private static readonly Tier[] Tiers =
    {
        new Tier(1,   30, "Kitten"),
        new Tier(10,  34, "Tabby"),
        new Tier(25,  38, "Alley Cat"),
        new Tier(50,  42, "Panther"),
        new Tier(100, 46, "Lynx"),
        new Tier(150, 49, "Lion"),
        new Tier(250, 52, "Tiger"),
        new Tier(500, 54, "Sphinx"),
    };

    private const int BaselineBlanks = 30;

    public static int GetBlanks(int level)
    {
        return GetTier(level).blanks;
    }

    public static float GetTimeScale(int level)
    {
        return GetBlanks(level) / (float)BaselineBlanks;
    }

    public static string GetTierName(int level)
    {
        return GetTier(level).name;
    }

    private static Tier GetTier(int level)
    {
        Tier result = Tiers[0];
        for (int i = 0; i < Tiers.Length; i++)
        {
            if (level >= Tiers[i].startLevel)
                result = Tiers[i];
        }
        return result;
    }
}