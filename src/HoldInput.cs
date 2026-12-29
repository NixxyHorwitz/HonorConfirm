namespace HonorConfirm
{
    /// <summary>
    /// Turns buttons into an answer: either two, where one has to be held, or a single one that accepts when tapped and
    /// rejects when held. A button that was already down when the question appeared doesn't count until it's released, so
    /// one long press can't answer two questions.
    /// </summary>
    public sealed class HoldInput
    {
        /// <summary>Anything longer that still isn't a full hold is no answer: it was probably meant as a hold.</summary>
        public const int TapMs = 250;
        private const int OneButton = 3;

        private readonly int holdMs;
        private int current; // 0 none, 1 accept, 2 reject, OneButton
        private int since;

        public HoldInput(int holdMs) { this.holdMs = holdMs; }

        /// <summary>Both buttons have been up since the last Reset.</summary>
        public bool Armed { get; private set; }
        public bool Holding { get { return current != 0; } }

        public void Reset()
        {
            Armed = false;
            current = 0;
        }

        /// <summary>One button for both answers.</summary>
        public Decision? Update(bool down, int now)
        {
            int held = unchecked(now - since);
            if (!down)
            {
                bool tapped = current == OneButton && held <= TapMs;
                Armed = true;
                current = 0;
                if (!tapped) return null;
                Reset();
                return Decision.Accepted;
            }
            if (!Armed) return null;
            if (current != OneButton)
            {
                current = OneButton;
                since = now;
                return null;
            }
            if (held < holdMs) return null;
            Reset();
            return Decision.Rejected;
        }

        /// <summary>A button for each answer.</summary>
        public Decision? Update(bool accept, bool reject, int now)
        {
            if (!accept && !reject) Armed = true;
            if (!Armed || accept == reject)
            {
                current = 0;
                return null;
            }

            int pressed = accept ? 1 : 2;
            if (pressed != current)
            {
                current = pressed;
                since = now;
            }
            if (unchecked(now - since) < holdMs) return null;
            Reset();
            return accept ? Decision.Accepted : Decision.Rejected;
        }
    }
}
