using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Cómo se coge un arma (ver <see cref="WeaponHold"/>).</summary>
    public enum HoldStyle
    {
        /// <summary>Pistola y revólver: a dos manos con los brazos estirados delante de la cara; bajada, en la mano derecha.</summary>
        Handgun,
        /// <summary>Subfusil de bolsillo: como la pistola, pero más recogida (pesa y sube al disparar).</summary>
        Compact,
        /// <summary>Subfusil con culata: culata al hombro, mejilla en el arma, la izquierda bajo el cañón.</summary>
        Shouldered,
        /// <summary>Sin culata (AK corta, recortada, subfusil barato): a dos manos delante del pecho, codos abajo.</summary>
        Stockless,
        /// <summary>Armas blancas: las mueve el golpe (<see cref="PlayerCombat"/>).</summary>
        Melee,
    }

    /// <summary>
    /// Poses de cada tipo de arma (2026-11-29, petición del usuario: «mejoraria los modelos de las armas y como la cogen
    /// cuando corren o de normal y como apuntan dependiendo del arma»). Lógica pura (tests en EditMode): dónde va el arma
    /// apuntando (respecto al hombro derecho, en el espacio del modelo), dónde va bajada y corriendo con las de dos manos
    /// (respecto a la columna) y cuánto se inclinan el tronco y la cabeza. Las usan <see cref="PlayerCombat"/>,
    /// <c>PlayerAnimator</c> y <c>NpcAnimator</c>.
    /// <para>
    /// Las posiciones son del origen del arma (el objeto <c>Pistola</c>), que se empuña por
    /// <see cref="WeaponModels.GripLocal"/>; el arma mira a +Z.
    /// </para>
    /// </summary>
    public static class WeaponHold
    {
        public static HoldStyle Style(string weaponId) => weaponId switch
        {
            null => HoldStyle.Handgun,
            ItemCatalog.Smg => HoldStyle.Shouldered,
            ItemCatalog.AkPistol or ItemCatalog.Shotgun or ItemCatalog.CheapSmg => HoldStyle.Stockless,
            ItemCatalog.MachinePistol => HoldStyle.Compact,
            ItemCatalog.Bat or ItemCatalog.Knife or ItemCatalog.Bottle or ItemCatalog.BrokenBottle => HoldStyle.Melee,
            _ => HoldStyle.Handgun,
        };

        /// <summary>¿Se lleva con las dos manos también bajada (y al correr)?</summary>
        public static bool TwoHandCarry(HoldStyle s) => s is HoldStyle.Shouldered or HoldStyle.Stockless;

        /// <summary>
        /// Apuntando: dónde va el arma respecto al pivote del hombro derecho (x 0.1, y a la altura del hombro), antes de
        /// girarla con la mira arriba o abajo. La pistola, lejos, con los brazos casi estirados; la de culata, con la
        /// culata (unos 0.17 m detrás de la empuñadura) en el hombro y el ojo sobre el arma; la de sin culata, más baja y
        /// recogida, delante del pecho.
        /// </summary>
        public static Vector3 AimOffset(HoldStyle s) => s switch
        {
            HoldStyle.Compact => new Vector3(0.03f, 0.01f, 0.52f),
            HoldStyle.Shouldered => new Vector3(-0.02f, 0.02f, 0.27f),
            HoldStyle.Stockless => new Vector3(-0.04f, -0.10f, 0.36f),
            _ => new Vector3(0.05f, 0.04f, 0.58f), // con 0.66 los brazos no llegaban: iban tiesos y la izquierda se quedaba a 9 cm
        };

        /// <summary>
        /// Dos manos, bajada (en reposo o andando): «preparada baja», en diagonal por delante del cuerpo, empuñadura a la
        /// altura de la cadera derecha y el cañón hacia el suelo a la izquierda. Respecto a la columna.
        /// </summary>
        public static readonly Vector3 LowReadyPos = new(0.12f, 0.06f, 0.24f);
        public static readonly Vector3 LowReadyEuler = new(38f, -32f, 12f);

        /// <summary>
        /// Dos manos, corriendo: cruzada delante del vientre, más alta y recogida que andando y con el cañón adelante, a la
        /// izquierda y algo abajo (2026-11-30; antes, sobre el pecho con el cañón arriba, y se quedaba pegada a la cara).
        /// </summary>
        public static readonly Vector3 PortPos = new(0.09f, 0.11f, 0.27f);
        public static readonly Vector3 PortEuler = new(20f, -30f, 10f);

        /// <summary>
        /// Arma de una mano bajada: hacia dónde apunta respecto al cuerpo (cañón adelante y abajo, algo hacia fuera), más
        /// abajo andando que corriendo. La muñeca se dobla para eso, sea cual sea el balanceo del brazo (antes la mano iba
        /// fija al antebrazo y, trotando con el codo doblado, el cañón acababa hacia arriba junto al hombro).
        /// </summary>
        public static Quaternion LoweredGun(Quaternion body, float run) => body * Quaternion.Euler(Mathf.Lerp(55f, 38f, Mathf.Clamp01(run)), 8f, 0f);

        /// <summary>
        /// La rotación local de la mano (hija del codo) para llevar el arma así, empuñada por <paramref name="grip"/>; la
        /// muñeca no se dobla más de <paramref name="maxBend"/> grados.
        /// </summary>
        public static Quaternion LoweredHand(Quaternion elbowWorld, Quaternion gunWorld, Quaternion grip, float maxBend = 75f)
        {
            var local = Quaternion.Inverse(elbowWorld) * (gunWorld * grip);
            float angle = Quaternion.Angle(Quaternion.identity, local);
            return angle > maxBend ? Quaternion.Slerp(Quaternion.identity, local, maxBend / angle) : local;
        }

        /// <summary>¿Se lleva al hombro cuando no se usa? (el bate, cogido con la derecha).</summary>
        public static bool ShoulderCarry(string weaponId) => weaponId == ItemCatalog.Bat;

        /// <summary>Bate al hombro: la mano derecha delante del pecho y el bate apoyado en el hombro, hacia atrás y arriba.</summary>
        public static readonly Vector3 ShoulderPos = new(0.1f, 0.22f, 0.2f);
        /// <remarks>El bate apunta arriba, atrás y a la derecha (por encima del hombro derecho): dirección (0.18, 0.8, -0.57) de la columna.</remarks>
        public static readonly Vector3 ShoulderEuler = new(-53.2f, 162.5f, 0f);

        /// <summary>Pose de llevarla (dos manos) según cuánto corre (0 andando, 1 trotando o esprintando).</summary>
        public static void Carry(float run, out Vector3 position, out Quaternion rotation)
        {
            run = Mathf.Clamp01(run);
            position = Vector3.Lerp(LowReadyPos, PortPos, run);
            rotation = Quaternion.Slerp(Quaternion.Euler(LowReadyEuler), Quaternion.Euler(PortEuler), run);
        }

        /// <summary>
        /// Cuánto se echa adelante el tronco y baja la cabeza apuntando (grados, encima de lo que ya hace la pose de
        /// apuntar), y cuánto se ladea la cabeza hacia el arma (la mejilla en la culata).
        /// </summary>
        public static (float lean, float headPitch, float headRoll) AimBody(HoldStyle s) => s switch
        {
            HoldStyle.Shouldered => (6f, 10f, -12f),
            HoldStyle.Stockless => (5f, 4f, 0f),
            HoldStyle.Compact => (2f, 0f, 0f),
            _ => (0f, 0f, 0f),
        };

        /// <summary>
        /// Al disparar, cuánto sube y retrocede el arma (metros y grados por disparo, se recupera sola): la recortada y la
        /// AK, mucho; la de culata, poco porque la sujeta el hombro.
        /// </summary>
        public static (float back, float kick) Recoil(HoldStyle s, string weaponId) => s switch
        {
            HoldStyle.Shouldered => (0.025f, 3f),
            HoldStyle.Stockless => weaponId == ItemCatalog.Shotgun ? (0.08f, 16f) : (0.05f, 8f),
            HoldStyle.Compact => (0.035f, 7f),
            _ => weaponId == ItemCatalog.Revolver ? (0.05f, 12f) : (0.035f, 8f),
        };
    }
}
