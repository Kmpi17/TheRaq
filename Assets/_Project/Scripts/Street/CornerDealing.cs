using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Vender en tus esquinas (petición del usuario, 2026-11-29). Va en el jugador. En una esquina de tu bloque
    /// (<see cref="TurfSystem.CornerAt"/>), a pie, sin la policía buscándote y con hierba o pastillas encima (se compran
    /// al proveedor por el móvil), cada poco viene un cliente (<see cref="StreetMath.BuyerInterval"/>): un civil de
    /// alrededor o uno que llega andando. Cuando está a tu lado, F le vende una unidad (<see cref="DealOffer"/>).
    /// <list type="bullet">
    /// <item><b>Policía</b>: si un agente te ve vender (<see cref="StreetMath.PoliceSeeRange"/>), búsqueda de nivel 1
    /// (<see cref="Crime.Dealing"/>); sin agentes, a veces llama un vecino.</item>
    /// <item><b>Rivales</b>: cada venta puede atraer a una banda enemiga (<see cref="StreetMath.RivalHeatChance"/>, más en
    /// las zonas en disputa), que manda a unos cuantos (<see cref="NpcPopulation.CallBackup"/>).</item>
    /// </list>
    /// </summary>
    public sealed class CornerDealing : MonoBehaviour
    {
        PlayerInventory inventory;
        VehicleEntry entry;
        Health health;
        NpcBrain buyer;
        float nextBuyer, buyerSince, hintUntil;
        TurfSystem.Corner corner;

        public NpcBrain Buyer => buyer;

        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            entry = GetComponent<VehicleEntry>();
            health = GetComponent<Health>();
        }

        bool HasGoods => inventory && (inventory.Items.Count(ItemCatalog.Weed) > 0 || inventory.Items.Count(ItemCatalog.Pills) > 0);

        void Update()
        {
            float now = Time.time;
            var turf = TurfSystem.Instance;
            var wanted = WantedSystem.Instance;
            bool can = turf && inventory && !(entry && entry.IsDriving) && !(health && health.IsDead) && !(wanted && wanted.Level > 0);
            corner = can ? turf.CornerAt(transform.position) : null;
            if (corner != null && corner.Owner != FactionCatalog.PlayerFaction) corner = null;
            if (corner == null || !HasGoods)
            {
                DropBuyer();
                nextBuyer = Mathf.Max(nextBuyer, now + 3f);
                return;
            }
            if (buyer)
            {
                if (buyer.Dead || !buyer.Buying || now - buyerSince > 45f) DropBuyer();
                return;
            }
            if (now < nextBuyer) return;
            nextBuyer = now + StreetMath.BuyerInterval(Night, MusicCareer.Shared.RankIndex, Random.value);
            buyer = FindBuyer();
            if (!buyer) return;
            buyerSince = now;
            buyer.ComeToBuy(transform);
            if (!buyer.GetComponent<DealOffer>()) buyer.gameObject.AddComponent<DealOffer>();
        }

        static bool Night => WeatherSystem.Instance && (WeatherSystem.Instance.Hour >= 20f || WeatherSystem.Instance.Hour < 6f);

        NpcBrain FindBuyer()
        {
            NpcBrain best = null;
            float bestSqr = 35f * 35f;
            foreach (var b in NpcBrain.Everyone)
            {
                if (!b || b.Dead || !b.FreeForErrand) continue;
                float sqr = (b.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = b;
                }
            }
            if (best) return best;
            // Nadie cerca: llega uno andando desde la vuelta de la esquina.
            var pop = NpcPopulation.Instance;
            if (!pop) return null;
            for (int i = 0; i < 6; i++)
            {
                var p = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(22f, 30f);
                if (!NavMesh.SamplePosition(p, out var hit, 5f, NavMesh.AllAreas) || hit.position.y > 2f) continue;
                var b = pop.Spawn(Faction.None, NpcRole.Civilian, false, hit.position, false, default);
                if (b) return b;
            }
            return null;
        }

        void DropBuyer()
        {
            if (!buyer) return;
            if (buyer.Buying) buyer.FinishBuy();
            buyer = null;
        }

        /// <summary>F con el cliente al lado: le vende una unidad de lo que quiera (o de lo que haya).</summary>
        public bool Sell(NpcBrain who)
        {
            if (!who || who != buyer || !who.BuyerWaiting || !HasGoods || corner == null) return false;
            string wants = Random.value < 0.6f ? ItemCatalog.Weed : ItemCatalog.Pills;
            if (inventory.Items.Count(wants) == 0) wants = wants == ItemCatalog.Weed ? ItemCatalog.Pills : ItemCatalog.Weed;
            int price = StreetMath.SalePrice(wants, Night, Random.value);
            inventory.Items.Remove(wants, 1);
            inventory.AddMoney(price);
            who.FinishBuy();
            buyer = null;
            Toast($"+{price} $ ({ItemCatalog.Get(wants).Name.ToLowerInvariant()})");
            Heat(corner);
            return true;
        }

        void Heat(TurfSystem.Corner c)
        {
            var pos = transform.position;
            var wanted = WantedSystem.Instance;
            bool seen = false;
            foreach (var b in NpcBrain.Everyone)
            {
                if (!b || b.Dead || b.Role != NpcRole.Police) continue;
                if ((b.transform.position - pos).sqrMagnitude < StreetMath.PoliceSeeRange * StreetMath.PoliceSeeRange
                    && !Physics.Linecast(b.transform.position + Vector3.up * 1.6f, pos + Vector3.up * 1.2f, ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc)), QueryTriggerInteraction.Ignore))
                {
                    seen = true;
                    break;
                }
            }
            if (wanted && seen) wanted.Report(Crime.Dealing, pos, ReportSource.Police);
            else if (wanted && Random.value < StreetMath.WitnessCallChance) wanted.Report(Crime.Dealing, pos, ReportSource.Witness);
            if (Random.value < StreetMath.RivalHeatChance(FactionCatalog.IsDisputed(pos)))
            {
                var rival = NearestRival(pos);
                if (rival != Faction.None && NpcPopulation.Instance && NpcPopulation.Instance.CallBackup(rival, pos))
                    PlayerPhone.Send("Tu bloque", $"Cuidado: los de {FactionCatalog.Name(rival)} se han enterado de que vendes en {c.Name} y vienen.");
            }
        }

        static Faction NearestRival(Vector3 p)
        {
            Faction best = Faction.None;
            float bestSqr = float.MaxValue;
            foreach (var (f, area) in FactionCatalog.Territories)
            {
                if (!FactionCatalog.Hostile(f, FactionCatalog.PlayerFaction)) continue;
                float sqr = (area.center - new Vector2(p.x, p.z)).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = f;
                }
            }
            return best;
        }

        static void Toast(string text)
        {
            if (NpcPopulation.Instance) NpcPopulation.Instance.Toast(text, 2.5f);
        }

        void OnGUI()
        {
            UiTheme.Use();
            if (corner == null || GameUi.MenuOpen) return;
            string text = buyer ? (buyer.BuyerWaiting ? "Tienes un cliente al lado: F para venderle" : "Viene un cliente…") : "Vendiendo en la esquina: espera a que venga alguien";
            var style = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            var r = new Rect(Screen.width / 2f - 300f, Screen.height - 150f, 600f, 24f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            GUI.color = new Color(0.65f, 1f, 0.6f);
            GUI.Label(r, text, style);
            GUI.color = Color.white;
        }
    }

    /// <summary>F con un cliente esperando a tu lado: vender (<see cref="CornerDealing.Sell"/>).</summary>
    public sealed class DealOffer : Interactable
    {
        NpcBrain brain;

        void Awake()
        {
            brain = GetComponent<NpcBrain>();
            radius = 2.2f;
        }

        public override string Prompt => "F: venderle";

        public override bool Available
        {
            get
            {
                var p = PlayerInteractor.Instance;
                var d = p ? p.GetComponent<CornerDealing>() : null;
                return brain && d && d.Buyer == brain && brain.BuyerWaiting;
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            var d = player ? player.GetComponent<CornerDealing>() : null;
            if (d) d.Sell(brain);
        }
    }
}
