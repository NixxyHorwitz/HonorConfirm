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

class CountingCanvas : ICanvas
{
    public int Sprites, Bad; public string Texts = "";
    public void Sprite(string dict, string name, float x, float y, float w, float h, float heading, int r, int g, int b, int a)
    {
        Sprites++; Check(x, y, a);
        if (w < 0 || h < 0 || Array.IndexOf(HonorCard.TextureDicts, dict) < 0) Bad++;
    }
    public void Text(string text, string font, float x, float y, float scale, int r, int g, int b, int a) { Texts += text + "|"; Check(x, y, a); }
    void Check(float x, float y, int a) { if (float.IsNaN(x) || Math.Abs(x) > 400 || y < 700 || y > 1000 || a < 0 || a > 255) Bad++; }
}

static class EngineTests
{
    static CountingCanvas Drawn(HonorCard card, int now)
    {
        var canvas = new CountingCanvas(); card.Draw(canvas, now, 0.5f, 0, null); return canvas;
    }

    static void TestCard()
    {
        var card = new HonorCard(); int bad = 0, t = int.MaxValue - 1000;
        Is("kartu kosong tidak menggambar", Drawn(card, t).Sprites, 0);
        card.Ask(-5, -3, 0.5, -400, -403, t);
        for (int i = 0; i < 3000; i += 16) bad += Drawn(card, unchecked(t + i)).Bad;
        Is("teks tanya", Drawn(card, unchecked(t + 500)).Texts.StartsWith("Terima honor -3?|"), true);
        card.Answer(true, -3, unchecked(t + 3000));
        for (int i = 3000; i < 6000; i += 16) bad += Drawn(card, unchecked(t + i)).Bad;
        Is("nilai gambar selalu wajar", bad, 0); Is("hasil hilang sendiri", card.Visible, false);
    }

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

        g = new FakeGame(50); g.Event(5); g.Frame(); g.Engine.Reject(); g.Run(6000);
        Is("baik ditolak", g.Honor, 50);
        g = new FakeGame(50); g.Event(-20); g.Frame(); g.Engine.Reject(); g.Run(6000);
        Is("buruk ditolak", g.Honor, 50);

        g = new FakeGame(50); g.Event(5); g.Frame(); g.Run(4900);
        Is("belum 5 detik", g.Honor, 50); g.Run(200); Is("waktu habis: terima", g.Honor, 60);
        g = new FakeGame(50); g.Settings.AcceptOnTimeout = false; g.Event(5); g.Run(5200);
        Is("waktu habis: tolak", g.Honor, 50); Is("selesai", g.Engine.Asking, false);

        g = new FakeGame(0); g.Event(5); g.Frame(); g.Event(-10); g.Frame(); g.Event(1); g.Frame();
        Is("dua lagi menunggu", g.Engine.Waiting, 2); Is("semua ditahan", g.Honor, 0);
        g.Engine.Accept(); g.Frame(); g.Engine.Reject(); g.Frame(); g.Engine.Accept(); g.Frame();
        Is("antre dijawab satu-satu", g.Honor, 12);

        g = new FakeGame(0); g.Event(5); g.Frame(); g.Run(4500); g.Event(5); g.Frame(); g.Engine.Accept(); g.Run(4500);
        Is("antrean dapat 5 detik penuh", g.Honor, 10); g.Run(700); Is("lalu habis", g.Honor, 20);

        g = new FakeGame(0); for (int i = 0; i < 12; i++) { g.Event(-2); g.Frame(); }
        g.Run(5100 * 5); Is("antrean penuh digabung, tidak hilang", g.Honor, -12); Is("kosong", g.Engine.Asking, false);

        g = new FakeGame(236); g.Event(20); g.Frame(); g.Engine.Accept(); Is("batas 240", g.Honor, 240);
        g = new FakeGame(-236); g.Settings.BadMultiplier = 3; g.Event(-20); g.Frame(); g.Engine.Accept(); Is("batas -240", g.Honor, -240);
        g = new FakeGame(300); g.Limit = 320; g.Frame(); g.Event(15); g.Frame(); g.Engine.Accept(); Is("batas 320", g.Honor, 320);

        g = new FakeGame(10); g.Event(5); g.Frame(); g.Loading = true; g.Run(500);
        g.Honor = 120; g.Good = 90; g.Bad = 3; g.Loading = false; g.Run(6000);
        Is("load save tidak diubah", g.Honor, 120); Is("konfirmasi lama batal", g.Engine.Asking, false);

        g = new FakeGame(100); g.Hold = true; g.Run(500); g.Honor = 80; g.Hold = false; g.Run(6000);
        Is("checkpoint dikembalikan: dibiarkan", g.Honor, 80);
        g = new FakeGame(100); g.Hold = true; g.Event(10); g.Run(6000); Is("jeda: belum disentuh", g.Honor, 110);
        g.Hold = false; g.Frame(); Is("setelah jeda ditanya", g.Engine.Asking, true); g.Engine.Accept(); Is("setelah jeda 2x", g.Honor, 120);
        g = new FakeGame(100); g.Event(5); g.Frame(); g.Hold = true; g.Run(10000); g.Hold = false; g.Run(1000);
        Is("hitung mundur berhenti saat pause", g.Engine.Asking, true);

