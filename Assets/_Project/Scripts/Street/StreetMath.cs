using System.Text;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Números de la economía de la calle (petición del usuario, 2026-11-29): vender en las esquinas, tomar las de otras
    /// bandas y defender las tuyas, y la crew. Lógica pura (tests en EditMode, <c>StreetEconomyTests</c>).
    /// </summary>
    public static class StreetMath
    {
        // ---------- Esquinas ----------

        /// <summary>A cuánto (m) de la esquina se cuenta que estás en ella (para vender o tomarla).</summary>
        public const float CornerRadius = 7f;
        /// <summary>Tomar una esquina: sin nadie de su banda en pie a <see cref="CaptureClearRadius"/> m, aguantar estos segundos.</summary>
        public const float CaptureSeconds = 45f, CaptureClearRadius = 22f;
        /// <summary>Un ataque a una de tus esquinas: tienes este tiempo para llegar; a esta distancia aparecen; a esta, la defiendes.</summary>
        public const float AttackWarnSeconds = 180f, AttackSpawnDistance = 70f, DefendRadius = 30f;
        /// <summary>Fama de la calle por tomar y por defender una esquina.</summary>
        public const int CaptureFame = 25, DefendFame = 10;

        /// <summary>Lo que se avanza tomando una esquina: sube estando y sin defensores; si no, baja a la mitad de ritmo.</summary>
        public static float CaptureProgress(float current, float dt, bool present, bool clear)
            => present && clear ? Mathf.Min(CaptureSeconds, current + dt) : Mathf.Max(0f, current - dt * 0.5f);

        /// <summary>Segundos hasta el siguiente ataque a tus esquinas (6–10 min), algo antes cuantas más tienes.</summary>
        public static float NextAttackDelay(float roll01, int conquered)
            => Mathf.Lerp(360f, 600f, Mathf.Clamp01(roll01)) / (1f + 0.15f * Mathf.Max(0, conquered - 1));

        /// <summary>Atacantes que mandan a por una esquina.</summary>
        public static int AttackersFor(float roll01) => 3 + (roll01 > 0.6f ? 1 : 0);

        /// <summary>Nombre legible de una esquina a partir del nombre de su sitio («AparcamientoP2» → «Aparcamiento P2»).</summary>
        public static string PrettyName(string spotName)
        {
            if (string.IsNullOrEmpty(spotName)) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < spotName.Length; i++)
            {
                char c = spotName[i];
                if (i > 0 && (char.IsUpper(c) || (char.IsDigit(c) && !char.IsDigit(spotName[i - 1]))) && spotName[i - 1] != ' ' && !char.IsUpper(spotName[i - 1]))
                    sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString();
        }

        // ---------- Venta ----------

        /// <summary>Lo que trae el proveedor de una vez.</summary>
        public const int SupplierLot = 10;

        /// <summary>Lo que paga el proveedor por un paquete prensado (los almacenes trap). Es el único que los compra.</summary>
        public const int PackagePrice = 800;

        /// <summary>Lo que te cobra el proveedor por un lote.</summary>
        public static int SupplierPrice(string id) => id switch
        {
            ItemCatalog.Weed => 100,
            ItemCatalog.Pills => 220,
            _ => 0,
        };

        /// <summary>Lo que paga un cliente por una unidad: hierba 20–30 $, pastillas 40–60 $; de noche, un 15 % más.</summary>
        public static int SalePrice(string id, bool night, float roll01)
        {
            float p = id switch
            {
                ItemCatalog.Weed => Mathf.Lerp(20f, 30f, Mathf.Clamp01(roll01)),
                ItemCatalog.Pills => Mathf.Lerp(40f, 60f, Mathf.Clamp01(roll01)),
                _ => 0f,
            };
            return Mathf.RoundToInt(p * (night ? 1.15f : 1f));
        }

        /// <summary>Segundos hasta el siguiente cliente: 9–18 s, antes de noche y con más fama.</summary>
        public static float BuyerInterval(bool night, int rank, float roll01)
            => Mathf.Lerp(9f, 18f, Mathf.Clamp01(roll01)) * (night ? 0.7f : 1f) * Mathf.Max(0.6f, 1f - 0.08f * Mathf.Max(0, rank));

        /// <summary>Probabilidad de que un vecino llame a la policía por una venta (sin agentes cerca).</summary>
        public const float WitnessCallChance = 0.04f;
        /// <summary>A cuántos metros un agente te ve vender.</summary>
        public const float PoliceSeeRange = 28f;

        /// <summary>Probabilidad de que una venta atraiga a una banda rival: más en las zonas en disputa.</summary>
        public static float RivalHeatChance(bool disputed) => disputed ? 0.12f : 0.04f;

        // ---------- Crew ----------

        /// <summary>Gente que te sigue según tu rango: «Del bloque» 1, «Conocido en el barrio» 2, a partir de ahí 3.</summary>
        public static int CrewSlots(int rank) => Mathf.Clamp(rank, 0, 3);

        /// <summary>Más lejos que esto (m) y sin verte, el de la crew aparece a tu lado al llamarle.</summary>
        public const float CrewTeleportDistance = 60f;

        static readonly string[] crewNames = { "Dante", "Marcus", "Andre", "Terrell", "Darius", "Isaiah", "Jamal", "Kevin", "Malik", "Tavon" };

        /// <summary>Nombre (inventado) para el de la crew número <paramref name="i"/>.</summary>
        public static string CrewName(int i) => crewNames[Mathf.Abs(i) % crewNames.Length];
    }
}
