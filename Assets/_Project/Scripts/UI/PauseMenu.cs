using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace GTAChiraq
{
    /// <summary>
    /// Menú de pausa con las opciones del juego (2026-12-02, petición del usuario). Esc (o Start en el mando) lo abre si no
    /// hay otro menú abierto; para el tiempo y suelta el ratón. Aquí, abrir, cerrar y aplicar; las páginas (resumen,
    /// propiedades y opciones) están en <c>PauseMenu.Pages.cs</c>. Cada cambio se aplica en el momento y se guarda (<see cref="GameSettings"/>). Se crea solo en cuanto hay una escena con
    /// <see cref="PlayerHud"/> (no hace falta regenerar la escena).
    /// <para>La escala de render, las sombras y el antialiasing son del asset de URP: en el editor, al salir de Play se
    /// devuelven a como estaban, para no cambiar el asset del proyecto.</para>
    /// </summary>
    [DefaultExecutionOrder(-200)] // lee Esc antes que el mapa y los paneles, que también lo usan
    public sealed partial class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }
        public bool IsOpen { get; private set; }

        float timeScaleBefore = 1f;
        GameSettings settings;
        Resolution[] resolutions;

        // Lo que tenía el asset de URP al empezar (se devuelve al salir).
        UniversalRenderPipelineAsset urp;
        float urpScale, urpShadow;
        int urpMsaa;
        public static readonly int[] MsaaChoices = { 1, 2, 4 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure();

        static void Ensure()
        {
            if (Instance || !Object.FindAnyObjectByType<PlayerHud>()) return;
            new GameObject("MenuPausa").AddComponent<PauseMenu>();
        }

        void Awake()
        {
            Instance = this;
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp)
            {
                urpScale = urp.renderScale;
                urpShadow = urp.shadowDistance;
                urpMsaa = urp.msaaSampleCount;
            }
            settings = GameSettings.Current.Clone();
            if (!GameSettings.Off) Apply(settings, resolutionToo: true);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (IsOpen) Close();
            RestoreUrp();
        }

        void OnApplicationQuit() => RestoreUrp();

        void RestoreUrp()
        {
            if (!urp) return;
            urp.renderScale = urpScale;
            urp.shadowDistance = urpShadow;
            urp.msaaSampleCount = urpMsaa;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool start = pad != null && pad.startButton.wasPressedThisFrame;
            if (IsOpen)
            {
                if (esc || start)
                {
                    Close();
                    GameUi.EscapeHandledFrame = Time.frameCount;
                }
            }
            else if ((esc || start) && !GameUi.MenuOpen)
            {
                Open();
                GameUi.EscapeHandledFrame = Time.frameCount;
            }
        }

        public void Open() => Open(PausePage.Summary);

        /// <summary>Abre por una página. Desde el menú principal solo enseña las opciones.</summary>
        public void Open(PausePage page)
        {
            if (IsOpen) return;
            IsOpen = true;
            GameUi.MenuOpen = true;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            settings = GameSettings.Current.Clone();
            resolutions = Screen.resolutions;
            BuildScreen(page);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            DestroyScreen();
            GameUi.MenuOpen = false;
            Time.timeScale = timeScaleBefore <= 0f ? 1f : timeScaleBefore;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <summary>Aplica unas opciones (también al empezar).</summary>
        public void Apply(GameSettings s, bool resolutionToo)
        {
            s.Clamp();
            if (s.Quality >= 0 && s.Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != s.Quality)
                QualitySettings.SetQualityLevel(s.Quality, true);
            QualitySettings.vSyncCount = s.VSync ? 1 : 0;
            Application.targetFrameRate = s.VSync ? -1 : s.MaxFps == 0 ? -1 : s.MaxFps;
            if (urp)
            {
                urp.renderScale = s.RenderScale;
                urp.shadowDistance = GameSettings.ShadowDistances[s.Shadows];
                if (s.Msaa >= 0) urp.msaaSampleCount = MsaaChoices[Mathf.Clamp(s.Msaa, 0, MsaaChoices.Length - 1)];
            }
            AudioListener.volume = s.MasterVolume;
            if (resolutionToo && !Application.isEditor)
            {
                var mode = s.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                if (s.ResolutionW > 0 && s.ResolutionH > 0) Screen.SetResolution(s.ResolutionW, s.ResolutionH, mode);
                else Screen.fullScreenMode = mode;
            }
        }

        void Changed(bool resolution = false)
        {
            GameSettings.Save(settings.Clone());
            Apply(settings, resolution);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
