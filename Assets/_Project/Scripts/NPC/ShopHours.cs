using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Horario de un local (<see cref="NpcMath.ShopOpen"/>): de 8:00 a 21:00 (o el que se le dé, <see cref="SetHours"/>), y
    /// la tienda de licores siempre. Cerrado, apaga el cartel de OPEN y baja la persiana entera (en el armero, la puerta
    /// con candado). Lee la hora de <see cref="WeatherSystem"/>; sin él, abierto.
    /// Lo pone el generador en cada local.
    /// </summary>
    public sealed class ShopHours : MonoBehaviour
    {
        [SerializeField] bool liquor;
        [SerializeField] GameObject openSign;
        [SerializeField] GameObject closedShutter;
        [Tooltip("Hora a la que abre y a la que cierra (el armero, de 14 a 4: pasa la medianoche).")]
        [SerializeField] int opensAt = NpcMath.ShopOpensAt;
        [SerializeField] int closesAt = NpcMath.ShopClosesAt;

        float nextCheck;
        bool? shown;

        public bool Liquor => liquor;
        public bool IsOpen => !WeatherSystem.Instance || IsOpenAt(WeatherSystem.Instance.Hour);
        public int OpensAt => opensAt;

        /// <summary>Si está abierto a esa hora.</summary>
        public bool IsOpenAt(float hour) => liquor || NpcMath.OpenBetween(hour, opensAt, closesAt);

        /// <summary>Otro horario que el de las tiendas (lo usa el generador para el armero).</summary>
        public void SetHours(int opens, int closes)
        {
            opensAt = opens;
            closesAt = closes;
        }

        /// <summary>Lo usa el generador.</summary>
        public void Configure(bool liquor, GameObject openSign, GameObject closedShutter)
        {
            this.liquor = liquor;
            this.openSign = openSign;
            this.closedShutter = closedShutter;
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 2f;
            Refresh();
        }

        /// <summary>Pone el local como toca a la hora actual (también desde el editor, para las capturas).</summary>
        public void Refresh() => Show(IsOpen || HoldOpen);

        /// <summary>Con el jugador dentro de la tienda no se baja la persiana (lo pone <see cref="ShopInterior"/>).</summary>
        public bool HoldOpen { get; set; }

        public void Show(bool open)
        {
            if (shown == open) return;
            shown = open;
            if (openSign) openSign.SetActive(open);
            if (closedShutter) closedShutter.SetActive(!open);
        }
    }
}
