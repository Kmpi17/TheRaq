using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Las esquinas y la guerra por ellas (petición del usuario, 2026-11-29). Las esquinas son los sitios de venta de
    /// las bandas (<see cref="NpcSpot"/> habituales con <see cref="NpcActivity.Sell"/>, que pone el generador); su dueño
    /// es la banda del sitio (<see cref="NpcSpot.Faction"/>), y lo que cambie queda en <see cref="Overrides"/> (se guarda
    /// en la partida). Va en el jugador.
    /// <list type="bullet">
    /// <item><b>Tomar una</b>: en una esquina de otra banda, sin nadie de los suyos en pie alrededor
    /// (<see cref="StreetMath.CaptureClearRadius"/>), aguantar <see cref="StreetMath.CaptureSeconds"/> s. Pasa a tu bloque:
    /// desde entonces la vigilan los tuyos (la población saca allí gente de tu bando) y puedes vender en ella.</item>
    /// <item><b>Perderla</b>: cada 6–10 min atacan una de las que has tomado. Te llega un mensaje al móvil; si llegas en
    /// <see cref="StreetMath.AttackWarnSeconds"/> s aparecen los atacantes y hay que echarlos; si no llegas, la pierdes.</item>
    /// </list>
    /// </summary>
    public sealed class TurfSystem : MonoBehaviour
    {
        public sealed class Corner
        {
            public NpcSpot Spot;
            public string Name;
            public Faction Original;
            public float Capture;
            public bool UnderAttack, AttackSpawned;
            public Faction Attacker;
            public float AttackDeadline;
            public readonly List<NpcBrain> Attackers = new();
            public Faction Owner => Spot ? Spot.Faction : Original;
            public Vector3 Position => Spot ? Spot.transform.position : Vector3.zero;
        }

        public static TurfSystem Instance { get; private set; }

        /// <summary>Dueño de cada esquina que ha cambiado (nombre del sitio → banda). Se guarda (<see cref="Serialize"/>).</summary>
        public static readonly Dictionary<string, Faction> Overrides = new();

        readonly List<Corner> corners = new();
        float nextAttack = -1f;
        Health playerHealth;
        VehicleEntry entry;
        Corner capturing;

        public IReadOnlyList<Corner> Corners
        {
            get
            {
                if (corners.Count == 0) Build();
                return corners;
            }
        }

        void Awake()
        {
            Instance = this;
            playerHealth = GetComponent<Health>();
            entry = GetComponent<VehicleEntry>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            corners.Clear();
            foreach (var s in NpcSpot.All)
            {
                if (!s || s.Activity != NpcActivity.Sell || !s.Habitual || s.Faction == Faction.None) continue;
                var c = new Corner { Spot = s, Name = StreetMath.PrettyName(s.name), Original = s.OriginalFaction };
                if (Overrides.TryGetValue(s.name, out var f)) s.SetFaction(f);
                corners.Add(c);
            }
        }

        /// <summary>Vuelve a poner los dueños guardados (al cargar la partida).</summary>
        public void ApplyOverrides()
        {
            foreach (var c in Corners)
                c.Spot.SetFaction(Overrides.TryGetValue(c.Spot.name, out var f) ? f : c.Original);
        }

        /// <summary>La esquina en la que estás (a <see cref="StreetMath.CornerRadius"/> m), o null.</summary>
        public Corner CornerAt(Vector3 p)
        {
            foreach (var c in Corners)
            {
                var d = c.Position - p;
                d.y = 0f;
                if (d.sqrMagnitude < StreetMath.CornerRadius * StreetMath.CornerRadius) return c;
            }
            return null;
        }

        public int Conquered
        {
            get
            {
                int n = 0;
                foreach (var c in Corners) if (c.Owner == FactionCatalog.PlayerFaction && c.Original != FactionCatalog.PlayerFaction) n++;
                return n;
            }
        }

        void Update()
        {
            if (Corners.Count == 0) return;
            float now = Time.time;
            bool alive = playerHealth && !playerHealth.IsDead;
            bool onFoot = !(entry && entry.IsDriving);
            CaptureTick(alive && onFoot, Time.deltaTime);
            if (nextAttack < 0f) nextAttack = now + StreetMath.NextAttackDelay(Random.value, Conquered);
            if (now >= nextAttack)
            {
                nextAttack = now + StreetMath.NextAttackDelay(Random.value, Conquered);
                StartAttack();
            }
            foreach (var c in corners) if (c.UnderAttack) AttackTick(c, now);
        }

        // ---------- Tomar ----------

        void CaptureTick(bool can, float dt)
        {
            var here = can ? CornerAt(transform.position) : null;
            if (here != null && here.Owner == FactionCatalog.PlayerFaction) here = null;
            foreach (var c in corners)
            {
                if (c == here || c.Capture <= 0f) continue;
                c.Capture = StreetMath.CaptureProgress(c.Capture, dt, false, false);
            }
            capturing = here;
            if (here == null) return;
            bool clear = Defenders(here) == 0;
            here.Capture = StreetMath.CaptureProgress(here.Capture, dt, true, clear);
            if (here.Capture >= StreetMath.CaptureSeconds) Take(here);
        }

        /// <summary>Los de la banda dueña que siguen en pie cerca de la esquina.</summary>
        int Defenders(Corner c)
        {
            int n = 0;
            float r2 = StreetMath.CaptureClearRadius * StreetMath.CaptureClearRadius;
            foreach (var b in NpcBrain.Everyone)
            {
                if (!b || b.Dead || b.Role != NpcRole.Gang || b.Faction != c.Owner || b.InCrew) continue;
                if (b.Current is NpcBrain.State.Downed or NpcBrain.State.Surrender or NpcBrain.State.Flee or NpcBrain.State.Knocked) continue;
                if ((b.transform.position - c.Position).sqrMagnitude < r2) n++;
            }
            return n;
        }

        void Take(Corner c)
        {
            var from = c.Owner;
            SetOwner(c, FactionCatalog.PlayerFaction);
            c.Capture = 0f;
            NpcMemory.Remember(from, NpcMemory.KillSeconds); // no se les olvida
            MusicCareer.Shared.AddFame(StreetMath.CaptureFame);
            PlayerPhone.Send("Tu bloque", $"La esquina de {c.Name} ya es nuestra. Quítale el sitio a {FactionCatalog.Name(from)} y que se enteren.");
        }

        void SetOwner(Corner c, Faction f)
        {
            if (!c.Spot) return;
            c.Spot.SetFaction(f);
            if (f == c.Original) Overrides.Remove(c.Spot.name);
            else Overrides[c.Spot.name] = f;
        }

        // ---------- Ataques ----------

        void StartAttack()
        {
            var options = new List<Corner>();
            foreach (var c in corners)
                if (c.Owner == FactionCatalog.PlayerFaction && c.Original != FactionCatalog.PlayerFaction && !c.UnderAttack) options.Add(c);
            if (options.Count == 0) return;
            var target = options[Random.Range(0, options.Count)];
            target.UnderAttack = true;
            target.AttackSpawned = false;
            target.Attackers.Clear();
            target.Attacker = FactionCatalog.Hostile(target.Original, FactionCatalog.PlayerFaction) ? target.Original : FactionCatalog.Gangs[Random.Range(0, FactionCatalog.Gangs.Length)];
            if (target.Attacker == FactionCatalog.PlayerFaction) target.Attacker = target.Original;
            target.AttackDeadline = Time.time + StreetMath.AttackWarnSeconds;
            PlayerPhone.Send("Tu bloque", $"¡Los de {FactionCatalog.Name(target.Attacker)} vienen a por la esquina de {target.Name}! Tienes 3 minutos o nos la quitan.");
        }

        void AttackTick(Corner c, float now)
        {
            float d = Flat(c.Position - transform.position);
            if (!c.AttackSpawned)
            {
                if (d < StreetMath.AttackSpawnDistance) SpawnAttackers(c);
                else if (now > c.AttackDeadline) Lose(c);
                return;
            }
            c.Attackers.RemoveAll(b => !b || b.Dead || b.Current is NpcBrain.State.Downed or NpcBrain.State.Surrender or NpcBrain.State.Flee
                                       || Flat(b.transform.position - c.Position) > 80f);
            if (c.Attackers.Count == 0)
            {
                c.UnderAttack = false;
                MusicCareer.Shared.AddFame(StreetMath.DefendFame);
                PlayerPhone.Send("Tu bloque", $"Hemos aguantado la esquina de {c.Name}. Se han ido corriendo.");
                return;
            }
            // Han llegado y tú te has ido lejos: se la quedan.
            if (now > c.AttackDeadline + 120f && d > StreetMath.AttackSpawnDistance) Lose(c);
        }

        void SpawnAttackers(Corner c)
        {
            c.AttackSpawned = true;
            var pop = NpcPopulation.Instance;
            if (!pop)
            {
                Lose(c);
                return;
            }
            int n = StreetMath.AttackersFor(Random.value);
            var dir = (c.Position - transform.position);
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.1f ? dir.normalized : Vector3.forward;
            for (int i = 0; i < n; i++)
            {
                // Al otro lado de la esquina, para que lleguen andando a ella.
                var p = c.Position + dir * 12f + Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * dir * Random.Range(0f, 6f);
                if (!NavMesh.SamplePosition(p, out var hit, 8f, NavMesh.AllAreas)) continue;
                var b = pop.Spawn(c.Attacker, NpcRole.Gang, true, hit.position, true, c.Position);
                if (!b) continue;
                b.Pinned = true;
                if (playerHealth) b.Engage(playerHealth);
                c.Attackers.Add(b);
            }
            if (c.Attackers.Count == 0) Lose(c);
        }

        void Lose(Corner c)
        {
            c.UnderAttack = false;
            foreach (var b in c.Attackers) if (b) b.Pinned = false;
            c.Attackers.Clear();
            SetOwner(c, c.Attacker);
            PlayerPhone.Send("Tu bloque", $"Nos han quitado la esquina de {c.Name}. Ahora es de {FactionCatalog.Name(c.Attacker)}.");
        }

        // ---------- Partida ----------

        /// <summary>«nombre:banda,…» de las esquinas que han cambiado de dueño.</summary>
        public static string Serialize()
        {
            var sb = new StringBuilder();
            foreach (var kv in Overrides) sb.Append(kv.Key).Append(':').Append((int)kv.Value).Append(',');
            return sb.ToString();
        }

        public static void Restore(string text)
        {
            Overrides.Clear();
            if (!string.IsNullOrEmpty(text))
                foreach (var entry in text.Split(','))
                {
                    int colon = entry.LastIndexOf(':');
                    if (colon <= 0 || !int.TryParse(entry.Substring(colon + 1), out int f)) continue;
                    if (!System.Enum.IsDefined(typeof(Faction), f)) continue;
                    Overrides[entry.Substring(0, colon)] = (Faction)f;
                }
            if (Instance) Instance.ApplyOverrides();
        }

        // ---------- HUD ----------

        void OnGUI()
        {
            UiTheme.Use();
            if (capturing == null || GameUi.MenuOpen) return;
            int def = Defenders(capturing);
            string text = def > 0
                ? $"Esquina de {capturing.Name} ({FactionCatalog.Name(capturing.Owner)}): échalos ({def} en pie)"
                : $"Tomando la esquina de {capturing.Name}: {Mathf.FloorToInt(capturing.Capture)} / {StreetMath.CaptureSeconds:0} s";
            var style = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var r = new Rect(Screen.width / 2f - 300f, Screen.height - 120f, 600f, 26f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            GUI.color = def > 0 ? new Color(1f, 0.55f, 0.4f) : new Color(0.6f, 0.9f, 1f);
            GUI.Label(r, text, style);
            GUI.color = Color.white;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
