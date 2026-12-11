using System;
using System.IO;
using NetRunner.Settings;
using UnityEngine;

namespace NetRunner.Player
{
    /// <summary>Device preferences shared by save slots in one game profile.</summary>
    [Serializable]
    internal sealed class LatchOptions
    {
        private const string Filename = "latch-07.json";
        [SerializeField] private int brightness = 100;
        [SerializeField] private int volume = 50;
        [SerializeField] private bool contrast;
        [SerializeField] private bool large;
        [SerializeField] private bool quiet;
        [SerializeField] private bool still;
        [SerializeField] private bool offline;
        [SerializeField] private string[] pins = { "map", "scan", "files" };

        public int Brightness => brightness;
        public int Volume => volume;
        public bool Contrast => contrast;
        public bool Large => large;
        public bool Quiet => quiet;
        public bool Still => still;
        public bool Radio => !offline;
        public string[] Pins => pins;

        public static LatchOptions Read(string directory)
        {
            string path = Path.Combine(directory, Filename);
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length < 2048)
                {
                    LatchOptions data = JsonUtility.FromJson<LatchOptions>(File.ReadAllText(path));
                    if (data?.pins?.Length == 3 && Array.TrueForAll(data.pins, key => !string.IsNullOrEmpty(key))
                        && data.brightness >= 50 && data.brightness <= 100 && data.volume >= 0 && data.volume <= 100)
                    {
                        return data;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("LATCH: " + ex.Message);
            }

            return new LatchOptions();
        }

        public bool Save(string directory)
        {
            try
            {
                LocalGameFiles.Write(Path.Combine(directory, Filename), JsonUtility.ToJson(this));
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        public void Toggle(string key)
        {
            switch (key)
            {
                case "light": brightness = brightness <= 50 ? 100 : brightness - 10; break;
                case "sound": volume = (volume + 25) % 125; break;
                case "theme": contrast = !contrast; break;
                case "scale": large = !large; break;
                case "silent": quiet = !quiet; break;
                case "motion": still = !still; break;
                case "radio": offline = !offline; break;
            }
        }
    }
}
