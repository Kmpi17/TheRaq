using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// IK de pies (2026-11-30, fase 4 de la segunda pasada de animación): cada pie busca el suelo que tiene debajo con un
    /// rayo y se pone encima (bordillos, escalones, cuestas), la pelvis baja lo que haga falta para que llegue el pie más
    /// bajo y el tobillo se inclina con la cuesta. Lo usan <see cref="PlayerAnimator"/> y <see cref="NpcAnimator"/> (este,
    /// solo cerca de la cámara).
    ///
    /// Va después de poner las piernas y antes de los brazos: el arma y las manos siguen al cuerpo ya bajado. Lo que
    /// toca se deshace al empezar el fotograma siguiente (<see cref="Restore"/>), porque los animadores suavizan desde la
    /// pose anterior y, si no, el IK se sumaría a sí mismo.
    /// </summary>
    public sealed class FootIk
    {
        /// <summary>Lo que ven los rayos: todo menos personajes (capa 2, el jugador; 7, los NPC).</summary>
        public const int Mask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc));
        /// <summary>Más desnivel que esto entre el pie y el suelo no se corrige (es un hueco o un muro, no un bordillo).</summary>
        public const float MaxOffset = 0.4f;
        /// <summary>Cuánto se puede inclinar el pie con la cuesta.</summary>
        public const float MaxTilt = 25f;
        /// <summary>Lo más que baja la pelvis.</summary>
        public const float MaxDrop = 0.2f;
        /// <summary>Altura del tobillo sobre el suelo con el pie plano (esqueleto: pelvis 0.92 − 0.44 − 0.4).</summary>
        public const float AnkleRest = 0.08f;

        readonly Transform root, pelvis;
        readonly Transform[] hip, knee, ankle;
        readonly float[] offset = new float[2], planted = new float[2];
        readonly Vector3[] normal = { Vector3.up, Vector3.up };
        readonly Quaternion[] savedHip = new Quaternion[2], savedKnee = new Quaternion[2], savedAnkle = new Quaternion[2];
        Vector3 savedPelvis;
        float pelvisOffset;
        bool applied;
        // Bloqueo de pies (2026-12-13): quieto, el pie que pisa no se mueve en horizontal (ver FootLock).
        readonly FootLock[] locks = { new FootLock(), new FootLock() };
        float lockW;
        /// <summary>Cuánto pisa un pie (<see cref="planted"/>) para contar como apoyado al bloquearlo.</summary>
        const float LockPlanted = 0.5f;
        /// <summary>Lo que tarda el bloqueo en entrar o salir del todo (s).</summary>
        const float LockBlendSeconds = 0.12f;

        public FootIk(Transform root, Transform pelvis, Transform[] hip, Transform[] knee, Transform[] ankle)
        {
            this.root = root;
            this.pelvis = pelvis;
            this.hip = hip;
            this.knee = knee;
            this.ankle = ankle;
        }

        /// <summary>Cuánto ha bajado la pelvis este fotograma (negativo), para quien lo quiera ver.</summary>
        public float PelvisOffset => pelvisOffset;

        bool Valid => root && pelvis && hip[0] && hip[1] && knee[0] && knee[1] && ankle[0] && ankle[1];

        /// <summary>Deja la pelvis y las piernas como las puso el animador el fotograma anterior (sin el IK).</summary>
        public void Restore()
        {
            if (!applied || !Valid) return;
            applied = false;
            pelvis.localPosition = savedPelvis;
            for (int i = 0; i < 2; i++)
            {
                hip[i].localRotation = savedHip[i];
                knee[i].localRotation = savedKnee[i];
                ankle[i].localRotation = savedAnkle[i];
            }
        }

        /// <summary>
        /// Pone los pies en el suelo. <paramref name="weight"/> 0 lo va quitando (en el aire, escalando, en un clip de
        /// acción…); los cambios se suavizan para que un bordillo no dé un salto. Con <paramref name="lockFeet"/> (quieto),
        /// además el pie que pisa se queda donde está en el mundo y da un paso si la pose se le va lejos (<see cref="FootLock"/>).
        /// </summary>
        public void Apply(float weight, float dt, bool lockFeet = false)
        {
            if (!Valid) return;
            float k = 1f - Mathf.Exp(-14f * dt);
            float rootY = root.position.y;
            lockW = Mathf.MoveTowards(lockW, lockFeet && weight > 0.5f ? 1f : 0f, dt / LockBlendSeconds);
            if (lockW <= 0f)
            {
                locks[0].Reset();
                locks[1].Reset();
            }
            bool any = Mathf.Abs(pelvisOffset) > 1e-4f || Mathf.Abs(offset[0]) > 1e-4f || Mathf.Abs(offset[1]) > 1e-4f || lockW > 0f;
            if (weight <= 0.001f && !any) return;

            for (int i = 0; i < 2; i++)
            {
                float want = 0f;
                var up = Vector3.up;
                // Lo apoyado que va el pie en la animación: el tobillo a ras de suelo (8 cm) cuenta entero; levantado
                // 20 cm, nada. El pie que va por el aire no baja la pelvis ni se pega a un escalón que pasa por debajo.
                float lift = ankle[i].position.y - rootY;
                planted[i] = 1f - Mathf.Clamp01((lift - AnkleRest - 0.02f) / 0.12f);
                if (weight > 0.001f)
                {
                    var a = ankle[i].position;
                    if (Physics.Raycast(new Vector3(a.x, rootY + 0.6f, a.z), Vector3.down, out var hit, 0.6f + MaxOffset,
                            Mask, QueryTriggerInteraction.Ignore))
                    {
                        float off = hit.point.y - rootY;
                        if (Mathf.Abs(off) < MaxOffset)
                        {
                            want = off * weight * Mathf.Lerp(off > 0f ? 0.5f : 0.3f, 1f, planted[i]);
                            up = Vector3.Slerp(Vector3.up, hit.normal, weight);
                        }
                    }
                }
                offset[i] = Mathf.Lerp(offset[i], want, k);
                normal[i] = Vector3.Slerp(normal[i], up, k);
            }
            // La pelvis baja hasta que llegue el pie más bajo; nunca sube (el controlador ya está encima de lo más alto).
            // Solo cuentan los pies que apoyan, y como mucho MaxDrop (bajar más dobla la otra rodilla en cuclillas).
            float drop = Mathf.Min(0f, Mathf.Min(offset[0] * planted[0], offset[1] * planted[1]));
            pelvisOffset = Mathf.Lerp(pelvisOffset, Mathf.Max(drop, -MaxDrop), k);

            savedPelvis = pelvis.localPosition;
            for (int i = 0; i < 2; i++)
            {
                savedHip[i] = hip[i].localRotation;
                savedKnee[i] = knee[i].localRotation;
                savedAnkle[i] = ankle[i].localRotation;
            }
            applied = true;

            // Dónde van los pies bloqueados (antes de bajar la pelvis: en la pose del animador). De uno en uno: da el paso
            // el que más lejos tiene la pose.
            var held = new Vector3[2];
            if (lockW > 0f)
            {
                float e0 = locks[0].Error(ankle[0].position), e1 = locks[1].Error(ankle[1].position);
                for (int i = 0; i < 2; i++)
                {
                    bool turn = !locks[1 - i].Stepping && (i == 0 ? e0 >= e1 : e1 > e0);
                    held[i] = locks[i].Update(ankle[i].position, planted[i] > LockPlanted, turn, dt);
                }
            }

            pelvis.position += Vector3.up * pelvisOffset;
            for (int i = 0; i < 2; i++)
            {
                var footRot = ankle[i].rotation;
                var target = ankle[i].position + Vector3.up * (offset[i] - pelvisOffset);
                if (lockW > 0f)
                {
                    var h = held[i] + Vector3.up * offset[i]; // held es de antes de bajar la pelvis
                    target = Vector3.Lerp(target, h, lockW);
                }
                SolveLeg(hip[i], knee[i], ankle[i], target);
                var tilt = Quaternion.FromToRotation(Vector3.up, normal[i]);
                float angle = Quaternion.Angle(Quaternion.identity, tilt);
                if (angle > MaxTilt) tilt = Quaternion.Slerp(Quaternion.identity, tilt, MaxTilt / angle);
                ankle[i].rotation = tilt * footRot;
            }
        }

        /// <summary>
        /// IK de dos huesos de una pierna en el espacio del mundo: dobla la rodilla en su propio plano lo justo para que
        /// la distancia cadera–tobillo sea la del objetivo y luego gira la cadera hacia él. Si la pierna va recta del todo
        /// (sin plano), solo gira la cadera. Lógica testeable (<c>FootIkTests</c>).
        /// </summary>
        public static void SolveLeg(Transform hip, Transform knee, Transform ankle, Vector3 target)
        {
            var a = hip.position;
            var b = knee.position;
            var c = ankle.position;
            float l1 = Vector3.Distance(a, b), l2 = Vector3.Distance(b, c);
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            float d = Mathf.Clamp(Vector3.Distance(a, target), Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            var n = Vector3.Cross(b - a, c - b);
            if (n.sqrMagnitude > 1e-8f)
            {
                n.Normalize();
                float current = Vector3.Angle(a - b, c - b);
                float wanted = Mathf.Acos(Mathf.Clamp((l1 * l1 + l2 * l2 - d * d) / (2f * l1 * l2), -1f, 1f)) * Mathf.Rad2Deg;
                knee.rotation = Quaternion.AngleAxis(current - wanted, n) * knee.rotation;
            }
            var now = ankle.position - a;
            var want = target - a;
            if (now.sqrMagnitude > 1e-8f && want.sqrMagnitude > 1e-8f)
                hip.rotation = Quaternion.FromToRotation(now, want) * hip.rotation;
        }
    }
}
