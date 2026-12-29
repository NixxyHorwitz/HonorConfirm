using System;
using System.Windows.Forms;

namespace HonorConfirm
{
    /// <summary>
    /// A button that can answer. Each belongs to a game input, because RDR2's prompts can only show the icon of an input.
    /// The camera button is the default, for both answers: it's the only controller button that does nothing but change
    /// the view. Every D-pad direction is taken several times over, by the game and by other mods.
    /// </summary>
    public sealed class AnswerButton
    {
        public readonly Keys Key;
        public readonly uint Input;
        public readonly string Label;

        private AnswerButton(Keys key, string input, string label)
        {
            Key = key;
            Input = GameHash.Of(input);
            Label = label;
        }

        /// <summary>V on a keyboard, View on a controller.</summary>
        public static readonly AnswerButton Camera = new AnswerButton(Keys.V, "INPUT_FOCUS_CAM", "V");
        public static readonly AnswerButton Right = new AnswerButton(Keys.Right, "INPUT_FRONTEND_RIGHT", "panah kanan");
        public static readonly AnswerButton Left = new AnswerButton(Keys.Left, "INPUT_FRONTEND_LEFT", "panah kiri");

        private static readonly AnswerButton[] All =
        {
            Camera, Right, Left,
            new AnswerButton(Keys.Up, "INPUT_FRONTEND_UP", "panah atas"),
            new AnswerButton(Keys.Down, "INPUT_FRONTEND_DOWN", "panah bawah"),
            new AnswerButton(Keys.PageUp, "INPUT_CREATOR_LT", "Page Up"),
            new AnswerButton(Keys.PageDown, "INPUT_CREATOR_RT", "Page Down"),
            new AnswerButton(Keys.Enter, "INPUT_FRONTEND_ACCEPT", "Enter"),
            new AnswerButton(Keys.Delete, "INPUT_FRONTEND_DELETE", "Delete"),
        };

        public static AnswerButton Find(string name)
        {
            Keys key;
            int number;
            if (int.TryParse(name, out number) || !Enum.TryParse(name, true, out key)) return null;
            return Array.Find(All, delegate(AnswerButton b) { return b.Key == key; });
        }
    }
}
