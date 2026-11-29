using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Helicóptero de la policía (nivel 4): llega de lejos, da vueltas a 42 m de altura sobre donde te vieron por última
    /// vez y te busca con el foco. Si te ve (a menos de 32 m en horizontal y sin tejado en medio), avisa a la búsqueda.
    /// Sin nivel 4, se va y desaparece. El modelo es de cajas y se crea en tiempo de juego (no está en la escena).
    /// </summary>
    public sealed class PoliceHelicopter : MonoBehaviour
    {
        const float Altitude = 42f, Speed = 18f, Orbit = 22f, SeeRadius = 32f;

        WantedSystem wanted;
        Transform rotor, tailRotor;
        Light spot;
        bool leaving;
        Vector3 velocity;
        float orbitPhase;

        public bool Leaving => leaving;

        public static PoliceHelicopter Create(WantedSystem system, Vector3 near)
        {
            var go = new GameObject("Helicoptero_Policia");
            var dir = Random.insideUnitCircle.normalized;
            go.transform.position = near + new Vector3(dir.x, 0f, dir.y) * 220f + Vector3.up * Altitude;
            var h = go.AddComponent<PoliceHelicopter>();
            h.wanted = system;
            h.Build();
            return h;
        }

        void Build()
        {
            var dark = new Color(0.08f, 0.09f, 0.12f);
            var white = new Color(0.8f, 0.8f, 0.78f);
            Part("Cabina", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.3f), new Vector3(2f, 1.8f, 3.4f), dark);
            Part("Franja", PrimitiveType.Cube, new Vector3(0f, -0.3f, 0.3f), new Vector3(2.02f, 0.25f, 2.6f), white);
            Part("Cola", PrimitiveType.Cube, new Vector3(0f, 0.25f, -3.2f), new Vector3(0.35f, 0.4f, 4.2f), dark);
            Part("Deriva", PrimitiveType.Cube, new Vector3(0f, 0.9f, -5.1f), new Vector3(0.12f, 1.3f, 0.7f), dark);
            Part("PatinIzq", PrimitiveType.Cube, new Vector3(-0.85f, -1.15f, 0.3f), new Vector3(0.1f, 0.1f, 3f), dark);
            Part("PatinDer", PrimitiveType.Cube, new Vector3(0.85f, -1.15f, 0.3f), new Vector3(0.1f, 0.1f, 3f), dark);
            rotor = new GameObject("Rotor").transform;
            rotor.SetParent(transform, false);
            rotor.localPosition = new Vector3(0f, 1.05f, 0.2f);
            Part("Pala1", PrimitiveType.Cube, Vector3.zero, new Vector3(9f, 0.05f, 0.3f), dark, rotor);
            Part("Pala2", PrimitiveType.Cube, Vector3.zero, new Vector3(0.3f, 0.05f, 9f), dark, rotor);
            tailRotor = new GameObject("RotorCola").transform;
            tailRotor.SetParent(transform, false);
            tailRotor.localPosition = new Vector3(0.2f, 0.9f, -5.1f);
            Part("PalaCola", PrimitiveType.Cube, Vector3.zero, new Vector3(0.04f, 1.4f, 0.15f), dark, tailRotor);

            // Foco: luz de punto hacia abajo.
            spot = new GameObject("Foco").AddComponent<Light>();
            spot.transform.SetParent(transform, false);
            spot.transform.localPosition = new Vector3(0f, -1.2f, 1.2f);
            spot.type = LightType.Spot;
            spot.range = 90f;
            spot.spotAngle = 24f;
            spot.intensity = 320f; // cae con la distancia al cuadrado: a ~45 m ilumina como una farola a 6 m
            spot.color = new Color(0.95f, 0.97f, 1f);
            spot.shadows = LightShadows.None;

            var audio = gameObject.AddComponent<AudioSource>();
            audio.clip = ProceduralSfx.RotorLoop();
            audio.loop = true;
            audio.spatialBlend = 1f;
            audio.minDistance = 20f;
            audio.maxDistance = 260f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.volume = 0.6f;
            audio.Play();
        }

        void Part(string name, PrimitiveType type, Vector3 pos, Vector3 size, Color color, Transform parent = null)
        {
            var p = GameObject.CreatePrimitive(type);
            p.name = name;
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent ? parent : transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = size;
            var r = p.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader) r.material = new Material(shader) { color = color };
            else r.material.color = color;
        }

        public void Leave() => leaving = true;

        void Update()
        {
            float dt = Time.deltaTime;
            rotor.Rotate(0f, 1400f * dt, 0f, Space.Self);
            tailRotor.Rotate(2000f * dt, 0f, 0f, Space.Self);
            var player = wanted ? wanted.Player : null;
            if (!wanted || !player || wanted.Level < 4) leaving = true;

            Vector3 goal;
            if (leaving)
            {
                var away = transform.position - (player ? player.position : Vector3.zero);
                away.y = 0f;
                goal = transform.position + (away.sqrMagnitude > 1f ? away.normalized : Vector3.forward) * 50f;
                if (!player || away.magnitude > 300f) { Destroy(gameObject); return; }
            }
            else
            {
                orbitPhase += dt * 0.35f;
                var center = wanted.SeenRecently ? player.position : wanted.LastKnown;
                goal = center + new Vector3(Mathf.Cos(orbitPhase), 0f, Mathf.Sin(orbitPhase)) * Orbit;
            }
            goal.y = (player ? player.position.y : 0f) + Altitude;
            var to = goal - transform.position;
            var want = Vector3.ClampMagnitude(to * 0.6f, Speed);
            velocity = Vector3.MoveTowards(velocity, want, 6f * dt);
            transform.position += velocity * dt;
            var flat = new Vector3(velocity.x, 0f, velocity.z);
            if (flat.sqrMagnitude > 0.5f)
            {
                var tilt = Quaternion.Euler(Mathf.Clamp(flat.magnitude, 0f, 12f), 0f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat) * tilt, 2f * dt);
            }

            // Foco: sobre el jugador si lo ve; si no, barriendo la zona.
            if (leaving || !player) { spot.enabled = false; return; }
            spot.enabled = true;
            var horizontal = new Vector2(player.position.x - transform.position.x, player.position.z - transform.position.z).magnitude;
            bool sees = horizontal < SeeRadius && !Physics.Linecast(spot.transform.position, player.position + Vector3.up * 1.2f,
                ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc) | (1 << GameLayers.Vehicle)), QueryTriggerInteraction.Ignore);
            if (sees) wanted.Spotted(player.position);
            var look = sees ? player.position : wanted.LastKnown + new Vector3(Mathf.Sin(Time.time * 0.7f), 0f, Mathf.Cos(Time.time * 0.5f)) * 15f;
            spot.transform.rotation = Quaternion.Slerp(spot.transform.rotation, Quaternion.LookRotation(look - spot.transform.position), 4f * dt);
        }
    }
}
