using System.Globalization;
using System.Text;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Opciones del juego (2026-12-02, petición del usuario: «haz las opciones del juego»). Solo datos: se guardan en
    /// PlayerPrefs (<see cref="Key"/>) como «clave=valor;…» y los aplica <see cref="PauseMenu"/>. Lo que leen otros
    /// sistemas va en <see cref="Current"/> (sensibilidad e inversión de la cámara, campo de visión, volumen de la radio,
    /// tamaño del HUD). Con <see cref="Off"/> (tests) no se lee ni se escribe nada: PlayerPrefs es el registro de
    /// Windows y lo comparte el editor del usuario.
    /// </summary>
    public sealed class GameSettings
    {
        public const string Key = "opciones";

        // Gráficos.
        public int Quality = -1;          // nivel de QualitySettings; −1 = el del proyecto
        public bool Fullscreen = true;
        public int ResolutionW, ResolutionH; // 0 = la actual
        public bool VSync = true;
        public int MaxFps = 60;           // 0 = sin límite (solo sin VSync)
        public float RenderScale = 1f;    // 0.5…1 (URP)
        public int Shadows = 2;           // 0 sin, 1 cerca, 2 normal, 3 lejos
        public int Msaa = -1;             // índice en PauseMenu.MsaaChoices (sin, 2×, 4×); −1 = el del proyecto

        // Sonido.
        public float MasterVolume = 1f;
        public float RadioVolume = 1f;

        // Control.
        public float MouseSensitivity = 1f;
        public float StickSensitivity = 1f;
        public bool InvertY;
        public float FovOffset;           // grados sobre el de la cámara (−10…+15)

        // Interfaz.
        public float HudSize = 1f;        // 0.75…1.4

        public static readonly int[] FpsChoices = { 30, 60, 120, 144, 0 };
        public static readonly float[] ShadowDistances = { 0f, 40f, 80f, 150f };
        public static readonly string[] ShadowNames = { "Sin sombras", "Cerca", "Normal", "Lejos" };

        static GameSettings current;
        static bool? commandLineTests;

        /// <summary>Lo que se usa ahora (cargado la primera vez que se pide).</summary>
        public static GameSettings Current => current ??= Load();

        /// <summary>Los tests lo encienden (como <see cref="SaveGame.Disabled"/>).</summary>
        public static bool Disabled { get; set; }

        public static bool Off
        {
            get
            {
                commandLineTests ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-runTests") >= 0;
                return Disabled || commandLineTests.Value;
            }
        }

        public static GameSettings Load() => Off ? new GameSettings() : Parse(PlayerPrefs.GetString(Key, ""));

        public static void Save(GameSettings s)
        {
            current = s;
            if (Off) return;
            PlayerPrefs.SetString(Key, s.Serialize());
            PlayerPrefs.Save();
        }

        /// <summary>Para los tests: vuelve a los valores de fábrica sin tocar PlayerPrefs.</summary>
        public static void ResetCurrent() => current = new GameSettings();

        public GameSettings Clone() => Parse(Serialize());

        public string Serialize()
        {
            var sb = new StringBuilder();
            void W(string k, object v) => sb.Append(k).Append('=').Append(System.Convert.ToString(v, CultureInfo.InvariantCulture)).Append(';');
            W("calidad", Quality);
            W("pantalla", Fullscreen ? 1 : 0);
            W("resw", ResolutionW);
            W("resh", ResolutionH);
            W("vsync", VSync ? 1 : 0);
            W("fps", MaxFps);
            W("escala", RenderScale);
            W("sombras", Shadows);
            W("msaa", Msaa);
            W("volumen", MasterVolume);
            W("radio", RadioVolume);
            W("raton", MouseSensitivity);
            W("mando", StickSensitivity);
            W("invertir", InvertY ? 1 : 0);
            W("fov", FovOffset);
            W("hud", HudSize);
            return sb.ToString();
        }

        /// <summary>Lee «clave=valor;…»; lo que falte o no se entienda se queda con su valor de fábrica, y todo se acota.</summary>
        public static GameSettings Parse(string text)
        {
            var s = new GameSettings();
            if (string.IsNullOrEmpty(text)) return s;
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string k = part.Substring(0, eq), v = part.Substring(eq + 1);
                bool isF = float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f);
                if (!isF) continue;
                int i = Mathf.RoundToInt(f);
                switch (k)
                {
                    case "calidad": s.Quality = i; break;
                    case "pantalla": s.Fullscreen = i != 0; break;
                    case "resw": s.ResolutionW = i; break;
                    case "resh": s.ResolutionH = i; break;
                    case "vsync": s.VSync = i != 0; break;
                    case "fps": s.MaxFps = i; break;
                    case "escala": s.RenderScale = f; break;
                    case "sombras": s.Shadows = i; break;
                    case "msaa": s.Msaa = i; break;
                    case "volumen": s.MasterVolume = f; break;
                    case "radio": s.RadioVolume = f; break;
                    case "raton": s.MouseSensitivity = f; break;
                    case "mando": s.StickSensitivity = f; break;
                    case "invertir": s.InvertY = i != 0; break;
                    case "fov": s.FovOffset = f; break;
                    case "hud": s.HudSize = f; break;
                }
            }
            s.Clamp();
            return s;
        }

        public void Clamp()
        {
            if (System.Array.IndexOf(FpsChoices, MaxFps) < 0) MaxFps = 60;
            RenderScale = Mathf.Clamp(RenderScale, 0.5f, 1f);
            Shadows = Mathf.Clamp(Shadows, 0, ShadowDistances.Length - 1);
            Msaa = Mathf.Clamp(Msaa, -1, 2);
            MasterVolume = Mathf.Clamp01(MasterVolume);
            RadioVolume = Mathf.Clamp01(RadioVolume);
            MouseSensitivity = Mathf.Clamp(MouseSensitivity, 0.2f, 3f);
            StickSensitivity = Mathf.Clamp(StickSensitivity, 0.2f, 3f);
            FovOffset = Mathf.Clamp(FovOffset, -10f, 15f);
            HudSize = Mathf.Clamp(HudSize, 0.75f, 1.4f);
            if (ResolutionW < 0 || ResolutionH < 0) ResolutionW = ResolutionH = 0;
        }
    }
}
