using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Inventario del jugador: casillas (<see cref="Inventory"/>), dinero y arma equipada. Cada arma lleva en su casilla
    /// sus balas, su suciedad y sus piezas (<see cref="WeaponState"/>), así que dos armas iguales no comparten
    /// cargador; la equipada es una casilla concreta. Tab abre el panel (cámara lenta y cursor libre), donde se usa, equipa o tira cada objeto con el ratón.
    /// La rueda del ratón (o la cruceta) cambia entre puños y las armas que se llevan.
    /// </summary>
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] int slotCount = 12;
        [Tooltip("\"id:cantidad\" de cada objeto con el que se empieza.")]
        [SerializeField] string[] startingItems = { "pistola:1", "municion_9mm:36", "botiquin:1", "alitas:2" };
        [SerializeField] int startingMoney = 150;
        [SerializeField] float slowMotionScale = 0.2f;

        Health health;
        PlayerVitals vitals;
        CharacterController controller;
        int selected = -1;
        float previousScroll;
        string message;
        float messageUntil;

        public Inventory Items { get; private set; }
        int money;
        /// <summary>Lo que llevas (con el truco del dinero infinito, siempre <see cref="CheatMoney"/>).</summary>
        public int Money { get => InfiniteMoney ? CheatMoney : money; private set => money = value; }
        /// <summary>El dinero de verdad, sin el truco (es lo que se guarda en la partida).</summary>
        public int RealMoney => money;

        /// <summary>
        /// Truco para probar (petición del usuario, 2026-11-29): F9 lo enciende y lo apaga. Encendido, comprar no gasta y
        /// se ve <see cref="CheatMoney"/>; al apagarlo vuelves a tener lo que llevabas. No se guarda en la partida.
        /// </summary>
        public static bool InfiniteMoney;
        public const int CheatMoney = 999999;
        int equippedSlot = -1;
        string equippedId;

        /// <summary>Casilla del arma en la mano (−1: puños). Deja de valer si en esa casilla ya no está esa arma.</summary>
        public int EquippedSlot => equippedSlot >= 0 && equippedSlot < Items.SlotCount && Items[equippedSlot].Id == equippedId ? equippedSlot : -1;
        public string EquippedId => EquippedSlot >= 0 ? equippedId : null; // null: puños
        public bool IsOpen { get; private set; }

        /// <summary>El arma en la mano tal como dispara, con sus piezas (<see cref="WeaponParts.Effective"/>); null: puños.</summary>
        public ItemDef EquippedWeapon => EquippedSlot >= 0 ? WeaponAt(EquippedSlot) : null;

        ItemDef cachedWeapon;
        string cachedWeaponKey;

        /// <summary>El arma de la casilla tal como dispara, con sus piezas (null si no hay un arma).</summary>
        public ItemDef WeaponAt(int slot)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].IsEmpty) return null;
            var stack = Items[slot];
            if (stack.Def?.Kind != ItemKind.Weapon) return null;
            if (string.IsNullOrEmpty(stack.Mods)) return stack.Def;
            string key = stack.Id + "|" + stack.Mods; // se rehace solo si cambian las piezas
            if (key != cachedWeaponKey)
            {
                cachedWeapon = WeaponParts.Effective(stack);
                cachedWeaponKey = key;
            }
            return cachedWeapon;
        }
        public string Message => Time.unscaledTime < messageUntil ? message : null;

        void Awake()
        {
            health = GetComponent<Health>();
            vitals = GetComponent<PlayerVitals>();
            controller = GetComponent<CharacterController>();
            Items = new Inventory(slotCount);
            foreach (var entry in startingItems)
            {
                var parts = entry.Split(':');
                int n = parts.Length > 1 && int.TryParse(parts[1], out var v) ? v : 1;
                Items.Add(parts[0], n);
            }
            Money = startingMoney;
            foreach (int slot in Items.WeaponSlots()) SetMagazineAt(slot, WeaponAt(slot).MagazineSize); // las armas iniciales vienen cargadas
        }

        void OnDisable()
        {
            if (IsOpen) SetOpen(false);
        }

        /// <summary>Pone el dinero, los objetos, los cargadores y el arma de una partida guardada (<see cref="SaveGame"/>).</summary>
        public void Restore(SaveData data)
        {
            if (data == null) return;
            Items = new Inventory(slotCount);
            foreach (var (id, n) in data.Items)
                if (ItemCatalog.Get(id) != null) Items.Add(id, n);
            Money = data.Money;
            // Cada arma recibe sus datos, en orden; una partida de antes solo tiene un cargador por tipo de arma.
            var states = new List<ItemStack>(data.WeaponStates);
            var oldMagazines = new Dictionary<string, int>(data.Magazines);
            foreach (int slot in Items.WeaponSlots())
            {
                var stack = Items[slot];
                int k = states.FindIndex(st => st.Id == stack.Id);
                if (k >= 0)
                {
                    Items.SetWeaponState(slot, states[k]);
                    states.RemoveAt(k);
                }
                else if (oldMagazines.TryGetValue(stack.Id, out int m))
                {
                    SetMagazineAt(slot, m);
                    oldMagazines.Remove(stack.Id);
                }
                SetMagazineAt(slot, Items[slot].Rounds); // recorta a lo que cabe
            }
            Unequip();
            if (data.Equipped != null) EquipSlot(NthSlotOf(data.Equipped, data.EquippedIndex));
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame)
            {
                InfiniteMoney = !InfiniteMoney;
                if (NpcPopulation.Instance) NpcPopulation.Instance.Toast(InfiniteMoney ? "Truco: dinero infinito (F9 para quitarlo)" : "Truco quitado: dinero normal");
            }
            bool onFoot = !controller || controller.enabled;
            // Con otro menú abierto (armario, caja fuerte) Tab no abre el inventario.
            if (GameInput.Actions.Inventory.WasPressedThisFrame() && (onFoot || IsOpen) && (IsOpen || !GameUi.MenuOpen)) SetOpen(!IsOpen);
            if (IsOpen && !onFoot) SetOpen(false);
            if (EquippedSlot < 0) Unequip();

            float scroll = GameInput.Actions.WeaponScroll.ReadValue<float>();
            if (!IsOpen && !GameUi.MenuOpen && Mathf.Abs(scroll) > 0.1f && Mathf.Abs(previousScroll) <= 0.1f) Cycle(scroll > 0f ? 1 : -1);
            previousScroll = scroll;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            GameUi.MenuOpen = open;
            Time.timeScale = open ? slowMotionScale : 1f;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        // ---------- Armas ----------

        /// <summary>Pasa al arma siguiente (o anterior) entre puños y las armas del inventario.</summary>
        public void Cycle(int direction)
        {
            var list = new List<int> { -1 };
            list.AddRange(Items.WeaponSlots());
            int i = Mathf.Max(0, list.IndexOf(EquippedSlot));
            EquipSlot(list[((i + direction) % list.Count + list.Count) % list.Count]);
        }

        /// <summary>Saca un arma de tipo <paramref name="id"/> (la que ya está en la mano si es de ese tipo); null: puños.</summary>
        public void Equip(string id) => EquipSlot(id == null ? -1 : SlotOf(id));

        /// <summary>Saca el arma de la casilla <paramref name="slot"/> (−1 o algo que no es un arma: puños).</summary>
        public void EquipSlot(int slot)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].IsEmpty || Items[slot].Def?.Kind != ItemKind.Weapon)
            {
                Unequip();
                return;
            }
            equippedSlot = slot;
            equippedId = Items[slot].Id;
        }

        void Unequip()
        {
            equippedSlot = -1;
            equippedId = null;
        }

        /// <summary>Casilla del arma de tipo <paramref name="weaponId"/>: la de la mano si es de ese tipo; si no, la primera.</summary>
        public int SlotOf(string weaponId)
        {
            if (weaponId == null) return -1;
            return EquippedId == weaponId ? EquippedSlot : Items.FirstSlotOf(weaponId);
        }

        int NthSlotOf(string weaponId, int n)
        {
            foreach (int slot in Items.WeaponSlots())
                if (Items[slot].Id == weaponId && n-- <= 0) return slot;
            return Items.FirstSlotOf(weaponId);
        }

        /// <summary>Balas en el cargador del arma de tipo <paramref name="weaponId"/> (<see cref="SlotOf"/>).</summary>
        public int Magazine(string weaponId) => MagazineAt(SlotOf(weaponId));
        public void SetMagazine(string weaponId, int rounds) => SetMagazineAt(SlotOf(weaponId), rounds);

        public int MagazineAt(int slot) => slot >= 0 && slot < Items.SlotCount && !Items[slot].IsEmpty ? Items[slot].Rounds : 0;

        public void SetMagazineAt(int slot, int rounds)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].IsEmpty) return;
            var state = Items[slot];
            state.Rounds = Mathf.Clamp(rounds, 0, WeaponAt(slot)?.MagazineSize ?? 0); // con cargador largo caben más
            Items.SetWeaponState(slot, state);
        }

        /// <summary>Suciedad del arma de la casilla (0 limpia, 1 del todo sucia).</summary>
        public float DirtAt(int slot) => slot >= 0 && slot < Items.SlotCount && !Items[slot].IsEmpty ? Items[slot].Dirt : 0f;

        /// <summary>Un disparo con el arma de la casilla: se ensucia un poco (<see cref="WeaponParts.AfterShot"/>).</summary>
        public void SoilAt(int slot)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].Def?.Kind != ItemKind.Weapon) return;
            Items.SetWeaponState(slot, WeaponParts.AfterShot(Items[slot]));
        }

        /// <summary>Limpia el arma de la casilla (la usan el armero y la mesa de trabajo).</summary>
        public void CleanAt(int slot)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].Def?.Kind != ItemKind.Weapon) return;
            Items.SetWeaponState(slot, WeaponParts.Clean(Items[slot]));
        }

        /// <summary>Llena el cargador con la munición del inventario. Devuelve cuántas balas ha metido.</summary>
        public int Reload(string weaponId)
        {
            int slot = SlotOf(weaponId);
            var def = WeaponAt(slot);
            if (def == null || !def.UsesAmmo || slot < 0) return 0;
            int need = def.MagazineSize - MagazineAt(slot);
            int taken = need > 0 ? Items.Remove(def.AmmoId, need) : 0;
            SetMagazineAt(slot, MagazineAt(slot) + taken);
            return taken;
        }

        // ---------- Objetos ----------

        /// <summary>Recoge un objeto del suelo. Devuelve cuántos se han quedado (el dinero siempre entero).</summary>
        public int Pickup(string id, int count)
        {
            if (id == ItemCatalog.Money)
            {
                Money += count;
                Say($"+${count}");
                return count;
            }
            int added = Items.Add(id, count);
            Say(added > 0 ? $"+{added} {ItemCatalog.DisplayName(id)}" : "Inventario lleno");
            return added;
        }

        /// <summary>
        /// Recoge una casilla entera (de la caja fuerte, el almacén o el suelo): un arma conserva sus piezas, su suciedad
        /// y sus balas. Devuelve cuántos se han quedado y, en <paramref name="slot"/>, dónde ha ido el arma.
        /// </summary>
        public int Pickup(ItemStack stack, out int slot)
        {
            slot = -1;
            if (stack.Def?.Kind != ItemKind.Weapon) return Pickup(stack.Id, stack.Count);
            int added = Items.AddStack(stack, out slot);
            Say(added > 0 ? $"+1 {ItemCatalog.DisplayName(stack.Id)}" : "Inventario lleno");
            return added;
        }

        public int Pickup(ItemStack stack) => Pickup(stack, out _);

        public void AddMoney(int amount)
        {
            if (amount > 0) Money += amount;
        }

        /// <summary>
        /// Prepara la casilla para sacarla del inventario sin tirarla (guardarla en la caja fuerte): si es un arma, las
        /// balas de su cargador vuelven al inventario y deja de estar en la mano. Sus piezas y su suciedad se quedan en ella.
        /// </summary>
        public void UnloadForStorage(int slot)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].IsEmpty) return;
            var def = Items[slot].Def;
            if (def.Kind != ItemKind.Weapon) return;
            int rounds = MagazineAt(slot);
            SetMagazineAt(slot, 0);
            if (EquippedSlot == slot) Unequip();
            if (rounds > 0 && def.UsesAmmo) Items.Add(def.AmmoId, rounds);
        }

        public bool SpendMoney(int amount)
        {
            if (amount < 0 || Money < amount) return false;
            if (InfiniteMoney) return true; // el truco: no gasta
            Money -= amount;
            return true;
        }

        /// <summary>La suciedad en la ficha del arma: barra y porcentaje, y lo que suma a encasquillarse.</summary>
        static void DrawDirtBar(Rect r, float dirt, GUIStyle style)
        {
            GUI.DrawTexture(new Rect(r.x, r.y + 14, r.width, 6), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, new Color(0f, 0f, 0f, 0.5f), 0f, 0f);
            var fill = Color.Lerp(new Color(0.45f, 0.75f, 0.35f), new Color(0.6f, 0.4f, 0.2f), dirt);
            GUI.DrawTexture(new Rect(r.x, r.y + 14, r.width * Mathf.Clamp01(dirt), 6), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, fill, 0f, 0f);
            GUI.Label(new Rect(r.x, r.y - 6, r.width, 20), $"Suciedad {dirt * 100f:0} %  (+{WeaponParts.DirtJamChance * dirt * 100f:0.0} % atascos)", style);
        }

        /// <summary>Usa la casilla: equipa un arma, abre un paquete prensado, o consume un botiquín, comida, bebida o chaleco.</summary>
        public bool Use(int slot)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].IsEmpty) return false;
            var def = Items[slot].Def;
            switch (def.Kind)
            {
                case ItemKind.Weapon:
                    EquipSlot(EquippedSlot == slot ? -1 : slot);
                    return true;
                case ItemKind.Ammo:
                    Say("La munición se usa al recargar (R)");
                    return false;
                case ItemKind.Goods:
                    if (def.Id == ItemCatalog.Package)
                    {
                        bool opened = Items.OpenPackage(slot);
                        Say(opened ? $"Abres el paquete: +{ItemCatalog.PackageWeed} de hierba" : "No te cabe la hierba: haz sitio antes de abrirlo");
                        return opened;
                    }
                    Say("Esto se vende en tus esquinas (quédate en una y vendrán clientes) o al perista");
                    return false;
                case ItemKind.Part:
                    Say("Esta pieza se monta en el armero o en la mesa de trabajo");
                    return false;
                case ItemKind.Valuable:
                    if (def.Id == ItemCatalog.CashStack)
                    {
                        // El fajo se cuenta y pasa a ser dinero.
                        Items.RemoveAt(slot, 1);
                        AddMoney(def.Value);
                        Say($"Cuentas el fajo: +${def.Value}");
                        return true;
                    }
                    Say("Esto se vende: al perista, en la casa de empeños o desde tu almacén");
                    return false;
            }

            var pool = health ? health.Pool : null;
            var stamina = vitals ? vitals.Stamina : null;
            var wounds = health ? health.Wounds : null;
            bool useful = (def.Heal > 0f && pool != null && pool.Current < pool.Max)
                          || (def.StopsBleeding && wounds != null && wounds.Bleeding)
                          || (def.TreatsWounds && wounds != null && (wounds.Limp > 0.01f || wounds.ArmPenalty > 0.01f))
                          || (def.Armor > 0f && pool != null && pool.Armor < pool.MaxArmor)
                          || (def.Stamina > 0f && stamina != null && (stamina.Current < stamina.Max || def.StaminaBoostSeconds > 0f));
            if (!useful)
            {
                Say("Ahora no te hace falta");
                return false;
            }
            if (health)
            {
                health.Heal(def.Heal);
                health.AddArmor(def.Armor);
                if (def.TreatsWounds) health.Wounds.Treat();
                else if (def.StopsBleeding) health.Wounds.StopBleeding();
            }
            if (stamina != null)
            {
                stamina.Restore(def.Stamina);
                if (def.StaminaBoostSeconds > 0f) stamina.Boost(def.StaminaBoostSeconds);
            }
            Items.RemoveAt(slot, 1);
            Say($"Usado: {def.Name}");
            return true;
        }

        /// <summary>Tira al suelo todo el montón de la casilla. Las balas del cargador de un arma vuelven al inventario.</summary>
        public void Drop(int slot)
        {
            if (slot < 0 || slot >= Items.SlotCount || Items[slot].IsEmpty) return;
            UnloadForStorage(slot); // un arma: las balas del cargador se quedan contigo
            var stack = Items[slot];
            var def = stack.Def;
            Items.RemoveAt(slot, stack.Count);
            ItemPickup.Spawn(stack, transform.position + transform.forward * 1.3f + Vector3.up * 0.4f);
            Say($"Tirado: {def.Name}");
        }

        void Say(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 2.5f;
        }

        // ---------- Panel ----------

        void OnGUI()
        {
            UiTheme.Use();
            if (!IsOpen) return;
            const int cols = 4, cell = 96, gap = 6;
            int rows = Mathf.CeilToInt(Items.SlotCount / (float)cols);
            float w = cols * (cell + gap) + gap + 20f, h = rows * (cell + gap) + 210f;
            var area = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
            GUI.Box(area, GUIContent.none);
            var title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(area.x + 14, area.y + 8, w - 28, 30), $"INVENTARIO      ${Money}", title);

            var small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, alignment = TextAnchor.LowerLeft };
            for (int i = 0; i < Items.SlotCount; i++)
            {
                var r = new Rect(area.x + 10 + gap + (i % cols) * (cell + gap), area.y + 44 + (i / cols) * (cell + gap), cell, cell);
                if (GUI.Toggle(r, selected == i, GUIContent.none, GUI.skin.button)) selected = i;
                var stack = Items[i];
                if (stack.IsEmpty) continue;
                var def = stack.Def;
                var old = GUI.color;
                GUI.color = def.Color;
                GUI.DrawTexture(new Rect(r.x + 8, r.y + 8, 30, 30), Texture2D.whiteTexture);
                GUI.color = old;
                string extra = def.Kind == ItemKind.Weapon ? (EquippedSlot == i ? "\n[EQUIPADA]" : "") : $"  ×{stack.Count}";
                GUI.Label(new Rect(r.x + 6, r.y + 40, r.width - 10, r.height - 44), def.Name + extra, small);
            }

            float y = area.y + 50 + rows * (cell + gap);
            var info = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            if (selected >= 0 && selected < Items.SlotCount && !Items[selected].IsEmpty)
            {
                var def = Items[selected].Def;
                GUI.Label(new Rect(area.x + 14, y, w - 28, 50), $"{def.Name}: {def.Description}", info);
                if (def.Kind == ItemKind.Weapon && !def.Melee) DrawDirtBar(new Rect(area.x + w - 214, y + 60, 200, 22), Items[selected].Dirt, info);
                string useLabel = def.Kind == ItemKind.Weapon ? (EquippedSlot == selected ? "Guardar" : "Equipar") : def.Id == ItemCatalog.Package ? "Abrir" : "Usar";
                if (GUI.Button(new Rect(area.x + 14, y + 56, 120, 30), useLabel)) Use(selected);
                if (GUI.Button(new Rect(area.x + 144, y + 56, 120, 30), "Tirar")) Drop(selected);
            }
            else GUI.Label(new Rect(area.x + 14, y, w - 28, 50), "Elige una casilla.", info);

            string equipped = EquippedWeapon != null ? EquippedWeapon.Name : "Puños";
            GUI.Label(new Rect(area.x + 14, y + 96, w - 28, 50), $"En la mano: {equipped}   ·   Tab: cerrar   ·   Rueda: cambiar de arma", info);
            if (Message != null) GUI.Label(new Rect(area.x + 14, y + 124, w - 28, 30), Message, info);
        }
    }
}
