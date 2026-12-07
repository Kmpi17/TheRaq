using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Una trap house (2026-12-01, petición del usuario): casa tapiada de dos plantas o piso de un bloque donde una banda
    /// vende y guarda el género. La pone el generador (<c>PrototypeSceneBuilder.TrapHouses</c>) con:
    /// <list type="bullet">
    /// <item>los <b>puestos</b> de la gente (<see cref="NpcSpot"/> que la población no usa) y lo que hace cada uno
    /// (<see cref="OccupantRole"/>): guardias en la puerta y la escalera, vendedor, los del sofá, el que duerme y el jefe junto
    /// a la caja fuerte;</item>
    /// <item>los <b>contenedores</b> que se registran (<see cref="LootContainer"/>), con su dificultad;</item>
    /// <item>la <b>puerta</b> que se patea (<see cref="BreachDoor"/>), si la tiene;</item>
    /// <item>la caja del interior (<see cref="Contains"/>) y la entrada (para el mapa y para descubrirla).</item>
    /// </list>
    /// Estados (<see cref="TrapState"/>): sin descubrir → descubierta al acercarte → saqueada cuando te llevas casi todo →
    /// rehaciéndose → otra vez activa. Saca a la gente al acercarte (<see cref="TrapHouseMath.SpawnRange"/>) y la quita
    /// al alejarte si no hay alarma. Si te ven dentro, oyen la puerta o tiros, o te pillan registrando, salta la
    /// **alarma** y van todos a por ti (<see cref="NpcBrain"/>, <c>NpcBrain.TrapHouse.cs</c>). Los estados se guardan en
    /// la partida (<c>trap=</c>).
    /// </summary>
    public sealed class TrapHouse : MonoBehaviour
    {
        [SerializeField] string id;
        [SerializeField] string displayName = "Trap house";
        [SerializeField] TrapKind kind;
        [SerializeField, Range(1, 3)] int tier = 1;
        [Tooltip("Banda de la casa. None: la del territorio de la entrada.")]
        [SerializeField] Faction faction;
        [SerializeField] Vector3 roomCenter, roomSize; // local
        [Tooltip("Puerta de la calle (mapa y descubrir). En los pisos, el portal del bloque.")]
        [SerializeField] Transform entrance;
        [SerializeField] NpcSpot[] posts = new NpcSpot[0];
        [SerializeField] OccupantRole[] roles = new OccupantRole[0];
        [SerializeField] LootContainer[] containers = new LootContainer[0];
        [SerializeField] BreachDoor door;

        public static readonly List<TrapHouse> All = new();
        static readonly Dictionary<string, (TrapState state, float remaining)> pending = new();

        readonly List<NpcBrain> occupants = new();
        Transform player;
        Health playerHealth;
        TrapFlat flat; // solo en los pisos
        float nextCheck, stateSince, alertUntil = -1f, initialValue = -1f, suspiciousUntil = -1f, huntersPickedAt = -10f;
        readonly List<NpcBrain> hunters = new();
        Vector3 huntersPickedFor;

        public string Id => id;
        public string DisplayName => displayName;
        public TrapKind Kind => kind;
        public int Tier => tier;
        public TrapState State { get; private set; } = TrapState.Available;
        public bool Discovered => State != TrapState.Available;
        public bool Alerted => Time.time < alertUntil;
        /// <summary>Lo que sabe la casa ahora (<see cref="HouseAwareness"/>).</summary>
        public HouseAwareness Awareness => Alerted ? HouseAwareness.Alerted : Time.time < suspiciousUntil ? HouseAwareness.Suspicious : HouseAwareness.Calm;
        /// <summary>Donde te vieron (o se oyó algo) por última vez.</summary>
        public Vector3 LastKnown { get; private set; }
        public float LastKnownTime { get; private set; } = -100f;
        /// <summary>Los puestos de la casa (para las rondas de los guardias).</summary>
        public NpcSpot[] Posts => posts;
        public Faction Owner => faction != Faction.None ? faction : FactionCatalog.TerritoryAt(EntrancePosition);
        public Vector3 EntrancePosition => entrance ? entrance.position : transform.position;
        public IReadOnlyList<NpcBrain> Occupants => occupants;
        public IReadOnlyList<LootContainer> Containers => containers;
        public BreachDoor Door => door;
        public bool PlayerInside { get; private set; }

        /// <summary>Lo usa el generador.</summary>
        public void Configure(string id, string name, TrapKind kind, int tier, Faction faction, Vector3 roomCenter, Vector3 roomSize,
            Transform entrance, NpcSpot[] posts, OccupantRole[] roles, LootContainer[] containers, BreachDoor door)
        {
            this.id = id;
            displayName = name;
            this.kind = kind;
            this.tier = Mathf.Clamp(tier, 1, 3);
            this.faction = faction;
            this.roomCenter = roomCenter;
            this.roomSize = roomSize;
            this.entrance = entrance;
            this.posts = posts;
            this.roles = roles;
            this.containers = containers;
            this.door = door;
        }

        void Awake() => flat = GetComponent<TrapFlat>();

        void OnEnable()
        {
            All.Add(this);
            stateSince = Time.time;
            if (id != null && pending.TryGetValue(id, out var p)) Apply(p.state, p.remaining);
        }

        void OnDisable()
        {
            All.Remove(this);
            foreach (var o in occupants) if (o) o.Pinned = false;
            occupants.Clear();
        }

        /// <summary>¿Está este punto dentro de la casa (o del piso)?</summary>
        public bool Contains(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world) - roomCenter;
            return Mathf.Abs(p.x) <= roomSize.x / 2f && Mathf.Abs(p.y) <= roomSize.y / 2f && Mathf.Abs(p.z) <= roomSize.z / 2f;
        }

        Vector3 Anchor => transform.TransformPoint(roomCenter);
        /// <summary>Centro de la casa o del piso en el mundo (capturas, mapa).</summary>
        public Vector3 Center => Anchor;
        public Vector3 Size => roomSize;

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.4f;
            if (!player)
            {
                var go = GameObject.FindWithTag("Player");
                if (!go) return;
                player = go.transform;
                playerHealth = go.GetComponent<Health>();
            }
            occupants.RemoveAll(o => !o);
            PlayerInside = Contains(player.position);

            // Recuperarse con el tiempo.
            var next = TrapHouseMath.Next(State, Time.time - stateSince);
            if (next != State) SetState(next);

            // Descubrirla: cerca de la puerta, o dentro.
            if (State == TrapState.Available && (PlayerInside || (player.position - EntrancePosition).sqrMagnitude < TrapHouseMath.DiscoverRange * TrapHouseMath.DiscoverRange))
            {
                SetState(TrapState.Discovered);
                NpcPopulation.Instance?.Toast($"Trap house: {displayName} · {TrapHouseMath.Stars(tier)} · sale en tu mapa", 5f);
            }

            // La gente: aparece cerca, se va lejos (si no hay jaleo).
            float d = Vector3.Distance(player.position, Anchor);
            if (d < TrapHouseMath.SpawnRange && occupants.Count == 0 && State != TrapState.Looted) Populate();
            else if (d > TrapHouseMath.DespawnRange && !Alerted && occupants.Count > 0) Depopulate();

            // Verte lo decide cada uno poco a poco (NpcBrain.TrapHouse.cs: campo de visión, distancia, agachado). Aquí, los
            // tiros: dentro o pegados a la casa, alarma con el sitio del disparo; algo más lejos, sospecha.
            if (NpcAlerts.Heard(Anchor, 0.5f, null, out var a) && (a.Gunshot || a.Radius >= 20f) && a.Source && a.Source.transform == player)
            {
                if (Near(a.Position, 6f)) Alert(Alerted ? null : "Han oído los tiros", a.Position);
                else if (Vector3.Distance(a.Position, Anchor) < 40f) Noise(a.Position, true);
            }
        }

        // ---------- Gente ----------

        /// <summary>Ocupa los puestos por orden hasta llegar a la gente que toca: los primeros son los que quedan al rehacerse.</summary>
        public void Populate()
        {
            var pop = NpcPopulation.Instance;
            if (!pop) return;
            var gang = Owner == Faction.None ? Faction.Dunmore : Owner;
            // En los pisos, rehacerse quita gente, pero no armas.
            int armsTier = flat ? tier : TrapHouseMath.EffectiveTier(tier, State);
            int want = flat ? TrapHouseMath.Occupants(flat.Kind, State) : TrapHouseMath.Occupants(posts.Length, armsTier, State);
            for (int i = 0; i < posts.Length && occupants.Count < want; i++)
            {
                var post = posts[i];
                if (!post) continue;
                var role = i < roles.Length ? roles[i] : OccupantRole.Lounger;
                if (flat && !TrapHouseMath.OnDuty(role, State)) continue;
                bool armed = Random.value < TrapHouseMath.ArmedChance(role, armsTier);
                var b = pop.Spawn(gang, NpcRole.Gang, armed, post.transform.position, false, default, post.transform.eulerAngles.y);
                if (!b) continue;
                b.Pinned = true;
                b.InitOccupant(this, post, role);
                occupants.Add(b);
            }
        }

        void Depopulate()
        {
            var pop = NpcPopulation.Instance;
            foreach (var o in occupants)
            {
                if (!o) continue;
                o.Pinned = false;
                if (o.Dead) continue; // el cuerpo lo quita la población
                if (pop) pop.Release(o);
                else Destroy(o.gameObject);
            }
            occupants.Clear();
        }

        /// <summary>¿Está dentro de la casa o a menos de <paramref name="margin"/> m de ella?</summary>
        public bool Near(Vector3 world, float margin)
        {
            var p = transform.InverseTransformPoint(world) - roomCenter;
            return Mathf.Abs(p.x) <= roomSize.x / 2f + margin && Mathf.Abs(p.y) <= roomSize.y / 2f + margin && Mathf.Abs(p.z) <= roomSize.z / 2f + margin;
        }

        /// <summary>
        /// Salta la alarma (te han visto dentro, han reventado la puerta, tiros): cada uno según su papel
        /// (<see cref="TaskFor"/>): uno o dos van a donde fue, el resto aguanta su puesto con el arma fuera.
        /// </summary>
        public void Alert(string why, Vector3? where = null)
        {
            bool was = Alerted;
            alertUntil = Time.time + TrapHouseMath.AlertSeconds;
            suspiciousUntil = Time.time + TrapHouseMath.AlertSeconds + TrapHouseMath.SuspiciousSeconds;
            if (where.HasValue)
            {
                LastKnown = where.Value;
                LastKnownTime = Time.time;
            }
            if (!was)
            {
                if (State == TrapState.Available) SetState(TrapState.Discovered);
                NpcPopulation.Instance?.Toast(why != null ? $"{why}: la casa está en alerta" : "La casa está en alerta", 3.5f);
                NpcMemory.Remember(Owner, NpcMemory.HitSeconds);
                huntersPickedAt = -10f;
            }
        }

        /// <summary>Uno de la casa te ve: alarma con tu posición (y se la pasa a los demás).</summary>
        public void Report(Vector3 playerPos, Vector3 seenFrom)
        {
            bool was = Alerted;
            Alert(was ? null : PlayerInside ? "Te han visto dentro" : "Te han visto", playerPos);
        }

        /// <summary>
        /// Un ruido (golpes, tiros a lo lejos, algo que se cae): sospecha. Los más cercanos que pueden ir (uno, dos si es
        /// fuerte) van a mirar; los demás se quedan atentos en su puesto.
        /// </summary>
        public void Noise(Vector3 where, bool loud)
        {
            if (Alerted) return;
            bool was = Awareness != HouseAwareness.Calm;
            suspiciousUntil = Time.time + TrapHouseMath.SuspiciousSeconds;
            LastKnown = where;
            LastKnownTime = Time.time;
            if (!was) NpcPopulation.Instance?.Toast("Dentro han oído algo…", 2.5f);
            int send = loud ? 2 : 1;
            foreach (var o in Closest(where, send, onlyHunters: true)) o.HouseInvestigate(where, false);
            foreach (var o in occupants)
                if (o && !o.Dead && o.Current is NpcBrain.State.AtSpot or NpcBrain.State.Walking) o.HouseHold(where, 15f);
        }

        /// <summary>Qué le toca a <paramref name="who"/> con la alarma (los que van a buscar se eligen por cercanía).</summary>
        public HouseTask TaskFor(NpcBrain who)
        {
            if (Time.time - huntersPickedAt > 4f || (huntersPickedFor - LastKnown).sqrMagnitude > 16f)
            {
                huntersPickedAt = Time.time;
                huntersPickedFor = LastKnown;
                int awake = 0;
                foreach (var o in occupants) if (o && !o.Dead) awake++;
                hunters.Clear();
                hunters.AddRange(Closest(LastKnown, TrapHouseMath.Hunters(tier, awake), onlyHunters: true));
            }
            return hunters.Contains(who) ? HouseTask.Hunt : HouseTask.Hold;
        }

        static readonly List<(NpcBrain b, float d)> sortScratch = new();

        List<NpcBrain> Closest(Vector3 where, int n, bool onlyHunters)
        {
            sortScratch.Clear();
            foreach (var o in occupants)
            {
                if (!o || o.Dead || o.Current is NpcBrain.State.Surrender or NpcBrain.State.Downed or NpcBrain.State.Flee) continue;
                if (onlyHunters && !TrapHouseMath.CanHunt(o.HouseRole)) continue;
                sortScratch.Add((o, (o.transform.position - where).sqrMagnitude));
            }
            sortScratch.Sort((x, y) => x.d.CompareTo(y.d));
            var result = new List<NpcBrain>(n);
            for (int i = 0; i < sortScratch.Count && i < n; i++) result.Add(sortScratch[i].b);
            return result;
        }

        /// <summary>Lo llaman los contenedores mientras registras: si te ven (o la caja fuerte se oye), alarma.</summary>
        public void NoticeSearch(Transform who, bool loud)
        {
            if (Alerted) return;
            foreach (var o in occupants)
            {
                if (!o || o.Dead || o.Current is NpcBrain.State.Surrender or NpcBrain.State.Downed) continue;
                float dist = Vector3.Distance(o.transform.position, who.position);
                if (o.CanSeePlayerFrom(TrapHouseMath.NoticeRange))
                {
                    Alert("Te han pillado robando", who.position);
                    return;
                }
                if (loud && dist < 15f)
                {
                    Noise(who.position, true);
                    return;
                }
            }
        }

        // ---------- Botín ----------

        float CurrentValue()
        {
            float v = 0f;
            foreach (var c in containers) if (c) v += c.RemainingValue;
            return v;
        }

        public void OnContainerSearched(LootContainer c)
        {
            if (initialValue >= 0f) return;
            foreach (var other in containers) if (other) other.RollNow();
            initialValue = Mathf.Max(1f, CurrentValue());
        }

        public void OnLootTaken(LootContainer c)
        {
            if (State is TrapState.Looted || initialValue <= 0f) return;
            if (CurrentValue() <= initialValue * TrapHouseMath.LootedFraction)
            {
                SetState(TrapState.Looted);
                StreetRep.OnTrapHouseRobbed(Owner, tier);
                NpcPopulation.Instance?.Toast($"Has saqueado {displayName}. {FactionCatalog.Name(Owner)} no lo va a olvidar.", 5f);
            }
        }

        /// <summary>Parte de lo que valía que queda (1 sin registrar).</summary>
        public float RemainingFraction => initialValue > 0f ? CurrentValue() / initialValue : 1f;

        // ---------- Estado ----------

        void SetState(TrapState s)
        {
            var before = State;
            State = s;
            stateSince = Time.time;
            if (s == TrapState.Recovering || (s == TrapState.Discovered && before == TrapState.Recovering))
            {
                foreach (var c in containers) if (c) c.Restock(TrapHouseMath.EffectiveTier(tier, s));
                initialValue = -1f;
                if (door) door.Repair();
            }
            if (s == TrapState.Looted) Depopulate();
        }

        void Apply(TrapState s, float remaining)
        {
            State = s;
            // El tiempo que le quedaba: se cuenta como si ya hubiera pasado el resto.
            float total = s == TrapState.Looted ? TrapHouseMath.LootedSeconds : s == TrapState.Recovering ? TrapHouseMath.RecoverSeconds : 0f;
            stateSince = Time.time - Mathf.Max(0f, total - remaining);
            if (s == TrapState.Looted)
                foreach (var c in containers) if (c) c.MarkEmptied();
            if (s == TrapState.Recovering)
                foreach (var c in containers) if (c) c.Restock(TrapHouseMath.EffectiveTier(tier, s));
        }

        // ---------- Partida ----------

        /// <summary>"id:estado:segundos|…" de las que no están sin descubrir.</summary>
        public static string Serialize()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            foreach (var h in All)
            {
                if (!h || h.State == TrapState.Available || string.IsNullOrEmpty(h.id)) continue;
                sb.Append(h.id).Append(':').Append((int)h.State).Append(':')
                    .Append(TrapHouseMath.Remaining(h.State, Time.time - h.stateSince).ToString("0", inv)).Append('|');
            }
            return sb.ToString();
        }

        public static void Restore(string text)
        {
            pending.Clear();
            if (string.IsNullOrEmpty(text)) return;
            foreach (var e in text.Split('|'))
            {
                var p = e.Split(':');
                if (p.Length != 3 || !int.TryParse(p[1], out int s) || !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var r)) continue;
                if (s < 0 || s > (int)TrapState.Recovering) continue;
                pending[p[0]] = ((TrapState)s, r);
            }
            foreach (var h in All)
                if (h && pending.TryGetValue(h.id, out var v)) h.Apply(v.state, v.remaining);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(roomCenter, roomSize);
        }
    }
}
