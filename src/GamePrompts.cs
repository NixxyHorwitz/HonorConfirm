using RDR2.Native;

namespace HonorConfirm
{
    /// <summary>
    /// The accept and reject buttons, as RDR2's own prompts: same icon, same filling ring, bottom right. One button for both
    /// answers gets a single prompt, because two on the same input could push each other away.
    /// </summary>
    public unsafe sealed class GamePrompts
    {
        private const int NoGroupRequired = 18; // the attribute the game sets on its own prompts
        private const int HighPriority = 2;

        private readonly GameText text;
        private readonly int holdMs;
        private AnswerButton accept, reject;
        private int acceptPrompt, rejectPrompt; // the same one when there's a single button
        private bool exist, enabled;

        public GamePrompts(GameText text, int holdMs)
        {
            this.text = text;
            this.holdMs = holdMs;
        }

        /// <summary>Whether the game is really showing them. It can hold prompts back, e.g. during some scenes.</summary>
        public bool Active { get { return exist && HUD._UI_PROMPT_IS_ACTIVE(acceptPrompt) && HUD._UI_PROMPT_IS_ACTIVE(rejectPrompt); } }
        public bool AcceptCompleted { get { return enabled && acceptPrompt != rejectPrompt && HUD._UI_PROMPT_HAS_HOLD_MODE_COMPLETED(acceptPrompt); } }
        public bool RejectCompleted { get { return enabled && HUD._UI_PROMPT_HAS_HOLD_MODE_COMPLETED(rejectPrompt); } }

        /// <summary>Shows the prompts. Disabled ones are greyed out and start over once enabled.</summary>
        public void Show(AnswerButton acceptWith, AnswerButton rejectWith, bool enable)
        {
            if (acceptWith != accept || rejectWith != reject) Remove(); // switched between keyboard and controller
            if (!exist)
            {
                accept = acceptWith;
                reject = rejectWith;
                rejectPrompt = Create(reject, accept == reject ? "Ketuk: terima / Tahan: tolak" : "Tolak");
                acceptPrompt = accept == reject ? rejectPrompt : Create(accept, "Terima");
                exist = true;
                enabled = !enable;
            }
            if (enabled == enable) return;
            enabled = enable;
            foreach (int prompt in All)
            {
                if (enable) HUD._UI_PROMPT_RESTART_MODES(prompt);
                HUD._UI_PROMPT_SET_ENABLED(prompt, enable);
            }
        }

        public void Remove()
        {
            if (!exist) return;
            exist = false;
            enabled = false;
            foreach (int prompt in All)
                if (HUD._UI_PROMPT_IS_VALID(prompt)) HUD._UI_PROMPT_DELETE(prompt);
        }

        private int[] All { get { return acceptPrompt == rejectPrompt ? new[] { rejectPrompt } : new[] { acceptPrompt, rejectPrompt }; } }

        private int Create(AnswerButton button, string label)
        {
            const ulong setText = 0x5DD02A8318420DD7;
            int prompt = HUD._UI_PROMPT_REGISTER_BEGIN();
            HUD._UI_PROMPT_SET_CONTROL_ACTION(prompt, button.Input);
            Function.Call(setText, prompt, text.Literal(label));
            HUD._UI_PROMPT_SET_PRIORITY(prompt, HighPriority);
            HUD._UI_PROMPT_SET_TRANSPORT_MODE(prompt, 0); // on foot, mounted, driving
            HUD._UI_PROMPT_SET_ATTRIBUTE(prompt, NoGroupRequired, true);
            HUD._UI_PROMPT_SET_HOLD_MODE(prompt, holdMs);
            HUD._UI_PROMPT_REGISTER_END(prompt);
            HUD._UI_PROMPT_SET_VISIBLE(prompt, true);
            return prompt;
        }
    }
}
