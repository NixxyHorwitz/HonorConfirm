using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using RDR2;
using RDR2.Native;

namespace HonorConfirm
{
    /// <summary>Connects HonorEngine to the game: reads and writes honor, draws the question, takes the answer.</summary>
    public unsafe class HonorConfirmScript : Script
    {
        private const string SupportedVersion = "1.0.1491.50";

        // Script globals in 1491.50: Global_40.f_11095.f_35 is honor. Global_40.f_7857 is the list of unlocked features,
        // where bit 6 widens the range from 240 to 320.
        private const int HonorGlobal = 40 + 11095 + 35;
        private const int FeaturesGlobal = 40 + 7857 + 1;
        private const int WideRangeBit = 1 << 6;
        private const int ResultMs = 1800;

        private readonly string folder = AppDomain.CurrentDomain.BaseDirectory;
        private readonly Config config;
        private readonly HonorEngine engine;
        private readonly HashSet<Keys> heldKeys = new HashSet<Keys>();
        private readonly uint honorStat = GameHash.Of("HONOR_CURRENT");
        private readonly uint positiveStat = GameHash.Of("HONOR_POSITIVE_TOTAL");
        private readonly uint negativeStat = GameHash.Of("HONOR_NEGATIVE_TOTAL");

        private bool disabled;
        private string resultText;
        private bool resultGood;
        private int resultUntil;

