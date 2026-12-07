using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Un sitio que se registra (2026-12-01): cajón, armario, colchón, sofá, nevera, caja fuerte, escondite, mesa, cajas,
    /// mueble. Se registra **manteniendo F** (<see cref="LootTables.SearchSeconds"/>, el jugador se agacha o se inclina y
    /// rebusca: <see cref="PlayerSearch"/>); al acabar, abre el panel de <see cref="LootBox"/>. Registrar hace ruido
    /// (<see cref="NpcAlerts"/>): en una trap house lo oyen los de dentro (<see cref="TrapHouse"/>), y en una casa de
    /// vecinos un civil que te vea llama a la policía (<see cref="Crime.Burglary"/>). El botín sale de
    /// <see cref="LootTables"/> con la dificultad de la casa y se repone cuando la casa se recupera (<see cref="Restock"/>).
    /// </summary>
    public sealed class LootContainer : LootBox
    {
        [SerializeField] LootSpot kind = LootSpot.Drawer;
        [SerializeField] int tier;
        [Tooltip("Dónde van las manos al registrar (si no, el propio objeto).")]
        [SerializeField] Transform searchPoint;
        [SerializeField] TrapHouse house;

        bool rolled;
        int seed;

        public LootSpot Kind => kind;
        public int Tier => tier;
        public TrapHouse House => house;
        /// <summary>Ya se ha registrado: F abre el panel sin esperar.</summary>
        public bool Searched { get; private set; }
        public Vector3 SearchPoint => searchPoint ? searchPoint.position : transform.position + Vector3.up * (LootTables.Low(kind) ? 0.3f : 0.9f);
        public float SearchSeconds => LootTables.SearchSeconds(kind);

        protected override string PanelTitle => LootTables.Label(kind).ToUpperInvariant();

        public override string Prompt
        {
            get
            {
                if (!Searched) return $"Mantén F: registrar {LootTables.Label(kind)}";
                return Empty ? $"{Capital(LootTables.Label(kind))}: no queda nada" : $"F: coger de {LootTables.Label(kind)}";
            }
        }

        static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>Lo usa el generador.</summary>
        public void Configure(LootSpot kind, int tier, float radius, Transform searchPoint = null, TrapHouse house = null)
        {
            this.kind = kind;
            this.tier = tier;
            this.radius = radius;
            this.searchPoint = searchPoint;
            this.house = house;
        }

        void Awake() => seed = Mathf.RoundToInt(transform.position.x * 13.7f) * 7919 ^ Mathf.RoundToInt(transform.position.z * 5.3f) * 104729 ^ (int)kind;

        void EnsureRolled()
        {
            if (rolled) return;
            rolled = true;
            var flat = house ? house.GetComponent<TrapFlat>() : null; // en los pisos, el botín va por tipo
            Contents = LootTables.Roll(kind, tier, new System.Random(seed + Random.Range(0, 1 << 20)), flat ? flat.Kind : null, flat && flat.Worn);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Searched)
            {
                base.Interact(player);
                return;
            }
            var search = player.GetComponent<PlayerSearch>();
            if (!search) search = player.gameObject.AddComponent<PlayerSearch>();
            search.Begin(this);
        }

        /// <summary>Mientras se registra (lo llama <see cref="PlayerSearch"/> cada fotograma): ruido y testigos.</summary>
        public void SearchTick(GameObject player, float dt, ref float noiseTimer)
        {
            noiseTimer -= dt;
            if (noiseTimer > 0f) return;
            noiseTimer = 0.8f;
            NpcAlerts.Report(transform.position, player, null, LootTables.NoiseRadius(kind));
            if (house) house.NoticeSearch(player.transform, kind == LootSpot.Safe);
            else WitnessCheck(player.transform);
        }

        bool reported;

        /// <summary>Un civil que te vea registrar una casa ajena llama a la policía (según el barrio, como siempre).</summary>
        void WitnessCheck(Transform player)
        {
            if (reported) return;
            var eye = player.position + Vector3.up * 1.3f;
            foreach (var npc in NpcBrain.Everyone)
            {
                if (!npc || npc.Dead || npc.Role != NpcRole.Civilian) continue;
                var head = npc.transform.position + Vector3.up * 1.6f;
                if ((head - eye).sqrMagnitude > 12f * 12f) continue;
                if (Physics.Linecast(head, eye, ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc)), QueryTriggerInteraction.Ignore)) continue;
                reported = true;
                if (Random.value < PoliceMath.CallChance(FactionCatalog.TerritoryAt(player.position)))
                    WantedSystem.Instance?.Report(Crime.Burglary, player.position, ReportSource.Witness);
                NpcPopulation.Instance?.Toast("Un vecino te ha visto robar");
                return;
            }
        }

        /// <summary>Se acabó de registrar: se abre.</summary>
        public void FinishSearch(PlayerInteractor player)
        {
            EnsureRolled();
            Searched = true;
            if (house) house.OnContainerSearched(this);
            base.Interact(player);
        }

        protected override void OnTaken(string id, int count, int money)
        {
            if (house) house.OnLootTaken(this);
        }

        /// <summary>La casa se ha recuperado: vuelve a haber de todo y hay que registrarlo otra vez.</summary>
        public void Restock(int newTier)
        {
            tier = newTier;
            rolled = false;
            Searched = false;
            reported = false;
            Contents = new Stash(LootTables.Slots);
        }

        /// <summary>Vacía sin dar nada (casa saqueada al cargar la partida).</summary>
        public void MarkEmptied()
        {
            rolled = true;
            Searched = true;
            Contents = new Stash(LootTables.Slots);
        }

        /// <summary>Para los tests: el botín ya echado, sin registrar.</summary>
        public void RollNow() => EnsureRolled();
    }
}
