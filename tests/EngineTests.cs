using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using HonorConfirm;

/// <summary>Plays the part of RDR2's honor function (func_880 in medium_update, 1491.50) against the engine.</summary>
class FakeGame
{
    public int Honor, Good, Bad, Limit = 240, Now = int.MaxValue - 4000; // also crosses the TickCount wrap
    public bool Loading, Hold;
    public readonly EngineSettings Settings = new EngineSettings();
    public readonly HonorEngine Engine;

    public FakeGame(int honor)
    {
        Honor = honor;
        Engine = new HonorEngine(Settings, delegate(int v) { Honor = v; }, delegate(string m) { });
        Frame();
    }

    public void Event(int amount)
    {
        Honor = Math.Max(-Limit, Math.Min(Limit, Honor + amount));
        if (amount > 0) Good++; else Bad++;
    }

    public void Frame() { Run(16); }

    public void Run(int ms)
    {
        for (int t = 0; t < ms; t += 16)
        {
            Now = unchecked(Now + 16);
            Engine.Update(new Sample { Honor = Honor, PositiveCount = Good, NegativeCount = Bad, Limit = Limit, Loading = Loading, Hold = Hold, NowMs = Now });
        }
    }
}

static class EngineTests
{
    static int failed, passed;

    static void Is(string what, object actual, object expected)
    {
        if (Equals(actual, expected)) { passed++; return; }
        failed++;
        Console.WriteLine("GAGAL  " + what + ": dapat " + actual + ", harusnya " + expected);
    }

