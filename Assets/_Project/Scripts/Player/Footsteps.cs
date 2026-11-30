using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Lo que se pisa (para el sonido del paso).</summary>
    public enum StepSurface { Concrete, Grass, Metal, Wood, Gravel, Soft, Wet, Snow }

    /// <summary>
    /// Pasos con sonido según lo que se pisa, y el roce de la ropa al correr (2026-11-30, extras de la segunda pasada
    /// de animación). Va en el jugador y en los NPC (lo añaden <see cref="PlayerAnimator"/> y <see cref="NpcAnimator"/>).
    ///
    /// El paso sale cuando el tobillo animado baja hasta el suelo (no con un temporizador): suena cuando el pie pisa,
    /// sea cual sea el clip, y se calla quieto o en el aire. La superficie sale del material de lo que hay debajo
    /// (<see cref="SurfaceFor"/>); con lluvia, el asfalto y la acera suenan mojados; con nieve, a nieve. Los sonidos son
    /// provisionales, generados en código (<see cref="ProceduralSfx.Step"/>). Los NPC solo suenan cerca de la cámara.
    /// </summary>
    public sealed class Footsteps : MonoBehaviour
    {
        /// <summary>El tobillo a menos de esto sobre la base cuenta como pisando; tiene que subir a <see cref="LiftHeight"/> para el siguiente.</summary>
        public const float ContactHeight = 0.105f, LiftHeight = 0.13f;
        /// <summary>Hasta dónde (de la cámara) suenan los pasos de los NPC.</summary>
        public const float NpcRange = 22f;

        Transform[] ankle = new Transform[2];
        readonly bool[] lifted = { true, true };
        readonly float[] lastStep = new float[2];
        Vector3 lastPos;
        AudioSource source;
        bool isPlayer;
        int variant;

        void Awake()
        {
            isPlayer = CompareTag("Player");
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "TobilloIzq") ankle[0] = t;
                else if (t.name == "TobilloDer") ankle[1] = t;
            }
            lastPos = transform.position;
        }

        AudioSource Source()
        {
            if (source) return source;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 25f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            return source;
        }

        void LateUpdate()
        {
            if (!ankle[0] || !ankle[1]) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var pos = transform.position;
            var moved = pos - lastPos;
            lastPos = pos;
            moved.y = 0f;
            float speed = moved.magnitude / dt;
            if (!isPlayer)
            {
                var cam = Camera.main;
                if (!cam || (cam.transform.position - pos).sqrMagnitude > NpcRange * NpcRange) return;
            }
            float baseY = pos.y;
            for (int i = 0; i < 2; i++)
            {
                float h = ankle[i].position.y - baseY;
                if (h > LiftHeight) lifted[i] = true;
                if (!lifted[i] || h > ContactHeight || speed < 0.4f || Time.time - lastStep[i] < 0.18f) continue;
                lifted[i] = false;
                lastStep[i] = Time.time;
                Step(ankle[i].position, speed);
            }
        }

        void Step(Vector3 foot, float speed)
        {
            var surface = StepSurface.Concrete;
            if (Physics.Raycast(foot + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, FootIk.Mask, QueryTriggerInteraction.Ignore))
            {
                var r = hit.collider.GetComponent<Renderer>();
                string name = r && r.sharedMaterial ? r.sharedMaterial.name : hit.collider.name;
                surface = SurfaceFor(name);
            }
            // Bajo techo (portal, piso, nave) la lluvia y la nieve no cuentan.
            var w = WeatherSystem.Instance;
            bool covered = Physics.Raycast(foot + Vector3.up * 2.2f, Vector3.up, 40f, FootIk.Mask, QueryTriggerInteraction.Ignore);
            if (w && !covered) surface = WithWeather(surface, w.Rain, w.Snow);
            // Más fuerte corriendo; los NPC, algo más bajos que el jugador.
            float volume = Mathf.Lerp(0.25f, 0.7f, Mathf.InverseLerp(1f, 7f, speed)) * (isPlayer ? 1f : 0.75f);
            var src = Source();
            src.pitch = Random.Range(0.9f, 1.1f);
            variant = (variant + 1 + Random.Range(0, 2)) % ProceduralSfx.StepVariants;
            src.PlayOneShot(ProceduralSfx.Step(surface, variant), volume);
            // La ropa: un roce corriendo.
            if (speed > 3.5f) src.PlayOneShot(ProceduralSfx.ClothSwish(variant), 0.12f * Mathf.InverseLerp(3.5f, 7f, speed) + 0.05f);
        }

        /// <summary>Superficie por el nombre del material de lo pisado (lógica pura, <c>FootstepsTests</c>).</summary>
        public static StepSurface SurfaceFor(string material)
        {
            if (string.IsNullOrEmpty(material)) return StepSurface.Concrete;
            string m = material.ToLowerInvariant();
            bool Has(params string[] keys)
            {
                foreach (var k in keys)
                    if (m.Contains(k)) return true;
                return false;
            }
            if (Has("nieve", "snow")) return StepSurface.Snow;
            if (Has("charco", "agua")) return StepSurface.Wet;
            if (Has("cesped", "hierba", "barro", "tierra", "campo", "jardin", "grass")) return StepSurface.Grass;
            if (Has("balasto", "grava", "cascote", "escombro", "gravilla")) return StepSurface.Gravel;
            if (Has("alfombra", "moqueta", "colchon", "edredon")) return StepSurface.Soft;
            if (Has("madera", "porche", "contrachapado", "tarima", "palet", "parquet", "wood")) return StepSurface.Wood;
            if (Has("acero", "chapa", "metal", "reja", "rejilla", "aluminio", "hierro")) return StepSurface.Metal;
            return StepSurface.Concrete;
        }

        /// <summary>Con lluvia el suelo duro suena mojado; con nieve, todo lo de fuera que no sea metal o madera cruje.</summary>
        public static StepSurface WithWeather(StepSurface s, float rain, float snow)
        {
            if (snow > 0.5f && s is StepSurface.Concrete or StepSurface.Grass or StepSurface.Gravel) return StepSurface.Snow;
            if (rain > 0.35f && s == StepSurface.Concrete) return StepSurface.Wet;
            return s;
        }
    }
}
