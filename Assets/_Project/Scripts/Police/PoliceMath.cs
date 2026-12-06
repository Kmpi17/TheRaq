using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Lo que hace subir la búsqueda (docs/npcs/policia.md).</summary>
    public enum Crime
    {
        /// <summary>Pegar a alguien.</summary>
        Assault,
        /// <summary>Forzar la puerta de un coche delante de alguien.</summary>
        CarTheft,
        /// <summary>Una patrulla reconoce el coche robado que llevas.</summary>
        StolenCarSpotted,
        /// <summary>El detector de disparos: la policía va a la zona, pero no sabe quién ha sido.</summary>
        GunshotDetected,
        /// <summary>Llevar una pistola encima en un cacheo.</summary>
        CarryingGun,
        /// <summary>Huir del alto.</summary>
        Fleeing,
        /// <summary>Disparar (a quien sea, menos a la policía).</summary>
        ShotsFired,
        /// <summary>Matar a alguien.</summary>
        Murder,
        /// <summary>Disparar o apuntar a la policía.</summary>
        AttackPolice,
        /// <summary>Matar a un policía.</summary>
        KillPolice,
        /// <summary>Atracar una tienda a punta de pistola (el dependiente pulsa la alarma).</summary>
        Robbery,
        /// <summary>Vender en una esquina delante de un agente (o que llame un vecino). Nivel 1.</summary>
        Dealing,
        /// <summary>Entrar a robar en una casa delante de un vecino (2026-12-01). Nivel 1.</summary>
        Burglary,
        /// <summary>Atracar a alguien por la calle (2026-12-01). Nivel 2, como el atraco a una tienda.</summary>
        Mugging,
    }

    /// <summary>
    /// Números de la policía (docs/npcs/policia.md): niveles de búsqueda, tiempo de llegada según el barrio, quién llama
    /// al 911, zona de búsqueda, cuánto hay que esconderse, unidades por nivel, cárcel y detector de disparos. Lógica
    /// pura (tests en EditMode, <c>PoliceTests</c>).
    /// </summary>
    public static class PoliceMath
    {
        public const int MaxLevel = 4;

        /// <summary>El nivel que da cada delito (la búsqueda nunca baja por un delito nuevo: ver <see cref="Raise"/>).</summary>
        public static int LevelFor(Crime c) => c switch
        {
            Crime.Fleeing or Crime.ShotsFired or Crime.Robbery or Crime.Mugging => 2,
            Crime.Murder => 3,
            Crime.AttackPolice or Crime.KillPolice => 4,
            _ => 1,
        };

        public static int Raise(int current, Crime c) => Mathf.Clamp(Mathf.Max(current, LevelFor(c)), 0, MaxLevel);

        /// <summary>
        /// Segundos desde el aviso hasta que llega la primera patrulla (petición del usuario: 20–40 s). Dentro de los
        /// bloques (los barrios de las bandas del sur) y en el polígono, 30–40 s; en las calles grandes, las zonas
        /// neutrales y el barrio norte, 20–25 s. En el Southside real la policía tardaba más que en el resto de la ciudad.
        /// </summary>
        public static float ResponseDelay(Faction territory, bool industrial, float roll01)
        {
            bool slow = industrial || territory is Faction.AshBlock or Faction.Kessler or Faction.Crestline or Faction.Dunmore or Faction.Larkin;
            return slow ? Mathf.Lerp(30f, 40f, roll01) : Mathf.Lerp(20f, 25f, roll01);
        }

        /// <summary>Lo que tarda de media una patrulla desde que sale (a 70–140 m) hasta que aparca (medido: ~13 s).</summary>
        public const float TravelSeconds = 12f;

        /// <summary>Refuerzos con la búsqueda ya en marcha: llegan antes que la primera patrulla.</summary>
        public static float ReinforcementDelay(float roll01) => Mathf.Lerp(10f, 16f, roll01);

        /// <summary>
        /// Probabilidad de que un civil que ve un delito tuyo llame al 911. Desconfianza según el barrio: en tu bloque y
        /// sus aliados casi nadie llama por ti; en los barrios rivales, algo más; en las zonas neutrales, la mayoría.
        /// </summary>
        public static float CallChance(Faction territory)
        {
            if (territory == Faction.None) return 0.75f;
            return FactionCatalog.SideOf(territory) == FactionCatalog.SideOf(FactionCatalog.PlayerFaction) ? 0.1f : 0.35f;
        }

        /// <summary>Lo que tarda un testigo en sacar el móvil y llamar.</summary>
        public static float CallSeconds(float roll01) => Mathf.Lerp(4f, 7f, roll01);

        /// <summary>Hasta dónde ve un policía (de noche, menos).</summary>
        public static float SightRange(float daylight) => Mathf.Lerp(24f, 36f, Mathf.Clamp01(daylight));

        /// <summary>Radio de la zona de búsqueda, centrada donde te vieron por última vez.</summary>
        public static float SearchRadius(int level) => 50f + 20f * Mathf.Clamp(level, 1, MaxLevel);

        /// <summary>Segundos sin que te vean, fuera de la zona, para perder la búsqueda.</summary>
        public static float LoseSeconds(int level) => 10f + 8f * Mathf.Clamp(level, 1, MaxLevel);

        /// <summary>Dentro de la zona tardan más en rendirse: siguen buscando.</summary>
        public const float InsideZoneFactor = 2.5f;

        /// <summary>Patrullas que persiguen a la vez en cada nivel.</summary>
        public static int Cars(int level) => Mathf.Clamp(level, 0, MaxLevel);

        /// <summary>Patrullas que van a investigar un aviso (sin haberte visto): una; dos si es un asesinato o más.</summary>
        public static int InvestigationCars(int level) => level >= 3 ? 2 : level > 0 ? 1 : 0;

        /// <summary>Segundos sin verte que aún cuentan como persecución (girar una esquina no te hace invisible).</summary>
        public const float PursuitMemorySeconds = 4f;

        /// <summary>
        /// Radio de la zona donde te buscan tras perderte de vista hace <paramref name="secondsLost"/> s: empieza en 30 m y
        /// crece a 3.5 m/s (lo que podrías haber andado), hasta el radio de búsqueda del nivel.
        /// </summary>
        public static float SearchZone(int level, float secondsLost)
            => Mathf.Min(SearchRadius(Mathf.Max(1, level)), 30f + 3.5f * Mathf.Max(0f, secondsLost));

        /// <summary>
        /// Suena la sirena: persiguiendo; al ir a un aviso, solo si es grave (nivel 2 o más; al nivel 1 van con las luces);
        /// buscando, solo desde el nivel 3 (si no, patrullan en silencio con las luces).
        /// </summary>
        public static bool Siren(PolicePhase phase, int level) => phase switch
        {
            PolicePhase.Pursuit => true,
            PolicePhase.Investigating => level >= 2,
            PolicePhase.Searching => level >= 3,
            _ => false,
        };

        /// <summary>Coche camuflado de la unidad táctica a partir del nivel 3.</summary>
        public static bool Tactical(int level) => level >= 3;

        public static bool Helicopter(int level) => level >= 4;

        /// <summary>
        /// Disparan a matar: en el nivel 4 siempre; en el 3, si llevas el arma en la mano. En los demás te dan el alto.
        /// </summary>
        public static bool Lethal(int level, bool weaponOut) => level >= 4 || level >= 3 && weaponOut;

        /// <summary>Distancia a la que un policía se para, te apunta y te da el alto.</summary>
        public const float OrderDistance = 8f;

        /// <summary>Segundos quieto delante de un policía que te apunta para que te detenga.</summary>
        public const float SurrenderSeconds = 2.5f;

        /// <summary>A esta velocidad (m/s) o más, delante del alto, cuenta como huir.</summary>
        public const float FleeSpeed = 2.8f;

        /// <summary>Si te alcanza corriendo a esta distancia, te reduce.</summary>
        public const float TackleDistance = 1.3f;

        /// <summary>Correr de un policía: más que trotar (4.4) y menos que esprintar (7.2).</summary>
        public const float RunSpeed = 5.1f;

        /// <summary>Probabilidad de que una patrulla reconozca el coche robado que llevas al verte.</summary>
        public const float StolenRecognizeChance = 0.3f;

        /// <summary>El dinero que te quitan en la cárcel (lo que llevas encima; la caja fuerte no se toca).</summary>
        public static int JailFine(int moneyOnHand) => Mathf.Max(0, Mathf.RoundToInt(moneyOnHand * 0.3f));

        /// <summary>Horas de juego que pasan en el calabozo.</summary>
        public const float JailHours = 8f;

        /// <summary>
        /// Barrios con detector de disparos (como en el South y West Side desde 2012): la manzana central, el barrio
        /// de viviendas de Kessler y el bloque con patio de Holloway.
        /// </summary>
        static readonly Rect[] detectorZones =
        {
            Rect.MinMaxRect(-100f, -70f, 100f, 70f),
            Rect.MinMaxRect(120f, -88f, 250f, 88f),
            Rect.MinMaxRect(-300f, 300f, -35f, 500f),
        };

        public static bool HasGunshotDetector(Vector3 world)
        {
            var p = new Vector2(world.x, world.z);
            foreach (var r in detectorZones) if (r.Contains(p)) return true;
            return false;
        }

        /// <summary>Si el detector coge este aviso: un disparo sin silenciador en un barrio con detector (2026-12-06).</summary>
        public static bool DetectorTriggers(NpcAlert alert) =>
            alert.Gunshot && !alert.Suppressed && HasGunshotDetector(alert.Position);

        /// <summary>El detector da la zona, no el sitio exacto: la policía va a un punto a hasta 25 m del disparo.</summary>
        public static Vector3 DetectorFix(Vector3 shot, Vector2 unitCircle) => shot + new Vector3(unitCircle.x, 0f, unitCircle.y) * 25f;

        /// <summary>Segundos que tarda el detector en dar el aviso.</summary>
        public const float DetectorDelay = 3f;

        /// <summary>Cacheos: probabilidad por minuto de que una patrulla venga a registrar una esquina cerca (sin búsqueda).</summary>
        public static float FriskChance(float daylight) => Mathf.Lerp(0.3f, 0.18f, Mathf.Clamp01(daylight));

        /// <summary>Segundos mínimos entre cacheos.</summary>
        public const float FriskCooldown = 150f;
    }
}
