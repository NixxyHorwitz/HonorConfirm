namespace HonorConfirm
{
    /// <summary>
    /// Turns two buttons into an answer once one of them has been held long enough. A button that was already down when
    /// the question appeared doesn't count until it's released, so one long press can't answer two questions.
    /// </summary>
    public sealed class HoldInput
    {
        private readonly int holdMs;
        private int current; // 0 none, 1 accept, 2 reject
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