        g = new FakeGame(0); g.Honor = 200; g.Run(6000); Is("trainer dibiarkan", g.Honor, 200);
        g = new FakeGame(0); g.Honor = 5; g.Frame(); Is("mod lain ditahan", g.Honor, 0); g.Engine.Accept(); Is("mod lain 2x", g.Honor, 10);
        g = new FakeGame(0); g.Settings.HandleOtherMods = false; g.Honor = 5; g.Run(6000); Is("mod lain dimatikan", g.Honor, 5);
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
        Is("ini 5 detik", c.Engine.ConfirmMs, 5000); Is("ini terima", c.AcceptButton, AnswerButton.Camera); Is("ini tolak", c.RejectButton, AnswerButton.Camera);
        Is("ini tahan", c.HoldMs, 400); Is("ini suara", c.Sounds, true); Is("ini font", c.GameFonts, true);
        c = new Config(); c.Parse(new[] { "BadMultiplier=0,25", "AcceptKey=5", "GoodMultiplier=abc", "RejectKey=Right" });
        Is("koma diterima", c.Engine.BadMultiplier, 0.25); Is("nilai rusak diabaikan", c.Engine.GoodMultiplier, 2.0);
        Is("tombol beda tetap bisa", c.RejectButton, AnswerButton.Right);
        c = new Config(); c.Parse(new[] { "AcceptKey=F5", "RejectKey=F6" });
        Is("ini v1 (F5/F6) ditolak dengan peringatan", c.Warnings.Count, 2); Is("lalu pakai tombol kamera", c.AcceptButton, AnswerButton.Camera);
        c = new Config(); c.Parse(new[] { "HoldSeconds=0.1" }); Is("ketuk selesai sebelum tahan", c.HoldMs > HoldInput.TapMs, true);
        Is("input kamera", AnswerButton.Find("V").Input, 0xE72B43F4u);
        c = new Config(); c.Parse(new[] { "AcceptKey=pagedown", "RejectKey=PageUp" });
        Is("tombol lain", c.AcceptButton.Input, 0x3C3DD371u); Is("Page Up", c.RejectButton.Input, 0x446258B6u);
        Is("input panah kanan", AnswerButton.Right.Input, 0xDEB34313u); Is("input panah kiri", AnswerButton.Left.Input, 0xA65EBAB4u);
        Is("input Enter", AnswerButton.Find("Enter").Input, 0xC7B5340Au); Is("input Delete", AnswerButton.Find("delete").Input, 0x4AF4D473u);
        Is("input atas", AnswerButton.Find("Up").Input, 0x6319DB71u); Is("input bawah", AnswerButton.Find("Down").Input, 0x05CA7C52u);

        // Holding: starts only after a release, needs the full time, and pauses the countdown.
        int t0 = int.MaxValue - 100; var h = new HoldInput(400); h.Reset();
        Is("sudah ditahan sejak awal", h.Update(true, false, t0), null); Is("tetap tidak dihitung", h.Update(true, false, unchecked(t0 + 900)), null);
        h.Update(false, false, unchecked(t0 + 1000)); Is("siap setelah dilepas", h.Armed, true);
        Is("mulai tahan", h.Update(true, false, unchecked(t0 + 1010)), null); Is("sedang menahan", h.Holding, true);
        Is("belum cukup", h.Update(true, false, unchecked(t0 + 1400)), null); Is("cukup: terima", h.Update(true, false, unchecked(t0 + 1410)), Decision.Accepted);
        Is("tahan terus tidak menjawab lagi", h.Update(true, false, unchecked(t0 + 3000)), null);
        h.Update(false, false, 0); h.Update(true, false, 10); h.Update(false, true, 300);
        Is("ganti tombol mulai dari nol", h.Update(false, true, 500), null); Is("tolak", h.Update(false, true, 700), Decision.Rejected);
        h.Update(false, false, 800); h.Update(true, true, 900); Is("dua-duanya tidak menjawab", h.Update(true, true, 2000), null); Is("bukan menahan", h.Holding, false);

        // One button: a tap accepts on release, a hold rejects, anything between is no answer.
        h.Reset(); Is("satu tombol: sudah ditekan sejak awal", h.Update(true, t0), null); Is("dilepas bukan ketukan", h.Update(false, unchecked(t0 + 50)), null);
        h.Update(true, unchecked(t0 + 100)); Is("ditahan: hitungan berhenti", h.Holding, true);
        Is("ketuk: terima", h.Update(false, unchecked(t0 + 200)), Decision.Accepted); Is("sekali saja", h.Update(false, unchecked(t0 + 216)), null);
        h.Update(true, 1000); Is("ragu-ragu", h.Update(true, 1390), null); Is("dilepas sebelum penuh: tidak menjawab", h.Update(false, 1395), null);
        h.Update(true, 2000); Is("tahan: tolak", h.Update(true, 2400), Decision.Rejected);
        Is("masih ditahan: pertanyaan berikutnya aman", h.Update(true, 9000), null); Is("dilepas: bukan terima", h.Update(false, 9010), null);

        g = new FakeGame(0); g.Event(5); g.Frame(); g.Run(4900); g.Engine.CountdownPaused = true; g.Run(3000);
        Is("waktu berhenti selama tombol ditahan", g.Honor, 0); g.Engine.CountdownPaused = false; g.Run(300); Is("lalu lanjut", g.Honor, 10);
        g = new FakeGame(236); g.Event(-4); g.Frame(); Is("pratinjau meter", g.Engine.HonorIfAccepted, 234); Is("honor sekarang", g.Engine.Honor, 236);
        g = new FakeGame(236); g.Limit = 240; g.Event(4); g.Frame(); Is("pratinjau berhenti di batas", g.Engine.HonorIfAccepted, 240);
        TestCard();

        Console.WriteLine(passed + " lolos, " + failed + " gagal");
        return failed == 0 ? 0 : 1;
    }
}
