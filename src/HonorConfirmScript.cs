using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using RDR2;
using RDR2.Native;

namespace HonorConfirm
{
    /// <summary>Connects HonorEngine to the game: reads and writes honor, shows the question, takes the answer.</summary>
    public unsafe class HonorConfirmScript : Script
    {
        private const string SupportedVersion = "1.0.1491.50";

        // Script globals in 1491.50: Global_40.f_11095.f_35 is honor. Global_40.f_7857 is the list of unlocked features,
        // where bit 6 widens the range from 240 to 320.
        private const int HonorGlobal = 40 + 11095 + 35;
        private const int FeaturesGlobal = 40 + 7857 + 1;
        private const int WideRangeBit = 1 << 6;
        // The game plays its big honor sounds for anything above this.
        private const int BigChange = 20;
        // How long the game's prompts may stay away before the card spells out the buttons itself.
        private const int PromptGraceMs = 400;

        // What the camera button normally does, switched off while it answers a question. INPUT_FOCUS_CAM stays on, because
        // the prompt uses it.
        private static readonly uint[] CameraActions =
        {
            GameHash.Of("INPUT_NEXT_CAMERA"), GameHash.Of("INPUT_CINEMATIC_CAM"), GameHash.Of("INPUT_VEH_DUCK"),
        };
        // The game changes the view on release or after a long hold, so it stays off until a little after the answer.
        private const int CameraOffMs = 300;

        private readonly string folder = AppDomain.CurrentDomain.BaseDirectory;
        private readonly Config config;
        private readonly HonorEngine engine;
        private readonly HoldInput input;
        private readonly HonorCard card = new HonorCard();
        private readonly GameCanvas canvas;
        private readonly GamePrompts prompts;
        private readonly HashSet<Keys> heldKeys = new HashSet<Keys>();
        private readonly uint honorStat = GameHash.Of("HONOR_CURRENT");
        private readonly uint positiveStat = GameHash.Of("HONOR_POSITIVE_TOTAL");
        private readonly uint negativeStat = GameHash.Of("HONOR_NEGATIVE_TOTAL");

        private bool disabled;
        private bool texturesRequested;
        private bool questionShown;
        private bool hintLogged;
        private int promptsSeenAt;
        private bool cameraOff;
        private int cameraUsedAt;

        public HonorConfirmScript()
        {
            try { File.WriteAllText(LogPath, ""); } catch (Exception) { }

            config = Config.Load(Path.Combine(folder, "HonorConfirm.ini"));
            foreach (string warning in config.Warnings) Log(warning);
            engine = new HonorEngine(config.Engine, WriteHonor, Log);
            engine.Decided += OnDecided;
            input = new HoldInput(config.HoldMs);
            var text = new GameText();
            canvas = new GameCanvas(text, config.GameFonts);
            prompts = new GamePrompts(text, config.HoldMs);

            string version = GameFileVersion();
            Log("HonorConfirm 2.0 beta 2, game " + version + ", baik x" + Number(config.Engine.GoodMultiplier) + ", buruk x"
                + Number(config.Engine.BadMultiplier) + ", " + Number(config.Engine.ConfirmMs / 1000.0) + " detik, terima "
                + config.AcceptButton.Label + ", tolak " + config.RejectButton.Label
                + (config.AcceptButton == config.RejectButton ? " (ketuk/tahan)" : ""));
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
            Aborted += OnAborted;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (disabled) return;

            int now = Environment.TickCount;
            var sample = new Sample { NowMs = now, Loading = Game.IsLoading };
            if (!sample.Loading)
            {
                sample.Honor = Game.GetGlobalPtr(HonorGlobal).GetInt();
                if (sample.Honor < -320 || sample.Honor > 320)
                {
                    Log("Mod dimatikan: nilai honor tidak masuk akal (" + sample.Honor + ").");
                    disabled = true;
                    prompts.Remove();
                    return;
                }
                sample.Limit = (Game.GetGlobalPtr(FeaturesGlobal).GetInt() & WideRangeBit) != 0 ? 320 : 240;
                sample.PositiveCount = ReadStat(positiveStat);
                sample.NegativeCount = ReadStat(negativeStat);
                sample.Hold = Game.IsPaused || !Game.IsScreenFadedIn || Game.Player.Character.IsDead;
            }

            engine.CountdownPaused = input.Holding;
            engine.Update(sample);

            if (sample.Loading) card.Hide();
            if (sample.Loading || sample.Hold)
            {
                prompts.Remove();
                input.Reset();
                if (!engine.Asking) questionShown = false;
                return;
            }

            RequestTextures();
            KeepCameraOff(now);
            if (engine.Asking)
            {
                if (!questionShown) StartQuestion(now);
                TakeAnswer(now);
            }
            // An answer can leave another question waiting, which starts in the next frame.
            if (!engine.Asking)
            {
                questionShown = false;
                prompts.Remove();
            }
            card.Draw(canvas, now, engine.TimeLeft, engine.Waiting, questionShown ? Hint(now) : null);
        }

