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
            Require(MusicVolume.IsMusic("AMPLibraryAgent", "AppleInc.AppleMusicWin_nzyj5cx40ttqa"), "Music agent");
            Require(!MusicVolume.IsMusic("AMPLibraryAgent", "other") &&
                !MusicVolume.IsMusic("vodka", "AppleInc.AppleMusicWin_nzyj5cx40ttqa"), "Volume isolation");
            Require(MusicVolume.Step(.99f, 1) == 1 && MusicVolume.Step(.01f, -1) == 0 &&
                MusicVolume.Step(.5f, 1) > .5f && MusicVolume.Step(.5f, -1) < .5f, "Volume bounds");
            var hold = new Press();
            hold.Begin(0);
            Require(hold.Tick(499, false) == Gesture.Tap, "Short press");
            hold.Begin(1000);
            Require(hold.Tick(1499, true) == Gesture.None && hold.Tick(1500, true) == Gesture.Volume &&
                hold.Tick(1649, true) == Gesture.None && hold.Tick(1650, true) == Gesture.Volume &&
                hold.Tick(1700, false) == Gesture.None, "Repeat without tap");
            hold.Begin(2000);
            Require(hold.Tick(2500, false) == Gesture.Volume, "Threshold");
            var custom = new Layout(Keys.Control | Keys.F21, Keys.Shift | Keys.F22);
            Require(Layout.Decode(custom.Encode()) == custom && Layout.Decode("alternate") == Layout.Alternate,
                "Custom and previous preferences");
            Require(!Layout.Valid(Keys.VolumeUp) && !Layout.Valid(Keys.VolumeDown), "Block system volume keys");
            using var first = new Hotkeys();
            using var other = new Hotkeys();
            if (first.Bind(custom) is string error) throw new InvalidOperationException(error);
            Require(other.Bind(custom) != null, "Conflict");
            Require(first.Bind(new Layout(custom.Second, custom.First)) == null, "Swap");
            Require(first.Bind(new Layout(Keys.F1, Keys.F1)) != null, "Duplicate");
            first.Suspend();
            Require(other.Bind(custom) == null, "Release");
            using var dialog = new KeyEditor(custom, _ => null);
            Console.WriteLine("PASS: key capture form, layouts, registration, conflict, press timing, app filter, volume bounds");
            return 0;
        }
        catch (Exception e) { Console.WriteLine(e.Message); return 1; }
    }
}