        public HonorConfirmScript()
        {
            try { File.WriteAllText(LogPath, ""); } catch (Exception) { }

            config = Config.Load(Path.Combine(folder, "HonorConfirm.ini"));
            foreach (string warning in config.Warnings) Log(warning);
            engine = new HonorEngine(config.Engine, WriteHonor, Log);
            engine.Decided += OnDecided;

            string version = GameFileVersion();
            Log("HonorConfirm 1.0, game " + version + ", baik x" + Number(config.Engine.GoodMultiplier) + ", buruk x"
                + Number(config.Engine.BadMultiplier) + ", terima " + config.AcceptKey + ", tolak " + config.RejectKey);
            if (version != SupportedVersion && !config.AllowOtherGameVersion)
            {
                // Honor could live somewhere else in another build, and writing there could damage a save.
                Log("Mod dimatikan: hanya untuk game versi " + SupportedVersion + ".");
                disabled = true;
            }

            Interval = 0;
            Tick += OnTick;
            KeyDown += OnKeyDown;
            KeyUp += OnKeyUp;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (disabled) return;

            var sample = new Sample { NowMs = Environment.TickCount, Loading = Game.IsLoading };
            if (!sample.Loading)
            {
                sample.Honor = Game.GetGlobalPtr(HonorGlobal).GetInt();
                if (sample.Honor < -320 || sample.Honor > 320)
                {
                    Log("Mod dimatikan: nilai honor tidak masuk akal (" + sample.Honor + ").");
                    disabled = true;
                    return;
                }
                sample.Limit = (Game.GetGlobalPtr(FeaturesGlobal).GetInt() & WideRangeBit) != 0 ? 320 : 240;
                sample.PositiveCount = ReadStat(positiveStat);
                sample.NegativeCount = ReadStat(negativeStat);
                sample.Hold = Game.IsPaused || !Game.IsScreenFadedIn || Game.Player.Character.IsDead;
            }

            engine.Update(sample);
            if (sample.Loading || sample.Hold) return;

            if (engine.Asking)
            {
                ReadController();
                if (engine.Asking) DrawQuestion();
            }
            if (!engine.Asking && resultText != null)
            {
                if (unchecked(resultUntil - Environment.TickCount) > 0) DrawResult();
                else resultText = null;
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            // Holding a key repeats it. Only the first press counts, or it would answer the next question too.
            if (!heldKeys.Add(e.KeyCode) || disabled || Game.IsPaused) return;
            if (e.KeyCode == config.AcceptKey) engine.Accept();
            else if (e.KeyCode == config.RejectKey) engine.Reject();
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            heldKeys.Remove(e.KeyCode);
        }

        private void ReadController()
        {
            if (!config.Controller || Game.IsUsingKeyboardAndMouse) return;
            if (Pressed(eInputType.FrontendRight)) engine.Accept();
            else if (Pressed(eInputType.FrontendLeft)) engine.Reject();
        }

        private static bool Pressed(eInputType input)
        {
            return Game.IsControlJustPressed(input) || Game.IsDisabledControlJustPressed(input);
        }

        private void OnDecided(int raw, int applied, Decision decision, bool timedOut)
        {
            resultGood = raw > 0;
            resultText = decision == Decision.Accepted
                ? "Honor " + HonorEngine.Signed(applied) + (timedOut ? " diterima otomatis" : " diterima")
                : "Honor " + HonorEngine.Signed(raw) + (timedOut ? " ditolak otomatis" : " ditolak");
            resultUntil = unchecked(Environment.TickCount + ResultMs);
        }

        // ---- Game data ----

        private void WriteHonor(int value)
        {
            Game.GetGlobalPtr(HonorGlobal).SetInt(value);
            // The game keeps this stat equal to honor.
            ulong* id = stackalloc ulong[2];
            id[0] = honorStat;
            id[1] = 0;
            STATS.STAT_ID_SET_INT(id, value, true);
        }

        private static int ReadStat(uint stat)
        {
            ulong* id = stackalloc ulong[2];
            id[0] = stat;
            id[1] = 0;
            ulong value = 0; // the game writes a full 8-byte slot
            return STATS.STAT_ID_GET_INT(id, (int*)&value) ? (int)value : 0;
        }

        private static string GameFileVersion()
        {
            try { return Process.GetCurrentProcess().MainModule.FileVersionInfo.FileVersion; }
            catch (Exception) { return "?"; }
        }

        // ---- Drawing ----

        private void DrawQuestion()
        {
            const float x = 0.5f, y = 0.80f, width = 0.27f, height = 0.105f, left = x - width / 2 + 0.012f;
            int raw = engine.CurrentRaw;
            bool good = raw > 0;
            double multiplier = good ? config.Engine.GoodMultiplier : config.Engine.BadMultiplier;
            int r, g, b;
            ToneColor(good, out r, out g, out b);

            Box(x, y, width, height, 12, 10, 8, 205);
            Box(x, y - height / 2, width, 0.003f, r, g, b, 255);

            Write((good ? "Honor baik" : "Honor buruk") + (engine.Waiting > 0 ? "   (" + engine.Waiting + " lagi menunggu)" : ""),
                left, y - 0.045f, 0.32f, 215, 205, 185);
            Write(HonorEngine.Signed(raw) + "  x" + Number(multiplier) + "  =  " + HonorEngine.Signed(engine.CurrentScaled),
                left, y - 0.022f, 0.46f, r, g, b);
            Write(Hints(), left, y + 0.014f, 0.32f, 255, 255, 255);

            float bar = (width - 0.024f) * engine.TimeLeft;
            Box(left + bar / 2, y + height / 2 - 0.007f, bar, 0.004f, r, g, b, 230);
        }

        private string Hints()
        {
            if (config.Controller && !Game.IsUsingKeyboardAndMouse) return "[D-pad kanan] Terima     [D-pad kiri] Tolak";
            return "[" + config.AcceptKey + "] Terima     [" + config.RejectKey + "] Tolak";
        }

        private void DrawResult()
        {
            int r, g, b;
            ToneColor(resultGood, out r, out g, out b);
            Box(0.5f, 0.80f, 0.27f, 0.045f, 12, 10, 8, 190);
            Write(resultText, 0.5f - 0.27f / 2 + 0.012f, 0.80f - 0.013f, 0.36f, r, g, b);
        }

        private static void ToneColor(bool good, out int r, out int g, out int b)
        {
            r = good ? 150 : 220;
            g = good ? 200 : 85;
            b = good ? 130 : 70;
        }

        private static void Box(float x, float y, float width, float height, int r, int g, int b, int a)
        {
            GRAPHICS.DRAW_RECT(x, y, width, height, r, g, b, a, false, false);
        }

        // The text natives in the .NET API stopped working in build 1436, so these are the replacements.
        private const ulong VarString = 0xFA925AC00EB830B9;
        private const ulong BgSetTextScale = 0xA1253A3C870B6843;
        private const ulong BgSetTextColor = 0x16FA5CE47F184F1E;
        private const ulong BgDisplayText = 0x16794E044C9EFB58;

        // The game reads text when it renders the frame, after the call has returned, so the memory has to stay valid.
        // There are only a few different texts, so they're simply kept.
        private readonly Dictionary<string, IntPtr> texts = new Dictionary<string, IntPtr>();

        private void Write(string text, float x, float y, float scale, int r, int g, int b)
        {
            // Pass pointers, never ulong: InputArgument has no ulong conversion, so C# would quietly go through float.
            ulong* literal = (ulong*)TextPointer("LITERAL_STRING");
            ulong* content = (ulong*)TextPointer(text);
            ulong* message = (ulong*)Function.Call<ulong>(VarString, 10, literal, content);
            Function.Call(BgSetTextScale, scale, scale);
            Function.Call(BgSetTextColor, r, g, b, 255);
            Function.Call(BgDisplayText, message, x, y);
        }

        private IntPtr TextPointer(string text)
        {
            IntPtr pointer;
            if (texts.TryGetValue(text, out pointer)) return pointer;
            byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
            pointer = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, pointer, bytes.Length);
            texts[text] = pointer;
            return pointer;
        }

        // ---- Misc ----

        private string LogPath { get { return Path.Combine(folder, "HonorConfirm.log"); } }

        private void Log(string message)
        {
            try { File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message + Environment.NewLine); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static string Number(double value) { return value.ToString("0.##", CultureInfo.InvariantCulture); }
    }
}
