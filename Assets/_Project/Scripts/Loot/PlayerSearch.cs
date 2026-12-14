using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// El jugador registrando algo (2026-12-01; lo añade <see cref="LootContainer"/> la primera vez): mientras se mantenga
    /// F se queda quieto, agachado si lo registrado está en el suelo, rebuscando con las manos en
    /// <see cref="Point"/> (<see cref="PlayerAnimator"/> lee <see cref="Searching"/> y <see cref="Rummage"/>), con una barra
    /// en pantalla. Al soltar F, alejarse, morir o abrir un menú se corta. Al llenar la barra abre el contenedor.
    /// </summary>
    public sealed class PlayerSearch : MonoBehaviour
    {
        LootContainer target;
        PlayerMovement movement;
        PlayerInteractor interactor;
        PlayerVitals vitals;
        float progress, noiseTimer;
        bool crouchedForIt;

        public bool Searching => target;
        public Vector3 Point { get; private set; }
        /// <summary>Del 0 al 1.</summary>
        public float Progress => target ? Mathf.Clamp01(progress / target.SearchSeconds) : 0f;
        /// <summary>Vaivén de las manos al rebuscar (−1…1).</summary>
        public float Rummage => target ? Mathf.Sin(progress * 11f) : 0f;
        public LootContainer Target => target;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            interactor = GetComponent<PlayerInteractor>();
            vitals = GetComponent<PlayerVitals>();
        }

        public void Begin(LootContainer c)
        {
            if (target || !c) return;
            target = c;
            progress = 0f;
            noiseTimer = 0.3f;
            Point = c.SearchPoint;
            if (movement)
            {
                movement.Locked = true;
                movement.ResetMotion();
                crouchedForIt = LootTables.Low(c.Kind) && !movement.Crouching && movement.SetCrouching(true);
            }
            // De cara a lo que registra.
            var d = Point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            LootBox.PlayRummage(Point);
        }

        public void Cancel()
        {
            if (!target) return;
            target = null;
            if (movement)
            {
                if (!(vitals && vitals.Dead)) movement.Locked = false;
                if (crouchedForIt) movement.SetCrouching(false);
            }
            crouchedForIt = false;
        }

        void Update()
        {
            if (!target) return;
            bool far = (target.transform.position - transform.position).sqrMagnitude > (target.Radius + 0.8f) * (target.Radius + 0.8f);
            if (far || (vitals && vitals.Dead) || GameUi.MenuOpen || !GameInput.Actions.Interact.IsPressed() || !target.isActiveAndEnabled)
            {
                Cancel();
                return;
            }
            progress += Time.deltaTime;
            target.SearchTick(gameObject, Time.deltaTime, ref noiseTimer);
            if (progress >= target.SearchSeconds)
            {
                var c = target;
                Cancel();
                if (interactor) c.FinishSearch(interactor);
            }
        }

        void OnDisable() => Cancel();

        void OnGUI()
        {
            UiTheme.Use();
            if (!target || GameUi.Covered) return;
            float w = 280f, h = 16f;
            var r = new Rect((UiTheme.ScreenW - w) / 2f, UiTheme.ScreenH * 0.62f, w, h);
            UiTheme.Bar(r, Progress, UiTheme.Accent, $"Registrando {LootTables.Label(target.Kind)}…");
        }
    }
}