    static int Main()
    {
        FakeGame g;

        g = new FakeGame(50); g.Event(5); g.Frame();
        Is("ditahan sebelum dijawab", g.Honor, 50); Is("bertanya", g.Engine.Asking, true); Is("tampil 2x", g.Engine.CurrentScaled, 10);
        g.Engine.Accept(); g.Run(100);
        Is("baik diterima 2x", g.Honor, 60); Is("tidak bertanya lagi", g.Engine.Asking, false);

        g = new FakeGame(50); g.Event(-10); g.Frame(); g.Engine.Accept(); g.Run(100);
        Is("buruk diterima 0.5x", g.Honor, 45);
        g = new FakeGame(50); g.Event(-5); g.Frame(); g.Engine.Accept();
        Is("buruk -5 dibulatkan ke -3", g.Honor, 47);
        g = new FakeGame(50); g.Event(-1); g.Frame(); g.Engine.Accept();
        Is("buruk -1 tetap -1", g.Honor, 49);

        g = new FakeGame(50); g.Event(5); g.Frame(); g.Engine.Reject(); g.Run(5000);
        Is("baik ditolak", g.Honor, 50);
        g = new FakeGame(50); g.Event(-20); g.Frame(); g.Engine.Reject(); g.Run(5000);
        Is("buruk ditolak", g.Honor, 50);

        g = new FakeGame(50); g.Event(5); g.Frame(); g.Run(2900);
        Is("belum 3 detik", g.Honor, 50); g.Run(200); Is("waktu habis: terima", g.Honor, 60);
        g = new FakeGame(50); g.Settings.AcceptOnTimeout = false; g.Event(5); g.Run(3200);
        Is("waktu habis: tolak", g.Honor, 50); Is("selesai", g.Engine.Asking, false);

        g = new FakeGame(0); g.Event(5); g.Frame(); g.Event(-10); g.Frame(); g.Event(1); g.Frame();
        Is("dua lagi menunggu", g.Engine.Waiting, 2); Is("semua ditahan", g.Honor, 0);
        g.Engine.Accept(); g.Frame(); g.Engine.Reject(); g.Frame(); g.Engine.Accept(); g.Frame();
        Is("antre dijawab satu-satu", g.Honor, 12);

        g = new FakeGame(0); g.Event(5); g.Frame(); g.Run(2500); g.Event(5); g.Frame(); g.Engine.Accept(); g.Run(2500);
        Is("antrean dapat 3 detik penuh", g.Honor, 10); g.Run(700); Is("lalu habis", g.Honor, 20);

        g = new FakeGame(0); for (int i = 0; i < 12; i++) { g.Event(-2); g.Frame(); }
        g.Run(3100 * 5); Is("antrean penuh digabung, tidak hilang", g.Honor, -12); Is("kosong", g.Engine.Asking, false);

        g = new FakeGame(236); g.Event(20); g.Frame(); g.Engine.Accept(); Is("batas 240", g.Honor, 240);
        g = new FakeGame(-236); g.Settings.BadMultiplier = 3; g.Event(-20); g.Frame(); g.Engine.Accept(); Is("batas -240", g.Honor, -240);
        g = new FakeGame(300); g.Limit = 320; g.Frame(); g.Event(15); g.Frame(); g.Engine.Accept(); Is("batas 320", g.Honor, 320);

        g = new FakeGame(10); g.Event(5); g.Frame(); g.Loading = true; g.Run(500);
        g.Honor = 120; g.Good = 90; g.Bad = 3; g.Loading = false; g.Run(4000);
        Is("load save tidak diubah", g.Honor, 120); Is("konfirmasi lama batal", g.Engine.Asking, false);

        g = new FakeGame(100); g.Hold = true; g.Run(500); g.Honor = 80; g.Hold = false; g.Run(4000);
        Is("checkpoint dikembalikan: dibiarkan", g.Honor, 80);
        g = new FakeGame(100); g.Hold = true; g.Event(10); g.Run(6000); Is("jeda: belum disentuh", g.Honor, 110);
        g.Hold = false; g.Frame(); Is("setelah jeda ditanya", g.Engine.Asking, true); g.Engine.Accept(); Is("setelah jeda 2x", g.Honor, 120);
        g = new FakeGame(100); g.Event(5); g.Frame(); g.Hold = true; g.Run(10000); g.Hold = false; g.Run(1000);
        Is("hitung mundur berhenti saat pause", g.Engine.Asking, true);

        g = new FakeGame(0); g.Honor = 200; g.Run(4000); Is("trainer dibiarkan", g.Honor, 200);
        g = new FakeGame(0); g.Honor = 5; g.Frame(); Is("mod lain ditahan", g.Honor, 0); g.Engine.Accept(); Is("mod lain 2x", g.Honor, 10);
        g = new FakeGame(0); g.Settings.HandleOtherMods = false; g.Honor = 5; g.Run(4000); Is("mod lain dimatikan", g.Honor, 5);
        g = new FakeGame(0); for (int i = 0; i < 300; i++) { g.Honor = 7; g.Frame(); }
        Is("mod yang ngotot tidak dilawan terus", g.Honor, 7);

        Is("hash nama", GameHash.Of("adder"), 0xB779A091u); Is("hash tanpa beda huruf", GameHash.Of("HONOR_CURRENT"), GameHash.Of("honor_current"));

        // Every total still adds up over a long random session.
        var random = new Random(7); g = new FakeGame(0); g.Limit = 1000000; int expected = 0;
        int[] sizes = { -40, -20, -10, -5, -2, -1, 1, 2, 5, 10, 20, 40 };
        for (int i = 0; i < 5000; i++)
        {
            int size = sizes[random.Next(sizes.Length)];
            g.Event(size); g.Frame();
            if (random.Next(2) == 0) { g.Engine.Accept(); expected += g.Engine.Scale(size); } else g.Engine.Reject();
            g.Run(16 * random.Next(1, 5));
        }
        Is("5000 kejadian acak", g.Honor, expected);

        Thread.CurrentThread.CurrentCulture = new CultureInfo("id-ID");
        var c = Config.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HonorConfirm.ini"));
        Is("ini tanpa peringatan", string.Join("|", c.Warnings.ToArray()), "");
        Is("ini baik (locale Indonesia)", c.Engine.GoodMultiplier, 2.0); Is("ini buruk", c.Engine.BadMultiplier, 0.5);
        Is("ini 3 detik", c.Engine.ConfirmMs, 3000); Is("ini F5", c.AcceptKey, Keys.F5); Is("ini F6", c.RejectKey, Keys.F6);
        c = new Config(); c.Parse(new[] { "BadMultiplier=0,25", "AcceptKey=5", "GoodMultiplier=abc", "RejectKey=F5" });
        Is("koma diterima", c.Engine.BadMultiplier, 0.25); Is("nilai rusak diabaikan", c.Engine.GoodMultiplier, 2.0);
        Is("tombol kembar dikembalikan", c.RejectKey, Keys.F6);

        Console.WriteLine(passed + " lolos, " + failed + " gagal");
        return failed == 0 ? 0 : 1;
    }
}
