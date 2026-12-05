// Baby animals that can hatch. Each one is made from the kitten frames:
// new ears on top (rows 0-4) and a new body color. Midnight forms stay the same.
public class Animal
{
    public string name;
    public string[] idle, blink, eat, stare;
}

public static class Animals
{
    static readonly string[] CatEars = null; // keep the kitten as drawn
    static readonly string[] BunnyEars = {
        "...KK......KK...",
        "..KXPK....KPXK..",
        "..KXPK....KPXK..",
        "..KXPK....KPXK..",
        ".KKXXKKKKKKXXKK.",
    };
    static readonly string[] PuppyEars = {
        "................",
        "................",
        "..KKK......KKK..",
        ".KnnnK....KnnnK.",
        ".KnnXKKKKKKXnnK.",
    };
    static readonly string[] BearEars = {
        "................",
        "..KKK......KKK..",
        ".KXPXK....KXPXK.",
        ".KXXXK....KXXXK.",
        ".KKXXKKKKKKXXKK.",
    };

    public static readonly Animal[] All = {
        Make("KITTEN", CatEars, 'W'),
        Make("BUNNY", BunnyEars, 'p'),
        Make("PUPPY", PuppyEars, 'T'),
        Make("BEAR CUB", BearEars, 'N'),
    };

    static Animal Make(string name, string[] ears, char body)
    {
        return new Animal
        {
            name = name,
            idle = Swap(Art.CatIdle, ears, body),
            blink = Swap(Art.CatBlink, ears, body),
            eat = Swap(Art.CatEat, ears, body),
            stare = Swap(Art.CatStare, ears, body),
        };
    }

    static string[] Swap(string[] cat, string[] ears, char body)
    {
        var rows = new string[cat.Length];
        for (int r = 0; r < cat.Length; r++)
        {
            string row = (ears != null && r < ears.Length) ? ears[r] : cat[r];
            rows[r] = row.Replace('W', body).Replace('X', body);
        }
        return rows;
    }
}
