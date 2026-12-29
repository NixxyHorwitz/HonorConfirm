using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using HonorConfirm;

/// <summary>
/// Draws the card to a PNG with reference copies of the game's textures. Positions and textures match the mod;
/// the fonts are Windows look-alikes, because the game's own fonts only exist inside the game.
/// Usage: CardPreview.exe textures-folder output.png
/// </summary>
static class CardPreview
{
    class Canvas : ICanvas
    {
        public Graphics G;
        public string Folder;
        public float MiddleX;
        readonly Dictionary<string, Image> images = new Dictionary<string, Image>();

        public void Sprite(string dict, string name, float x, float y, float width, float height, float heading, int r, int g, int b, int a)
        {
            string file = Path.Combine(Folder, dict + "__" + name + ".png");
            Image image;
            if (!images.TryGetValue(file, out image)) images[file] = image = Image.FromFile(file);
            var tint = new ColorMatrix { Matrix00 = r / 255f, Matrix11 = g / 255f, Matrix22 = b / 255f, Matrix33 = a / 255f };
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(tint);
                GraphicsState state = G.Save();
                G.TranslateTransform(MiddleX + x, y);
                G.RotateTransform(heading);
                var target = new[] { new PointF(-width / 2, -height / 2), new PointF(width / 2, -height / 2), new PointF(-width / 2, height / 2) };
                if (width > 0.5f) G.DrawImage(image, target, new RectangleF(0, 0, image.Width, image.Height), GraphicsUnit.Pixel, attributes);
                G.Restore(state);
            }
        }

        public void Text(string text, string font, float x, float y, float scale, int r, int g, int b, int a)
        {
            using (var face = new Font(font == HonorCard.TitleFont ? "Bernard MT Condensed" : "Rockwell", scale * 58, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(Color.FromArgb(a, r, g, b)))
                G.DrawString(text, face, brush, MiddleX + x, y, StringFormat.GenericTypographic);
        }
    }

    static void Main(string[] args)
    {
        const int cellWidth = 760, cellHeight = 250, top = 720;
        string[] labels = { "Honor baik, baru muncul", "Honor buruk, waktu hampir habis, 2 menunggu", "Setelah diterima", "Setelah ditolak", "Tengah animasi terima (buruk)", "Cadangan kalau prompt game tidak tampil" };
        using (var sheet = new Bitmap(cellWidth * 2, (cellHeight + 26) * 3))
        using (var g = Graphics.FromImage(sheet))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for (int i = 0; i < labels.Length; i++)
            {
                int left = i % 2 * cellWidth, y = i / 2 * (cellHeight + 26);
                var area = new Rectangle(left, y, cellWidth, cellHeight);
                using (var ground = new LinearGradientBrush(area, Color.FromArgb(146, 134, 100), Color.FromArgb(84, 88, 62), 70f)) g.FillRectangle(ground, area);
                g.DrawString(labels[i], SystemFonts.DefaultFont, Brushes.Black, left + 6, y + cellHeight + 5);

                var canvas = new Canvas { G = g, Folder = args[0], MiddleX = left + cellWidth / 2f };
                GraphicsState state = g.Save();
                g.SetClip(area);
                g.TranslateTransform(0, y - top);
                var card = new HonorCard();
                bool good = i == 0 || i == 2 || i == 5;
                if (good) card.Ask(5, 10, 2, -76, -66, 0); else card.Ask(-40, -20, 0.5, 90, 70, 0);
                int now = 1000;
                if (i == 2) { card.Answer(true, 10, 200); now = 1100; }
                if (i == 3) { card.Answer(false, 0, 200); now = 1100; }
                if (i == 4) { card.Answer(true, -20, 800); now = 950; }
                card.Draw(canvas, now, i == 1 ? 0.18f : 0.94f, i == 1 ? 2 : 0, i == 5 ? "Tahan panah kanan: terima     Tahan panah kiri: tolak" : null);
                g.Restore(state);
            }
            sheet.Save(args[1], ImageFormat.Png);
        }
    }
}
