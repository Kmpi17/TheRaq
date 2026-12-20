using System.Collections;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Puerta que se tira a patadas (2026-12-01): la de los pisos trap (al fondo del pasillo) y la de algunas casas.
    /// F da una patada (<see cref="PlayerKick"/>); aguanta <see cref="TrapHouseMath.DoorKicks"/> según la dificultad.
    /// Cada patada retumba (los de dentro lo oyen: <see cref="TrapHouse.Alert"/>) y la última revienta el cerrojo: la hoja
    /// gira de golpe sobre sus bisagras hacia dentro, da contra la pared y rebota (2026-12-03: antes salía volando; el
    /// usuario no quiere puertas que desaparezcan o se desplacen), el cerrojo y la tranca saltan, la cámara tiembla y el
    /// tiempo va a cámara lenta un momento para entrar. Cuando la casa se rehace, la puerta vuelve a su sitio
    /// (<see cref="Repair"/>).
    /// </summary>
    public sealed class BreachDoor : Interactable
    {
        [Tooltip("Pivote en el canto de las bisagras; la hoja cuelga de él.")]
        [SerializeField] Transform leaf;
        [Tooltip("Grados que gira la hoja al reventar (el signo dice hacia qué lado: hacia dentro).")]
        [SerializeField] float openAngle = 95f;
        [SerializeField] TrapHouse house;
        [SerializeField] int kicksNeeded = 1;
        [Tooltip("Hacia fuera de la puerta (donde está el que patea).")]
        [SerializeField] Vector3 outward = Vector3.back;

        static AudioClip thud, breakClip;
        Vector3 leafPos;
        Quaternion leafRot;
        int kicks;
        Coroutine swing;
        // Lo que va atornillado a la hoja y salta al reventar (cerrojos, tranca): dónde estaba, para ponerlo al rehacer.
        readonly System.Collections.Generic.List<(Transform part, Transform parent, Vector3 pos, Quaternion rot)> fittings = new();

        public bool Broken { get; private set; }
        public int Kicks => kicks;
        public int KicksNeeded => kicksNeeded;
        public static bool SlowMotion { get; private set; }
        /// <summary>El pivote de la hoja (las bisagras).</summary>
        public Transform Hinge => leaf;
        public float OpenAngle => openAngle;
        /// <summary>Hacia la calle (o el pasillo), en horizontal.</summary>
        public Vector3 Outward => outward;

        public override string Prompt => kicksNeeded > 1 ? $"F: patear la puerta ({kicks}/{kicksNeeded})" : "F: patear la puerta";
        public override bool Available => !Broken && leaf;

        /// <summary>Lo usa el generador. <paramref name="hinge"/> es el pivote de las bisagras, con la hoja dentro.</summary>
        public void Configure(Transform hinge, float openAngle, TrapHouse house, int kicksNeeded, Vector3 outwardWorld, float radius)
        {
            leaf = hinge;
            this.openAngle = openAngle;
            this.house = house;
            this.kicksNeeded = Mathf.Max(1, kicksNeeded);
            outward = outwardWorld.normalized;
            this.radius = radius;
        }

        void Awake()
        {
            if (!leaf) return;
            leafPos = leaf.localPosition;
            leafRot = leaf.localRotation;
            foreach (var t in leaf.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Cerrojo") || t.name.StartsWith("Barra"))
                    fittings.Add((t, t.parent, t.localPosition, t.localRotation));
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Broken) return;
            var kick = player.GetComponent<PlayerKick>();
            if (!kick) kick = player.gameObject.AddComponent<PlayerKick>();
            kick.Kick(-outward, () => Impact(player.gameObject));
        }

        /// <summary>La patada llega (público para los tests).</summary>
        public void Impact(GameObject by)
        {
            if (Broken) return;
            kicks++;
            thud ??= ProceduralSfx.Crash(false, 0);
            breakClip ??= ProceduralSfx.WoodBreak();
            AudioSource.PlayClipAtPoint(thud, transform.position, 1f);
            ThirdPersonCamera.Shake(kicks >= kicksNeeded ? 0.6f : 0.3f);
            NpcAlerts.Report(transform.position, by, null, 25f);
            if (house) house.Alert(kicks >= kicksNeeded ? "Han reventado la puerta" : "Han oído los golpes en la puerta", transform.position);
            if (kicks < kicksNeeded)
            {
                if (leaf) StartCoroutine(Shudder());
                return;
            }
            Broken = true;
            AudioSource.PlayClipAtPoint(breakClip, transform.position, 1f);
            if (leaf)
            {
                // La hoja cortaba la malla de navegación (NavMeshObstacle): abierta, la gente puede salir a por ti.
                foreach (var block in leaf.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>()) block.enabled = false;
                // El collider fuera mientras gira (no empuja ni atrapa a nadie) y de vuelta cuando ya está contra la pared.
                SetColliders(false);
                // Saltan el cerrojo y la tranca.
                var ignore = by ? by.GetComponentsInChildren<Collider>() : new Collider[0];
                foreach (var (part, _, _, _) in fittings)
                {
                    if (!part) continue;
                    part.SetParent(null, true);
                    if (!part.GetComponent<Collider>()) part.gameObject.AddComponent<BoxCollider>();
                    Debris.Launch(part.gameObject, 2f, -outward * Random.Range(2.5f, 4.5f) + Vector3.up * Random.Range(0.5f, 1.5f),
                        Random.insideUnitSphere * 8f, ignore);
                }
                if (swing != null) StopCoroutine(swing);
                swing = StartCoroutine(SlamOpen());
            }
            StartCoroutine(Breach());
        }

        void SetColliders(bool on)
        {
            foreach (var c in leaf.GetComponentsInChildren<Collider>(true))
                if (!fittings.Exists(f => f.part && c.transform.IsChildOf(f.part))) c.enabled = on;
        }

        /// <summary>La hoja gira de golpe sobre las bisagras (<see cref="DoorMath.Slam"/>), en tiempo real (va en cámara lenta).</summary>
        IEnumerator SlamOpen()
        {
            var basePos = leafPos;
            for (float t = 0f; t < DoorMath.SlamSeconds && leaf && Broken; t += Time.unscaledDeltaTime)
            {
                leaf.localPosition = basePos;
                leaf.localRotation = leafRot * Quaternion.AngleAxis(openAngle * DoorMath.Slam(t / DoorMath.SlamSeconds), Vector3.up);
                yield return null;
            }
            if (!leaf || !Broken) yield break;
            leaf.localRotation = leafRot * Quaternion.AngleAxis(openAngle, Vector3.up);
            SetColliders(true);
            swing = null;
        }

        IEnumerator Shudder()
        {
            for (float t = 0f; t < 0.25f && leaf && !Broken; t += Time.deltaTime)
            {
                // Se dobla un poco hacia dentro sobre las bisagras y vuelve, temblando.
                float a = 4f * Mathf.Sin(t * 60f) * (1f - t / 0.25f);
                leaf.localRotation = leafRot * Quaternion.AngleAxis(Mathf.Sign(openAngle) * Mathf.Abs(a), Vector3.up);
                yield return null;
            }
            if (leaf && !Broken) leaf.localRotation = leafRot;
        }

        /// <summary>Cámara lenta al reventar la puerta, para entrar.</summary>
        IEnumerator Breach()
        {
            if (Time.timeScale < 0.99f || GameUi.MenuOpen) yield break;
            SlowMotion = true;
            Time.timeScale = 0.35f;
            Time.fixedDeltaTime = 0.02f * 0.35f;
            yield return new WaitForSecondsRealtime(1.1f);
            if (!GameUi.MenuOpen) Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            SlowMotion = false;
        }

        /// <summary>La casa se ha rehecho: puerta nueva y cerrada, con su cerrojo y su tranca.</summary>
        public void Repair()
        {
            if (!Broken || !leaf) return;
            Broken = false;
            kicks = 0;
            if (swing != null) StopCoroutine(swing);
            swing = null;
            leaf.localPosition = leafPos;
            leaf.localRotation = leafRot;
            foreach (var (part, parent, pos, rot) in fittings)
            {
                if (!part || !parent) continue;
                var body = part.GetComponent<Rigidbody>();
                if (body) Destroy(body);
                var debris = part.GetComponent<Debris>();
                if (debris) Destroy(debris);
                foreach (var t in part.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = parent.gameObject.layer;
                part.SetParent(parent, false);
                part.SetLocalPositionAndRotation(pos, rot);
            }
            SetColliders(true);
            foreach (var block in leaf.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>()) block.enabled = true;
        }
    }
}
