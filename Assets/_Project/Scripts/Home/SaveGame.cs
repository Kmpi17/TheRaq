using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Lo que guarda la partida además de lo que ya se guardaba solo (ropa, caja fuerte y carrera musical): el dinero y
    /// lo que llevas encima, los datos de cada arma (balas, suciedad, acabado y piezas), el arma en la mano, la hora, el chaleco y los días que han
    /// pasado. Texto de una línea por campo (<see cref="Serialize"/>), lógica pura (tests en EditMode).
    /// </summary>
    public sealed class SaveData
    {
        public const int Version = 1;
        public int Money;
        public readonly List<(string id, int count)> Items = new();
        /// <summary>Balas por tipo de arma: lo de las partidas de antes del 2026-12-06 (ahora van en <see cref="WeaponStates"/>).</summary>
        public readonly Dictionary<string, int> Magazines = new();
        /// <summary>Datos de cada arma que llevas (balas, suciedad, acabado, piezas), en el orden de las casillas.</summary>
        public readonly List<ItemStack> WeaponStates = new();
        public string Equipped;
        /// <summary>Cuál de las armas de tipo <see cref="Equipped"/> va en la mano (0: la primera).</summary>
        public int EquippedIndex;
        public float Hour = 9f;
        public float Armor;
        public int Day = 1;
        public int Missions;
        /// <summary>Esquinas que han cambiado de dueño (<see cref="TurfSystem.Serialize"/>).</summary>
        public string Corners = "";
        /// <summary>Estados de las trap houses (<see cref="TrapHouse.Serialize"/>, 2026-12-01).</summary>
        public string TrapHouses = "";
        /// <summary>Reputación en la calle (<see cref="StreetRep.Serialize"/>, 2026-12-01).</summary>
        public string Reputation = "";

        public string Serialize()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("version=").Append(Version).Append('\n');
            sb.Append("dinero=").Append(Money).Append('\n');
            sb.Append("objetos=");
            foreach (var (id, n) in Items) sb.Append(id).Append(':').Append(n).Append(',');
            sb.Append('\n');
            sb.Append("cargadores=");
            foreach (var kv in Magazines) sb.Append(kv.Key).Append(':').Append(kv.Value).Append(',');
            sb.Append('\n');
            sb.Append("armas=");
            foreach (var w in WeaponStates) sb.Append(WeaponState.Encode(w)).Append(',');
            sb.Append('\n');
            sb.Append("arma=").Append(Equipped ?? "").Append('\n');
            sb.Append("arma_n=").Append(EquippedIndex).Append('\n');
            sb.Append("hora=").Append(Hour.ToString("0.###", inv)).Append('\n');
            sb.Append("chaleco=").Append(Armor.ToString("0.#", inv)).Append('\n');
            sb.Append("dia=").Append(Day).Append('\n');
            sb.Append("misiones=").Append(Missions).Append('\n');
            sb.Append("esquinas=").Append(Corners ?? "").Append('\n');
            sb.Append("trap=").Append(TrapHouses ?? "").Append('\n');
            sb.Append("rep=").Append(Reputation ?? "").Append('\n');
            return sb.ToString();
        }

        /// <summary>Lee el texto; lo que falte o esté roto se queda con el valor por defecto. Null si no hay partida.</summary>
        public static SaveData Deserialize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var inv = CultureInfo.InvariantCulture;
            var d = new SaveData();
            bool any = false;
            foreach (var raw in text.Split('\n'))
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string key = raw.Substring(0, eq).Trim(), value = raw.Substring(eq + 1).Trim();
                any = true;
                switch (key)
                {
                    case "dinero": if (int.TryParse(value, out int m)) d.Money = Mathf.Max(0, m); break;
                    case "objetos": foreach (var (id, n) in Pairs(value)) d.Items.Add((id, n)); break;
                    case "cargadores": foreach (var (id, n) in Pairs(value)) d.Magazines[id] = n; break;
                    case "armas":
                        foreach (var entry in value.Split(','))
                            if (WeaponState.TryDecode(entry, out var w, out _)) d.WeaponStates.Add(w);
                        break;
                    case "arma": d.Equipped = value.Length > 0 ? value : null; break;
                    case "arma_n": if (int.TryParse(value, out int en)) d.EquippedIndex = Mathf.Max(0, en); break;
                    case "hora": if (float.TryParse(value, NumberStyles.Float, inv, out float h)) d.Hour = Mathf.Repeat(h, 24f); break;
                    case "chaleco": if (float.TryParse(value, NumberStyles.Float, inv, out float a)) d.Armor = Mathf.Max(0f, a); break;
                    case "dia": if (int.TryParse(value, out int day)) d.Day = Mathf.Max(1, day); break;
                    case "misiones": if (int.TryParse(value, out int ms)) d.Missions = Mathf.Max(0, ms); break;
                    case "esquinas": d.Corners = value; break;
                    case "trap": d.TrapHouses = value; break;
                    case "rep": d.Reputation = value; break;
                }
            }
            if (any) d.UpgradeLegacyWeapons();
            return any ? d : null;
        }

        /// <summary>
        /// Una partida de antes con la «Pistola con cargador largo»: pasa a ser una pistola 9 mm con el cargador largo
        /// montado. Como entonces no había datos por arma, se crean aquí, en el orden de las casillas, con el cargador
        /// que tenía cada tipo de arma (así la pistola de siempre y la convertida no se cambian los datos).
        /// </summary>
        void UpgradeLegacyWeapons()
        {
            bool legacy = Items.Exists(it => it.id == WeaponState.LegacyLongMagPistol)
                          || WeaponStates.Exists(w => w.Id == WeaponState.LegacyLongMagPistol);
            if (!legacy) return;
            if (WeaponStates.Count == 0)
                foreach (var (id, n) in Items)
                {
                    if (ItemCatalog.Get(id)?.Kind != ItemKind.Weapon && id != WeaponState.LegacyLongMagPistol) continue;
                    Magazines.TryGetValue(id, out int rounds);
                    for (int k = 0; k < n; k++)
                        WeaponStates.Add(WeaponState.Upgrade(new ItemStack { Id = id, Count = 1, Rounds = rounds }));
                }
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].id == WeaponState.LegacyLongMagPistol) Items[i] = (ItemCatalog.Pistol, Items[i].count);
            if (Equipped == WeaponState.LegacyLongMagPistol)
            {
                Equipped = ItemCatalog.Pistol;
                EquippedIndex = 0;
                foreach (var w in WeaponStates) // la convertida va en la mano: cuántas pistolas hay antes que ella
                {
                    if (w.Id != ItemCatalog.Pistol) continue;
                    if (w.Mod(WeaponSlot.Magazine) == ItemCatalog.PartLongMag) break;
                    EquippedIndex++;
                }
            }
        }

        static IEnumerable<(string, int)> Pairs(string value)
        {
            foreach (var entry in value.Split(','))
            {
                var kv = entry.Split(':');
                if (kv.Length == 2 && kv[0].Length > 0 && int.TryParse(kv[1], out int n) && n > 0) yield return (kv[0], n);
            }
        }

        /// <summary>Hora a la que te despiertas después de dormir 8 h, y si ha pasado un día.</summary>
        public static float WakeHour(float hour, out bool nextDay)
        {
            float wake = hour + 8f;
            nextDay = wake >= 24f;
            return Mathf.Repeat(wake, 24f);
        }
    }

    /// <summary>
    /// Guardar y cargar la partida (PlayerPrefs, clave «partida»). Se guarda al dormir en la cama de casa
    /// (<see cref="Bed"/>); al empezar, si hay partida, se carga y te despiertas en casa. <see cref="Disabled"/> lo
    /// ponen los tests (PlayerPrefs es el registro de Windows y lo comparte el editor del usuario): con él no se lee ni
    /// se escribe nada. También se apaga solo al lanzar los tests desde la línea de comandos (<c>-runTests</c>).
    /// </summary>
    public static class SaveGame
    {
        public const string Key = "partida";
        static bool? commandLineTests;

        public static bool Disabled { get; set; }

        /// <summary>Guardado apagado (tests): nada lee ni escribe PlayerPrefs de la partida ni de la carrera.</summary>
        public static bool Off
        {
            get
            {
                commandLineTests ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-runTests") >= 0;
                return Disabled || commandLineTests.Value;
            }
        }

        public static bool Exists => !Off && PlayerPrefs.HasKey(Key);

        /// <summary>
        /// Todo lo que se guarda por separado y forma parte de una partida (dinero y mundo, caja, almacén, ropa y carrera).
        /// Un sistema nuevo que guarde algo de la partida en PlayerPrefs añade aquí su clave; las opciones no van.
        /// </summary>
        public static readonly string[] TextKeys = { Key, "casa.caja", Warehouse.PrefsKey, "jugador.ropa" };
        public static readonly string[] NumberKeys = { "jugador.ropa.inicio2", "career.tracks", "career.fame" };
        public const string BackupPrefix = "anterior.";

        /// <summary>
        /// Partida nueva: lo guardado se aparta con el prefijo <see cref="BackupPrefix"/> (queda una copia, la última) y el
        /// mundo vuelve a cero al recargar la escena.
        /// </summary>
        public static void StartOver()
        {
            MusicCareer.ResetShared();
            TurfSystem.Overrides.Clear();
            TrapHouse.Restore("");
            StreetRep.Reset();
            if (Off) return;
            foreach (var k in TextKeys)
            {
                if (PlayerPrefs.HasKey(k)) PlayerPrefs.SetString(BackupPrefix + k, PlayerPrefs.GetString(k));
                else PlayerPrefs.DeleteKey(BackupPrefix + k);
                PlayerPrefs.DeleteKey(k);
            }
            foreach (var k in NumberKeys)
            {
                if (PlayerPrefs.HasKey(k)) PlayerPrefs.SetInt(BackupPrefix + k, PlayerPrefs.GetInt(k));
                else PlayerPrefs.DeleteKey(BackupPrefix + k);
                PlayerPrefs.DeleteKey(k);
            }
            PlayerPrefs.Save();
        }

        public static SaveData Load() => Off ? null : SaveData.Deserialize(PlayerPrefs.GetString(Key, ""));

        public static bool Save(SaveData data)
        {
            if (Off || data == null) return false;
            PlayerPrefs.SetString(Key, data.Serialize());
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Lo que hay ahora en el jugador y en el mundo.</summary>
        public static SaveData Capture(PlayerInventory inventory, Health health, int day)
        {
            var d = new SaveData { Day = day, Missions = MissionRunner.Completed, Corners = TurfSystem.Serialize(), TrapHouses = TrapHouse.Serialize(), Reputation = StreetRep.Serialize() };
            if (inventory)
            {
                d.Money = inventory.RealMoney; // sin el truco del dinero infinito
                for (int i = 0; i < inventory.Items.SlotCount; i++)
                    if (!inventory.Items[i].IsEmpty) d.Items.Add((inventory.Items[i].Id, inventory.Items[i].Count));
                int equipped = inventory.EquippedSlot;
                foreach (int slot in inventory.Items.WeaponSlots())
                {
                    var w = inventory.Items[slot];
                    if (equipped >= 0 && slot < equipped && w.Id == inventory.EquippedId) d.EquippedIndex++;
                    d.WeaponStates.Add(w);
                }
                d.Equipped = inventory.EquippedId;
            }
            if (health) d.Armor = health.Pool.Armor;
            if (WeatherSystem.Instance) d.Hour = WeatherSystem.Instance.Hour;
            return d;
        }
    }
}
