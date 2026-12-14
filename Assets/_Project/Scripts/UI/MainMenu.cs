using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GTAChiraq
{
    /// <summary>
    /// Menú principal (2026-12-14, petición del usuario; diseño «Bajo las vías»): sobre la avenida del tren al anochecer,
    /// con las paradas CONTINUAR, PARTIDA NUEVA, OPCIONES y SALIR. Sale al empezar a jugar y al volver desde la pausa; no
    /// hace falta regenerar la escena. Con <see cref="SaveGame.Off"/> (tests) no sale nunca solo.
    /// <para>El juego ya está cargado detrás: al continuar se quita el menú; para empezar de cero se aparta lo guardado
    /// (<see cref="SaveGame.StartOver"/>) y se vuelve a cargar la escena.</para>
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public sealed class MainMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static bool pending = true;

        /// <summary>Desde dónde se ve la avenida y hacia dónde (coordenadas del mundo, como las capturas de «avenida_tren»).</summary>
        static readonly Vector3 ViewFrom = new(104.5f, 2.3f, -45f), ViewTo = new(109f, 5.6f, 30f);
        const float MenuHour = 19.75f, StopStep = 112f, FirstStop = 480f;

        RectTransform canvas;
        CanvasGroup content;
        Image black;
        FadeGraphic cone;
        ThirdPersonCamera follow;
        Camera cam;
        NpcPopulation population;
        float cameraFov, hourBefore = -1f, coneAt = -10f;
        bool spawnBefore = true, leaving;
        int frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsOpen = false;
            pending = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(default, default);
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!pending || SaveGame.Off || IsOpen || !FindAnyObjectByType<PlayerHud>()) return;
            Open();
        }

        /// <summary>Lo enseña ahora mismo (también las capturas).</summary>
        public static MainMenu Open()
        {
            pending = false;
            return new GameObject("MenuPrincipal").AddComponent<MainMenu>();
        }

        /// <summary>Vuelve al menú desde la pausa: recarga el juego desde lo último guardado.</summary>
        public static void Return()
        {
            pending = true;
            Reload();
        }

        static void Reload()
        {
            if (PauseMenu.Instance) PauseMenu.Instance.Close();
            Time.timeScale = 1f;
            GameUi.MenuOpen = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().name : "Prototype");
        }

        void Awake()
        {
            IsOpen = true;
            GameUi.MenuOpen = true;
            cam = Camera.main;
            if (cam)
            {
                cameraFov = cam.fieldOfView;
                follow = cam.GetComponent<ThirdPersonCamera>();
                if (follow) follow.enabled = false;
            }
            population = FindAnyObjectByType<NpcPopulation>();
            if (population)
            {
                spawnBefore = population.AutoSpawn;
                population.AutoSpawn = false; // que nadie se acerque al jugador mientras está el menú
            }
            Build();
        }

        void OnDestroy()
        {
            if (canvas) Destroy(canvas.gameObject);
            if (IsOpen) GameUi.MenuOpen = false;
            IsOpen = false;
        }

        void Build()
        {
            UiKit.EnsureEvents();
            canvas = UiKit.Canvas("Menu principal", 50, interactive: true);
            var all = UiKit.Stretch(UiKit.Group(canvas, "Contenido", 0f, 0f, 0f, 0f));
            content = all.gameObject.AddComponent<CanvasGroup>();
            FadeGraphic.Make(all, UiKit.Asphalt.Alpha(0.96f), UiKit.Asphalt.Alpha(0f), 1100f);

            var left = UiKit.Place(UiKit.Group(all, "Izquierda", 0f, 0f, 1920f, 1080f), 0f, 0f, 1920f, 1080f, new Vector2(0f, 0.5f));
            UiKit.Text(left, "CHIRAQ", UiKit.Face.Sign, 250f, UiKit.Snow, 144f, 90f, 1100f, 250f);
            UiKit.Text(left, "Southside, invierno de 2012", UiKit.Face.Body, 34f, UiKit.Ash, 152f, 336f, 900f, 44f);

            var save = SaveGame.Load();
            UiKit.Fill(left, 112f, 420f, 8f, 3f * StopStep + 130f, UiKit.SteelLight);
            cone = FadeGraphic.Make(left, UiKit.Sodium.Alpha(0.34f), UiKit.Sodium.Alpha(0f), 0f);
            UiKit.Place(cone.rectTransform, 116f, 0f, 760f, 116f, UiKit.TopLeft);
            cone.Spread = 0.25f;

            string resume = save == null ? "No hay partida guardada" : $"Día {save.Day}  ·  {DayCycleMath.Clock(save.Hour)}  ·  {UiKit.Dollars(save.Money)}";
            var first = Stop(left, 0, "CONTINUAR", resume, Continue);
            first.interactable = save != null;
            var fresh = Stop(left, 1, "PARTIDA NUEVA", null, NewGame);
            Stop(left, 2, "OPCIONES", null, () => PauseMenu.Instance.Open(PausePage.Graphics));
            Stop(left, 3, "SALIR", null, PauseMenu.Quit);
            UiKit.Hints(left, 152f, 1000f, "↑", "", "↓", "elegir", "Intro", "entrar");
            PanelIn.On(left, -120f);

            black = UiKit.Veil(canvas, Color.black, raycast: false);
            UiKit.Select(save != null ? first : fresh);
        }

        UiStop Stop(Transform parent, int index, string name, string subtitle, System.Action action)
        {
            float y = FirstStop + index * StopStep;
            var stop = UiStop.Make(parent, name, 100f, y - 50f, 720f, 100f, () => { if (!leaving) action(); });
            stop.LightWhenSelected = true;
            stop.Lay(new Vector2(2f, 36f), new Vector2(72f, subtitle != null ? 0f : 10f), 48f, 66f);
            if (subtitle != null) UiKit.Text(stop.transform, subtitle, UiKit.Face.Body, 24f, UiKit.Ash, 74f, 72f, 640f, 30f);
            stop.OnLit = () =>
            {
                cone.rectTransform.anchoredPosition = new Vector2(116f, -(y - 58f));
                coneAt = Time.unscaledTime;
            };
            return stop;
        }

        void Update()
        {
            GameUi.MenuOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Los primeros fotogramas son del juego: carga la partida, pone la hora y coloca la cámara.
            if (++frames < 3) return;
            var weather = WeatherSystem.Instance;
            if (weather)
            {
                if (hourBefore < 0f) hourBefore = weather.Hour;
                if (Mathf.Abs(weather.Hour - MenuHour) > 0.02f) weather.SetHour(MenuHour);
            }
            if (!leaving) black.color = new Color(0f, 0f, 0f, Mathf.MoveTowards(black.color.a, 0f, Time.unscaledDeltaTime * 1.5f));
            bool options = PauseMenu.Instance && PauseMenu.Instance.IsOpen;
            content.alpha = options ? 0f : 1f;
            content.blocksRaycasts = !options;
            if (!options && !leaving && UnityEngine.EventSystems.EventSystem.current && !UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject)
                UiKit.Select(content.GetComponentInChildren<UiStop>());
            // La farola parpadea una vez al encenderse.
            float since = Time.unscaledTime - coneAt;
            float light = since < 0.05f ? 0.2f : since < 0.1f ? 1f : since < 0.16f ? 0.45f : 1f;
            cone.color = new Color(1f, 1f, 1f, light);
        }

        void LateUpdate()
        {
            if (!cam || !follow || follow.enabled) return;
            // Vaivén muy lento: se nota que está vivo sin marear.
            float t = Time.unscaledTime * 0.18f;
            var from = ViewFrom + new Vector3(Mathf.Sin(t) * 0.5f, Mathf.Sin(t * 0.7f) * 0.15f, 0f);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(ViewTo - from));
            cam.fieldOfView = 52f;
        }

        void Continue()
        {
            leaving = true;
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                black.color = new Color(0f, 0f, 0f, t / 0.35f);
                yield return null;
            }
            black.color = Color.black;
            Destroy(content.gameObject);
            if (hourBefore >= 0f && WeatherSystem.Instance) WeatherSystem.Instance.SetHour(hourBefore);
            if (population) population.AutoSpawn = spawnBefore;
            if (cam) cam.fieldOfView = cameraFov;
            if (follow) follow.enabled = true;
            IsOpen = false;
            enabled = false; // el velo sigue un momento; el menú ya no manda
            GameUi.MenuOpen = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
            {
                black.color = new Color(0f, 0f, 0f, Mathf.Clamp01((0.7f - t) / 0.5f));
                yield return null;
            }
            Destroy(gameObject);
        }

        void NewGame()
        {
            if (!SaveGame.Exists)
            {
                Continue(); // no hay nada cargado: el juego de detrás ya es nuevo
                return;
            }
            ConfirmBox.Show(canvas, "¿EMPEZAR DE CERO?", "Pierdes el dinero, la casa llena, las esquinas y los temas de la partida guardada.", "EMPEZAR DE CERO", () =>
            {
                leaving = true;
                SaveGame.StartOver();
                pending = false;
                Reload();
            });
        }
    }

    /// <summary>Degradado de izquierda a derecha, que se puede abrir como un haz de luz (<see cref="Spread"/>: alto a la izquierda, de 0 a 1).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FadeGraphic : MaskableGraphic
    {
        Color from, to;
        float spread = 1f;

        public float Spread
        {
            get => spread;
            set
            {
                spread = value;
                SetVerticesDirty();
            }
        }

        /// <summary>Pegado a la izquierda, de alto a bajo, con el ancho que se diga.</summary>
        public static FadeGraphic Make(Transform parent, Color from, Color to, float width)
        {
            var g = new GameObject("Degradado", typeof(RectTransform)).AddComponent<FadeGraphic>();
            g.transform.SetParent(parent, false);
            g.from = from;
            g.to = to;
            g.raycastTarget = false;
            var rt = g.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(width, 0f);
            return g;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float half = r.height / 2f, mid = r.center.y;
            vh.AddVert(new Vector3(r.xMin, mid - half * spread), from * color, Vector4.zero);
            vh.AddVert(new Vector3(r.xMin, mid + half * spread), from * color, Vector4.zero);
            vh.AddVert(new Vector3(r.xMax, mid + half), to * color, Vector4.zero);
            vh.AddVert(new Vector3(r.xMax, mid - half), to * color, Vector4.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}
