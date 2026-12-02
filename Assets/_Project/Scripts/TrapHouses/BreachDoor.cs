using System.Collections;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Puerta que se tira a patadas (2026-12-01): la de los pisos trap (al fondo del pasillo) y la de algunas casas.
    /// F da una patada (<see cref="PlayerKick"/>); aguanta <see cref="TrapHouseMath.DoorKicks"/> según la dificultad.
    /// Cada patada retumba (los de dentro lo oyen: <see cref="TrapHouse.Alert"/>) y la última la arranca del marco: la
    /// hoja sale volando (<see cref="Debris"/>), la cámara tiembla y el tiempo va a cámara lenta un momento para entrar.
    /// Cuando la casa se rehace, la puerta vuelve a su sitio (<see cref="Repair"/>).
    /// </summary>
    public sealed class BreachDoor : Interactable
    {
        [SerializeField] Transform leaf;
        [SerializeField] TrapHouse house;
        [SerializeField] int kicksNeeded = 1;
        [Tooltip("Hacia fuera de la puerta (donde está el que patea).")]
        [SerializeField] Vector3 outward = Vector3.back;

        static AudioClip thud, breakClip;
        Vector3 leafPos;
        Quaternion leafRot;
        Transform leafParent;
        int kicks;

        public bool Broken { get; private set; }
        public int Kicks => kicks;
        public int KicksNeeded => kicksNeeded;
        public static bool SlowMotion { get; private set; }

        public override string Prompt => kicksNeeded > 1 ? $"F: patear la puerta ({kicks}/{kicksNeeded})" : "F: patear la puerta";
        public override bool Available => !Broken && leaf;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(Transform leaf, TrapHouse house, int kicksNeeded, Vector3 outwardWorld, float radius)
        {
            this.leaf = leaf;
            this.house = house;
            this.kicksNeeded = Mathf.Max(1, kicksNeeded);
            outward = outwardWorld.normalized;
            this.radius = radius;
        }

        void Awake()
        {
            if (!leaf) return;
            leafParent = leaf.parent;
            leafPos = leaf.localPosition;
            leafRot = leaf.localRotation;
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
            thud ??= ProceduralSfx.Crash();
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
                var block = leaf.GetComponent<UnityEngine.AI.NavMeshObstacle>();
                if (block) block.enabled = false;
                leaf.SetParent(null, true);
                var colliders = by ? by.GetComponentsInChildren<Collider>() : new Collider[0];
                Debris.Launch(leaf.gameObject, 25f, -outward * 7f + Vector3.up * 1.5f, new Vector3(Random.Range(-3f, 3f), Random.Range(-4f, 4f), Random.Range(-2f, 2f)), colliders);
                Destroy(leaf.GetComponent<Debris>()); // es la puerta de la casa: no entra en el tope de trozos
            }
            StartCoroutine(Breach());
        }

        IEnumerator Shudder()
        {
            var basePos = leaf.localPosition;
            for (float t = 0f; t < 0.25f && leaf && !Broken; t += Time.deltaTime)
            {
                leaf.localPosition = basePos + leaf.parent.InverseTransformDirection(-outward) * (0.04f * Mathf.Sin(t * 60f) * (1f - t / 0.25f));
                yield return null;
            }
            if (leaf && !Broken) leaf.localPosition = basePos;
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

        /// <summary>La casa se ha rehecho: puerta nueva y cerrada.</summary>
        public void Repair()
        {
            if (!Broken || !leaf) return;
            Broken = false;
            kicks = 0;
            var body = leaf.GetComponent<Rigidbody>();
            if (body) Destroy(body);
            foreach (var t in leaf.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            leaf.SetParent(leafParent, false);
            leaf.localPosition = leafPos;
            leaf.localRotation = leafRot;
            var block = leaf.GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if (block) block.enabled = true;
        }
    }
}
