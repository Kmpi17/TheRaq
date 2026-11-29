using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Daños que se ven en un coche (petición del usuario, 2026-11-28): los choques abollan la chapa (se hunden los
    /// vértices de la carrocería cerca del golpe, más cuanto más fuerte, <see cref="CarDamageMath.DentDepth"/>) y los
    /// golpes fuertes o los tiros a la altura de las ventanillas rompen los cristales (el habitáculo pasa a un cristal
    /// roto, claro y mate, y saltan unos trozos). Lo añade <see cref="VehicleController"/> en Awake; los tiros llegan por
    /// <see cref="BulletHit"/> (jugador, NPC y coches de banda).
    /// </summary>
    public sealed class CarDamage : MonoBehaviour
    {
        static Material brokenGlass;

        readonly List<MeshFilter> panels = new();
        readonly Dictionary<MeshFilter, Vector3[]> vertices = new();
        Renderer cabin;
        int glassSlot = -1;
        float lastDent;

        public bool GlassBroken { get; private set; }
        /// <summary>Lo que se ha hundido en total (m), para tests.</summary>
        public float TotalDent { get; private set; }

        void Awake()
        {
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                string n = mf.name;
                if (n == "Carroceria" || n == "Habitaculo" || n.StartsWith("Capo") || n.StartsWith("Faldon")) panels.Add(mf);
                if (n == "Habitaculo")
                {
                    cabin = mf.GetComponent<Renderer>();
                    if (cabin)
                    {
                        var mats = cabin.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                            if (mats[i] && mats[i].name.StartsWith("Cristal")) glassSlot = i;
                    }
                }
            }
        }

        /// <summary>Choque a <paramref name="speed"/> m/s en <paramref name="point"/> (mundo), empujando hacia <paramref name="normal"/>.</summary>
        public void OnImpact(Vector3 point, Vector3 normal, float speed)
        {
            if (speed < CarDamageMath.MinDentSpeed || Time.time - lastDent < 0.08f) return;
            lastDent = Time.time;
            Dent(point, normal, CarDamageMath.DentDepth(speed), CarDamageMath.DentRadius(speed));
            if (speed >= CarDamageMath.GlassBreakSpeed) BreakGlass(point);
        }

        /// <summary>Un tiro le da al coche: un bollo pequeño y, a la altura de las ventanillas, el cristal se rompe.</summary>
        public static void BulletHit(Collider hit, Vector3 point, Vector3 dir)
        {
            if (!hit) return;
            var car = hit.GetComponentInParent<CarDamage>();
            if (!car) return;
            car.Dent(point, -dir, 0.015f, 0.12f);
            float h = car.transform.InverseTransformPoint(point).y;
            if (h > CarDamageMath.WindowHeight) car.BreakGlass(point);
        }

        void Dent(Vector3 point, Vector3 pushTowards, float depth, float radius)
        {
            if (depth <= 0f) return;
            foreach (var mf in panels)
            {
                if (!mf) continue;
                var t = mf.transform;
                var localPoint = t.InverseTransformPoint(point);
                var b = mf.sharedMesh.bounds;
                if (b.SqrDistance(localPoint) > radius * radius) continue;
                // La primera vez, una copia propia de la malla (las demás copias del coche no se abollan).
                if (!vertices.TryGetValue(mf, out var verts))
                {
                    if (!mf.sharedMesh.isReadable) continue;
                    var own = Instantiate(mf.sharedMesh);
                    own.name = mf.sharedMesh.name + "_Abollada";
                    mf.sharedMesh = own;
                    verts = own.vertices;
                    vertices[mf] = verts;
                }
                var localPush = t.InverseTransformDirection(-pushTowards).normalized;
                bool changed = false;
                for (int i = 0; i < verts.Length; i++)
                {
                    float d = Vector3.Distance(verts[i], localPoint);
                    if (d > radius) continue;
                    float k = CarDamageMath.Falloff(d, radius) * depth;
                    verts[i] += localPush * k;
                    TotalDent += k;
                    changed = true;
                }
                if (!changed) continue;
                mf.sharedMesh.vertices = verts;
                mf.sharedMesh.RecalculateNormals();
                mf.sharedMesh.RecalculateBounds();
            }
        }

        public void BreakGlass(Vector3 point)
        {
            if (GlassBroken || !cabin || glassSlot < 0) return;
            GlassBroken = true;
            if (!brokenGlass)
            {
                var src = cabin.sharedMaterials[glassSlot];
                brokenGlass = new Material(src) { name = "CristalRoto" };
                brokenGlass.SetColor("_BaseColor", new Color(0.42f, 0.45f, 0.48f));
                if (brokenGlass.HasProperty("_Smoothness")) brokenGlass.SetFloat("_Smoothness", 0.15f);
            }
            var mats = cabin.sharedMaterials;
            mats[glassSlot] = brokenGlass;
            cabin.sharedMaterials = mats;
            // Unos trozos de cristal que saltan y desaparecen.
            for (int i = 0; i < 8; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = "TrozoCristal";
                s.layer = GameLayers.IgnoreRaycast;
                s.transform.position = point + Random.insideUnitSphere * 0.25f;
                s.transform.localScale = new Vector3(0.05f, 0.005f, 0.04f) * Random.Range(0.7f, 1.6f);
                s.transform.rotation = Random.rotation;
                s.GetComponent<Renderer>().sharedMaterial = brokenGlass;
                var rb = s.AddComponent<Rigidbody>();
                rb.mass = 0.02f;
                rb.linearVelocity = Random.insideUnitSphere * 2f + Vector3.up;
                foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(s.GetComponent<Collider>(), c, true);
                Destroy(s, 4f);
            }
        }
    }

    /// <summary>Cuentas de los daños del coche (lógica pura, tests en EditMode).</summary>
    public static class CarDamageMath
    {
        /// <summary>Por debajo (m/s), los choques no abollan.</summary>
        public const float MinDentSpeed = 3.5f;
        /// <summary>A partir de aquí (m/s, unos 40 km/h) un choque rompe los cristales.</summary>
        public const float GlassBreakSpeed = 11f;
        /// <summary>Altura (m, en el coche) desde la que un tiro da en las ventanillas.</summary>
        public const float WindowHeight = 1.0f;

        /// <summary>Cuánto se hunde la chapa en el centro del golpe: 1 cm por m/s por encima del mínimo, hasta 18 cm.</summary>
        public static float DentDepth(float speed) => Mathf.Clamp((speed - MinDentSpeed) * 0.01f, 0f, 0.18f);

        /// <summary>Hasta dónde llega el bollo: de 35 cm a 90 cm.</summary>
        public static float DentRadius(float speed) => Mathf.Lerp(0.35f, 0.9f, Mathf.Clamp01((speed - MinDentSpeed) / 20f));

        /// <summary>Caída suave del bollo desde el centro (1) al borde (0).</summary>
        public static float Falloff(float distance, float radius)
        {
            if (radius <= 0f || distance >= radius) return 0f;
            float x = 1f - distance / radius;
            return x * x * (3f - 2f * x);
        }
    }
}
