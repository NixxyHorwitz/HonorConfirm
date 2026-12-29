using System;
using System.Globalization;

namespace HonorConfirm
{
    /// <summary>Draws in pixels of a 1080-high screen. X is measured from the middle, so any aspect ratio works.</summary>
    public interface ICanvas
    {
        void Sprite(string dict, string name, float x, float y, float width, float height, float heading, int r, int g, int b, int a);
        void Text(string text, string font, float x, float y, float scale, int r, int g, int b, int a);
    }

    /// <summary>
    /// The question on screen, built from the textures and fonts of RDR2's own honor meter. Only layout and animation,
    /// so it can be previewed outside the game.
    /// </summary>
    public sealed class HonorCard
    {
        public static readonly string[] TextureDicts = { "honor_display", "feeds", "generic_textures", "menu_textures" };
        public const string TitleFont = "$title";
        public const string BodyFont = "$body";

        private const float CenterY = 838;
        private const float MeterHalf = 212;
        private const float MeterY = 878;
        private const int MeterRange = 320;
        private const int FadeInMs = 180, FadeOutMs = 300, SlideMs = 650, ResultMs = 1900;

        private bool visible, answered, good, accepted;
        private int raw, scaled, before, after, shownAt, answeredAt;
        private double multiplier;

        public bool Visible { get { return visible; } }

        public void Ask(int raw, int scaled, double multiplier, int honor, int honorAfter, int now)
        {
            // Following straight on from another question: no new fade, it would only flicker.
            if (!visible) shownAt = now;
            visible = true;
            answered = false;
            good = raw > 0;
            this.raw = raw;
            this.scaled = scaled;
            this.multiplier = multiplier;
            before = honor;
            after = honorAfter;
        }

        public void Answer(bool accepted, int applied, int now)
        {
            if (!visible) return;
            answered = true;
            this.accepted = accepted;
            answeredAt = now;
            scaled = applied;
            after = before + applied;
        }

        public void Hide() { visible = false; }

        public void Draw(ICanvas canvas, int now, float timeLeft, int waiting, string hint)
        {
            if (!visible) return;
            float fade = Clamp(unchecked(now - shownAt) / (float)FadeInMs);
            int sinceAnswer = unchecked(now - answeredAt);
            if (answered)
            {
                if (sinceAnswer >= ResultMs) { visible = false; return; }
                fade = Math.Min(fade, Clamp((ResultMs - sinceAnswer) / (float)FadeOutMs));
            }

            // Brush stroke behind everything, as in the game's own notifications.
            canvas.Sprite("feeds", "toast_bg", 0, CenterY, 640, 192, 0, 0, 0, 0, Alpha(222, fade));

            DrawFace(canvas, fade);
            DrawTexts(canvas, waiting, fade);
            DrawMeter(canvas, now, sinceAnswer, fade);

            if (!answered)
            {
                // Runs out evenly from both ends.
                canvas.Sprite("menu_textures", "divider_line", 0, 907, 2 * MeterHalf * Clamp(timeLeft), 4, 0, 235, 230, 218, Alpha(230, fade));
                if (hint != null) canvas.Text(hint, BodyFont, -MeterHalf, 938, 0.32f, 235, 230, 218, Alpha(255, fade));
            }
        }

        private void DrawFace(ICanvas canvas, float fade)
        {
            const float x = -205, y = 807;
            bool dim = answered && !accepted;
            if (good) canvas.Sprite("honor_display", "honor_background", x, y, 74, 74, 0, 235, 230, 218, Alpha(dim ? 110 : 255, fade));
            else canvas.Sprite("honor_display", "honor_background", x, y, 74, 74, 0, 176, 18, 18, Alpha(dim ? 110 : 255, fade));
            canvas.Sprite("honor_display", good ? "honor_good" : "honor_bad", x, y, 70, 70, 0, good ? 12 : 245, good ? 12 : 240, good ? 12 : 228, Alpha(255, fade));
        }

        private void DrawTexts(ICanvas canvas, int waiting, float fade)
        {
            const float x = -152;
            string title, detail;
            if (!answered)
            {
                title = "Terima honor " + HonorEngine.Signed(scaled) + "?";
                detail = "Nilai asli " + HonorEngine.Signed(raw) + ", dikali " + multiplier.ToString("0.##", CultureInfo.InvariantCulture)
                         + (waiting > 0 ? "   -   " + waiting + " lagi menunggu" : "");
            }
            else if (accepted)
            {
                title = "Honor " + HonorEngine.Signed(scaled);
                detail = "Diterima";
            }
            else
            {
                title = "Honor ditolak";
                detail = "Tidak ada yang berubah";
            }

            bool red = !good && !(answered && !accepted);
            canvas.Text(title, TitleFont, x, 774, 0.62f, red ? 224 : 255, red ? 44 : 255, red ? 38 : 255, Alpha(255, fade));
            canvas.Text(detail, BodyFont, x, 819, 0.34f, 200, 194, 180, Alpha(255, fade));
        }

        private void DrawMeter(ICanvas canvas, int now, int sinceAnswer, float fade)
        {
            // The game stores half of the bar: faint in the middle, solid at the end. The other half is the same, turned around.
            canvas.Sprite("honor_display", "honor_bar_grad_half", -MeterHalf / 2, MeterY, MeterHalf, 9, 180, 196, 22, 22, Alpha(255, fade));
            canvas.Sprite("honor_display", "honor_bar_grad_half", MeterHalf / 2, MeterY, MeterHalf, 9, 0, 235, 230, 218, Alpha(255, fade));
            canvas.Sprite("honor_display", "honor_bad", -MeterHalf - 22, MeterY, 34, 34, 0, 196, 22, 22, Alpha(255, fade));
            canvas.Sprite("honor_display", "honor_good", MeterHalf + 22, MeterY, 34, 34, 0, 235, 230, 218, Alpha(255, fade));

            float from = MeterX(before), to = MeterX(after);
            if (!answered)
            {
                // Where honor would end up, breathing gently.
                float pulse = 0.5f + 0.5f * (float)Math.Sin(unchecked(now - shownAt) / 190.0);
                Pointer(canvas, to, good ? 235 : 224, good ? 230 : 44, good ? 218 : 38, Alpha(70 + (int)(110 * pulse), fade));
                Pointer(canvas, from, 255, 255, 255, Alpha(255, fade));
            }
            else
            {
                float t = accepted ? Clamp(sinceAnswer / (float)SlideMs) : 0;
                t = 1 - (1 - t) * (1 - t) * (1 - t);
                Pointer(canvas, from + (to - from) * t, 255, 255, 255, Alpha(255, fade));
            }
        }

        private static void Pointer(ICanvas canvas, float x, int r, int g, int b, int a)
        {
            canvas.Sprite("generic_textures", "honor_pointer_menu", x, MeterY + 14, 16, 16, 0, r, g, b, a);
        }

        private static float MeterX(int honor)
        {
            return MeterHalf * Math.Max(-1f, Math.Min(1f, honor / (float)MeterRange));
        }

        private static float Clamp(float value) { return Math.Max(0f, Math.Min(1f, value)); }
        private static int Alpha(int alpha, float fade) { return (int)(alpha * fade); }
    }
}
