using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Heridas (lógica pura, igual para el jugador y los NPC): que se note dónde da un tiro (petición del usuario,
    /// 2026-11-22).
    /// <list type="bullet">
    /// <item><b>Sangrado</b>: cada bala en el tronco abre una herida que sangra <see cref="TorsoBleed"/> de vida por
    /// segundo y no se corta sola; en brazos o piernas, <see cref="LimbBleed"/>, que se corta sola poco a poco (un
    /// roce). La venda lo para todo; el botiquín también, y además cura y venda los miembros.</item>
    /// <item><b>Pierna</b>: cojera (<see cref="Limp"/>, 0–1) según el daño en las piernas: una bala de 9 mm en la pierna
    /// es ~0.4, dos ~0.85. Más lento, sin esprintar a partir de <see cref="NoSprintLimp"/>.</item>
    /// <item><b>Brazo</b>: peor puntería (<see cref="ArmPenalty"/>, 0–1): la dispersión se multiplica por
    /// <see cref="SpreadFactor"/> y la mira tiembla.</item>
    /// </list>
    /// </summary>
    public sealed class WoundState
    {
        public const float TorsoBleed = 1f;        // vida por segundo por cada bala en el tronco
        public const float LimbBleed = 0.45f;      // por cada bala en brazo o pierna (se corta sola)
        public const float LimbClotRate = 0.02f;   // cuánto baja por segundo el sangrado de los miembros
        public const float MaxBleed = 4f;
        public const float SeverityDamage = 40f;   // daño en la pierna (o el brazo) que da cojera (o temblor) máximo
        public const float NoSprintLimp = 0.6f;

        public float HeavyBleed { get; private set; }
        public float LightBleed { get; private set; }
        public float BleedRate => HeavyBleed + LightBleed;
        public bool Bleeding => BleedRate > 0.01f;
        public float LegDamage { get; private set; }
        public float ArmDamage { get; private set; }
        /// <summary>Pierna más herida: −1 izquierda, +1 derecha, 0 ninguna.</summary>
        public int LimpSide { get; private set; }
        float legLeft, legRight;

        public float Limp => Mathf.Clamp01(LegDamage / SeverityDamage);
        public float ArmPenalty => Mathf.Clamp01(ArmDamage / SeverityDamage);
        public bool CanSprint => Limp < NoSprintLimp;

        /// <summary>Velocidad máxima respecto a la normal: hasta un 55 % menos con la pierna destrozada.</summary>
        public float SpeedFactor => 1f - 0.45f * Limp;

        /// <summary>Multiplica la dispersión: hasta ×2.5 con el brazo destrozado.</summary>
        public float SpreadFactor => 1f + 1.5f * ArmPenalty;

        /// <summary>Apunta una herida: zona, tipo, vida perdida y lado (−1 izquierda, +1 derecha; 0 si no se sabe).</summary>
        public void Hit(BodyZone zone, DamageKind kind, float healthLost, int side)
        {
            if (kind == DamageKind.Fall || healthLost <= 0f) return;
            bool bullet = kind is DamageKind.Bullet or DamageKind.Cut; // los cortes (navaja, botella rota) también sangran
            switch (zone)
            {
                case BodyZone.Torso:
                case BodyZone.Unknown:
                    if (bullet) HeavyBleed = Mathf.Min(MaxBleed, HeavyBleed + TorsoBleed);
                    break;
                case BodyZone.Leg:
                    LegDamage += healthLost;
                    if (side < 0) legLeft += healthLost;
                    else legRight += healthLost;
                    LimpSide = legLeft > legRight ? -1 : 1;
                    if (bullet) LightBleed = Mathf.Min(MaxBleed, LightBleed + LimbBleed);
                    break;
                case BodyZone.Arm:
                    ArmDamage += healthLost;
                    if (bullet) LightBleed = Mathf.Min(MaxBleed, LightBleed + LimbBleed);
                    break;
            }
        }

        /// <summary>Pasa el tiempo: devuelve la vida que se pierde sangrando en <paramref name="dt"/>.</summary>
        public float Tick(float dt)
        {
            if (dt <= 0f) return 0f;
            float lost = BleedRate * dt;
            LightBleed = Mathf.Max(0f, LightBleed - LimbClotRate * dt);
            return lost;
        }

        /// <summary>Venda: para el sangrado (las heridas de los miembros siguen ahí).</summary>
        public void StopBleeding()
        {
            HeavyBleed = 0f;
            LightBleed = 0f;
        }

        /// <summary>Botiquín: para el sangrado y venda los miembros (la cojera y el temblor bajan a la mitad).</summary>
        public void Treat()
        {
            StopBleeding();
            LegDamage *= 0.5f;
            legLeft *= 0.5f;
            legRight *= 0.5f;
            ArmDamage *= 0.5f;
        }

        public void Clear()
        {
            StopBleeding();
            LegDamage = ArmDamage = legLeft = legRight = 0f;
            LimpSide = 0;
        }
    }
}
