using System;
using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Carga por zonas (petición del usuario, 2026-11-21: "cargar la parte del mapa en la que esté y lo de alrededor
    /// que use menos recursos, con niebla para que no se note"). El generador reparte lo que se dibuja de <c>Mundo</c>
    /// en celdas de <see cref="cellSize"/> m (<c>PrototypeSceneBuilder.Streaming.cs</c>); aquí, cada
    /// <see cref="Interval"/> s, cada celda se pone según su distancia a la cámara (<see cref="StreamingMath"/>):
    /// cerca, todo; a media distancia, solo lo grande (sin props pequeños); detrás de la niebla, nada (ni luces).
    /// La cámara tampoco dibuja más allá de donde acaba la niebla. Los cambios se reparten entre fotogramas
    /// (<see cref="budgetPerFrame"/>) para no dar tirones al cruzar celdas.
    /// <para>Lo que un sistema apaga a propósito (los trozos de una valla rota) se le dice con <see cref="Forget"/>
    /// para no volver a encenderlo. Las farolas con <see cref="NightLight"/> se apagan con
    /// <see cref="NightLight.SetInRange"/>, que se combina con el día y la noche.</para>
    /// </summary>
    public sealed class WorldStreaming : MonoBehaviour
    {
        [Serializable]
        public struct Cell
        {
            public Vector2 min, max;
            public int smallStart, smallCount, bigStart, bigCount, lightStart, lightCount;
        }

        public const float Interval = 0.2f;

        [SerializeField] float cellSize = 40f;
        [SerializeField] Cell[] cells = new Cell[0];
        [SerializeField] Renderer[] renderers = new Renderer[0];
        [SerializeField] Light[] lights = new Light[0];
        [SerializeField] int budgetPerFrame = 4000;
        [Tooltip("Apagar los objetos lejanos (medido en batchmode el 2026-11-21: no bajó el tiempo de CPU). Apagado, " +
                 "solo se recorta la cámara al final de la niebla y se apagan las luces de detrás. Se puede cambiar en juego.")]
        [SerializeField] bool hideFarObjects;
        bool appliedHide;

        static WorldStreaming instance;
        static readonly HashSet<Renderer> forgotten = new();

        StreamingMath.Level[] state;
        readonly Queue<int> pending = new();
        int pendingCell = -1, pendingIndex;
        float nextCheck;
        Camera cam;

        public static WorldStreaming Instance => instance;
        public float CellSize => cellSize;
        public int CellCount => cells.Length;
        public int RendererCount => renderers.Length;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(float size, Cell[] newCells, Renderer[] newRenderers, Light[] newLights)
        {
            cellSize = size;
            cells = newCells;
            renderers = newRenderers;
            lights = newLights;
        }

        /// <summary>Ese renderer lo ha apagado otro sistema (una valla rota): la carga ya no lo enciende.</summary>
        public static void Forget(Renderer r)
        {
            if (r) forgotten.Add(r);
        }

        bool paused;

        /// <summary>
        /// En pausa, todo encendido y la cámara a 400 m, como sin carga por zonas (para medir la diferencia). Al
        /// quitarla, se recalcula todo.
        /// </summary>
        public bool Paused
        {
            get => paused;
            set
            {
                if (paused == value) return;
                paused = value;
                pending.Clear();
                pendingCell = -1;
                for (int i = 0; i < state.Length; i++)
                {
                    state[i] = value ? StreamingMath.Level.Full : (StreamingMath.Level)255;
                    pending.Enqueue(i);
                }
                if (value)
                {
                    Work(int.MaxValue);
                    if (cam) cam.farClipPlane = 400f;
                }
                else Refresh(immediate: true);
            }
        }

        /// <summary>El nivel de una celda ahora mismo (tests).</summary>
        public StreamingMath.Level LevelOf(int cell) => state != null && cell >= 0 && cell < state.Length ? state[cell] : StreamingMath.Level.Full;

        /// <summary>La celda que contiene el punto (x, z), o −1.</summary>
        public int CellAt(Vector3 p)
        {
            for (int i = 0; i < cells.Length; i++)
                if (p.x >= cells[i].min.x && p.x < cells[i].max.x && p.z >= cells[i].min.y && p.z < cells[i].max.y) return i;
            return -1;
        }

        void Awake()
        {
            instance = this;
            forgotten.Clear();
            state = new StreamingMath.Level[cells.Length];
            for (int i = 0; i < state.Length; i++) state[i] = StreamingMath.Level.Full; // en la escena está todo encendido
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Start()
        {
            appliedHide = hideFarObjects;
            Refresh(immediate: true);
        }

        /// <summary>Apagar o no los objetos lejanos (lo de la casilla del inspector).</summary>
        public bool HideFarObjects { get => hideFarObjects; set => hideFarObjects = value; }

        void Update()
        {
            if (paused) return;
            if (hideFarObjects != appliedHide)
            {
                // Se ha cambiado la casilla: todas las celdas se vuelven a poner.
                appliedHide = hideFarObjects;
                pending.Clear();
                pendingCell = -1;
                for (int i = 0; i < state.Length; i++)
                {
                    state[i] = (StreamingMath.Level)255;
                    pending.Enqueue(i);
                }
                nextCheck = 0f;
            }
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + Interval;
                Refresh(immediate: false);
            }
            Work(budgetPerFrame);
        }

        /// <summary>Recalcula qué toca en cada celda; con <paramref name="immediate"/>, lo aplica ya todo.</summary>
        public void Refresh(bool immediate)
        {
            if (!cam || !cam.isActiveAndEnabled) cam = Camera.main;
            if (!cam) return;
            float fogEnd = RenderSettings.fog ? RenderSettings.fogEndDistance : 400f;
            var (detail, far) = StreamingMath.Radii(fogEnd);
            cam.farClipPlane = StreamingMath.FarClip(fogEnd);
            var p = cam.transform.position;
            var xz = new Vector2(p.x, p.z);
            for (int i = 0; i < cells.Length; i++)
            {
                var want = StreamingMath.LevelFor(StreamingMath.DistanceToRect(xz, cells[i].min, cells[i].max), detail, far);
                if (want == state[i]) continue;
                bool queued = (byte)state[i] == 255;
                state[i] = want;
                if (!queued && !pending.Contains(i)) pending.Enqueue(i);
            }
            if (immediate) Work(int.MaxValue);
        }

        void Work(int budget)
        {
            while (budget > 0)
            {
                if (pendingCell < 0)
                {
                    if (pending.Count == 0) return;
                    pendingCell = pending.Dequeue();
                    pendingIndex = 0;
                }
                var c = cells[pendingCell];
                var level = state[pendingCell];
                int total = c.smallCount + c.bigCount;
                while (pendingIndex < total && budget > 0)
                {
                    bool small = pendingIndex < c.smallCount;
                    var r = renderers[small ? c.smallStart + pendingIndex : c.bigStart + pendingIndex - c.smallCount];
                    pendingIndex++;
                    budget--;
                    if (!r || forgotten.Contains(r)) continue;
                    bool on = !appliedHide || level == StreamingMath.Level.Full || level == StreamingMath.Level.Big && !small;
                    if (r.enabled != on) r.enabled = on;
                }
                if (pendingIndex < total) return;
                bool lit = level != StreamingMath.Level.Off;
                for (int k = 0; k < c.lightCount; k++)
                {
                    var l = lights[c.lightStart + k];
                    if (!l) continue;
                    if (l.TryGetComponent<NightLight>(out var night)) night.SetInRange(lit);
                    else if (l.enabled != lit) l.enabled = lit;
                }
                pendingCell = -1;
            }
        }
    }

    /// <summary>Números de la carga por zonas (lógica pura, testeable en EditMode).</summary>
    public static class StreamingMath
    {
        public enum Level : byte { Full, Big, Off }

        /// <summary>Lo pequeño (props) es lo que mide menos de esto en su lado mayor.</summary>
        public const float SmallSize = 3f;

        /// <summary>
        /// Radios según dónde acaba la niebla: lo pequeño hasta algo más de la mitad (allí la niebla ya tapa casi la
        /// mitad), y lo grande hasta un poco más allá del final de la niebla (allí ya no se ve nada).
        /// </summary>
        public static (float detail, float far) Radii(float fogEnd)
        {
            float detail = Mathf.Clamp(fogEnd * 0.55f, 60f, 160f);
            float far = Mathf.Max(detail + 20f, fogEnd + 25f);
            return (detail, far);
        }

        /// <summary>La cámara no dibuja más allá del final de la niebla (antes, 400 m fijos).</summary>
        public static float FarClip(float fogEnd) => Mathf.Clamp(fogEnd + 30f, 120f, 400f);

        public static Level LevelFor(float distance, float detail, float far) =>
            distance <= detail ? Level.Full : distance <= far ? Level.Big : Level.Off;

        /// <summary>Distancia en el plano de un punto a un rectángulo (0 dentro).</summary>
        public static float DistanceToRect(Vector2 p, Vector2 min, Vector2 max)
        {
            float dx = Mathf.Max(min.x - p.x, 0f, p.x - max.x);
            float dz = Mathf.Max(min.y - p.y, 0f, p.y - max.y);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
