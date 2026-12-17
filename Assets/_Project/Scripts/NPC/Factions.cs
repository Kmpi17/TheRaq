using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Grupos del barrio (todos inventados; ver NPCS.md). <see cref="None"/>: civiles o zona de nadie.</summary>
    public enum Faction { None, AshBlock, Kessler, Crestline, Dunmore, Larkin, Holloway, Merrin }

    /// <summary>
    /// Bandos: el del jugador (Ash Block y sus sets aliados), el rival (Dunmore y Larkin) y los dos grupos del barrio
    /// norte, que van por libre (cada uno es su propio bando: enemigos de todos y entre ellos).
    /// </summary>
    public enum FactionSide { Neutral, Block, Rival, Holloway, Merrin }

    public enum FactionRelation { Neutral, Ally, Hostile }

    /// <summary>
    /// Facciones, bandos, territorios y ropa (lógica pura, testeable en EditMode). Ash Block, Kessler Courts y
    /// Crestline son un bando; Dunmore y Larkin Street, otro; Holloway y Merrin Court (barrio norte) van cada uno por
    /// su cuenta. Los territorios son rectángulos en metros (x, z) del plano; lo que no cae en ninguno es zona de nadie
    /// (franja de negocios, avenida, instituto, cocheras, polígono sur). KINGSLEY PLAZA está en disputa entre los dos
    /// del norte (<see cref="IsDisputed(Vector2)"/>).
    /// </summary>
    public static class FactionCatalog
    {
        /// <summary>El jugador es de Ash Block.</summary>
        public const Faction PlayerFaction = Faction.AshBlock;

        public static string Name(Faction f) => f switch
        {
            Faction.AshBlock => "Ash Block",
            Faction.Kessler => "Kessler Courts",
            Faction.Crestline => "Crestline",
            Faction.Dunmore => "Dunmore",
            Faction.Larkin => "Larkin Street",
            Faction.Holloway => "Holloway",
            Faction.Merrin => "Merrin Court",
            _ => "Nadie",
        };

        /// <summary>
        /// Color del territorio en el mapa: el de la ropa del grupo (granate Kessler, mostaza Dunmore, verde Larkin, morado
        /// Holloway, naranja Merrin); el bloque del jugador en azul claro y Crestline, que viste de negro, en gris azulado.
        /// </summary>
        public static Color MapColor(Faction f) => f switch
        {
            Faction.AshBlock => new Color(0.35f, 0.75f, 0.95f),
            Faction.Kessler => new Color(0.6f, 0.12f, 0.16f),
            Faction.Crestline => new Color(0.38f, 0.42f, 0.52f),
            Faction.Dunmore => new Color(0.85f, 0.65f, 0.15f),
            Faction.Larkin => new Color(0.15f, 0.5f, 0.25f),
            Faction.Holloway => new Color(0.5f, 0.25f, 0.65f),
            Faction.Merrin => new Color(0.9f, 0.45f, 0.1f),
            _ => Color.clear,
        };

        public static IEnumerable<Rect> Disputed => disputed;

        public static FactionSide SideOf(Faction f) => f switch
        {
            Faction.AshBlock or Faction.Kessler or Faction.Crestline => FactionSide.Block,
            Faction.Dunmore or Faction.Larkin => FactionSide.Rival,
            Faction.Holloway => FactionSide.Holloway,
            Faction.Merrin => FactionSide.Merrin,
            _ => FactionSide.Neutral,
        };

        /// <summary>Mismo bando: aliados; bandos distintos: enemigos; con civiles o zona de nadie: neutral.</summary>
        public static FactionRelation Relation(Faction a, Faction b)
        {
            var sa = SideOf(a);
            var sb = SideOf(b);
            if (sa == FactionSide.Neutral || sb == FactionSide.Neutral) return FactionRelation.Neutral;
            return sa == sb ? FactionRelation.Ally : FactionRelation.Hostile;
        }

        public static bool Hostile(Faction a, Faction b) => Relation(a, b) == FactionRelation.Hostile;

        // Territorios (xMin, zMin, xMax, zMax), con las aceras de alrededor.
        static readonly (Faction faction, Rect area)[] territories =
        {
            (Faction.AshBlock, Rect.MinMaxRect(-103f, -78f, 103f, 78f)),
            (Faction.Kessler, Rect.MinMaxRect(112f, -88f, 260f, 88f)),
            (Faction.Larkin, Rect.MinMaxRect(112f, 88f, 260f, 300f)),
            (Faction.Dunmore, Rect.MinMaxRect(-106f, 88f, -30f, 300f)),
            (Faction.Dunmore, Rect.MinMaxRect(-30f, 102f, 103f, 300f)),
            (Faction.Crestline, Rect.MinMaxRect(-300f, 88f, -106f, 300f)),
            // Barrio norte (z 300…500): Holloway al oeste de S WEBLEY AVE (bloque con patio, HOLLOWAY PARK); Merrin Court
            // al este de la avenida (rotonda de S MERRIN CT, torre suelta, iglesia) y la parte del centro al sur del
            // bulevar (diagonal y edificio en cuña). La plaza queda en medio, en disputa.
            (Faction.Holloway, Rect.MinMaxRect(-300f, 300f, -35f, 500f)),
            (Faction.Merrin, Rect.MinMaxRect(112f, 300f, 300f, 500f)),
            (Faction.Merrin, Rect.MinMaxRect(-35f, 300f, 103f, 384f)),
        };

        // Zonas en disputa: de nadie, pero dos grupos se las pelean y allí se disparan al verse.
        static readonly Rect[] disputed =
        {
            Rect.MinMaxRect(-35f, 406f, 103f, 500f), // KINGSLEY PLAZA y su patio de carga (Holloway contra Merrin)
        };

        /// <summary>Grupos con territorio (sin <see cref="Faction.None"/>).</summary>
        public static readonly Faction[] Gangs =
            { Faction.AshBlock, Faction.Kessler, Faction.Crestline, Faction.Dunmore, Faction.Larkin, Faction.Holloway, Faction.Merrin };

        public static IEnumerable<(Faction faction, Rect area)> Territories => territories;

        public static bool IsDisputed(Vector2 xz)
        {
            foreach (var r in disputed)
                if (r.Contains(xz)) return true;
            return false;
        }

        public static bool IsDisputed(Vector3 world) => IsDisputed(new Vector2(world.x, world.z));

        /// <summary>Polígono industrial del sur (cocheras, desguace, almacenes, frigorífico): allí los civiles suelen ser obreros.</summary>
        public static bool IsIndustrial(Vector3 world) => world.z < -95f;

        /// <summary>De quién es el punto (x, z) del plano; <see cref="Faction.None"/> si es zona de nadie.</summary>
        public static Faction TerritoryAt(Vector2 xz)
        {
            foreach (var (f, r) in territories)
                if (r.Contains(xz)) return f;
            return Faction.None;
        }

        public static Faction TerritoryAt(Vector3 world) => TerritoryAt(new Vector2(world.x, world.z));

        /// <summary>Centro aproximado del territorio (para saber de dónde vienen las incursiones).</summary>
        public static Vector2 Center(Faction f)
        {
            foreach (var (fa, r) in territories)
                if (fa == f) return r.center;
            return Vector2.zero;
        }

        // ---------- Ropa: un color de acento por grupo (ficticio) y ropa variada para los civiles ----------

        static readonly Dictionary<Faction, string[]> accentTops = new()
        {
            [Faction.AshBlock] = new[] { "sudadera_gris", "camiseta_blanca", "plumifero_negro", "sudadera_gris", "baloncesto_negra", "sudadera_blanca", "camiseta_rip", "camiseta_estampada" },
            [Faction.Kessler] = new[] { "sudadera_granate", "camiseta_granate", "plumifero_negro", "universitaria_granate", "baloncesto_roja", "polo_emblema" },
            [Faction.Crestline] = new[] { "plumifero_negro", "chaleco_negro", "sudadera_negra", "camisa_vaquera", "universitaria_negra", "camiseta_negra", "chaqueta_cuero", "sudadera_capucha_negra" },
            [Faction.Dunmore] = new[] { "sudadera_mostaza", "camiseta_amarilla", "plumifero_beige" },
            [Faction.Larkin] = new[] { "sudadera_verde", "camiseta_verde", "plumifero_negro", "universitaria_verde" },
            [Faction.Holloway] = new[] { "sudadera_morada", "camiseta_morada", "plumifero_negro", "sudadera_morada" },
            [Faction.Merrin] = new[] { "sudadera_naranja", "camiseta_naranja", "plumifero_naranja", "sudadera_negra" },
        };
        static readonly Dictionary<Faction, string[]> accentHeads = new()
        {
            [Faction.AshBlock] = new[] { "gorro_gris", "pescador_blanco", "gorra_blanca", null },
            [Faction.Kessler] = new[] { "gorra_granate", "gorro_negro", null },
            [Faction.Crestline] = new[] { "gorra_negra", "gorro_negro", "panuelo_negro", "gorra_pegatina", null },
            [Faction.Dunmore] = new[] { "gorro_mostaza", "gorra_negra", null },
            [Faction.Larkin] = new[] { "gorra_verde", "gorro_negro", null },
            [Faction.Holloway] = new[] { "gorra_morada", "gorro_morado", "panuelo_negro", null },
            [Faction.Merrin] = new[] { "gorro_naranja", "gorra_negra", "gorra_naranja", null },
        };
        static readonly string[] gangLegs = { "vaqueros_oscuros", "vaqueros_negros", "chandal_gris", "vaqueros_claros", "pitillo_negro", "pitillo_lavado", "chandal_negro", "cargo_camuflaje", "pitillo_roto" };
        static readonly string[] gangFeet = { "zapatillas_blancas", "zapatillas_negras", "botas_trabajo", "altas_blancas", "altas_negras", "altas_rojas", "botas_trigo", "botas_sin_atar" };
        static readonly string[] civTops = { "plumifero_beige", "camisa_vaquera", "sudadera_azul", "plumifero_azul", "polo_rayas", "abrigo_marron", "sudadera_gris", "camiseta_blanca", "baloncesto_azul", "camiseta_roja", "chaleco_rojo", "camiseta_estampada", "chaqueta_cuero", "cortavientos", "polo_emblema" };
        static readonly string[] civHeads = { null, null, "gorro_gris", "pescador_beige", "gorra_negra", null, "gorra_azul", "pescador_negro", "gorra_pegatina" };
        static readonly string[] civLegs = { "vaqueros_oscuros", "pantalon_caqui", "chandal_gris", "vaqueros_claros", "pitillo_oscuro" };
        static readonly string[] civFeet = { "zapatillas_blancas", "zapatillas_negras", "botas_trabajo", "altas_blancas", "botas_trigo" };

        // Obreros del polígono: chaleco reflectante o abrigo, pantalón de trabajo y botas.
        static readonly string[] workTops = { "chaleco_reflectante", "chaleco_reflectante", "abrigo_marron", "plumifero_azul", "sudadera_gris" };
        static readonly string[] workHeads = { "gorro_gris", "gorro_negro", "gorra_negra", null };
        static readonly string[] workLegs = { "pantalon_trabajo", "pantalon_trabajo", "vaqueros_oscuros", "pantalon_caqui" };

        static string Pick(string[] a, System.Random rng) => a[rng.Next(a.Length)];

        /// <summary>Ropa de obrero (civiles del polígono industrial).</summary>
        /// <summary>Uniforme de la policía; la unidad táctica va de paisano con chaleco y gorra negra.</summary>
        public static List<string> PoliceOutfit(bool tactical, System.Random rng) => tactical
            ? new List<string> { "gorra_negra", "chaleco_tactico", rng.NextDouble() < 0.5 ? "vaqueros_oscuros" : "pantalon_trabajo", "botas_negras" }
            : new List<string> { "gorra_policia", "camisa_policia", "pantalon_policia", "botas_negras" };

        public static List<string> WorkerOutfit(System.Random rng)
        {
            var ids = new List<string>();
            var head = Pick(workHeads, rng);
            if (head != null) ids.Add(head);
            ids.Add(Pick(workTops, rng));
            ids.Add(Pick(workLegs, rng));
            ids.Add("botas_trabajo");
            return ids;
        }

        /// <summary>Parte de los que van de incursión se tapan la cara: el pasamontañas sustituye a lo que llevaran en la cabeza.</summary>
        public const double RaiderMaskChance = 0.6;
        public const string RaiderMask = "pasamontanas";

        /// <summary>La ropa de un NPC que va de incursión: la de su grupo y, a veces (<see cref="RaiderMaskChance"/>), pasamontañas.</summary>
        public static List<string> RaiderOutfit(Faction f, System.Random rng)
        {
            var ids = RandomOutfit(f, rng);
            if (rng.NextDouble() >= RaiderMaskChance) return ids;
            ids.RemoveAll(id => ClothingCatalog.Get(id)?.Slot == ClothingSlot.Head);
            ids.Insert(0, RaiderMask);
            return ids;
        }

        /// <summary>Prendas (ids de <see cref="ClothingCatalog"/>) para un NPC: con el acento de su grupo, o de civil.</summary>
        public static List<string> RandomOutfit(Faction f, System.Random rng)
        {
            var ids = new List<string>();
            bool gang = f != Faction.None && accentTops.ContainsKey(f);
            var head = gang ? Pick(accentHeads[f], rng) : Pick(civHeads, rng);
            if (head != null) ids.Add(head);
            ids.Add(gang ? Pick(accentTops[f], rng) : Pick(civTops, rng));
            ids.Add(gang ? Pick(gangLegs, rng) : Pick(civLegs, rng));
            ids.Add(gang ? Pick(gangFeet, rng) : Pick(civFeet, rng));
            if (gang && rng.NextDouble() < 0.25) ids.Add(rng.NextDouble() < 0.5 ? "cadena_oro" : "cadena_plata");
            if (rng.NextDouble() < 0.08) ids.Add(rng.NextDouble() < 0.7 ? "gafas_negras" : "gafas_doradas");
            return ids;
        }
    }
}
