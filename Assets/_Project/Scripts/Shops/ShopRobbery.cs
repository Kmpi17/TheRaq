using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Números del atraco (lógica pura, tests en EditMode <c>ShopAndMapTests</c>).</summary>
    public static class RobberyMath
    {
        /// <summary>Segundos apuntando al dependiente hasta que acaba de llenar la bolsa.</summary>
        public const float FillSeconds = 7f;
        /// <summary>Sin apuntarle este tiempo, el dependiente se agacha tras el mostrador y el atraco se acaba.</summary>
        public const float GraceSeconds = 2.5f;
        /// <summary>Hasta dónde y con qué ángulo cuenta que le apuntas.</summary>
        public const float AimRange = 10f, AimAngle = 14f;
        /// <summary>Lo que tarda la caja en volver a tener dinero: un día de juego (20 min reales).</summary>
        public const float RefillSeconds = 1200f;
        /// <summary>Después de un atraco, la tienda no te atiende durante este tiempo (medio día).</summary>
        public const float BannedSeconds = 600f;

        /// <summary>
        /// Lo que hay en la caja: de 180 a 420 $, más de noche (a esa hora la tienda de licores es lo único abierto y hace
        /// caja); si el atraco se corta a medias, la parte que ya había metido en la bolsa.
        /// </summary>
        public static int Take(float roll01, float hour, float progress01)
        {
            bool night = hour >= 21f || hour < 6f;
            float full = Mathf.Lerp(180f, 420f, Mathf.Clamp01(roll01)) * (night ? 1.3f : 1f);
            return Mathf.RoundToInt(full * Mathf.Clamp01(progress01) / 5f) * 5;
        }

        /// <summary>¿Le está apuntando? (ángulo entre lo que apunta la cámara y el pecho del dependiente).</summary>
        public static bool AimsAt(Vector3 rayOrigin, Vector3 rayDir, Vector3 target, float distanceFromPlayer)
            => distanceFromPlayer <= AimRange && Vector3.Angle(rayDir, target - rayOrigin) <= AimAngle;
    }

    /// <summary>
    /// Atraco a la tienda de licores (petición del usuario, 2026-11-21): dentro, apunta con la pistola al dependiente.
    /// Levanta las manos y pulsa la alarma (búsqueda de nivel 2, <see cref="Crime.Robbery"/>), y mientras le sigas
    /// apuntando llena la bolsa (<see cref="RobberyMath.FillSeconds"/>). Si dejas de apuntarle, se agacha y te llevas lo
    /// que ya había metido; si sales de la tienda, nada. La caja tarda un día en volver a tener dinero y, mientras, la
    /// tienda no te atiende. El dependiente está tras la mampara antibalas: no se le puede disparar, solo amenazar.
    /// </summary>
    public sealed class ShopRobbery : MonoBehaviour
    {
        [SerializeField] ShopInterior shop;

        public enum Phase { Ready, Robbing, Empty }

        public Phase Current { get; private set; } = Phase.Ready;
        public float Progress { get; private set; }
        public int LastTake { get; private set; }
        float emptySince = -1e9f, lastAimed, roll;
        Transform player;
        PlayerCombat combat;
        PlayerInventory inventory;
        ThirdPersonCamera cam;

        public ShopInterior Shop => shop;
        /// <summary>La tienda no atiende al jugador (le ha atracado hace poco).</summary>
        public bool Banned => Time.time - emptySince < RobberyMath.BannedSeconds;
        public bool RegisterEmpty => Current == Phase.Empty;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(ShopInterior shop) => this.shop = shop;

        void Update()
        {
            if (Current == Phase.Empty && Time.time - emptySince >= RobberyMath.RefillSeconds) Current = Phase.Ready;
            if (!shop || !FindPlayer()) return;
            bool threat = PlayerThreatensClerk();
            Step(threat, Time.deltaTime);
        }

        bool FindPlayer()
        {
            if (player) return true;
            var go = GameObject.FindWithTag("Player");
            if (!go) return false;
            player = go.transform;
            combat = go.GetComponent<PlayerCombat>();
            inventory = go.GetComponent<PlayerInventory>();
            cam = FindAnyObjectByType<ThirdPersonCamera>();
            return true;
        }

        bool PlayerThreatensClerk()
        {
            if (!shop.PlayerInside || !shop.HasClerk || !combat || !combat.IsAiming) return false;
            var weapon = inventory ? inventory.EquippedWeapon : null;
            if (weapon == null || string.IsNullOrEmpty(weapon.AmmoId)) return false; // con un arma de fuego
            var chest = shop.Clerk.transform.position + Vector3.up * 1.3f;
            var ray = cam ? cam.AimRay : new Ray(player.position + Vector3.up * 1.4f, player.forward);
            return RobberyMath.AimsAt(ray.origin, ray.direction, chest, Vector3.Distance(player.position, shop.Clerk.transform.position));
        }

        /// <summary>Un paso del atraco: <paramref name="threat"/> = el jugador le está apuntando (público para los tests).</summary>
        public void Step(bool threat, float dt)
        {
            var clerk = shop ? shop.Clerk : null;
            switch (Current)
            {
                case Phase.Ready:
                    if (!threat || !clerk || clerk.Dead) return;
                    Current = Phase.Robbing;
                    Progress = 0f;
                    lastAimed = Time.time;
                    roll = Random.value;
                    clerk.SetHandsUp(true);
                    // Pulsa la alarma silenciosa: la policía viene, aunque nadie más lo vea.
                    WantedSystem.Instance?.Report(Crime.Robbery, player ? player.position : transform.position, ReportSource.Witness);
                    NpcPopulation.Instance?.Toast("«¡Vale, vale, no dispares! Te lo doy todo…»", 3f);
                    break;

                case Phase.Robbing:
                    if (!clerk || clerk.Dead || !shop.PlayerInside)
                    {
                        // Muerto o te has ido: lo de la bolsa se queda en la tienda.
                        Finish(0, null);
                        return;
                    }
                    if (threat)
                    {
                        lastAimed = Time.time;
                        Progress = Mathf.Min(1f, Progress + dt / RobberyMath.FillSeconds);
                        if (Progress >= 1f) Finish(RobberyMath.Take(roll, Hour, 1f), "Te llevas la caja");
                    }
                    else if (Time.time - lastAimed > RobberyMath.GraceSeconds)
                    {
                        clerk.Duck(12f);
                        Finish(RobberyMath.Take(roll, Hour, Progress), "El dependiente se ha agachado tras el mostrador");
                    }
                    break;
            }
        }

        static float Hour => WeatherSystem.Instance ? WeatherSystem.Instance.Hour : 12f;

        void Finish(int money, string message)
        {
            Current = Phase.Empty;
            emptySince = Time.time;
            LastTake = money;
            var clerk = shop ? shop.Clerk : null;
            if (clerk && !clerk.Dead && clerk.HandsUp) clerk.SetHandsUp(false);
            if (money > 0 && inventory) inventory.AddMoney(money);
            if (message != null) NpcPopulation.Instance?.Toast(money > 0 ? $"{message}: +${money}" : message, 4f);
        }

        void OnGUI()
        {
            UiTheme.Use();
            if (Current != Phase.Robbing) return;
            float w = 320f, x = (Screen.width - w) / 2f, y = Screen.height * 0.72f;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(x - 4f, y - 26f, w + 8f, 44f), Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.8f, 0.2f);
            GUI.DrawTexture(new Rect(x, y, w * Progress, 12f), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(x, y - 24f, w, 22f), "ATRACO: no dejes de apuntarle mientras llena la bolsa");
        }
    }
}
