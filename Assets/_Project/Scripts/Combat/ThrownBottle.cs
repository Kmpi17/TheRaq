using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Botella lanzada (apuntar y pegar con la botella equipada, <see cref="PlayerCombat"/>). Vuela con física y se rompe
    /// en lo primero que toca: si es alguien, le hace <see cref="Damage"/> como un golpe (en la cabeza duele más,
    /// <see cref="DamageModel"/>) y avisa a los NPC (<see cref="NpcAlerts.Hit"/>); si no, solo hace ruido, lo justo
    /// para distraer a los de alrededor.
    /// </summary>
    public sealed class ThrownBottle : MonoBehaviour
    {
        public const float Damage = 15f;
        public const float Speed = 17f;

        GameObject thrower;
        bool broken;
        static AudioClip glassClip;
        static Material glassMat;

        /// <summary>Crea la botella en <paramref name="from"/> y la lanza hacia <paramref name="target"/> con una parábola corta.</summary>
        public static ThrownBottle Launch(Vector3 from, Vector3 target, GameObject thrower)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "BotellaLanzada";
            go.transform.localScale = new Vector3(0.08f, 0.13f, 0.08f);
            go.transform.position = from;
            if (!glassMat)
            {
                glassMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                glassMat.SetColor("_BaseColor", new Color(0.18f, 0.38f, 0.16f));
            }
            go.GetComponent<Renderer>().sharedMaterial = glassMat;
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.4f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = CombatMath.ThrowVelocity(from, target, Speed);
            body.angularVelocity = new Vector3(Random.Range(8f, 14f), Random.Range(-3f, 3f), 0f);
            var b = go.AddComponent<ThrownBottle>();
            b.thrower = thrower;
            if (thrower)
                foreach (var mine in thrower.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(go.GetComponent<Collider>(), mine, true);
            Destroy(go, 6f);
            return b;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (broken) return;
            broken = true;
            var point = collision.GetContact(0).point;
            var dir = GetComponent<Rigidbody>().linearVelocity.normalized;
            var victim = collision.collider.GetComponentInParent<Health>();
            if (victim && !victim.IsDead)
            {
                victim.TakeDamage(new DamageInfo(Damage, DamageKind.Melee, point, dir, thrower));
                NpcAlerts.Hit(point, thrower, victim.gameObject);
            }
            else NpcAlerts.Report(point, thrower, null, 9f); // el ruido de cristales: se giran a mirar
            glassClip ??= ProceduralSfx.Glass();
            AudioSource.PlayClipAtPoint(glassClip, point, 0.8f);
            Destroy(gameObject);
        }
    }
}
