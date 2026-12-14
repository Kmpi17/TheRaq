using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// El móvil del jugador (petición del usuario, 2026-11-29: «teléfono con contactos y mensajes en lugar del móvil
    /// fijo del estudio»). T lo saca y lo guarda (Start en el mando), a pie o en el coche. Abierto pone
    /// <see cref="GameUi.MenuOpen"/> y suelta el ratón; el tiempo sigue.
    /// <list type="bullet">
    /// <item><b>Teddy</b> (el mánager): el siguiente encargo de <see cref="MissionCatalog"/> (antes se pedía en el móvil
    /// de la mesita del estudio).</item>
    /// <item><b>Nando</b> (el proveedor): lotes de hierba y de pastillas para vender en tus esquinas
    /// (<see cref="StreetMath.SupplierPrice"/>); te compra los paquetes prensados
    /// (<see cref="StreetMath.PackagePrice"/>). Con la policía buscándote no hay tratos.</item>
    /// <item><b>Mi gente</b>: la crew (<see cref="PlayerCrew"/>): seguidme, esperad aquí, venid, despedir.</item>
    /// <item><b>Esquinas</b>: de quién es cada una y cuáles están atacando (<see cref="TurfSystem"/>).</item>
    /// <item><b>Mensajes</b>: lo que te mandan (<see cref="Send"/>): tu bloque, la crew, Teddy. Los nuevos avisan en
    /// pantalla.</item>
    /// </list>
    /// </summary>
    public sealed class PlayerPhone : MonoBehaviour
    {
        public readonly struct Message
        {
            public readonly string From, Text, When;
            public Message(string from, string text, string when) { From = from; Text = text; When = when; }
        }

        enum Page { Home, Teddy, Supplier, Crew, Corners, Messages }

        public const string SupplierName = "Nando", ManagerName = "Teddy";
        const int MaxMessages = 30;

        static readonly List<Message> inbox = new();
        public static IReadOnlyList<Message> Inbox => inbox;
        public static int Unread { get; private set; }
        public static PlayerPhone Instance { get; private set; }

        Page page;
        Vector2 scroll;
        float supplierReadyAt;
        string status = "";
        PlayerInventory inventory;
        PlayerCrew crew;
        Health health;

        public bool IsOpen { get; private set; }

        /// <summary>Manda un mensaje al móvil del jugador (y lo avisa en pantalla).</summary>
        public static void Send(string from, string text, bool toast = true)
        {
            var w = WeatherSystem.Instance;
            string when = w ? $"{Mathf.FloorToInt(w.Hour):00}:{Mathf.FloorToInt(w.Hour % 1f * 60f):00}" : "";
            inbox.Insert(0, new Message(from, text, when));
            if (inbox.Count > MaxMessages) inbox.RemoveAt(inbox.Count - 1);
            Unread++;
            if (toast && NpcPopulation.Instance) NpcPopulation.Instance.Toast($"Mensaje de {from}: {text}", 5f);
        }

        /// <summary>Vacía la bandeja (tests).</summary>
        public static void ClearInbox()
        {
            inbox.Clear();
            Unread = 0;
        }

        void Awake()
        {
            Instance = this;
            inventory = GetComponent<PlayerInventory>();
            crew = GetComponent<PlayerCrew>();
            health = GetComponent<Health>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (IsOpen && health && health.IsDead)
            {
                SetOpen(false);
                return;
            }
            if (!GameInput.Actions.Phone.WasPressedThisFrame()) return;
            if (IsOpen) SetOpen(false);
            else if (!GameUi.MenuOpen) SetOpen(true);
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            GameUi.MenuOpen = open;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
            page = Page.Home;
            status = "";
            scroll = Vector2.zero;
        }

        // ---------- Pantalla ----------

        static GUIStyle text, title, small;

        void OnGUI()
        {
            UiTheme.Use();
            text ??= new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, normal = { textColor = UiTheme.TextColor } };
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 24, font = UiKit.LegacyFont(UiKit.Face.Title), normal = { textColor = Color.white } };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, normal = { textColor = UiTheme.Dim } };
            if (!IsOpen)
            {
                if (Unread > 0 && !GameUi.MenuOpen)
                {
                    var r = new Rect(UiTheme.ScreenW - 260f, UiTheme.ScreenH - 46f, 240f, 26f);
                    GUI.Box(r, GUIContent.none);
                    GUI.Label(new Rect(r.x + 10f, r.y + 3f, r.width, r.height), $"✉ {Unread} mensaje{(Unread > 1 ? "s" : "")} nuevo{(Unread > 1 ? "s" : "")} (T)", text);
                }
                return;
            }
            float w = 320f, h = 520f;
            var frame = new Rect(UiTheme.ScreenW - w - 40f, UiTheme.ScreenH - h - 40f, w, h);
            GUI.Box(frame, GUIContent.none);
            var screen = new Rect(frame.x + 12f, frame.y + 34f, w - 24f, h - 70f);
            GUI.color = UiKit.Asphalt;
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var wth = WeatherSystem.Instance;
            GUI.Label(new Rect(frame.x + 16f, frame.y + 8f, w - 32f, 22f), wth ? $"{Mathf.FloorToInt(wth.Hour):00}:{Mathf.FloorToInt(wth.Hour % 1f * 60f):00}" : "", small);
            GUI.Label(new Rect(frame.x + w - 120f, frame.y + 8f, 110f, 22f), "T: guardar", small);
            GUILayout.BeginArea(new Rect(screen.x + 10f, screen.y + 10f, screen.width - 20f, screen.height - 20f));
            switch (page)
            {
                case Page.Home: HomePage(); break;
                case Page.Teddy: TeddyPage(); break;
                case Page.Supplier: SupplierPage(); break;
                case Page.Crew: CrewPage(); break;
                case Page.Corners: CornersPage(); break;
                case Page.Messages: MessagesPage(); break;
            }
            if (status.Length > 0)
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label(status, text);
            }
            GUILayout.EndArea();
        }

        bool Button(string label) => GUILayout.Button(label, GUILayout.Height(34f));

        void Back()
        {
            GUILayout.Space(8f);
            if (Button("← Volver"))
            {
                page = Page.Home;
                status = "";
                scroll = Vector2.zero;
            }
        }

        void Go(Page p)
        {
            page = p;
            status = "";
            scroll = Vector2.zero;
            if (p == Page.Messages) Unread = 0;
        }

        void HomePage()
        {
            GUILayout.Label("Contactos", title);
            GUILayout.Space(6f);
            if (Button($"{ManagerName} (mánager): encargos")) Go(Page.Teddy);
            if (Button($"{SupplierName} (proveedor)")) Go(Page.Supplier);
            if (Button(crew ? $"Mi gente ({crew.Members.Count}/{crew.Capacity})" : "Mi gente")) Go(Page.Crew);
            if (Button("Esquinas")) Go(Page.Corners);
            if (Button(Unread > 0 ? $"Mensajes ({Unread} nuevos)" : "Mensajes")) Go(Page.Messages);
        }

        // ---------- Teddy ----------

        MissionRunner Runner(bool create)
        {
            var r = GetComponent<MissionRunner>();
            return r || !create ? r : gameObject.AddComponent<MissionRunner>();
        }

        /// <summary>Lo que dice Teddy del siguiente encargo (y si se puede empezar).</summary>
        public string TeddySays(out bool canStart)
        {
            canStart = false;
            var next = MissionCatalog.Get(MissionRunner.Completed);
            var runner = Runner(false);
            if (runner && runner.Active) return $"«Céntrate en lo que tienes: {runner.Current.Title}»";
            if (next == null) return "«De momento no tengo nada más. Graba temas»";
            if (MusicCareer.Shared.RankIndex < next.MinRank) return $"«Antes tienes que ser {MusicCareer.RankNames[next.MinRank]}. Graba más temas»";
            canStart = true;
            return $"«Tengo algo para ti: {next.Title}»";
        }

        /// <summary>Empieza el siguiente encargo, si se puede (lo que antes hacía el móvil del estudio).</summary>
        public bool StartNextMission()
        {
            TeddySays(out bool can);
            if (!can) return false;
            var runner = Runner(true);
            if (!runner || runner.Active) return false;
            runner.Begin(MissionCatalog.Get(MissionRunner.Completed));
            return true;
        }

        void TeddyPage()
        {
            GUILayout.Label($"{ManagerName}, el mánager", title);
            GUILayout.Label(TeddySays(out bool can), text);
            GUILayout.Space(6f);
            if (can && Button("Acepto el encargo"))
            {
                if (StartNextMission())
                {
                    SetOpen(false);
                    return;
                }
            }
            Back();
        }

        // ---------- Proveedor ----------

        /// <summary>Compra un lote al proveedor. Devuelve lo que contesta.</summary>
        public string BuyFromSupplier(string id)
        {
            var wanted = WantedSystem.Instance;
            if (wanted && wanted.Level > 0) return $"{SupplierName}: «¿Con la poli detrás de ti? Ni me llames»";
            if (Time.time < supplierReadyAt) return $"{SupplierName}: «Espera, que voy liado. Llámame en un rato»";
            if (!inventory) return "";
            int price = StreetMath.SupplierPrice(id);
            if (inventory.Items.SpaceFor(id) < StreetMath.SupplierLot) return "No te cabe en el inventario";
            if (!inventory.SpendMoney(price)) return $"{SupplierName}: «Sin dinero no hay nada. Son {price} $»";
            inventory.Items.Add(id, StreetMath.SupplierLot);
            supplierReadyAt = Time.time + 20f;
            return $"{SupplierName}: «Te lo he dejado donde siempre». +{StreetMath.SupplierLot} {ItemCatalog.Get(id).Name.ToLowerInvariant()}";
        }

        /// <summary>Le vende al proveedor los paquetes prensados que lleves encima, todos. Devuelve lo que contesta.</summary>
        public string SellPackages()
        {
            var wanted = WantedSystem.Instance;
            if (wanted && wanted.Level > 0) return $"{SupplierName}: «¿Con la poli detrás de ti? Ni me llames»";
            int count = inventory ? inventory.Items.Remove(ItemCatalog.Package, inventory.Items.Count(ItemCatalog.Package)) : 0;
            if (count == 0) return $"{SupplierName}: «¿Qué paquetes? Tráeme alguno»";
            inventory.AddMoney(count * StreetMath.PackagePrice);
            return $"{SupplierName}: «Buen material. Mando a uno a por {(count == 1 ? "él" : "ellos")}». +{count * StreetMath.PackagePrice} $";
        }

        void SupplierPage()
        {
            GUILayout.Label($"{SupplierName}, el proveedor", title);
            GUILayout.Label("Véndelo en las esquinas de tu bloque: quédate en una y vendrán clientes.", small);
            GUILayout.Space(6f);
            if (Button($"{StreetMath.SupplierLot} bolsitas de hierba — {StreetMath.SupplierPrice(ItemCatalog.Weed)} $")) status = BuyFromSupplier(ItemCatalog.Weed);
            if (Button($"{StreetMath.SupplierLot} pastillas — {StreetMath.SupplierPrice(ItemCatalog.Pills)} $")) status = BuyFromSupplier(ItemCatalog.Pills);
            int packages = inventory ? inventory.Items.Count(ItemCatalog.Package) : 0;
            if (packages > 0 && Button($"Vender {packages} {(packages == 1 ? "paquete" : "paquetes")} — {packages * StreetMath.PackagePrice} $")) status = SellPackages();
            if (inventory) GUILayout.Label($"Llevas: {inventory.Items.Count(ItemCatalog.Weed)} de hierba, {inventory.Items.Count(ItemCatalog.Pills)} pastillas · ${inventory.Money}", small);
            Back();
        }

        // ---------- Crew ----------

        void CrewPage()
        {
            GUILayout.Label("Mi gente", title);
            if (!crew)
            {
                Back();
                return;
            }
            GUILayout.Label(crew.Capacity == 0
                ? $"Nadie te sigue hasta que seas {MusicCareer.RankNames[1]}."
                : $"Plazas: {crew.Members.Count}/{crew.Capacity}. Recluta con F a los chavales de tu bloque.", small);
            GUILayout.Space(4f);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(200f));
            NpcBrain fire = null;
            foreach (var b in crew.Members)
            {
                if (!b) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{b.CrewName} · {Mathf.CeilToInt(b.Health.Pool.Current)} de vida{(b.CrewHolding ? " · esperando" : "")}", text, GUILayout.Width(180f));
                if (GUILayout.Button("Despedir", GUILayout.Height(26f))) fire = b;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            if (fire) crew.Dismiss(fire);
            if (crew.Members.Count > 0)
            {
                if (Button("Seguidme")) { crew.HoldAll(false); status = "«Vamos»"; }
                if (Button("Esperad aquí")) { crew.HoldAll(true); status = "«Aquí te esperamos»"; }
                if (Button("Venid (los que estén lejos)")) { crew.CallAll(); status = "«Vamos para allá»"; }
            }
            Back();
        }

        // ---------- Esquinas ----------

        void CornersPage()
        {
            GUILayout.Label("Esquinas", title);
            GUILayout.Label("Toma una: echa a los de la banda y aguanta allí 45 s. Si atacan una tuya, tienes 3 minutos para ir.", small);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(300f));
            var turf = TurfSystem.Instance;
            if (turf)
                foreach (var c in turf.Corners)
                {
                    bool mine = c.Owner == FactionCatalog.PlayerFaction;
                    string state = c.UnderAttack ? $" · ¡LA ATACA {FactionCatalog.Name(c.Attacker).ToUpperInvariant()}!" : "";
                    GUI.color = mine ? new Color(0.6f, 1f, 0.6f) : FactionCatalog.Hostile(c.Owner, FactionCatalog.PlayerFaction) ? new Color(1f, 0.6f, 0.55f) : Color.white;
                    GUILayout.Label($"{c.Name}: {(mine ? "tuya" : FactionCatalog.Name(c.Owner))}{state}", text);
                    GUI.color = Color.white;
                }
            GUILayout.EndScrollView();
            Back();
        }

        // ---------- Mensajes ----------

        void MessagesPage()
        {
            GUILayout.Label("Mensajes", title);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(340f));
            if (inbox.Count == 0) GUILayout.Label("No tienes mensajes.", small);
            foreach (var m in inbox)
            {
                GUILayout.Label($"{m.From}  {m.When}", small);
                GUILayout.Label(m.Text, text);
                GUILayout.Space(6f);
            }
            GUILayout.EndScrollView();
            Back();
        }
    }
}
