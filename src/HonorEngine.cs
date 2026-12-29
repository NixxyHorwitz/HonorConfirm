using System;
using System.Collections.Generic;

namespace HonorConfirm
{
    public enum Decision { Accepted, Rejected }

    /// <summary>What the game looked like this frame.</summary>
    public struct Sample
    {
        public int Honor;          // current honor value
        public int PositiveCount;  // the game's own count of good honor events
        public int NegativeCount;  // the game's own count of bad honor events
        public int Limit;          // 240, or 320 once the story widens the range
        public bool Loading;       // loading screen up, or no player: forget everything
        public bool Hold;          // paused / faded out / dead: decide nothing yet
        public int NowMs;          // real time, so Dead Eye doesn't stretch the countdown
    }

    public sealed class EngineSettings
    {
        public double GoodMultiplier = 2.0;
        public double BadMultiplier = 0.5;
        public int ConfirmMs = 5000;
        public bool AcceptOnTimeout = true;
        public bool HandleOtherMods = true;
    }

    /// <summary>
    /// Takes each honor change back as soon as the game makes it, and asks before giving it out again (multiplied).
    /// Knows nothing about RDR2, so it can be tested outside the game.
    /// </summary>
    public sealed class HonorEngine
    {
        // A genuine check covers a frame, or a fade at most. More events than this means a different save.
        private const int MaxEventsPerCheck = 10;
        // Honor written directly by another mod. Anything bigger is a trainer setting a value, so it's left alone.
        private const int MaxOtherModChange = 40;
        // Another mod that keeps restoring its own value would fight us forever; stop after this many in the window.
        private const int OtherModBurst = 8;
        private const int OtherModWindowMs = 5000;
        private const int MaxQueue = 5;
        // No frames for this long means the game was loading or stalled.
        private const int GapMs = 5000;

        private readonly EngineSettings settings;
        private readonly Action<int> writeHonor;
        private readonly Action<string> log;
        private readonly List<int> queue = new List<int>();
        private readonly Queue<int> otherModTimes = new Queue<int>();

        private bool hasBaseline;
        private bool wasHeld;
        private bool otherModsBlocked;
        private int honor;
        private int positive;
        private int negative;
        private int limit = 240;
        private int lastNow;
        private int elapsed;

        public event Action<int, int, Decision, bool> Decided; // raw, applied, decision, by timeout

        public HonorEngine(EngineSettings settings, Action<int> writeHonor, Action<string> log)
        {
            this.settings = settings;
            this.writeHonor = writeHonor;
            this.log = log;
        }

        public bool Asking { get { return queue.Count > 0; } }
        public int Waiting { get { return Math.Max(0, queue.Count - 1); } }
        public int CurrentRaw { get { return queue.Count > 0 ? queue[0] : 0; } }
        public int CurrentScaled { get { return Scale(CurrentRaw); } }
        public int Honor { get { return honor; } }
        /// <summary>What honor becomes if the current question is accepted.</summary>
        public int HonorIfAccepted { get { return Target(CurrentRaw); } }
        /// <summary>Set while a button is being held, so time can't run out halfway through an answer.</summary>
        public bool CountdownPaused { get; set; }
        public float TimeLeft
        {
            get { return Math.Max(0f, 1f - (float)elapsed / Math.Max(1, settings.ConfirmMs)); }
        }

        /// <summary>Rounds away from zero, like the game does, so a change never disappears.</summary>
        public int Scale(int raw)
        {
            double value = raw * (raw > 0 ? settings.GoodMultiplier : settings.BadMultiplier);
            // The tiny nudge keeps e.g. 10 * 1.1 = 11.000000000000002 from becoming 12.
            return (int)(value >= 0 ? Math.Ceiling(value - 1e-9) : Math.Floor(value + 1e-9));
        }

