using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Carácter de un NPC (petición del usuario, 2026-12-02: «no todos los NPC deben tener el mismo comportamiento»). Se
    /// tira al sacarlo (<see cref="PersonalityMath.Roll"/>) y cambia la moral, lo deprisa que sospecha, si se acerca a
    /// encararte o aguanta en su sitio y qué hace cuando le apuntas (<see cref="PersonalityMath.AimedAt"/>).
    /// </summary>
    public enum NpcPersonality
    {
        /// <summary>Se asusta enseguida: manos arriba o sale corriendo; armado, casi nunca pelea solo.</summary>
        Coward,
        /// <summary>Imprevisible: se queda helado, huye o, armado, dispara de los nervios.</summary>
        Nervous,
        /// <summary>No va a buscarte, pero defiende su sitio: retrocede o se pone a cubierto y responde.</summary>
        Defensive,
        /// <summary>Seguro de sí: te encara y, armado, saca el arma si le provocas.</summary>
        Confident,
        /// <summary>Busca pelea: sospecha antes y, armado, dispara primero.</summary>
        Aggressive,
    }

    /// <summary>Lo que hace un NPC al que el jugador apunta con un arma.</summary>
    public enum ThreatReaction
    {
        None,
        /// <summary>Manos arriba, quieto mientras le apunten.</summary>
        HandsUp,
        /// <summary>Se aleja andando hacia atrás sin dejar de mirarte.</summary>
        BackAway,
        /// <summary>Paralizado (agachado, cubriéndose) hasta que dejas de apuntarle.</summary>
        Freeze,
        /// <summary>Sale corriendo.</summary>
        Flee,
        /// <summary>Armado: corre a cubrirse y solo dispara si sigues apuntándole o le disparas.</summary>
        TakeCover,
        /// <summary>Armado: saca el arma y pelea.</summary>
        DrawWeapon,
    }

    /// <summary>Números de las personalidades (lógica pura, tests en <c>NpcPersonalityTests</c>).</summary>
    public static class PersonalityMath
    {
        /// <summary>Personalidad al azar según el papel: los civiles, sobre todo cobardes y nerviosos; los de banda, de todo.</summary>
        public static NpcPersonality Roll(NpcRole role, bool raider, float roll01)
        {
            float r = Mathf.Clamp01(roll01);
            if (role == NpcRole.Police) return NpcPersonality.Confident;
            if (raider) return r < 0.5f ? NpcPersonality.Aggressive : NpcPersonality.Confident;
            if (role == NpcRole.Civilian)
                return r < 0.38f ? NpcPersonality.Coward : r < 0.72f ? NpcPersonality.Nervous : r < 0.88f ? NpcPersonality.Defensive : NpcPersonality.Confident;
            return r < 0.08f ? NpcPersonality.Coward : r < 0.25f ? NpcPersonality.Nervous : r < 0.5f ? NpcPersonality.Defensive
                : r < 0.75f ? NpcPersonality.Confident : NpcPersonality.Aggressive;
        }

        /// <summary>Multiplica la moral de partida.</summary>
        public static float MoraleFactor(NpcPersonality p) => p switch
        {
            NpcPersonality.Coward => 0.6f,
            NpcPersonality.Nervous => 0.8f,
            NpcPersonality.Confident => 1.15f,
            NpcPersonality.Aggressive => 1.25f,
            _ => 1f,
        };

        /// <summary>Se suma al umbral de moral por debajo del cual huye (cobardes, antes; agresivos, después).</summary>
        public static float FleeMoraleOffset(NpcPersonality p) => p switch
        {
            NpcPersonality.Coward => 0.12f,
            NpcPersonality.Nervous => 0.06f,
            NpcPersonality.Confident => -0.04f,
            NpcPersonality.Aggressive => -0.08f,
            _ => 0f,
        };

        /// <summary>Lo deprisa que sube la sospecha al verte en su barrio.</summary>
        public static float SuspicionFactor(NpcPersonality p) => p switch
        {
            NpcPersonality.Coward => 0.6f,
            NpcPersonality.Defensive => 0.9f,
            NpcPersonality.Confident => 1.1f,
            NpcPersonality.Aggressive => 1.5f,
            _ => 1f,
        };

        /// <summary>No se acerca a encararte: se queda en su sitio mirándote (los defensivos y los cobardes).</summary>
        public static bool HoldsGround(NpcPersonality p) => p is NpcPersonality.Defensive or NpcPersonality.Coward;

        /// <summary>
        /// Sin arma de fuego, ¿va a por ti al acabársele la paciencia? Solo el agresivo con algo en la mano (bate,
        /// navaja, botella) o el agresivo o seguro de sí si ya le has pegado. Los demás se quedan en avisos.
        /// </summary>
        public static bool UnarmedAttacks(NpcPersonality p, bool hasMelee, bool provoked)
            => provoked ? p is NpcPersonality.Aggressive or NpcPersonality.Confident : p == NpcPersonality.Aggressive && hasMelee;

        /// <summary>
        /// Qué hace al ver que le apuntas. <paramref name="allies"/>: los suyos armados cerca; <paramref name="distance"/>
        /// en m. Sin arma nunca te ataca (petición del usuario): manos arriba, se aparta, se queda helado o huye. Armado,
        /// según el carácter y si está en inferioridad (solo y de cerca, se rinde más; con los suyos, pelea más).
        /// </summary>
        public static ThreatReaction AimedAt(bool armed, NpcPersonality p, int allies, float distance, float roll01)
        {
            float close = Mathf.Clamp01(1f - (distance - 3f) / 9f); // 1 a 3 m o menos, 0 a 12 m o más
            float hands, back, freeze, flee, cover = 0f, draw = 0f;
            if (!armed)
            {
                (hands, back, freeze, flee) = p switch
                {
                    NpcPersonality.Coward => (0.35f, 0.05f, 0.2f, 0.4f),
                    NpcPersonality.Nervous => (0.2f, 0.1f, 0.35f, 0.35f),
                    NpcPersonality.Defensive => (0.3f, 0.5f, 0.05f, 0.15f),
                    NpcPersonality.Confident => (0.3f, 0.5f, 0f, 0.2f),
                    _ => (0.2f, 0.6f, 0f, 0.2f),
                };
                // De cerca se levantan las manos; de lejos se corre.
                hands *= 0.5f + close;
                flee *= 1.5f - close;
            }
            else
            {
                (hands, back, freeze, flee, cover, draw) = p switch
                {
                    NpcPersonality.Coward => (0.45f, 0f, 0f, 0.45f, 0.05f, 0.05f),
                    NpcPersonality.Nervous => (0.25f, 0f, 0.15f, 0.3f, 0.05f, 0.25f),
                    NpcPersonality.Defensive => (0.05f, 0.15f, 0f, 0f, 0.6f, 0.2f),
                    NpcPersonality.Confident => (0.1f, 0f, 0f, 0.1f, 0.3f, 0.5f),
                    _ => (0f, 0f, 0f, 0.1f, 0.2f, 0.7f),
                };
                // En superioridad se pelea más; solo y encañonado de cerca, se rinde más.
                float backup = Mathf.Clamp(allies, 0, 4) * 0.25f;
                draw *= 1f + backup;
                cover *= 1f + backup * 0.5f;
                if (allies == 0) hands *= 1f + close;
                flee *= allies == 0 ? 1f : 0.5f;
            }
            float total = hands + back + freeze + flee + cover + draw;
            if (total <= 0f) return ThreatReaction.Flee;
            float x = Mathf.Clamp01(roll01) * total;
            if ((x -= hands) < 0f) return ThreatReaction.HandsUp;
            if ((x -= back) < 0f) return ThreatReaction.BackAway;
            if ((x -= freeze) < 0f) return ThreatReaction.Freeze;
            if ((x -= flee) < 0f) return ThreatReaction.Flee;
            if ((x -= cover) < 0f) return ThreatReaction.TakeCover;
            return armed ? ThreatReaction.DrawWeapon : ThreatReaction.Flee;
        }

        /// <summary>¿Le está apuntando? A menos de <paramref name="range"/> m y dentro del cono de la mira.</summary>
        public static bool InAimCone(Vector3 shooter, Vector3 aimDir, Vector3 target, float range, float coneDeg)
        {
            var to = target - shooter;
            to.y = 0f;
            var dir = new Vector3(aimDir.x, 0f, aimDir.z);
            if (to.sqrMagnitude > range * range || dir.sqrMagnitude < 1e-4f) return false;
            if (to.sqrMagnitude < 0.01f) return true;
            // De cerca el cono se ensancha (a 2 m, apuntar «hacia él» basta).
            float cone = coneDeg + Mathf.Clamp01(1f - to.magnitude / 6f) * 20f;
            return Vector3.Angle(dir, to) < cone;
        }
    }
}
