using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Interior de una tienda (lo hace el generador, <c>PrototypeSceneBuilder.ShopInteriors</c>): sabe si el jugador está
    /// dentro (<see cref="Contains"/>, una caja en coordenadas del local), saca al dependiente detrás del mostrador cuando
    /// el jugador se acerca con la tienda abierta y lo quita cuando se aleja, y no deja bajar la persiana con el jugador
    /// dentro (<see cref="ShopHours.HoldOpen"/>). Si matan al dependiente, la tienda no atiende hasta que se reponga
    /// (cuando el jugador se va lejos y vuelve otro día).
    /// </summary>
    public sealed class ShopInterior : MonoBehaviour
    {
        [SerializeField] ShopHours hours;
        [SerializeField] Vector3 roomCenter;   // local
        [SerializeField] Vector3 roomSize;     // local
        [SerializeField] Transform clerkPost;  // donde está el dependiente; su forward mira a la tienda
        [Tooltip("El dependiente no se deja atracar: si le apuntan o le disparan, saca la escopeta (el armero).")]
        [SerializeField] bool defends;

        public const float ClerkSpawnRange = 45f, ClerkDespawnRange = 70f;
        /// <summary>Lo que tarda en ponerse otro dependiente si matan al de turno (segundos de juego real: medio día).</summary>
        public const float ReplaceClerkSeconds = 600f;

        NpcBrain clerk;
        float clerkKilledAt = -1e9f;
        float nextCheck;
        Transform player;

        public NpcBrain Clerk => clerk;
        public bool HasClerk => clerk && !clerk.Dead;
        /// <summary>Han matado al dependiente y aún no hay otro.</summary>
        public bool ClerkKilled => (clerk && clerk.Dead) || Time.time - clerkKilledAt < ReplaceClerkSeconds;
        public bool PlayerInside { get; private set; }
        public ShopHours Hours => hours;
        public Transform ClerkPost => clerkPost;
        public bool Defends => defends;
        public Vector3 RoomCenter => roomCenter;
        public Vector3 RoomSize => roomSize;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(ShopHours hours, Vector3 roomCenter, Vector3 roomSize, Transform clerkPost, bool defends = false)
        {
            this.defends = defends;
            this.hours = hours;
            this.roomCenter = roomCenter;
            this.roomSize = roomSize;
            this.clerkPost = clerkPost;
        }

        /// <summary>¿Está este punto dentro de la tienda?</summary>
        public bool Contains(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world) - roomCenter;
            return Mathf.Abs(p.x) <= roomSize.x / 2f && p.y >= -roomSize.y / 2f - 0.5f && p.y <= roomSize.y / 2f && Mathf.Abs(p.z) <= roomSize.z / 2f;
        }

        void Update()
        {
            if (!player)
            {
                var go = GameObject.FindWithTag("Player");
                if (!go) return;
                player = go.transform;
            }
            PlayerInside = Contains(player.position);
            if (hours) hours.HoldOpen = PlayerInside;

            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            if (clerk && clerk.Dead)
            {
                clerkKilledAt = Time.time;
                return; // el cuerpo se queda (lo quita la población como cualquier otro)
            }
            // Desde el centro de la sala, no desde el objeto: el sótano del armero está en coordenadas del mundo y su
            // objeto queda en el origen, a 200 m (bug 2026-12-06: el armero nunca salía).
            float d = Vector3.Distance(player.position, transform.TransformPoint(roomCenter));
            bool open = !hours || hours.IsOpen || PlayerInside;
            if (!clerk && open && d < ClerkSpawnRange && Time.time - clerkKilledAt >= ReplaceClerkSeconds) SpawnClerk();
            else if (clerk && (d > ClerkDespawnRange || (!open && !PlayerInside)))
            {
                if (NpcPopulation.Instance) NpcPopulation.Instance.Release(clerk);
                else Destroy(clerk.gameObject);
                clerk = null;
            }
        }

        /// <summary>Saca al dependiente ya (también para los tests).</summary>
        public NpcBrain SpawnClerk()
        {
            var pop = NpcPopulation.Instance;
            if (!pop || !clerkPost) return null;
            clerk = pop.Spawn(Faction.None, NpcRole.Civilian, false, clerkPost.position, false, default, clerkPost.eulerAngles.y);
            if (clerk) clerk.InitClerk(this, clerkPost.position, clerkPost.forward);
            return clerk;
        }

        void OnDisable()
        {
            if (hours) hours.HoldOpen = false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(roomCenter, roomSize);
        }
    }
}
