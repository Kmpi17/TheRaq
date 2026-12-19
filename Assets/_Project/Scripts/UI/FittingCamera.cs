using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Cámara del panel de la ropa (<see cref="ClothesView"/>): se pone delante del jugador, por el lado con más sitio
    /// libre, con una luz suya; de cuerpo entero o cerca de la cara (<see cref="Near"/>). El personaje queda centrado en
    /// lo que el panel deja libre a la izquierda y se gira con <see cref="Turn"/>. Mientras está, apaga la
    /// <see cref="ThirdPersonCamera"/>; al apagarse este componente, todo vuelve a como estaba.
    /// </summary>
    public sealed class FittingCamera : MonoBehaviour
    {
        /// <summary>Alto de mundo que entra en la pantalla, altura del centro y distancia (m).</summary>
        struct Framing
        {
            public float Tall, Centre, Distance;
        }

        static readonly Framing WholeBody = new() { Tall = 2.6f, Centre = 0.9f, Distance = 3.2f };
        static readonly Framing Face = new() { Tall = 0.95f, Centre = 1.47f, Distance = 1.6f };
        const float MinDistance = 0.9f, BodyRadius = 0.2f, TurnSpeed = 540f, LampIntensity = 5f;
        const int Directions = 16;

        Transform player;
        Camera cam;
        ThirdPersonCamera follow;
        Quaternion rotationBefore;
        float fovBefore, yaw, yawTarget, near, room;
        Vector3 toCamera;
        Light lamp;

        /// <summary>Cerca de la cara y el cuello (accesorios) en vez de cuerpo entero.</summary>
        public bool Near { get; set; }

        /// <summary>Parte del ancho de la pantalla que tapa el panel de la derecha.</summary>
        public float Covered { get; set; }

        public static FittingCamera On(Transform player, bool near)
        {
            var f = new GameObject("Camara del probador").AddComponent<FittingCamera>();
            f.Near = near;
            f.near = near ? 1f : 0f;
            f.Begin(player);
            return f;
        }

        void Begin(Transform who)
        {
            player = who;
            rotationBefore = player.rotation;
            if (player.TryGetComponent(out PlayerMovement movement)) movement.SetCrouching(false);
            toCamera = FreeSide(out room);
            yaw = yawTarget = Quaternion.LookRotation(toCamera).eulerAngles.y;
            cam = Camera.main;
            if (cam)
            {
                fovBefore = cam.fieldOfView;
                follow = cam.GetComponent<ThirdPersonCamera>();
                if (follow && follow.enabled) follow.enabled = false;
                else follow = null;
            }
            lamp = gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 50f;
            lamp.innerSpotAngle = 25f;
            lamp.range = 7f;
            lamp.color = new Color(1f, 0.96f, 0.9f);
            lamp.shadows = LightShadows.None;
        }

        /// <summary>Gira al personaje esos grados (positivo, a su derecha).</summary>
        public void Turn(float degrees) => yawTarget += degrees;

        /// <summary>
        /// Hacia dónde hay sitio para alejarse, empezando por la espalda del jugador (delante tiene el mostrador). Mira
        /// todo el cuerpo, para que un mueble bajo no tape las piernas.
        /// </summary>
        Vector3 FreeSide(out float free)
        {
            var feet = player.position;
            var back = Vector3.ProjectOnPlane(-player.forward, Vector3.up).normalized;
            if (back == Vector3.zero) back = Vector3.back;
            int mask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc));
            var best = back;
            free = -1f;
            for (int i = 0; i < Directions; i++)
            {
                // 0, 1, -1, 2, -2…: a igual sitio gana lo más cercano a la espalda.
                float angle = (i + 1) / 2 * (i % 2 == 0 ? -1f : 1f) * 360f / Directions;
                var dir = Quaternion.Euler(0f, angle, 0f) * back;
                bool blocked = Physics.CapsuleCast(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.6f, BodyRadius, dir, out var hit,
                    WholeBody.Distance, mask, QueryTriggerInteraction.Ignore);
                float d = blocked ? hit.distance : WholeBody.Distance;
                if (d <= free + 0.05f) continue;
                free = d;
                best = dir;
            }
            return best;
        }

        void LateUpdate()
        {
            if (!player) return;
            float dt = Time.unscaledDeltaTime;
            yaw = Mathf.MoveTowards(yaw, yawTarget, TurnSpeed * dt);
            player.rotation = Quaternion.Euler(0f, yaw, 0f);
            near = Mathf.MoveTowards(near, Near ? 1f : 0f, 4f * dt);
            if (!cam) return;

            float t = Mathf.SmoothStep(0f, 1f, near);
            float tall = Mathf.Lerp(WholeBody.Tall, Face.Tall, t), centre = Mathf.Lerp(WholeBody.Centre, Face.Centre, t);
            float distance = Mathf.Max(MinDistance, Mathf.Min(room, Mathf.Lerp(WholeBody.Distance, Face.Distance, t)));
            float halfTan = tall * 0.5f / distance;
            // Mira un poco a la derecha del personaje, para dejarlo en el centro de lo que no tapa el panel.
            float aside = Mathf.Atan(Covered * halfTan * cam.aspect) * Mathf.Rad2Deg;
            var subject = player.position + Vector3.up * centre;
            var from = subject + toCamera * distance;
            cam.fieldOfView = 2f * Mathf.Atan(halfTan) * Mathf.Rad2Deg;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(-toCamera) * Quaternion.Euler(0f, aside, 0f));

            // La luz, por encima y a la izquierda de quien mira.
            var lampAt = from + Vector3.up * 0.5f + Vector3.Cross(Vector3.up, toCamera) * 0.6f;
            transform.SetPositionAndRotation(lampAt, Quaternion.LookRotation(subject - lampAt));
            float closer = distance / WholeBody.Distance;
            lamp.intensity = LampIntensity * closer * closer; // de cerca, la misma luz sobre el personaje
        }

        void OnDisable()
        {
            if (player) player.rotation = rotationBefore;
            if (cam) cam.fieldOfView = fovBefore;
            if (follow) follow.enabled = true;
            player = null;
        }
    }
}
