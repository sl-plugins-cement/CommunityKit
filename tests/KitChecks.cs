using System;
using CommunityKit;

static class KitChecks
{
    private static int _passed;

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL " + name);
        Console.WriteLine("PASS " + name);
        _passed++;
    }

    private sealed class Record
    {
        public int Value;
    }

    public static void Main()
    {
        // TextSafety
        Check(TextSafety.Plain("<b>Boss</b>") == "＜b＞Boss＜/b＞", "markup becomes visible look-alikes");
        Check(TextSafety.Plain("{hsm}\\n") == "｛hsm｝＼n", "HSM braces and backslash are neutralised");
        Check(TextSafety.Plain("a\u0001b\nc") == "ab c", "control characters dropped, newline becomes a space");
        Check(TextSafety.Plain("  padded  ") == "padded", "surrounding whitespace trimmed");
        Check(TextSafety.Plain(null) == string.Empty, "null is empty");
        Check(TextSafety.Plain("鸡腿鸡腿鸡腿", 4) == "鸡腿鸡腿", "cut to the limit");
        Check(TextSafety.Plain("ab🍗🍗", 3) == "ab🍗", "an emoji is never split");

        // RespawnMath: WaveTimer holds a paused timer at 30 seconds until the pause ends.
        Check(RespawnMath.SecondsUntilReady(120, 0) == 120, "no pause counts straight down");
        Check(RespawnMath.SecondsUntilReady(120, 50) == 120, "a short pause ends before the hold");
        Check(RespawnMath.SecondsUntilReady(60, 50) == 80, "a long pause holds at 30");
        Check(RespawnMath.SecondsUntilReady(20, 10) == 30, "inside the threshold the pause adds on");
        Check(RespawnMath.SecondsUntilReady(-3, -1) == 0, "negative timers are ready");

        // DoNotTrackStore
        var store = new DoNotTrackStore<Record>();
        int writes = 0;
        bool deleted = false;
        Check(store.Join("tracked", false, () => throw new Exception("deleted"), () => new Record(), out _) == null, "tracked join loads from storage");
        Check(store.Change("tracked", r => r.Value++, () => { writes++; return new Record(); }) != null && writes == 1, "tracked change is written");
        Record? session = store.Join("dnt", true, () => deleted = true, () => new Record(), out bool hadStored);
        Check(session != null && deleted && hadStored, "Do Not Track join deletes the stored record");
        Check(store.Change("dnt", r => r.Value += 5, () => { writes++; return new Record(); })!.Value == 5 && writes == 1, "Do Not Track change stays in memory");
        store.Leave("dnt");
        Check(store.Change("dnt", r => r.Value++, () => { writes++; return new Record(); }) == null && writes == 1, "late award after a Do Not Track disconnect is dropped");
        Check(store.IsUntracked("dnt"), "Do Not Track remembered for the server run");
        Check(store.Join("dnt", false, () => false, () => new Record(), out _) == null && !store.IsUntracked("dnt"), "rejoining without Do Not Track tracks again");

        // ColorRamp
        var stops = new[] { (0xFF, 0xF2, 0xA6), (0xFF, 0x9A, 0x2E), (0xE0, 0x2A, 0x1C) };
        Check(ColorRamp.Cell(0, 10, stops) == "#FFF2A6" && ColorRamp.Cell(9, 10, stops) == "#E02A1C", "ramp endpoints");
        Check(ColorRamp.At(0.5, stops) == "#FF9A2E", "ramp midpoint is the middle stop");
        Check(ColorRamp.At(double.NaN, stops) == "#FFF2A6" && ColorRamp.At(2, stops) == "#E02A1C", "ramp clamps");

        Console.WriteLine($"{_passed} checks passed");
    }
}
