using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Reputación en la calle (2026-12-01): lo que el barrio piensa de ti, con consecuencias.
    /// <list type="bullet">
    /// <item><see cref="Respect"/> (−1…1, global): sube robando trap houses de bandas rivales, atracando a pandilleros y
    /// moviendo mucho dinero; baja si te detienen o te rindes. Ayuda a regatear y a que te obedezcan en un atraco.</item>
    /// <item><b>Miedo</b> por barrio (0…1): sube atracando a la gente de ese barrio. Con miedo, los atracados se resisten
    /// menos, pero los vecinos te esquivan y los que lo ven llaman más a la policía.</item>
    /// <item><b>Bronca</b> por banda (0…1): sube robándoles la casa o atracando a los suyos. Con bronca alta te
    /// reconocen antes y mandan gente a por ti (<see cref="NpcMemory"/>).</item>
    /// </list>
    /// Todo baja solo con el tiempo. Se guarda en la partida (<c>rep=</c>). Los números van en <see cref="StreetRepMath"/>.
    /// </summary>
    public static class StreetRep
    {
        public static float Respect { get; private set; }
        static readonly Dictionary<Faction, float> fear = new(), anger = new();
        static float lastDecay = -1f;

        public static float Fear(Faction territory) { Decay(); return fear.TryGetValue(territory, out var v) ? v : 0f; }
        public static float Anger(Faction gang) { Decay(); return anger.TryGetValue(gang, out var v) ? v : 0f; }

        public static void Reset()
        {
            Respect = 0f;
            fear.Clear();
            anger.Clear();
        }

        static void Add(Dictionary<Faction, float> d, Faction f, float v) => d[f] = Mathf.Clamp01((d.TryGetValue(f, out var o) ? o : 0f) + v);

        static void Decay()
        {
            float now = Time.time;
            if (lastDecay < 0f || now < lastDecay) { lastDecay = now; return; }
            float dt = now - lastDecay;
            if (dt < 1f) return;
            lastDecay = now;
            foreach (var d in new[] { fear, anger })
            {
                var keys = new List<Faction>(d.Keys);
                foreach (var k in keys) d[k] = StreetRepMath.Decay(d[k], dt);
            }
        }

        static void SayRespect(float before)
        {
            string b = StreetRepMath.RespectLabel(before), a = StreetRepMath.RespectLabel(Respect);
            if (a != b) NpcPopulation.Instance?.Toast($"En la calle ahora eres: {a}");
        }

        public static void OnSale(int dollars)
        {
            float before = Respect;
            Respect = Mathf.Clamp(Respect + StreetRepMath.SaleRespect(dollars), -1f, 1f);
            SayRespect(before);
        }

        /// <summary>Has atracado a alguien en <paramref name="territory"/>.</summary>
        public static void OnMugging(Faction territory, NpcRole victimRole, Faction victimFaction)
        {
            Decay();
            float before = Respect;
            Add(fear, territory, StreetRepMath.MuggingFear);
            if (victimRole == NpcRole.Gang)
            {
                Add(anger, victimFaction, StreetRepMath.MuggingAnger);
                if (FactionCatalog.Hostile(victimFaction, FactionCatalog.PlayerFaction)) Respect = Mathf.Clamp(Respect + 0.04f, -1f, 1f);
                NpcMemory.Remember(victimFaction, NpcMemory.HitSeconds);
            }
            else if (FactionCatalog.SideOf(territory) == FactionCatalog.SideOf(FactionCatalog.PlayerFaction) && territory != Faction.None)
                Respect = Mathf.Clamp(Respect - 0.03f, -1f, 1f); // atracar a los tuyos no está bien visto
            SayRespect(before);
        }

        /// <summary>Has saqueado una trap house de <paramref name="owner"/>.</summary>
        public static void OnTrapHouseRobbed(Faction owner, int tier)
        {
            Decay();
            float before = Respect;
            Add(anger, owner, StreetRepMath.RobAnger(tier));
            Respect = Mathf.Clamp(Respect + StreetRepMath.RobRespect(tier, FactionCatalog.Hostile(owner, FactionCatalog.PlayerFaction)), -1f, 1f);
            NpcMemory.Remember(owner, NpcMemory.KillSeconds);
            SayRespect(before);
        }

        /// <summary>Has amenazado o atacado al armero, que es de los mayores de Crestline: Crestline se pone en contra.</summary>
        public static void OnGunsmithThreatened()
        {
            Decay();
            float before = Respect;
            Add(anger, Faction.Crestline, StreetRepMath.GunsmithAnger);
            Respect = Mathf.Clamp(Respect - 0.05f, -1f, 1f);
            NpcMemory.Remember(Faction.Crestline, NpcMemory.KillSeconds);
            SayRespect(before);
        }

        public static void OnArrested()
        {
            float before = Respect;
            Respect = Mathf.Clamp(Respect - 0.08f, -1f, 1f);
            SayRespect(before);
        }

        /// <summary>"respeto;fear:f=v|...;anger:f=v|...".</summary>
        public static string Serialize()
        {
            Decay();
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(Respect.ToString("0.###", inv));
            foreach (var (tag, d) in new[] { ("m", fear), ("b", anger) })
            {
                sb.Append(';').Append(tag).Append(':');
                foreach (var kv in d) if (kv.Value > 0.01f) sb.Append((int)kv.Key).Append('=').Append(kv.Value.ToString("0.##", inv)).Append('|');
            }
            return sb.ToString();
        }

        public static void Restore(string text)
        {
            Reset();
            if (string.IsNullOrEmpty(text)) return;
            var inv = CultureInfo.InvariantCulture;
            var parts = text.Split(';');
            if (float.TryParse(parts[0], NumberStyles.Float, inv, out var r)) Respect = Mathf.Clamp(r, -1f, 1f);
            for (int i = 1; i < parts.Length; i++)
            {
                var p = parts[i];
                if (p.Length < 2 || p[1] != ':') continue;
                var d = p[0] == 'm' ? fear : p[0] == 'b' ? anger : null;
                if (d == null) continue;
                foreach (var e in p.Substring(2).Split('|'))
                {
                    var kv = e.Split('=');
                    if (kv.Length == 2 && int.TryParse(kv[0], out int f) && float.TryParse(kv[1], NumberStyles.Float, inv, out var v))
                        d[(Faction)f] = Mathf.Clamp01(v);
                }
            }
        }
    }

    /// <summary>Números de la reputación (lógica pura, tests en <c>EconomyTests</c>).</summary>
    public static class StreetRepMath
    {
        public const float MuggingFear = 0.18f, MuggingAnger = 0.2f;
        /// <summary>Lo que baja por segundo el miedo y la bronca (a la mitad en ~10 min).</summary>
        public const float DecayPerSecond = 0.0012f;

        public static float Decay(float v, float seconds) => Mathf.Max(0f, v - DecayPerSecond * seconds);

        /// <summary>Lo que se enfada Crestline si amenazas o atacas al armero.</summary>
        public const float GunsmithAnger = 0.6f;

        public static float RobAnger(int tier) => 0.25f + 0.15f * Mathf.Clamp(tier, 1, 3);
        public static float RobRespect(int tier, bool rival) => (rival ? 0.06f : 0.02f) * Mathf.Clamp(tier, 1, 3);
        /// <summary>Vender mucho da nombre, poco a poco: 0.01 por cada 500 $.</summary>
        public static float SaleRespect(int dollars) => Mathf.Clamp(dollars / 50000f, 0f, 0.03f);

        /// <summary>Probabilidad extra de que un testigo llame a la policía con miedo en el barrio.</summary>
        public static float FearCallBonus(float fear) => 0.3f * Mathf.Clamp01(fear);

        public static string RespectLabel(float r) => r switch
        {
            < -0.4f => "un chivato",
            < -0.1f => "un don nadie",
            < 0.15f => "uno más",
            < 0.4f => "alguien",
            < 0.7f => "respetado",
            _ => "una leyenda del barrio",
        };
    }
}
