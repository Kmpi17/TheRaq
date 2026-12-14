using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Estado de una trap house (2026-12-01).</summary>
    public enum TrapState
    {
        /// <summary>Funcionando, pero aún no sabes que lo es (no sale en el mapa).</summary>
        Available,
        /// <summary>Funcionando y en tu mapa.</summary>
        Discovered,
        /// <summary>Saqueada: vacía y sin gente hasta que se rehaga.</summary>
        Looted,
        /// <summary>Rehaciéndose: vuelve a haber algo de género y menos gente.</summary>
        Recovering,
    }

    /// <summary>Casa baja con dos plantas, o piso de un bloque (se entra por el portal a un pasillo).</summary>
    public enum TrapKind { House, Apartment }

    /// <summary>Qué hace cada uno de la casa.</summary>
    public enum OccupantRole
    {
        /// <summary>Vigila la puerta o la escalera, siempre armado.</summary>
        Guard,
        /// <summary>Vende en la puerta o la ventana.</summary>
        Seller,
        /// <summary>Pasando el rato: sofá, la consola, la mesa.</summary>
        Lounger,
        /// <summary>Durmiendo la mona en un colchón: tarda en reaccionar.</summary>
        Sleeper,
        /// <summary>El que manda: junto a la caja fuerte, con la mejor arma.</summary>
        Boss,
        // Papeles de trabajo de los pisos trap (2026-12-07). El que se mueve lleva un WorkRound en su puesto.
        /// <summary>Cuida las plantas, de fila en fila; casi nunca va armado.</summary>
        Grower,
        /// <summary>Empaqueta en la mesa larga.</summary>
        Packer,
        /// <summary>Mueve cajas entre las estanterías.</summary>
        Hauler,
        /// <summary>Prepara lo que sale en el cuarto de carga.</summary>
        Loader,
        /// <summary>Llena bolsitas en el cuarto de preparar.</summary>
        Prepper,
    }

    /// <summary>
    /// Lo que sabe la casa (2026-12-02, petición del usuario: «mantener sus posiciones … investigar de manera gradual»):
    /// tranquila; con sospecha (un ruido, alguien raro en la puerta: uno o dos van a mirar, los demás atentos en su
    /// puesto); en alerta (te han visto dentro, han reventado la puerta o hay tiros: cada uno según su papel).
    /// </summary>
    public enum HouseAwareness { Calm, Suspicious, Alerted }

    /// <summary>Qué le toca a cada uno con la casa en alerta.</summary>
    public enum HouseTask
    {
        /// <summary>Aguanta su puesto con el arma fuera mirando hacia la amenaza (guardias, el jefe con la caja).</summary>
        Hold,
        /// <summary>Va a buscarte a donde te vieron u oyeron por última vez (uno o dos).</summary>
        Hunt,
    }

    /// <summary>Números de las trap houses (lógica pura, tests en <c>TrapHouseTests</c>).</summary>
    public static class TrapHouseMath
    {
        /// <summary>Lo que tarda en empezar a rehacerse una casa saqueada (s de juego real: unos 18 h del día de 20 min).</summary>
        public const float LootedSeconds = 900f;
        /// <summary>Lo que tarda en volver a funcionar del todo (s).</summary>
        public const float RecoverSeconds = 600f;
        /// <summary>Se da por saqueada cuando queda menos de esta parte de lo que valía.</summary>
        public const float LootedFraction = 0.3f;
        /// <summary>Clientes de la ventanilla: cada cuánto llega uno, cuánto tarda el primero y cuánto compra cada uno (s).</summary>
        public const float CustomerGapMin = 20f, CustomerGapMax = 40f, CustomerFirst = 3f, CustomerBuyMin = 10f, CustomerBuyMax = 20f;

        /// <summary>¿Se agacha el cliente en vez de correr a la salida? Con el peligro pegado, o en medio del camino.</summary>
        public static bool CustomerCowers(Vector3 me, Vector3 danger, Vector3 exit)
        {
            var toDanger = danger - me;
            var toExit = exit - me;
            toDanger.y = toExit.y = 0f;
            if (toDanger.magnitude < 2.5f) return true;
            float along = Vector3.Dot(toDanger, toExit.normalized);
            return along > 0f && along < toExit.magnitude && (toDanger - toExit.normalized * along).magnitude < 1.5f;
        }

        /// <summary>Distancias para sacar y quitar a la gente de la casa.</summary>
        public const float SpawnRange = 55f, DespawnRange = 85f;
        /// <summary>Se descubre al acercarse a la puerta a esta distancia (y viéndola).</summary>
        public const float DiscoverRange = 20f;
        /// <summary>Lo que dura la alarma de la casa sin verte.</summary>
        public const float AlertSeconds = 45f;
        /// <summary>Hasta dónde te ven los de dentro registrando.</summary>
        public const float NoticeRange = 13f;

        /// <summary>Estado siguiente tras <paramref name="elapsed"/> segundos en <paramref name="state"/>.</summary>
        public static TrapState Next(TrapState state, float elapsed) => state switch
        {
            TrapState.Looted when elapsed >= LootedSeconds => TrapState.Recovering,
            TrapState.Recovering when elapsed >= RecoverSeconds => TrapState.Discovered,
            _ => state,
        };

        /// <summary>Segundos que quedan para el siguiente estado (0 si no cambia solo).</summary>
        public static float Remaining(TrapState state, float elapsed) => state switch
        {
            TrapState.Looted => Mathf.Max(0f, LootedSeconds - elapsed),
            TrapState.Recovering => Mathf.Max(0f, RecoverSeconds - elapsed),
            _ => 0f,
        };

        /// <summary>Casas de la calle: cuántos de los puestos se ocupan según la dificultad y el estado.</summary>
        public static int Occupants(int posts, int tier, TrapState state)
        {
            if (state == TrapState.Looted) return 0;
            // 3, 4 y 6 según la dificultad (2026-12-01: con 8 «te revientan»).
            int n = Mathf.Min(posts, Mathf.Clamp(tier, 1, 3) switch { 1 => 3, 2 => 4, _ => 6 });
            return state == TrapState.Recovering ? Mathf.Max(1, n / 2) : n;
        }

        /// <summary>
        /// Pisos: la gente va por tipo, nunca 8 (petición del usuario, 2026-12-07); la dificultad solo cambia las armas.
        /// Rehaciéndose, la mitad redondeando hacia arriba y sin jefe (<see cref="OnDuty"/>).
        /// </summary>
        public static int Occupants(TrapFlatKind kind, TrapState state)
        {
            if (state == TrapState.Looted) return 0;
            int n = kind switch { TrapFlatKind.Home => 4, TrapFlatKind.Grow => 5, TrapFlatKind.Warehouse => 6, _ => 7 };
            return state == TrapState.Recovering ? (n + 1) / 2 : n;
        }

        /// <summary>Pisos: ¿está este papel con el piso en este estado? El jefe no vuelve hasta que funciona del todo.</summary>
        public static bool OnDuty(OccupantRole role, TrapState state) => role != OccupantRole.Boss || state != TrapState.Recovering;

        /// <summary>Dificultad con la que se rehace: una menos mientras se recupera (el botín, y en las casas también la gente).</summary>
        public static int EffectiveTier(int tier, TrapState state) => state == TrapState.Recovering ? Mathf.Max(1, tier - 1) : tier;

        /// <summary>Probabilidad de que vaya armado.</summary>
        public static float ArmedChance(OccupantRole role, int tier) => role switch
        {
            OccupantRole.Guard or OccupantRole.Boss => 1f,
            OccupantRole.Seller => 0.45f + 0.15f * tier,
            OccupantRole.Lounger => 0.3f + 0.15f * tier,
            OccupantRole.Packer or OccupantRole.Hauler or OccupantRole.Loader or OccupantRole.Prepper => 0.2f + 0.15f * tier,
            OccupantRole.Grower => 0.05f + 0.05f * tier,
            _ => 0.15f + 0.1f * tier,
        };

        /// <summary>Segundos que tarda en reaccionar a la alarma (el que duerme, mucho más).</summary>
        public static float ReactionDelay(OccupantRole role, float roll01) => role switch
        {
            OccupantRole.Sleeper => Mathf.Lerp(2.5f, 5f, roll01),
            OccupantRole.Lounger => Mathf.Lerp(0.6f, 1.6f, roll01),
            OccupantRole.Grower or OccupantRole.Packer or OccupantRole.Hauler or OccupantRole.Loader or OccupantRole.Prepper
                => Mathf.Lerp(0.4f, 1.2f, roll01), // tiene que soltar lo que lleva entre manos
            _ => Mathf.Lerp(0.2f, 0.6f, roll01),
        };

        /// <summary>Segundos que trabaja en cada parada de su recorrido (<see cref="WorkRound"/>): el cultivador, con calma.</summary>
        public static float WorkSeconds(OccupantRole role, float roll01)
            => role == OccupantRole.Grower ? Mathf.Lerp(8f, 16f, roll01) : Mathf.Lerp(4f, 9f, roll01);

        /// <summary>Segundos que la casa sigue con sospecha tras un ruido (atentos, más rápidos en verte).</summary>
        public const float SuspiciousSeconds = 40f;
        /// <summary>Lo que tarda uno en investigar: ir, mirar alrededor y volver a su puesto.</summary>
        public const float InvestigateLookSeconds = 6f;
        /// <summary>Margen alrededor de la casa del que no salen a perseguirte (m).</summary>
        public const float LeashMargin = 3f;

        /// <summary>
        /// Cuánto sube por segundo la sospecha de uno de la casa que te ve (a 1, te ha reconocido). De cerca y de frente,
        /// casi al momento; a 13 m, unos 4 s. Desde fuera (en la puerta, por una ventana) va más despacio, y con la casa
        /// en sospecha o en alerta, mucho más deprisa. Agachado se te ve menos; corriendo, más.
        /// </summary>
        public static float NoticeRate(float distance, bool playerInside, HouseAwareness awareness, bool crouched, bool running)
        {
            float rate = Mathf.Clamp01(1f - distance / NoticeRange) * 2.2f + 0.25f;
            if (distance > NoticeRange) rate = 0f;
            if (!playerInside) rate *= 0.6f;
            rate *= awareness switch { HouseAwareness.Alerted => 3f, HouseAwareness.Suspicious => 1.5f, _ => 1f };
            if (crouched) rate *= 0.55f;
            if (running) rate *= 1.3f;
            return rate;
        }

        /// <summary>Cuántos van a buscarte con la casa en alerta (los demás aguantan): 1, y 2 desde la dificultad 2.</summary>
        public static int Hunters(int tier, int awake) => Mathf.Clamp(tier >= 2 ? 2 : 1, 0, Mathf.Max(0, awake - 1));

        /// <summary>
        /// ¿Puede este papel ir a buscarte por la casa? El jefe guarda la caja, el que duerme bastante tiene con despertarse
        /// y el cultivador casi nunca va armado.
        /// </summary>
        public static bool CanHunt(OccupantRole role) => role is not (OccupantRole.Boss or OccupantRole.Sleeper or OccupantRole.Grower);

        /// <summary>Patadas que aguanta la puerta.</summary>
        public static int DoorKicks(int tier) => 1; // de una patada (petición del usuario, 2026-12-01)

        public static string Stars(int tier) => new string('■', Mathf.Clamp(tier, 1, 3)) + new string('□', 3 - Mathf.Clamp(tier, 1, 3));

        public static string StateLabel(TrapState s) => s switch
        {
            TrapState.Available => "sin descubrir",
            TrapState.Discovered => "activa",
            TrapState.Looted => "saqueada",
            TrapState.Recovering => "rehaciéndose",
            _ => "",
        };
    }
}
