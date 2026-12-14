using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Lleva la misión en curso: el paso actual (<see cref="MissionStep"/>), el objetivo en el mapa (icono
    /// <see cref="MapIcon.Objective"/>), el texto arriba en pantalla y el reloj si lo hay. Saca a los enemigos de un paso
    /// <see cref="StepKind.Eliminate"/> al acercarse. Falla si mueres o se acaba el tiempo. Al acabar paga, suma fama a
    /// la carrera musical y pasa a la siguiente (<see cref="Completed"/>, se guarda con la partida). Va en el jugador
    /// (lo añade el <see cref="PlayerPhone"/> si no está).
    /// </summary>
    public sealed class MissionRunner : MonoBehaviour
    {
        /// <summary>Misiones hechas (la siguiente es la de ese índice en <see cref="MissionCatalog"/>).</summary>
        public static int Completed { get; set; }

        public MissionDef Current { get; private set; }
        public int StepIndex { get; private set; }
        public MissionStep Step => Current != null && StepIndex < Current.Steps.Count ? Current.Steps[StepIndex] : null;
        public bool Active => Current != null;
        public Vector3? Target { get; private set; }
        public float StepElapsed => Time.time - stepStart;
        public IReadOnlyList<NpcBrain> Enemies => enemies;

        readonly List<NpcBrain> enemies = new();
        PlayerVitals vitals;
        VehicleEntry entry;
        PlayerInventory inventory;
        MapBlip objective;
        float stepStart, holdTime;
        string banner;
        float bannerUntil;

        void Awake()
        {
            vitals = GetComponent<PlayerVitals>();
            entry = GetComponent<VehicleEntry>();
            inventory = GetComponent<PlayerInventory>();
        }

        public void Begin(MissionDef def)
        {
            if (def == null || Active) return;
            Current = def;
            Say(def.Title.ToUpperInvariant() + "\n" + def.Briefing, 7f);
            StartStep(0);
        }

        void StartStep(int index)
        {
            StepIndex = index;
            stepStart = Time.time;
            holdTime = 0f;
            enemies.Clear();
            var step = Step;
            if (step == null)
            {
                Finish();
                return;
            }
            Target = Resolve(step.Place, transform.position);
            if (Target.HasValue)
            {
                if (!objective)
                {
                    objective = new GameObject("Mision_Objetivo").AddComponent<MapBlip>();
                    objective.Configure(MapIcon.Objective, "Objetivo");
                }
                objective.gameObject.SetActive(true);
                objective.transform.position = Target.Value;
            }
            else if (objective) objective.gameObject.SetActive(false);
        }

        /// <summary>
        /// El punto del sitio: el icono de ese tipo más cercano a <paramref name="from"/> (hay varias tiendas de cada
        /// clase), o el centro del territorio llevado a la acera más cercana.
        /// </summary>
        public static Vector3? Resolve(MissionPlace place, Vector3 from)
        {
            if (place.Icon.HasValue)
            {
                Vector3? best = null;
                float bestSqr = float.MaxValue;
                foreach (var b in MapBlip.All)
                {
                    if (!b || b.Icon != place.Icon.Value) continue;
                    float sqr = (b.transform.position - from).sqrMagnitude;
                    if (sqr < bestSqr) { bestSqr = sqr; best = b.transform.position; }
                }
                return best;
            }
            if (place.Territory != Faction.None)
            {
                var c = FactionCatalog.Center(place.Territory);
                var p = new Vector3(c.x, 0f, c.y);
                return NavMesh.SamplePosition(p, out var hit, 40f, NavMesh.AllAreas) ? hit.position : p;
            }
            return null;
        }

        void Update()
        {
            if (!Active) return;
            var step = Step;
            if (vitals && vitals.Dead)
            {
                Fail("Has caído");
                return;
            }
            if (step.TimeLimit > 0f && StepElapsed > step.TimeLimit)
            {
                Fail("Se acabó el tiempo");
                return;
            }
            if (Check(step, Time.deltaTime)) StartStep(StepIndex + 1);
        }

        /// <summary>Si el paso está hecho (público para los tests: <paramref name="dt"/> es el tiempo que pasa).</summary>
        public bool Check(MissionStep step, float dt)
        {
            bool driving = entry && entry.IsDriving;
            var pos = transform.position;
            switch (step.Kind)
            {
                case StepKind.GetCar:
                    return driving;
                case StepKind.GoTo:
                    if (Target.HasValue && MissionMath.Inside(pos, Target.Value, step.Radius)) holdTime += dt;
                    else holdTime = 0f;
                    return holdTime >= step.Seconds;
                case StepKind.DriveTo:
                    return driving && Target.HasValue && MissionMath.Inside(pos, Target.Value, step.Radius);
                case StepKind.LoseWanted:
                    return !WantedSystem.Instance || WantedSystem.Instance.Level == 0;
                case StepKind.Eliminate:
                    if (enemies.Count == 0)
                    {
                        if (Target.HasValue && (pos - Target.Value).sqrMagnitude < MissionMath.SpawnDistance * MissionMath.SpawnDistance) SpawnEnemies(step);
                        return false;
                    }
                    foreach (var e in enemies)
                        if (e && !e.Dead) return false;
                    return true;
            }
            return false;
        }

        /// <summary>Saca a los enemigos del paso (también para los tests).</summary>
        public void SpawnEnemies(MissionStep step)
        {
            var pop = NpcPopulation.Instance;
            if (!pop || !Target.HasValue) return;
            for (int i = 0; i < step.Count; i++)
            {
                var p = MissionMath.Ring(Target.Value, i, step.Count, 3f);
                if (NavMesh.SamplePosition(p, out var hit, 6f, NavMesh.AllAreas)) p = hit.position;
                var to = Target.Value - p;
                var b = pop.Spawn(step.Enemy, NpcRole.Gang, true, p, false, default, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                if (!b) continue;
                b.Pinned = true;
                b.MaybeModWeapon(); // uno de cada tres, con piezas en el arma
                enemies.Add(b);
            }
        }

        void Finish()
        {
            var def = Current;
            Current = null;
            Target = null;
            if (objective) objective.gameObject.SetActive(false);
            Completed = Mathf.Max(Completed, IndexOf(def) + 1);
            if (inventory) inventory.AddMoney(def.Reward);
            var career = MusicCareer.Shared;
            career.AddFame(def.Fame);
            career.Save();
            Say($"MISIÓN SUPERADA · +{def.Reward} $ · +{def.Fame} de fama\n{def.Done}", 7f);
            Unpin();
        }

        public void Fail(string why)
        {
            if (!Active) return;
            Say($"MISIÓN FALLIDA: {why}\nLlama otra vez a Teddy desde el móvil del estudio.", 6f);
            Current = null;
            Target = null;
            if (objective) objective.gameObject.SetActive(false);
            Unpin();
        }

        void Unpin()
        {
            foreach (var e in enemies)
                if (e) e.Pinned = false; // ya los quita la población como a cualquiera
            enemies.Clear();
        }

        static int IndexOf(MissionDef def)
        {
            for (int i = 0; i < MissionCatalog.All.Count; i++)
                if (MissionCatalog.All[i] == def) return i;
            return -1;
        }

        void Say(string text, float seconds)
        {
            banner = text;
            bannerUntil = Time.time + seconds;
        }

        GUIStyle style, small;

        void OnGUI()
        {
            UiTheme.Use();
            if (GameUi.MenuOpen) return;
            if (!Active && Time.time >= bannerUntil) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.UpperCenter, wordWrap = true, normal = { textColor = UiTheme.Accent }, font = UiKit.LegacyFont(UiKit.Face.Button) };
            small ??= new GUIStyle(style) { fontSize = 21, normal = { textColor = Color.white } };
            float w = Mathf.Min(760f, UiTheme.ScreenW - 40f), x = (UiTheme.ScreenW - w) / 2f;
            if (Time.time < bannerUntil) Shadowed(new Rect(x, UiTheme.ScreenH * 0.22f, w, 90f), banner, style);
            var step = Step;
            if (step == null) return;
            string text = step.Text;
            if (step.Kind == StepKind.Eliminate && enemies.Count > 0)
            {
                int left = 0;
                foreach (var e in enemies) if (e && !e.Dead) left++;
                text += $" ({left} quedan)";
            }
            if (step.Kind == StepKind.GoTo && holdTime > 0f) text += $" … {Mathf.CeilToInt(step.Seconds - holdTime)}";
            var rem = MissionMath.Remaining(step.TimeLimit, StepElapsed);
            if (rem.HasValue) text += $"   ⏱ {Mathf.FloorToInt(rem.Value / 60f)}:{Mathf.FloorToInt(rem.Value % 60f):00}";
            if (Target.HasValue) text += $"   ({Mathf.RoundToInt(Vector3.Distance(transform.position, Target.Value))} m)";
            Shadowed(new Rect(x, 12f, w, 30f), text, small);
        }

        static void Shadowed(Rect r, string text, GUIStyle s)
        {
            var old = s.normal.textColor;
            s.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, s);
            s.normal.textColor = old;
            GUI.Label(r, text, s);
        }
    }
}
