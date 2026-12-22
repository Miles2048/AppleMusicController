namespace AppleMusicController;

internal static class Checks
{
    internal static int Run()
    {
        static void Require(bool result, string reason)
        {
            if (!result) throw new InvalidOperationException(reason);
        }
        try
        {
            Require(Player.Matches("AppleInc.AppleMusicWin_nzyj5cx40ttqa!App"), "Store ID");
            Require(Player.Matches("AppleMusic.exe"), "EXE ID");
            Require(!Player.Matches("msedge.exe") && !Player.Matches("FakeAppleMusic.exe")
                && !Player.Matches(null), "Non-Apple sessions");
            using var first = new Hotkeys();
            using var other = new Hotkeys();
            Require(first.Bind(false) == null, "F13/F14 unavailable");
            Require(other.Bind(true) == null, "Alternate keys unavailable");
            Require(first.Bind(true) != null && first.Active && !first.Alternate, "Conflict handling");
            var received = new List<Command>();
            first.Pressed += received.Add;
            first.Dispatch(101, 1000);
            first.Dispatch(101, 1199);
            first.Dispatch(102, 1199);
            first.Dispatch(101, 1200);
            first.Dispatch(103, 1400);
            Require(received.SequenceEqual(new[] { Command.Toggle, Command.Next, Command.Toggle }), "Debounce");
            other.Dispose();
            Require(first.Bind(true) == null && first.Alternate, "Switch layout");
            Require(first.Bind(false) == null, "Release and restore");
            Console.WriteLine("PASS: Apple Music filter, both layouts, conflicts, debounce, cleanup");
            return 0;
        }
        catch (Exception e) { Console.WriteLine(e.Message); return 1; }
    }
}
