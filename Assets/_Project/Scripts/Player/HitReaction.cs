using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Respingo al recibir un tiro o un golpe (jugador y NPC), encima de lo que esté haciendo: el tronco se echa hacia
    /// donde iba la bala y la cabeza da un latigazo (más si dio en la cabeza); con un tiro en la pierna, la rodilla de ese
    /// lado cede; en el brazo, el hombro da un tirón hacia atrás. Dura unos 0.3 s. Lógica pura salvo el espacio del modelo.
    /// </summary>
    public sealed class HitReaction
    {
        float amount;
        Vector3 dirLocal = Vector3.forward;
        BodyZone zone;
        int side;

        public float Amount => amount;

        public void OnHit(DamageInfo info, Transform model, int hitSide)
        {
            if (info.Kind == DamageKind.Fall || !model) return;
            amount = Mathf.Min(1f, amount + (info.Kind == DamageKind.Bullet ? 1f : 0.6f));
            var d = model.InverseTransformDirection(info.Direction);
            d.y = 0f;
            dirLocal = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.back;
            zone = info.Zone;
            side = hitSide;
        }

        public void Tick(float dt) => amount = Mathf.MoveTowards(amount, 0f, 3.2f * dt);

        float Ease => amount * amount * (3f - 2f * amount);

        Quaternion Toward(float degrees) => Quaternion.AngleAxis(degrees * Ease, Vector3.Cross(Vector3.up, dirLocal));

        /// <summary>Se multiplica por delante de la rotación local de la columna.</summary>
        public Quaternion Spine => amount <= 0f ? Quaternion.identity : Toward(zone == BodyZone.Leg ? 8f : 15f);

        public Quaternion Head => amount <= 0f ? Quaternion.identity : Toward(zone == BodyZone.Head ? 28f : 7f);

        /// <summary>Grados de más en la rodilla <paramref name="i"/> (0 izquierda, 1 derecha).</summary>
        public float KneeBend(int i) => amount > 0f && zone == BodyZone.Leg && (side < 0) == (i == 0) ? 38f * Ease : 0f;

        /// <summary>
        /// Tambaleo (2026-11-30): la pelvis (en el espacio del modelo) se va hacia donde iba la bala y baja un poco; con un
        /// tiro en la pierna baja más (la pierna cede). Se suma a la posición de la pelvis.
        /// </summary>
        public Vector3 Pelvis => amount <= 0f ? Vector3.zero
            : (dirLocal * (zone == BodyZone.Leg ? 0.03f : 0.07f) + Vector3.down * (zone == BodyZone.Leg ? 0.07f : 0.025f)) * Ease;

        public Quaternion Shoulder(int i)
            => amount > 0f && zone == BodyZone.Arm && (side < 0) == (i == 0) ? Quaternion.Euler(26f * Ease, 0f, (i == 0 ? -1f : 1f) * 12f * Ease) : Quaternion.identity;
    }
}