        public void Update(Sample s)
        {
            int passed = hasBaseline ? unchecked(s.NowMs - lastNow) : 0;
            lastNow = s.NowMs;

            if (s.Loading || passed > GapMs)
            {
                if (hasBaseline) log("Loading: honor dibaca ulang, " + queue.Count + " konfirmasi dibatalkan.");
                hasBaseline = false;
                wasHeld = false;
                queue.Clear();
                elapsed = 0;
                if (s.Loading) return;
            }

            if (!hasBaseline)
            {
                TakeBaseline(s);
                log("Honor awal: " + honor);
                return;
            }

            if (s.Hold)
            {
                wasHeld = true;
                return;
            }

            limit = s.Limit;
            bool wasAsking = Asking;
            CheckForChange(s);
            wasHeld = false;

            if (wasAsking)
            {
                if (!CountdownPaused) elapsed += Math.Max(0, passed);
                if (elapsed >= settings.ConfirmMs)
                    Decide(settings.AcceptOnTimeout ? Decision.Accepted : Decision.Rejected, true);
            }
        }

        public void Accept() { if (Asking) Decide(Decision.Accepted, false); }
        public void Reject() { if (Asking) Decide(Decision.Rejected, false); }

        private void TakeBaseline(Sample s)
        {
            honor = s.Honor;
            positive = s.PositiveCount;
            negative = s.NegativeCount;
            limit = s.Limit;
            hasBaseline = true;
        }

        private void CheckForChange(Sample s)
        {
            int delta = s.Honor - honor;
            int newGood = s.PositiveCount - positive;
            int newBad = s.NegativeCount - negative;
            positive = s.PositiveCount;
            negative = s.NegativeCount;
            if (delta == 0) return;

            bool fromGame = newGood >= 0 && newBad >= 0 && newGood + newBad <= MaxEventsPerCheck
                            && (delta > 0 ? newGood > 0 : newBad > 0);

            if (!fromGame && !IsOtherModChange(delta, s.NowMs))
            {
                log("Honor diubah dari luar (" + honor + " -> " + s.Honor + "), dibiarkan.");
                honor = s.Honor;
                return;
            }

            writeHonor(honor); // take it back until the player has answered
            Enqueue(delta);
            log("Honor " + Signed(delta) + (fromGame ? "" : " (mod lain)") + " ditahan, menunggu konfirmasi.");
        }

        private bool IsOtherModChange(int delta, int now)
        {
            // Straight after a fade it's more likely a checkpoint being restored.
            if (!settings.HandleOtherMods || otherModsBlocked || wasHeld || Math.Abs(delta) > MaxOtherModChange)
                return false;

            otherModTimes.Enqueue(now);
            while (unchecked(now - otherModTimes.Peek()) > OtherModWindowMs) otherModTimes.Dequeue();
            if (otherModTimes.Count <= OtherModBurst) return true;

            otherModsBlocked = true;
            log("Mod lain terus menulis honor. Honor dari mod lain tidak lagi ditahan sampai game dibuka ulang.");
            return false;
        }

        private void Enqueue(int delta)
        {
            if (queue.Count >= MaxQueue)
            {
                // Too many to ask one by one: add it to the last one waiting that goes the same way.
                for (int i = queue.Count - 1; i >= 1; i--)
                {
                    if (Math.Sign(queue[i]) != Math.Sign(delta)) continue;
                    queue[i] += delta;
                    return;
                }
            }
            queue.Add(delta);
            if (queue.Count == 1) elapsed = 0;
        }

        private int Target(int raw)
        {
            int target = honor + Scale(raw);
            // Never past the game's limit, but don't pull honor back if it's already beyond it.
            return raw > 0 ? Math.Min(target, Math.Max(limit, honor)) : Math.Max(target, Math.Min(-limit, honor));
        }

        private void Decide(Decision decision, bool timedOut)
        {
            int raw = queue[0];
            queue.RemoveAt(0);
            elapsed = 0;

            int applied = 0;
            if (decision == Decision.Accepted)
            {
                int target = Target(raw);
                applied = target - honor;
                honor = target;
                writeHonor(honor);
            }

            log("Honor " + Signed(raw) + (decision == Decision.Accepted ? " diterima jadi " + Signed(applied) : " ditolak")
                + (timedOut ? " (waktu habis)" : "") + ". Total: " + honor);
            if (Decided != null) Decided(raw, applied, decision, timedOut);
        }

        public static string Signed(int value) { return value > 0 ? "+" + value : value.ToString(); }
    }
}
