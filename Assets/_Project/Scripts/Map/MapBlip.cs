using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Lo que se marca en el mapa (fijo, puesto por el generador).</summary>
    public enum MapIcon { Home, Studio, Food, Market, Pawn, Clothes, Accessories, Mission, Objective, Corner, TrapHouse, Fence, Warehouse, Gunsmith, Waypoint }

    /// <summary>
    /// Marca fija del mapa: la casa, el estudio y las tiendas. La pone el generador; <see cref="Minimap"/>
    /// las lee de <see cref="All"/>. Lo que se mueve (patrullas, helicóptero) lo saca el mapa de <see cref="WantedSystem"/>.
    /// </summary>
    public sealed class MapBlip : MonoBehaviour
    {
        [SerializeField] MapIcon icon;
        [SerializeField] string label;

        public static readonly List<MapBlip> All = new();

        public MapIcon Icon => icon;
        public string Label => label;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(MapIcon icon, string label)
        {
            this.icon = icon;
            this.label = label;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Letra y color del icono (OnGUI, sin texturas).</summary>
        public static (string letter, Color color) Style(MapIcon icon) => icon switch
        {
            MapIcon.Home => ("C", new Color(0.35f, 0.95f, 0.45f)),
            MapIcon.Studio => ("M", new Color(0.95f, 0.85f, 0.3f)),
            MapIcon.Food => ("$", new Color(0.95f, 0.6f, 0.2f)),
            MapIcon.Market => ("$", new Color(0.95f, 0.35f, 0.25f)),
            MapIcon.Pawn => ("E", new Color(0.85f, 0.75f, 0.2f)),
            MapIcon.Clothes => ("R", new Color(0.45f, 0.7f, 1f)),
            MapIcon.Accessories => ("G", new Color(0.9f, 0.5f, 0.85f)),
            MapIcon.Mission => ("!", new Color(1f, 0.9f, 0.2f)),
            MapIcon.Objective => ("●", new Color(1f, 0.85f, 0.1f)),
            MapIcon.Corner => ("E", new Color(0.7f, 0.7f, 0.7f)),
            MapIcon.TrapHouse => ("T", new Color(0.95f, 0.3f, 0.25f)),
            MapIcon.Fence => ("P", new Color(0.6f, 0.95f, 0.55f)),
            MapIcon.Warehouse => ("A", new Color(0.55f, 0.85f, 0.95f)),
            MapIcon.Gunsmith => ("Ar", new Color(0.8f, 0.8f, 0.85f)),
            MapIcon.Waypoint => ("X", new Color(1f, 0.6f, 0.18f)),
            _ => ("?", Color.white),
        };

        public static string Legend(MapIcon icon) => icon switch
        {
            MapIcon.Home => "Casa (torre T2)",
            MapIcon.Studio => "Estudio (sótano de T1)",
            MapIcon.Food => "Comida",
            MapIcon.Market => "Comida y licores 24 h",
            MapIcon.Pawn => "Casa de empeños (armas)",
            MapIcon.Clothes => "Ropa",
            MapIcon.Accessories => "Gorras, gafas y cadenas",
            MapIcon.Mission => "Encargos de Teddy (te llama al móvil, T)",
            MapIcon.Objective => "Objetivo de la misión",
            MapIcon.Corner => "Esquina de venta (color de su banda; verde, tuya)",
            MapIcon.TrapHouse => "Trap house (rojo activa, gris saqueada, ámbar rehaciéndose)",
            MapIcon.Fence => "Perista (compra lo robado)",
            MapIcon.Warehouse => "Tu almacén",
            MapIcon.Gunsmith => "Armero (piezas, acabados y limpieza; 14:00–4:00)",
            MapIcon.Waypoint => "Tu marca (clic derecho en el mapa; otra vez encima, se quita)",
            _ => "",
        };

        public static MapIcon For(ShopStock stock) => stock switch
        {
            ShopStock.Market or ShopStock.Dollar => MapIcon.Market,
            ShopStock.Pawn => MapIcon.Pawn,
            ShopStock.Clothes => MapIcon.Clothes,
            ShopStock.Accessories => MapIcon.Accessories,
            _ => MapIcon.Food,
        };
    }
}
