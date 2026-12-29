using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace HonorConfirm
{
    /// <summary>
    /// Reads HonorConfirm.ini. Script Hook's own reader parses numbers with the Windows locale, where Indonesian
    /// settings turn "0.5" into 5, so this one always uses a dot (and accepts a comma).
    /// </summary>
    public sealed class Config
    {
        public readonly EngineSettings Engine = new EngineSettings();
        public AnswerButton AcceptButton = AnswerButton.Right;
        public AnswerButton RejectButton = AnswerButton.Left;
        public int HoldMs = 400;
        public bool Controller = true;
        public bool Sounds = true;
        public bool GameFonts = true;
        public bool AllowOtherGameVersion = false;
        public readonly List<string> Warnings = new List<string>();

        public static Config Load(string path)
        {
            var config = new Config();
            if (!File.Exists(path))
            {
                config.Warnings.Add("HonorConfirm.ini tidak ditemukan, memakai nilai bawaan.");
                return config;
            }
            config.Parse(File.ReadAllLines(path));
            return config;
        }

        public void Parse(IEnumerable<string> lines)
        {
            foreach (string raw in lines)
            {
                string line = raw;
                int comment = line.IndexOf(';');
                if (comment >= 0) line = line.Substring(0, comment);
                int equals = line.IndexOf('=');
                if (equals <= 0) continue;
                string name = line.Substring(0, equals).Trim();
                string value = line.Substring(equals + 1).Trim();
                if (!Apply(name.ToLowerInvariant(), value))
                    Warnings.Add("Diabaikan di ini: " + name + "=" + value);
            }

            if (AcceptButton == RejectButton)
            {
                Warnings.Add("Tombol terima dan tolak sama, kembali ke panah kanan/kiri.");
                AcceptButton = AnswerButton.Right;
                RejectButton = AnswerButton.Left;
            }
        }

        private bool Apply(string name, string value)
        {
            double number;
            bool flag;
            AnswerButton button;
            switch (name)
            {
                case "goodmultiplier":
                    if (!TryNumber(value, 0, 100, out number)) return false;
                    Engine.GoodMultiplier = number;
                    return true;
                case "badmultiplier":
                    if (!TryNumber(value, 0, 100, out number)) return false;
                    Engine.BadMultiplier = number;
                    return true;
                case "confirmseconds":
                    if (!TryNumber(value, 0.5, 60, out number)) return false;
                    Engine.ConfirmMs = (int)(number * 1000);
                    return true;
                case "holdseconds":
                    if (!TryNumber(value, 0.1, 3, out number)) return false;
                    HoldMs = (int)(number * 1000);
                    return true;
                case "ontimeout":
                    if (value.Equals("accept", StringComparison.OrdinalIgnoreCase)) Engine.AcceptOnTimeout = true;
                    else if (value.Equals("reject", StringComparison.OrdinalIgnoreCase)) Engine.AcceptOnTimeout = false;
                    else return false;
                    return true;
                case "handleothermods":
                    if (!TryFlag(value, out flag)) return false;
                    Engine.HandleOtherMods = flag;
                    return true;
                case "controller":
                    if (!TryFlag(value, out flag)) return false;
                    Controller = flag;
                    return true;
                case "sounds":
                    if (!TryFlag(value, out flag)) return false;
                    Sounds = flag;
                    return true;
                case "gamefonts":
                    if (!TryFlag(value, out flag)) return false;
                    GameFonts = flag;
                    return true;
                case "allowothergameversion":
                    if (!TryFlag(value, out flag)) return false;
                    AllowOtherGameVersion = flag;
                    return true;
                case "acceptkey":
                    if ((button = AnswerButton.Find(value)) == null) return false;
                    AcceptButton = button;
                    return true;
                case "rejectkey":
                    if ((button = AnswerButton.Find(value)) == null) return false;
                    RejectButton = button;
                    return true;
            }
            return false;
        }

        private static bool TryNumber(string value, double min, double max, out double number)
        {
            return double.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number)
                   && number >= min && number <= max;
        }

        private static bool TryFlag(string value, out bool flag)
        {
            flag = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
            return flag || value == "0" || value.Equals("false", StringComparison.OrdinalIgnoreCase);
        }
    }
}
