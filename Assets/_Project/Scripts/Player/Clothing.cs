using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Partes del cuerpo. Cabeza, cara (gafas) y cuello (cadena) pueden ir sin nada (<see cref="ClothingCatalog.IsOptional"/>).</summary>
    public enum ClothingSlot { Head, Torso, Legs, Feet, Face, Neck }

    /// <summary>Forma de la prenda: decide qué piezas del modelo se ven (<see cref="PlayerOutfit"/>).</summary>
    /// <remarks>Los nuevos van siempre al final: el generador indexa las texturas de tejido por este orden.</remarks>
    public enum ClothingStyle
    {
        Cap, Beanie, Hoodie, Puffer, Tee, Jeans, Sweatpants, Sneakers, Boots,
        BucketHat, Durag, Polo, Vest, Shirt, Khakis, Sunglasses, Chain, ChainPendant,
        // 2026-11-29 (ropa de la época, docs/npcs/ropa_epoca.md): camiseta de baloncesto sobre camiseta, chaqueta
        // universitaria, vaqueros pitillo y zapatillas altas.
        Jersey, Varsity, SkinnyJeans, HighTops,
        // 2026-12-17 (catálogo de piezas de calidad, docs/npcs/catalogo_ropa.md): chaqueta de cuero con parches, cargo
        // de camuflaje, pasamontañas y camiseta estampada. Los colores van en la textura (no se tiñen).
        LeatherJacket, CamoCargo, Balaclava, TeeGraphic,
        // Segunda tanda: polo con emblema bordado, cortavientos de nailon y pitillo con rodillas rotas.
        PoloEmblem, Windbreaker, SkinnyRipped,
        // Sudadera con la capucha puesta (tapa el pelo).
        HoodieUp,
        // Gorra plana con la pegatina dorada en la visera y botas trigo sin atar con la lengüeta fuera.
        CapSticker, BootsOpen,
        // Chaleco portaplacas de verdad (MOLLE, cargadores) sobre camiseta azul marino de manga larga: el de la policía.
        TacticalVest,
        // Camiseta blanca de memorial: retrato inventado y borroso, alas y «RIP» (no es nadie real).
        TeeMemorial,
    }

    public sealed class ClothingDef
    {
        /// <summary>Uniforme (policía): solo lo llevan los NPC, no sale en el armario.</summary>
        public bool Uniform;
        public string Id, Name;
        public ClothingSlot Slot;
        public ClothingStyle Style;
        public Color Color;
    }

    /// <summary>Toda la ropa del juego, en código. Prendas genéricas de la época, sin marcas.</summary>
    public static class ClothingCatalog
    {
        static readonly Dictionary<string, ClothingDef> items = new();
        static readonly List<ClothingDef> ordered = new();

        static ClothingCatalog()
        {
            void Add(string id, string name, ClothingSlot slot, ClothingStyle style, Color color)
            {
                var def = new ClothingDef { Id = id, Name = name, Slot = slot, Style = style, Color = color };
                items[id] = def;
                ordered.Add(def);
            }

            Add("gorra_roja", "Gorra roja", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.7f, 0.1f, 0.1f));
            Add("gorra_negra", "Gorra negra", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.06f, 0.06f, 0.07f));
            Add("gorro_gris", "Gorro de lana gris", ClothingSlot.Head, ClothingStyle.Beanie, new Color(0.4f, 0.41f, 0.43f));
            Add("gorro_negro", "Gorro de lana negro", ClothingSlot.Head, ClothingStyle.Beanie, new Color(0.07f, 0.07f, 0.08f));
            Add("pescador_blanco", "Gorro de pescador blanco", ClothingSlot.Head, ClothingStyle.BucketHat, new Color(0.88f, 0.87f, 0.83f));
            Add("pescador_beige", "Gorro de pescador beige", ClothingSlot.Head, ClothingStyle.BucketHat, new Color(0.62f, 0.55f, 0.42f));
            Add("panuelo_negro", "Pañuelo de cabeza negro", ClothingSlot.Head, ClothingStyle.Durag, new Color(0.06f, 0.06f, 0.07f));

            Add("sudadera_negra", "Sudadera negra", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.12f, 0.12f, 0.13f));
            Add("sudadera_gris", "Sudadera gris", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.45f, 0.46f, 0.48f));
            Add("plumifero_negro", "Plumífero negro", ClothingSlot.Torso, ClothingStyle.Puffer, new Color(0.05f, 0.05f, 0.06f));
            Add("plumifero_beige", "Plumífero beige", ClothingSlot.Torso, ClothingStyle.Puffer, new Color(0.6f, 0.52f, 0.38f));
            Add("camiseta_blanca", "Camiseta blanca XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.9f, 0.9f, 0.88f));
            Add("camiseta_gris", "Camiseta gris XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.55f, 0.56f, 0.57f));
            Add("camiseta_amarilla", "Camiseta amarilla XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.85f, 0.68f, 0.2f));
            Add("camiseta_verde", "Camiseta verde XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.17f, 0.27f, 0.18f));
            // El polo de rayas lleva los colores en la textura: el tinte es casi blanco.
            Add("polo_rayas", "Polo de rayas", ClothingSlot.Torso, ClothingStyle.Polo, new Color(0.95f, 0.95f, 0.95f));
            Add("chaleco_negro", "Chaleco negro y camiseta", ClothingSlot.Torso, ClothingStyle.Vest, new Color(0.07f, 0.07f, 0.08f));
            Add("camisa_vaquera", "Camisa vaquera", ClothingSlot.Torso, ClothingStyle.Shirt, new Color(0.45f, 0.55f, 0.7f));

            Add("vaqueros_oscuros", "Vaqueros oscuros", ClothingSlot.Legs, ClothingStyle.Jeans, new Color(0.12f, 0.16f, 0.28f));
            Add("vaqueros_negros", "Vaqueros negros", ClothingSlot.Legs, ClothingStyle.Jeans, new Color(0.07f, 0.07f, 0.08f));
            Add("chandal_gris", "Pantalón de chándal gris", ClothingSlot.Legs, ClothingStyle.Sweatpants, new Color(0.42f, 0.43f, 0.45f));
            Add("vaqueros_claros", "Vaqueros anchos claros", ClothingSlot.Legs, ClothingStyle.Jeans, new Color(0.5f, 0.6f, 0.74f));
            Add("pantalon_caqui", "Pantalón caqui de bolsillos", ClothingSlot.Legs, ClothingStyle.Khakis, new Color(0.56f, 0.51f, 0.39f));

            Add("zapatillas_blancas", "Zapatillas blancas", ClothingSlot.Feet, ClothingStyle.Sneakers, new Color(0.92f, 0.92f, 0.9f));
            Add("zapatillas_negras", "Zapatillas negras", ClothingSlot.Feet, ClothingStyle.Sneakers, new Color(0.05f, 0.05f, 0.06f));
            Add("botas_trabajo", "Botas de trabajo", ClothingSlot.Feet, ClothingStyle.Boots, new Color(0.62f, 0.45f, 0.22f));

            // Colores de grupo (docs/npcs/facciones.md): granate Kessler, mostaza Dunmore, verde oscuro Larkin; y ropa de civil.
            Add("gorra_blanca", "Gorra blanca", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.88f, 0.88f, 0.86f));
            Add("gorra_granate", "Gorra granate", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.38f, 0.07f, 0.1f));
            Add("gorra_verde", "Gorra verde oscuro", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.1f, 0.22f, 0.13f));
            Add("gorro_mostaza", "Gorro de lana mostaza", ClothingSlot.Head, ClothingStyle.Beanie, new Color(0.72f, 0.55f, 0.12f));
            Add("sudadera_granate", "Sudadera granate", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.38f, 0.07f, 0.1f));
            Add("camiseta_granate", "Camiseta granate XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.42f, 0.08f, 0.11f));
            Add("sudadera_mostaza", "Sudadera mostaza", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.72f, 0.55f, 0.12f));
            Add("sudadera_verde", "Sudadera verde oscuro", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.1f, 0.22f, 0.13f));
            Add("sudadera_azul", "Sudadera azul", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.16f, 0.24f, 0.45f));
            Add("plumifero_azul", "Plumífero azul marino", ClothingSlot.Torso, ClothingStyle.Puffer, new Color(0.08f, 0.11f, 0.24f));
            Add("abrigo_marron", "Plumífero marrón", ClothingSlot.Torso, ClothingStyle.Puffer, new Color(0.32f, 0.21f, 0.13f));
            // Barrio norte: morado Holloway, naranja tostado Merrin Court. Y ropa de obrero del polígono.
            Add("gorra_morada", "Gorra morada", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.3f, 0.13f, 0.4f));
            Add("gorro_morado", "Gorro de lana morado", ClothingSlot.Head, ClothingStyle.Beanie, new Color(0.3f, 0.13f, 0.4f));
            Add("sudadera_morada", "Sudadera morada", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.3f, 0.13f, 0.4f));
            Add("camiseta_morada", "Camiseta morada XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.34f, 0.15f, 0.45f));
            Add("gorra_naranja", "Gorra naranja", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.78f, 0.36f, 0.08f));
            Add("gorro_naranja", "Gorro de lana naranja", ClothingSlot.Head, ClothingStyle.Beanie, new Color(0.78f, 0.36f, 0.08f));
            Add("sudadera_naranja", "Sudadera naranja", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.75f, 0.34f, 0.08f));
            Add("camiseta_naranja", "Camiseta naranja XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.8f, 0.38f, 0.1f));
            Add("plumifero_naranja", "Plumífero naranja", ClothingSlot.Torso, ClothingStyle.Puffer, new Color(0.7f, 0.32f, 0.08f));
            Add("chaleco_reflectante", "Chaleco reflectante", ClothingSlot.Torso, ClothingStyle.Vest, new Color(0.78f, 0.9f, 0.12f));
            Add("pantalon_trabajo", "Pantalón de trabajo", ClothingSlot.Legs, ClothingStyle.Khakis, new Color(0.16f, 0.2f, 0.27f));

            // Complementos: el color es el de la montura o el metal (los cristales siempre son oscuros).
            Add("gafas_negras", "Gafas de sol negras", ClothingSlot.Face, ClothingStyle.Sunglasses, new Color(0.04f, 0.04f, 0.05f));
            Add("gafas_doradas", "Gafas de sol doradas", ClothingSlot.Face, ClothingStyle.Sunglasses, new Color(0.8f, 0.64f, 0.26f));
            Add("gafas_blancas", "Gafas de sol blancas", ClothingSlot.Face, ClothingStyle.Sunglasses, new Color(0.9f, 0.9f, 0.88f));
            Add("cadena_oro", "Cadena de oro", ClothingSlot.Neck, ClothingStyle.Chain, new Color(0.85f, 0.68f, 0.25f));
            Add("cadena_plata", "Cadena de plata", ClothingSlot.Neck, ClothingStyle.Chain, new Color(0.76f, 0.77f, 0.79f));
            Add("cadena_colgante", "Cadena con colgante", ClothingSlot.Neck, ClothingStyle.ChainPendant, new Color(0.85f, 0.68f, 0.25f));

            // Ropa de la época (2026-11-29, docs/npcs/ropa_epoca.md): genérica, sin marcas ni números de jugadores reales.
            Add("baloncesto_roja", "Camiseta de baloncesto roja", ClothingSlot.Torso, ClothingStyle.Jersey, new Color(0.66f, 0.1f, 0.12f));
            Add("baloncesto_negra", "Camiseta de baloncesto negra", ClothingSlot.Torso, ClothingStyle.Jersey, new Color(0.08f, 0.08f, 0.09f));
            Add("baloncesto_azul", "Camiseta de baloncesto azul", ClothingSlot.Torso, ClothingStyle.Jersey, new Color(0.14f, 0.24f, 0.5f));
            Add("universitaria_negra", "Chaqueta universitaria negra", ClothingSlot.Torso, ClothingStyle.Varsity, new Color(0.08f, 0.08f, 0.09f));
            Add("universitaria_granate", "Chaqueta universitaria granate", ClothingSlot.Torso, ClothingStyle.Varsity, new Color(0.38f, 0.07f, 0.1f));
            Add("universitaria_verde", "Chaqueta universitaria verde", ClothingSlot.Torso, ClothingStyle.Varsity, new Color(0.1f, 0.22f, 0.13f));
            Add("camiseta_negra", "Camiseta negra XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.07f, 0.07f, 0.08f));
            Add("camiseta_roja", "Camiseta roja XL", ClothingSlot.Torso, ClothingStyle.Tee, new Color(0.62f, 0.1f, 0.1f));
            Add("chaleco_rojo", "Chaleco rojo y camiseta", ClothingSlot.Torso, ClothingStyle.Vest, new Color(0.6f, 0.1f, 0.1f));
            Add("sudadera_blanca", "Sudadera blanca", ClothingSlot.Torso, ClothingStyle.Hoodie, new Color(0.86f, 0.86f, 0.84f));
            Add("pitillo_negro", "Vaqueros pitillo negros", ClothingSlot.Legs, ClothingStyle.SkinnyJeans, new Color(0.07f, 0.07f, 0.08f));
            Add("pitillo_lavado", "Vaqueros pitillo lavados", ClothingSlot.Legs, ClothingStyle.SkinnyJeans, new Color(0.46f, 0.55f, 0.66f));
            Add("pitillo_oscuro", "Vaqueros pitillo oscuros", ClothingSlot.Legs, ClothingStyle.SkinnyJeans, new Color(0.13f, 0.17f, 0.3f));
            Add("chandal_negro", "Pantalón de chándal negro", ClothingSlot.Legs, ClothingStyle.Sweatpants, new Color(0.07f, 0.07f, 0.08f));
            Add("altas_blancas", "Zapatillas altas blancas", ClothingSlot.Feet, ClothingStyle.HighTops, new Color(0.92f, 0.92f, 0.9f));
            Add("altas_negras", "Zapatillas altas negras", ClothingSlot.Feet, ClothingStyle.HighTops, new Color(0.06f, 0.06f, 0.07f));
            Add("altas_rojas", "Zapatillas altas rojas", ClothingSlot.Feet, ClothingStyle.HighTops, new Color(0.6f, 0.08f, 0.1f));
            Add("botas_trigo", "Botas de trabajo color trigo", ClothingSlot.Feet, ClothingStyle.Boots, new Color(0.78f, 0.6f, 0.34f));
            Add("gorra_azul", "Gorra azul marino", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.08f, 0.11f, 0.24f));
            Add("pescador_negro", "Gorro de pescador negro", ClothingSlot.Head, ClothingStyle.BucketHat, new Color(0.07f, 0.07f, 0.08f));
            Add("panuelo_rojo", "Pañuelo de cabeza rojo", ClothingSlot.Head, ClothingStyle.Durag, new Color(0.6f, 0.08f, 0.1f));
            Add("panuelo_blanco", "Pañuelo de cabeza blanco", ClothingSlot.Head, ClothingStyle.Durag, new Color(0.88f, 0.88f, 0.86f));
            Add("gafas_rojas", "Gafas de sol rojas", ClothingSlot.Face, ClothingStyle.Sunglasses, new Color(0.6f, 0.08f, 0.1f));
            Add("colgante_plata", "Cadena de plata con colgante", ClothingSlot.Neck, ClothingStyle.ChainPendant, new Color(0.76f, 0.77f, 0.79f));

            // Piezas de calidad (2026-12-17, docs/npcs/catalogo_ropa.md): una prenda distinta cada una, con su construcción
            // pintada y los colores en la textura. El color de aquí solo vale para el cuerpo antiguo de piezas.
            Add("chaqueta_cuero", "Chaqueta de cuero con parches", ClothingSlot.Torso, ClothingStyle.LeatherJacket, new Color(0.3f, 0.18f, 0.11f));
            Add("camiseta_estampada", "Camiseta negra estampada", ClothingSlot.Torso, ClothingStyle.TeeGraphic, new Color(0.08f, 0.08f, 0.09f));
            Add("cargo_camuflaje", "Pantalón cargo de camuflaje", ClothingSlot.Legs, ClothingStyle.CamoCargo, new Color(0.3f, 0.32f, 0.2f));
            Add("pasamontanas", "Pasamontañas negro", ClothingSlot.Head, ClothingStyle.Balaclava, new Color(0.07f, 0.07f, 0.08f));
            Add("polo_emblema", "Polo blanco con emblema bordado", ClothingSlot.Torso, ClothingStyle.PoloEmblem, new Color(0.9f, 0.89f, 0.85f));
            Add("cortavientos", "Cortavientos negro y blanco", ClothingSlot.Torso, ClothingStyle.Windbreaker, new Color(0.5f, 0.5f, 0.5f));
            Add("sudadera_capucha_negra", "Sudadera negra con la capucha puesta", ClothingSlot.Torso, ClothingStyle.HoodieUp, new Color(0.07f, 0.07f, 0.08f));
            Add("sudadera_capucha_gris", "Sudadera gris con la capucha puesta", ClothingSlot.Torso, ClothingStyle.HoodieUp, new Color(0.42f, 0.43f, 0.45f));
            Add("gorra_pegatina", "Gorra plana negra con pegatina", ClothingSlot.Head, ClothingStyle.CapSticker, new Color(0.07f, 0.07f, 0.08f));
            Add("botas_sin_atar", "Botas trigo sin atar", ClothingSlot.Feet, ClothingStyle.BootsOpen, new Color(0.78f, 0.58f, 0.3f));
            Add("camiseta_rip", "Camiseta de memorial (RIP)", ClothingSlot.Torso, ClothingStyle.TeeMemorial, Color.white);
            Add("pitillo_roto", "Vaqueros pitillo rotos", ClothingSlot.Legs, ClothingStyle.SkinnyRipped, new Color(0.48f, 0.49f, 0.52f));

            // Uniformes de la policía (docs/npcs/policia.md): no salen en el armario del jugador.
            Add("gorra_policia", "Gorra de policía", ClothingSlot.Head, ClothingStyle.Cap, new Color(0.07f, 0.09f, 0.16f));
            Add("camisa_policia", "Camisa de policía", ClothingSlot.Torso, ClothingStyle.Shirt, new Color(0.11f, 0.14f, 0.24f));
            Add("pantalon_policia", "Pantalón de policía", ClothingSlot.Legs, ClothingStyle.Khakis, new Color(0.06f, 0.07f, 0.1f));
            Add("botas_negras", "Botas negras", ClothingSlot.Feet, ClothingStyle.Boots, new Color(0.05f, 0.05f, 0.06f));
            Add("chaleco_tactico", "Chaleco táctico", ClothingSlot.Torso, ClothingStyle.TacticalVest, new Color(0.13f, 0.14f, 0.12f));
            foreach (var id in UniformIds) items[id].Uniform = true;
        }

        public static ClothingDef Get(string id) => id != null && items.TryGetValue(id, out var def) ? def : null;
        public static IEnumerable<ClothingDef> All => ordered;
        public static IEnumerable<ClothingDef> InSlot(ClothingSlot slot) => ordered.Where(d => d.Slot == slot);

        /// <summary>
        /// Armario básico con el que se empieza: unas pocas prendas de cada parte, sin gafas ni cadenas. Lo demás se
        /// compra en las tiendas (<see cref="ShopCatalog"/>).
        /// </summary>
        public static IEnumerable<string> StarterWardrobe => starterWardrobe;

        static readonly string[] starterWardrobe =
        {
            "gorra_roja", "gorra_negra", "gorro_negro",
            "sudadera_negra", "sudadera_gris", "camiseta_blanca", "plumifero_negro",
            "vaqueros_oscuros", "vaqueros_negros", "vaqueros_claros", "chandal_gris",
            "zapatillas_blancas", "zapatillas_negras", "botas_trabajo",
        };

        static readonly string[] UniformIds = { "gorra_policia", "camisa_policia", "pantalon_policia", "botas_negras", "chaleco_tactico" };

        /// <summary>
        /// Lo que lleva puesto al empezar: el conjunto de img/gang.png (camiseta XL blanca, vaqueros claros, zapatillas
        /// blancas y la cabeza al aire, con las trenzas), que es el del personaje hecho en Blender (2026-11-29).
        /// </summary>
        public static readonly string[] StarterOutfit = { "camiseta_blanca", "vaqueros_claros", "zapatillas_blancas" };

        public static string SlotName(ClothingSlot slot) => slot switch
        {
            ClothingSlot.Head => "Cabeza",
            ClothingSlot.Torso => "Torso",
            ClothingSlot.Legs => "Piernas",
            ClothingSlot.Feet => "Pies",
            ClothingSlot.Face => "Cara",
            _ => "Cuello",
        };

        /// <summary>Partes que pueden ir sin nada: cabeza, cara y cuello.</summary>
        public static bool IsOptional(ClothingSlot slot) => slot is ClothingSlot.Head or ClothingSlot.Face or ClothingSlot.Neck;
    }

    /// <summary>
    /// Ropa del jugador (lógica pura): qué prendas tiene y cuál lleva en cada parte. Cabeza, cara y cuello pueden ir sin
    /// nada; el resto siempre lleva algo. Se guarda como texto (<see cref="Serialize"/>) en PlayerPrefs.
    /// </summary>
    public sealed class Outfit
    {
        readonly HashSet<string> owned = new();
        readonly Dictionary<ClothingSlot, string> equipped = new();
        string trying;
        public event Action Changed;
        /// <summary>Ha cambiado lo que se prueba, no lo que lleva: hay que pintarlo, no guardarlo.</summary>
        public event Action TryingChanged;

        public IEnumerable<string> Owned => owned;
        public bool Owns(string id) => owned.Contains(id);
        public string Equipped(ClothingSlot slot) => equipped.TryGetValue(slot, out var id) ? id : null;

        /// <summary>La prenda que se está probando en una tienda sin haberla comprado (null: ninguna). Nunca se guarda.</summary>
        public string Trying => trying;

        /// <summary>Lo que se ve en esa parte: lo que se prueba o, si no, lo que lleva.</summary>
        public string Shown(ClothingSlot slot) => ClothingCatalog.Get(trying)?.Slot == slot ? trying : Equipped(slot);

        /// <summary>Se prueba una prenda sin tenerla: una cada vez. Ponerse o quitarse algo de verdad acaba la prueba.</summary>
        public bool TryOn(string id)
        {
            if (ClothingCatalog.Get(id) == null) return false;
            trying = id;
            TryingChanged?.Invoke();
            return true;
        }

        /// <summary>Se quita lo que se prueba y vuelve a lo que llevaba.</summary>
        public void StopTrying()
        {
            if (trying == null) return;
            trying = null;
            TryingChanged?.Invoke();
        }

        public static Outfit Starter()
        {
            var o = new Outfit();
            foreach (var id in ClothingCatalog.StarterWardrobe) o.owned.Add(id);
            foreach (var id in ClothingCatalog.StarterOutfit) o.equipped[ClothingCatalog.Get(id).Slot] = id;
            return o;
        }

        /// <summary>Un conjunto ya puesto con esas prendas (los NPC): las tiene y las lleva.</summary>
        public static Outfit Of(IEnumerable<string> ids)
        {
            var o = new Outfit();
            foreach (var id in ids)
            {
                var def = ClothingCatalog.Get(id);
                if (def == null) continue;
                o.owned.Add(id);
                o.equipped[def.Slot] = id;
            }
            return o;
        }

        /// <summary>Se pone el conjunto de inicio (dándole las prendas si no las tiene) y se quita lo de cabeza, cara y cuello.</summary>
        public void WearStarter()
        {
            foreach (var id in ClothingCatalog.StarterWardrobe) owned.Add(id);
            equipped.Clear();
            trying = null;
            foreach (var id in ClothingCatalog.StarterOutfit)
            {
                owned.Add(id);
                equipped[ClothingCatalog.Get(id).Slot] = id;
            }
            Changed?.Invoke();
        }

        public bool Give(string id)
        {
            if (ClothingCatalog.Get(id) == null || !owned.Add(id)) return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Se pone una prenda que tiene. Devuelve false si no la tiene o no existe.</summary>
        public bool Equip(string id)
        {
            var def = ClothingCatalog.Get(id);
            if (def == null || !owned.Contains(id)) return false;
            equipped[def.Slot] = id;
            trying = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Se quita lo de esa parte. Solo cabeza, cara y cuello pueden quedarse sin nada.</summary>
        public bool Unequip(ClothingSlot slot)
        {
            if (!ClothingCatalog.IsOptional(slot) || !equipped.Remove(slot)) return false;
            trying = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>"tiene=a,b,c;lleva=Head:x,Torso:y".</summary>
        public string Serialize() =>
            "tiene=" + string.Join(",", owned) + ";lleva=" + string.Join(",", equipped.Select(kv => $"{kv.Key}:{kv.Value}"));

        /// <summary>Lee lo de <see cref="Serialize"/>. Si está vacío o roto, o le falta algo obligatorio, completa con lo de inicio.</summary>
        public static Outfit Deserialize(string text)
        {
            if (string.IsNullOrEmpty(text)) return Starter();
            var o = new Outfit();
            foreach (var part in text.Split(';'))
            {
                var kv = part.Split(new[] { '=' }, 2);
                if (kv.Length != 2) continue;
                if (kv[0] == "tiene")
                    foreach (var id in kv[1].Split(','))
                        if (ClothingCatalog.Get(id) != null) o.owned.Add(id);
                if (kv[0] == "lleva")
                    foreach (var pair in kv[1].Split(','))
                    {
                        var sv = pair.Split(':');
                        if (sv.Length == 2 && Enum.TryParse(sv[0], out ClothingSlot slot) && ClothingCatalog.Get(sv[1]) is { } def && def.Slot == slot)
                            o.equipped[slot] = sv[1];
                    }
            }
            if (o.owned.Count == 0) return Starter();
            // El armario básico se tiene siempre: así, las prendas nuevas del catálogo aparecen también en partidas viejas.
            foreach (var id in ClothingCatalog.StarterWardrobe) o.owned.Add(id);
            foreach (var id in ClothingCatalog.StarterOutfit)
            {
                var def = ClothingCatalog.Get(id);
                if (ClothingCatalog.IsOptional(def.Slot)) continue;
                if (o.Equipped(def.Slot) == null)
                {
                    o.owned.Add(id);
                    o.equipped[def.Slot] = id;
                }
            }
            foreach (var id in o.equipped.Values) o.owned.Add(id);
            return o;
        }
    }
}
