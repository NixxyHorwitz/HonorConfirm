using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using RDR2.Native;

namespace HonorConfirm
{
    /// <summary>Text for the game. It reads text while rendering, after the call has returned, so the memory is kept.</summary>
    public unsafe sealed class GameText
    {
        private const ulong VarString = 0xFA925AC00EB830B9;
        private readonly Dictionary<string, IntPtr> texts = new Dictionary<string, IntPtr>(); // only ever a few different ones

        // Results are pointers, never ulong: InputArgument has no ulong conversion, so C# would quietly go through float.
        public ulong* Literal(string text)
        {
            return (ulong*)Function.Call<ulong>(VarString, 10, Keep("LITERAL_STRING"), Keep(text));
        }

        /// <summary>Text in one of the game's fonts that still takes the colour set for it.</summary>
        public ulong* InFont(string text, string font)
        {
            ulong* message = Literal("<FONT FACE='" + font + "'>" + text + "</FONT>");
            return (ulong*)Function.Call<ulong>(VarString, 42, Keep("COLOR_STRING"), 0, message);
        }

        private ulong* Keep(string text)
        {
            IntPtr pointer;
            if (!texts.TryGetValue(text, out pointer))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
                pointer = Marshal.AllocHGlobal(bytes.Length);
                Marshal.Copy(bytes, 0, pointer, bytes.Length);
                texts[text] = pointer;
            }
            return (ulong*)pointer;
        }
    }

    public unsafe sealed class GameCanvas : ICanvas
    {
        // The text natives in the .NET API stopped working in build 1436, so these are the replacements.
        private const ulong BgSetTextScale = 0xA1253A3C870B6843;
        private const ulong BgSetTextColor = 0x16FA5CE47F184F1E;
        private const ulong BgDisplayText = 0x16794E044C9EFB58;

        private readonly GameText text;
        private readonly bool gameFonts;
        private float width = 1920;
        private int measuredAt;
        private bool measured;

        public GameCanvas(GameText text, bool gameFonts)
        {
            this.text = text;
            this.gameFonts = gameFonts;
        }

        /// <summary>Loads the textures ahead of time. Returns the ones this game doesn't have.</summary>
        public static List<string> Request(IEnumerable<string> dicts)
        {
            var missing = new List<string>();
            foreach (string dict in dicts)
            {
                if (!TXD.DOES_STREAMED_TEXTURE_DICT_EXIST(dict)) missing.Add(dict);
                else TXD.REQUEST_STREAMED_TEXTURE_DICT(dict, false);
            }
            return missing;
        }

        public void Sprite(string dict, string name, float x, float y, float w, float h, float heading, int r, int g, int b, int a)
        {
            Measure();
            float left = 0.5f + x / width, top = y / 1080f;
            if (TXD.HAS_STREAMED_TEXTURE_DICT_LOADED(dict))
                GRAPHICS.DRAW_SPRITE(dict, name, left, top, w / width, h / 1080f, heading, r, g, b, a, false);
            else if (name == "toast_bg") // without its background the text would be unreadable
                GRAPHICS.DRAW_RECT(left, top, w * 0.92f / width, h * 0.88f / 1080f, r, g, b, a, false, false);
        }

        public void Text(string content, string font, float x, float y, float scale, int r, int g, int b, int a)
        {
            Measure();
            Function.Call(BgSetTextScale, scale, scale);
            Function.Call(BgSetTextColor, r, g, b, a);
            Function.Call(BgDisplayText, gameFonts ? text.InFont(content, font) : text.Literal(content), 0.5f + x / width, y / 1080f);
        }

        // The game always reports 1280x720, so the real shape of the picture comes from its window.
        private void Measure()
        {
            int now = Environment.TickCount;
            if (measured && unchecked(now - measuredAt) < 3000) return;
            measured = true;
            measuredAt = now;
            Rect rect;
            using (Process game = Process.GetCurrentProcess())
            {
                if (GetClientRect(game.MainWindowHandle, out rect) && rect.Right > 0 && rect.Bottom > 0)
                    width = 1080f * rect.Right / rect.Bottom;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out Rect rect);
    }
}
