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
    /// <para>Daño acumulado (2026-12-02, petición del usuario: «daños visuales progresivos … que no desaparezcan»):
    /// cada golpe suma a <see cref="Damage"/> (0–1); los parachoques se aflojan y se tuercen (con uno muy fuerte se quedan
    /// colgando), los faros y pilotos cercanos se rompen, y con el coche tocado sale humo del motor (gris y, muy tocado,
    /// negro). Cada vértice se hunde como mucho <see cref="CarDamageMath.MaxVertexDent"/> por muchos golpes que lleve. Todo
    /// se hace solo en el golpe (nada por fotograma): copia de la malla la primera vez y un sistema de partículas.</para>
    /// </summary>
    public sealed class CarDamage : MonoBehaviour
    {
        static Material brokenGlass;

        readonly List<MeshFilter> panels = new();
        readonly Dictionary<MeshFilter, Vector3[]> vertices = new();
        readonly Dictionary<MeshFilter, Vector3[]> original = new();
        readonly List<Transform> bumpers = new();
        readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> bumperRest = new();
        readonly List<Renderer> lamps = new();
        readonly HashSet<Renderer> brokenLamps = new();
        static Material brokenLamp, smokeMaterial;
        static bool smokeLooked;
        ParticleSystem smoke;
        float bounds = 2.3f;
        Renderer cabin;
        int glassSlot = -1;
        float lastDent;

        public bool GlassBroken { get; private set; }
        /// <summary>Lo que se ha hundido en total (m), para tests.</summary>
        public float TotalDent { get; private set; }
        /// <summary>Daño acumulado del coche (0 nuevo, 1 hecho polvo).</summary>
        public float Damage { get; private set; }
        public int BrokenLamps => brokenLamps.Count;
        public bool Smoking => smoke && smoke.isPlaying;

        void Awake()
        {
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                string n = mf.name;
                if (n == "Carroceria" || n == "Habitaculo" || n.StartsWith("Capo") || n.StartsWith("Faldon")) panels.Add(mf);
                if (n == "Paragolpes")
                {
                    bumpers.Add(mf.transform);
                    bumperRest[mf.transform] = (mf.transform.localPosition, mf.transform.localRotation);
                }
                if ((n == "Faro" || n == "Piloto") && mf.TryGetComponent<Renderer>(out var lr)) lamps.Add(lr);
                if (n == "Carroceria") bounds = Mathf.Max(1.5f, mf.sharedMesh.bounds.extents.z);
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
            Damage = Mathf.Min(1f, Damage + CarDamageMath.DamageFrom(speed));
            LoosenBumpers(point, normal, speed);
            BreakLamps(point, speed);
            UpdateSmoke();
        }

        /// <summary>El parachoques cerca del golpe se mete hacia dentro y se tuerce; uno muy fuerte lo deja colgando.</summary>
        void LoosenBumpers(Vector3 point, Vector3 pushTowards, float speed)
        {
            float severity = Mathf.Clamp01((speed - CarDamageMath.MinDentSpeed) / 18f);
            foreach (var b in bumpers)
            {
                if (!b || (b.position - point).sqrMagnitude > 1.3f * 1.3f) continue;
                var rest = bumperRest[b];
                var localPush = b.parent ? b.parent.InverseTransformDirection(-pushTowards) : -pushTowards;
                localPush.y = 0f;
                var pos = b.localPosition + localPush.normalized * (0.06f * severity);
                // Lo que se ha movido de su sitio, con tope (que no se meta dentro del coche).
                pos = rest.pos + Vector3.ClampMagnitude(pos - rest.pos, 0.16f);
                b.localPosition = pos;
                float side = Mathf.Sign(b.parent ? b.parent.InverseTransformPoint(point).x : 1f);
                var tilt = Quaternion.Euler(Random.Range(-3f, 3f) * severity, 0f, side * Random.Range(3f, 9f) * severity);
                if (speed >= CarDamageMath.GlassBreakSpeed + 5f) tilt = Quaternion.Euler(0f, 0f, side * 14f) * tilt; // colgando
                var rot = tilt * b.localRotation;
                if (Quaternion.Angle(rest.rot, rot) < 22f) b.localRotation = rot;
            }
        }

        /// <summary>Los faros y pilotos a menos de 70 cm del golpe se rompen (se apagan: cristal oscuro).</summary>
        void BreakLamps(Vector3 point, float speed)
        {
            if (speed < CarDamageMath.LampBreakSpeed) return;
            foreach (var r in lamps)
            {
                if (!r || brokenLamps.Contains(r) || (r.bounds.center - point).sqrMagnitude > 0.7f * 0.7f) continue;
                if (!brokenLamp)
                {
                    brokenLamp = new Material(r.sharedMaterial) { name = "FaroRoto" };
                    brokenLamp.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.12f));
                    brokenLamp.DisableKeyword("_EMISSION");
                    if (brokenLamp.HasProperty("_EmissionColor")) brokenLamp.SetColor("_EmissionColor", Color.black);
                }
                r.sharedMaterial = brokenLamp;
                brokenLamps.Add(r);
            }
        }

        /// <summary>Humo del motor según el daño acumulado: nada, gris fino, negro y espeso.</summary>
        void UpdateSmoke()
        {
            var level = CarDamageMath.SmokeLevel(Damage);
            if (level == 0) return;
            if (!smoke)
            {
                if (!smokeLooked)
                {
                    smokeLooked = true;
                    var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (shader)
                    {
                        smokeMaterial = new Material(shader) { name = "HumoMotor" };
                        smokeMaterial.SetFloat("_Surface", 1f); // transparente
                        smokeMaterial.SetOverrideTag("RenderType", "Transparent");
                        smokeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        smokeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        smokeMaterial.SetInt("_ZWrite", 0);
                        smokeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        smokeMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    }
                }
                if (!smokeMaterial) return;
                var go = new GameObject("HumoMotor") { layer = GameLayers.IgnoreRaycast };
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.95f, bounds * 0.7f);
                smoke = go.AddComponent<ParticleSystem>();
                smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = smoke.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 60;
                main.gravityModifier = -0.05f;
                var shape = smoke.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.25f;
                var size = smoke.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
                var fade = smoke.colorOverLifetime;
                fade.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0f, 1f) });
                fade.color = g;
                smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMaterial;
            }
            var m = smoke.main;
            m.startColor = level >= 2 ? new Color(0.12f, 0.12f, 0.12f) : new Color(0.6f, 0.6f, 0.62f);
            var emission = smoke.emission;
            emission.rateOverTime = level >= 2 ? 18f : 6f;
            if (!smoke.isPlaying) smoke.Play();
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
                    own.MarkDynamic();
                    mf.sharedMesh = own;
                    verts = own.vertices;
                    vertices[mf] = verts;
                    original[mf] = (Vector3[])verts.Clone();
                }
                var rest = original[mf];
                var localPush = t.InverseTransformDirection(-pushTowards).normalized;
                bool changed = false;
                for (int i = 0; i < verts.Length; i++)
                {
                    float d = Vector3.Distance(verts[i], localPoint);
                    if (d > radius) continue;
                    float k = CarDamageMath.Falloff(d, radius) * depth;
                    // Los golpes se suman, pero cada punto se hunde como mucho MaxVertexDent (no se da la vuelta la chapa).
                    var moved = Vector3.ClampMagnitude(verts[i] + localPush * k - rest[i], CarDamageMath.MaxVertexDent);
                    TotalDent += (moved - (verts[i] - rest[i])).magnitude;
                    verts[i] = rest[i] + moved;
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
        /// <summary>A partir de aquí (m/s, unos 25 km/h) un golpe rompe los faros y pilotos de al lado.</summary>
        public const float LampBreakSpeed = 7f;
        /// <summary>Lo más que se hunde un punto de la chapa sumando todos los golpes (m).</summary>
        public const float MaxVertexDent = 0.3f;

        /// <summary>Daño que suma un choque (0–1): un golpe a 50 km/h, un 18 %; uno a 100, un 45 %.</summary>
        public static float DamageFrom(float speed) => Mathf.Clamp01((speed - MinDentSpeed) / 55f);

        /// <summary>Humo según el daño acumulado: 0 nada; 1 gris (desde el 40 %); 2 negro (desde el 75 %).</summary>
        public static int SmokeLevel(float damage) => damage >= 0.75f ? 2 : damage >= 0.4f ? 1 : 0;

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
