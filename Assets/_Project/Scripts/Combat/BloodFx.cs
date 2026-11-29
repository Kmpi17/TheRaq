using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// La sangre (petición del usuario, 2026-11-22: "realista contenida", estilo PS2, sin vísceras). Todo en código, sin
    /// assets: las texturas de las manchas se pintan al vuelo.
    /// <list type="bullet">
    /// <item>Bala que da en un personaje (<see cref="BulletHit"/>): salpicadura de gotas (partículas con gravedad) hacia
    /// donde iba la bala y algo hacia atrás, una mancha en el suelo donde caen y otra en la ropa, pegada al hueso donde dio
    /// (se mueve con él).</item>
    /// <item>Puñetazo en la cara (<see cref="MeleeHit"/>): unas pocas gotas, sin manchas.</item>
    /// <item>Mientras sangra (<see cref="Health"/>, <see cref="WoundState"/>): gotas en el suelo (<see cref="Drip"/>),
    /// que dejan rastro si anda o se arrastra.</item>
    /// <item>Al morir de un tiro o desangrado: un charco que crece despacio bajo el cuerpo (<see cref="StartPool"/>).</item>
    /// </list>
    /// Las manchas del suelo son las últimas <see cref="MaxDecals"/> (las viejas se reciclan); las de la ropa, como mucho
    /// <see cref="MaxStains"/> por personaje, y se quitan al revivir (<see cref="ClearStains"/>).
    /// </summary>
    public static class BloodFx
    {
        public const int MaxDecals = 90;
        public const int MaxStains = 8;
        public const string StainName = "ManchaSangre", PoolName = "CharcoSangre";

        static readonly Color Fresh = new(0.42f, 0.02f, 0.03f);
        static readonly Color Dried = new(0.24f, 0.015f, 0.02f);
        // Lo que no recibe manchas: el jugador (2), los coches (6) y los personajes (7).
        static readonly int GroundMask = ~((1 << 2) | (1 << 6) | (1 << 7));

        static ParticleSystem particles;
        static Material splatMat, dropMat, stainMat, poolMat, particleMat;
        static readonly Queue<GameObject> decals = new();
        static Mesh quad;

        /// <summary>Apagado (tests que miden otra cosa). No pinta nada pero no rompe la lógica.</summary>
        public static bool Disabled { get; set; }

        // ---------- Lo que se llama desde el combate ----------

        public static void BulletHit(Health victim, Vector3 point, Vector3 direction, Transform bone, BodyZone zone)
        {
            if (Disabled) return;
            var dir = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.forward;
            int count = zone == BodyZone.Head ? 26 : zone == BodyZone.Torso || zone == BodyZone.Unknown ? 18 : 12;
            Spray(point, dir, count, 1.2f, 3.2f);
            Spray(point, -dir, count / 3, 0.4f, 1.2f); // un poco hacia atrás, por donde entró
            // Donde caen las gotas, una mancha en el suelo (y otra pequeña al pie del herido).
            Ground(point + dir * Random.Range(0.4f, 1.3f) + Random.insideUnitSphere * 0.15f, Random.Range(0.28f, 0.55f), splatMat);
            if (Random.value < 0.6f) Ground(point + Random.insideUnitSphere * 0.25f, Random.Range(0.12f, 0.22f), dropMat);
            if (victim && bone) Stain(victim, bone, point, -dir);
            if (victim && victim.IsDead) StartPool(victim);
        }

        public static void MeleeHit(Vector3 point, Vector3 direction)
        {
            if (Disabled) return;
            Spray(point, direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.forward, 5, 0.6f, 1.6f);
        }

        /// <summary>Una gota en el suelo bajo <paramref name="from"/> (sangrando).</summary>
        public static void Drip(Vector3 from)
        {
            if (Disabled) return;
            Ground(from, Random.Range(0.05f, 0.11f), dropMat);
        }

        /// <summary>Charco bajo el cuerpo: crece despacio. Uno por personaje; se quita con él (o al revivir).</summary>
        public static void StartPool(Health corpse)
        {
            if (Disabled || !corpse) return;
            if (corpse.transform.Find(PoolName)) return;
            corpse.gameObject.AddComponent<BloodPool>();
        }

        /// <summary>Quita las manchas de la ropa y el charco (al revivir).</summary>
        public static void ClearStains(Health h)
        {
            if (!h) return;
            foreach (var t in h.GetComponentsInChildren<Transform>(true))
                if (t && (t.name == StainName || t.name == PoolName)) Object.Destroy(t.gameObject);
            var pool = h.GetComponent<BloodPool>();
            if (pool) Object.Destroy(pool);
        }

        // ---------- Piezas ----------

        static void Spray(Vector3 point, Vector3 dir, int count, float minSpeed, float maxSpeed)
        {
            EnsureParticles();
            if (!particles) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var v = (dir + Random.insideUnitSphere * 0.55f + Vector3.up * 0.25f).normalized * Random.Range(minSpeed, maxSpeed);
                p.position = point + Random.insideUnitSphere * 0.03f;
                p.velocity = v;
                p.startSize = Random.Range(0.015f, 0.05f);
                p.startLifetime = Random.Range(0.35f, 0.8f);
                p.startColor = Color.Lerp(Fresh, Dried, Random.value * 0.4f);
                particles.Emit(p, 1);
            }
        }

        static void Ground(Vector3 above, float size, Material mat)
        {
            EnsureMaterials();
            if (!Physics.Raycast(above + Vector3.up * 0.3f, Vector3.down, out var hit, 3f, GroundMask, QueryTriggerInteraction.Ignore)) return;
            if (hit.normal.y < 0.5f) return; // solo en el suelo
            var go = Decal("SangreSuelo", mat, hit.point + hit.normal * (0.004f + Random.value * 0.004f), hit.normal, size);
            decals.Enqueue(go);
            while (decals.Count > MaxDecals)
            {
                var old = decals.Dequeue();
                if (old) Object.Destroy(old);
            }
        }

        static void Stain(Health victim, Transform bone, Vector3 point, Vector3 outward)
        {
            EnsureMaterials();
            int n = 0;
            foreach (var t in victim.GetComponentsInChildren<Transform>(true)) if (t.name == StainName) n++;
            if (n >= MaxStains) return;
            var go = Decal(StainName, stainMat, point + outward * 0.012f, outward, Random.Range(0.07f, 0.12f));
            go.transform.SetParent(bone, true);
            go.layer = bone.gameObject.layer;
        }

        static GameObject Decal(string name, Material mat, Vector3 position, Vector3 normal, float size)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = Quad();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        static Mesh Quad()
        {
            if (quad) return quad;
            quad = new Mesh { name = "QuadSangre" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quad.RecalculateBounds();
            return quad;
        }

        // ---------- Materiales y texturas (se pintan una vez) ----------

        static void EnsureMaterials()
        {
            if (splatMat) return;
            splatMat = DecalMaterial("SangreSalpicadura", SplatTexture(64, 7, 11), Fresh, 0.75f);
            dropMat = DecalMaterial("SangreGota", SplatTexture(32, 2, 23), Fresh, 0.75f);
            stainMat = DecalMaterial("SangreRopa", SplatTexture(32, 3, 37), Dried, 0.25f);
            poolMat = DecalMaterial("SangreCharco", PoolTexture(64, 51), Dried, 0.85f);
        }

        internal static Material PoolMaterial
        {
            get
            {
                EnsureMaterials();
                return poolMat;
            }
        }

        internal static Mesh PoolMesh => Quad();

        static Material DecalMaterial(string name, Texture2D tex, Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_MainTex", tex);
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness); // mojada: brilla un poco con las farolas
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest + 10;
            return m;
        }

        /// <summary>Mancha irregular: un borrón central con el borde ruidoso y gotas satélite alrededor.</summary>
        static Texture2D SplatTexture(int size, int satellites, int seed)
        {
            var rng = new System.Random(seed);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Mancha", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            var drops = new List<Vector3>();
            for (int i = 0; i < satellites; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 0.25f + (float)rng.NextDouble() * 0.2f;
                drops.Add(new Vector3(0.5f + Mathf.Cos(a) * d, 0.5f + Mathf.Sin(a) * d, 0.02f + (float)rng.NextDouble() * 0.045f));
            }
            float phase = (float)rng.NextDouble() * 10f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float dx = u - 0.5f, dy = v - 0.5f;
                float ang = Mathf.Atan2(dy, dx);
                float edge = 0.26f + 0.05f * Mathf.Sin(ang * 5f + phase) + 0.03f * Mathf.Sin(ang * 11f + phase * 2f)
                             + 0.02f * (Mathf.PerlinNoise(u * 9f + phase, v * 9f) - 0.5f);
                bool inside = Mathf.Sqrt(dx * dx + dy * dy) < edge;
                foreach (var d in drops)
                    if (!inside && (new Vector2(u - d.x, v - d.y)).magnitude < d.z) inside = true;
                // Algo de variación de tono dentro (más oscuro en el borde, donde se seca antes).
                byte shade = (byte)Mathf.Clamp(200 + 55f * Mathf.PerlinNoise(u * 6f, v * 6f + phase), 0f, 255f);
                px[y * size + x] = inside ? new Color32(shade, shade, shade, 255) : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Charco: forma redonda con el borde ondulado y algún lóbulo.</summary>
        static Texture2D PoolTexture(int size, int seed)
        {
            var rng = new System.Random(seed);
            float phase = (float)rng.NextDouble() * 10f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Charco", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float dx = (u - 0.5f) * 1.15f, dy = v - 0.5f;
                float ang = Mathf.Atan2(dy, dx);
                float edge = 0.4f + 0.05f * Mathf.Sin(ang * 3f + phase) + 0.03f * Mathf.Sin(ang * 7f + phase * 1.7f);
                bool inside = Mathf.Sqrt(dx * dx + dy * dy) < edge;
                byte shade = (byte)Mathf.Clamp(170 + 60f * Mathf.PerlinNoise(u * 4f + phase, v * 4f), 0f, 255f);
                px[y * size + x] = inside ? new Color32(shade, shade, shade, 255) : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static void EnsureParticles()
        {
            if (particles) return;
            var go = new GameObject("SangreParticulas");
            particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.3f;
            main.maxParticles = 800;
            main.startSpeed = 0f;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            // Las gotas chocan con el suelo y se acaban ahí (la mancha la pone Ground).
            var col = particles.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.collidesWith = GroundMask;
            col.lifetimeLoss = 1f;
            col.quality = ParticleSystemCollisionQuality.Low;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (!particleMat)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                particleMat = new Material(shader) { name = "SangreGotas" };
                particleMat.SetColor("_BaseColor", Color.white);
            }
            r.sharedMaterial = particleMat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            particles.Play();
        }
    }

    /// <summary>Charco que crece bajo un cuerpo (lo pone <see cref="BloodFx.StartPool"/>). Se va con el cuerpo.</summary>
    public sealed class BloodPool : MonoBehaviour
    {
        Transform disc;
        float start, target;
        Transform pelvis;

        void Start()
        {
            start = Time.time;
            target = Random.Range(0.9f, 1.5f);
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Cuerpo") pelvis = t;
            Place();
        }

        void Place()
        {
            var from = (pelvis ? pelvis.position : transform.position) + Vector3.up * 0.5f;
            if (!Physics.Raycast(from, Vector3.down, out var hit, 3f, ~((1 << 2) | (1 << 6) | (1 << 7)), QueryTriggerInteraction.Ignore)) return;
            var go = new GameObject(BloodFx.PoolName);
            go.AddComponent<MeshFilter>().sharedMesh = BloodFx.PoolMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = BloodFx.PoolMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            disc = go.transform;
            disc.SetParent(transform, true);
            disc.SetPositionAndRotation(hit.point + hit.normal * 0.006f, Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            disc.localScale = Vector3.one * 0.1f;
        }

        void Update()
        {
            // El cuerpo cae en el primer segundo: el charco se coloca cuando ya está en el suelo, bajo la pelvis.
            float age = Time.time - start;
            if (age < 1.2f && disc && pelvis)
            {
                var p = pelvis.position;
                disc.position = new Vector3(p.x, disc.position.y, p.z);
            }
            if (!disc) return;
            float k = 1f - Mathf.Exp(-age / 9f); // crece deprisa al principio y luego casi nada
            disc.localScale = Vector3.one * Mathf.Lerp(0.1f, target, k);
            if (age > 60f) enabled = false;
        }
    }
}