        private void StartQuestion(int now)
        {
            int raw = engine.CurrentRaw;
            card.Ask(raw, engine.CurrentScaled, raw > 0 ? config.Engine.GoodMultiplier : config.Engine.BadMultiplier,
                engine.Honor, engine.HonorIfAccepted, now);
            questionShown = true;
            promptsSeenAt = now;
            input.Reset();
            Play("show_info", "Study_Sounds");
        }

        private void TakeAnswer(int now)
        {
            bool controllerInUse = !Game.IsUsingKeyboardAndMouse;
            if (controllerInUse && !config.Controller)
            {
                prompts.Remove();
                input.Reset();
                return;
            }
            // A controller always uses the camera button. The other inputs mean something else there: Page Up is a trigger.
            AnswerButton accept = controllerInUse ? AnswerButton.Camera : config.AcceptButton;
            AnswerButton reject = controllerInUse ? AnswerButton.Camera : config.RejectButton;
            if (accept == AnswerButton.Camera || reject == AnswerButton.Camera)
            {
                cameraOff = true;
                cameraUsedAt = now;
                KeepCameraOff(now);
            }

            Decision? answer = accept == reject ? input.Update(IsDown(accept), now) : input.Update(IsDown(accept), IsDown(reject), now);
            // The game's ring and our own clock run side by side. Whichever is done first counts, so an answer
            // still works if the game isn't showing its prompts.
            if (answer == null && input.Armed)
            {
                if (prompts.AcceptCompleted) answer = Decision.Accepted;
                else if (prompts.RejectCompleted) answer = Decision.Rejected;
            }
            if (answer == null)
            {
                prompts.Show(accept, reject, input.Armed);
                return;
            }
            input.Reset();
            prompts.Show(accept, reject, false);
            if (answer == Decision.Accepted) engine.Accept(); else engine.Reject();
        }

        private void KeepCameraOff(int now)
        {
            if (!cameraOff) return;
            if (IsDown(AnswerButton.Camera)) cameraUsedAt = now;
            cameraOff = unchecked(now - cameraUsedAt) < CameraOffMs;
            if (cameraOff) foreach (uint action in CameraActions) PAD.DISABLE_CONTROL_ACTION(0, action, false);
        }

        private bool IsDown(AnswerButton button)
        {
            // Alt-tabbing away swallows the key-up, so check that the key really still is down.
            if (heldKeys.Contains(button.Key) && GetAsyncKeyState(button.Key) >= 0) heldKeys.Remove(button.Key);
            return heldKeys.Contains(button.Key) || PAD.IS_CONTROL_PRESSED(0, button.Input) || PAD.IS_DISABLED_CONTROL_PRESSED(0, button.Input);
        }

        private string Hint(int now)
        {
            if (prompts.Active) promptsSeenAt = now;
            if (unchecked(now - promptsSeenAt) < PromptGraceMs) return null;
            if (!hintLogged) Log("Prompt tombol dari game tidak tampil, memakai petunjuk di kartu.");
            hintLogged = true;
            if (!Game.IsUsingKeyboardAndMouse) return config.Controller ? "Ketuk View: terima     Tahan View: tolak" : null;
            return (config.AcceptButton == config.RejectButton ? "Ketuk " : "Tahan ") + config.AcceptButton.Label + ": terima     Tahan "
                + config.RejectButton.Label + ": tolak";
        }

        private void OnDecided(int raw, int applied, Decision decision, bool timedOut)
        {
            bool accepted = decision == Decision.Accepted;
            card.Answer(accepted, applied, Environment.TickCount);
            questionShown = false;
            input.Reset();
            if (!accepted) Play("BACK", "HUD_SHOP_SOUNDSET");
            else Play((raw > 0 ? "Honor_Increase_" : "Honor_Decrease_") + (Math.Abs(applied) > BigChange ? "Big" : "Small"), "Honor_Display_Sounds");
        }

        private void Play(string sound, string soundset)
        {
            if (config.Sounds) AUDIO.PLAY_SOUND_FRONTEND(sound, soundset, true, 0);
        }

        private void RequestTextures()
        {
            if (texturesRequested) return;
            texturesRequested = true;
            foreach (string dict in GameCanvas.Request(HonorCard.TextureDicts)) Log("Tekstur " + dict + " tidak ada di game ini.");
        }

        private void OnKeyDown(object sender, KeyEventArgs e) { heldKeys.Add(e.KeyCode); }
        private void OnKeyUp(object sender, KeyEventArgs e) { heldKeys.Remove(e.KeyCode); }

        private void OnAborted(object sender, EventArgs e)
        {
            // Prompts belong to the game, so a reload (Insert) would leave them on screen.
            try { prompts.Remove(); } catch (Exception) { }
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(Keys key);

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
