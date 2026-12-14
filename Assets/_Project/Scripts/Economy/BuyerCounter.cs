using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Un comprador fijo (2026-12-01): el **perista**, que compra lo robado, la mercancía y las armas sin preguntar
    /// (precios en <see cref="MarketMath"/>, <see cref="BuyerKind.Fence"/>). Lo saca cuando el jugador se acerca (un NPC
    /// fijo, <see cref="NpcBrain.InitStationary"/>) y lo quita al alejarse. F abre el panel: se elige un montón, se ve lo
    /// que ofrece por unidad y se acepta o se le pide más (+15 % o +30 %, <see cref="BuyerMood"/>): si se pasa, baja la
    /// oferta, y a la tercera se harta y no quiere tratos durante 3 min. No trata con la policía detrás ni si lo matan.
    /// </summary>
    public sealed class BuyerCounter : MenuInteractable
    {
        [SerializeField] BuyerKind buyer = BuyerKind.Fence;
        [SerializeField] string title = "Perista";
        [SerializeField] Transform post;

        public const float SpawnRange = 45f, DespawnRange = 70f;

        readonly BuyerMood mood = new();
        PlayerInventory inventory;
        NpcBrain dealer;
        Transform player;
        float nextCheck, killedAt = -1e9f;
        int selected = -1;
        float ask = 1f;
        string reply;

        public BuyerKind Buyer => buyer;
        public BuyerMood Mood => mood;
        public NpcBrain Dealer => dealer;
        bool DealerDown => (dealer && dealer.Dead) || Time.time - killedAt < 600f;

        public override string Prompt
        {
            get
            {
                if (DealerDown) return $"{title}: no hay nadie";
                if (WantedSystem.Instance && WantedSystem.Instance.Level > 0) return $"{title}: «Con la poli detrás no, colega»";
                if (mood.Sulking) return $"{title}: «Vuelve luego, hoy no»";
                return $"F: venderle al {title.ToLowerInvariant()}";
            }
        }

        public override bool Available => true;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(BuyerKind buyer, string title, Transform post, float radius)
        {
            this.buyer = buyer;
            this.title = title;
            this.post = post;
            this.radius = radius;
        }

        public override void Interact(PlayerInteractor p)
        {
            if (DealerDown || mood.Sulking || (WantedSystem.Instance && WantedSystem.Instance.Level > 0)) return;
            base.Interact(p);
        }

        protected override void OnOpened()
        {
            inventory = User.GetComponent<PlayerInventory>();
            selected = -1;
            ask = 1f;
            reply = "«¿Qué me traes?»";
        }

        protected override void Update()
        {
            base.Update();
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            if (!player)
            {
                var go = GameObject.FindWithTag("Player");
                if (!go) return;
                player = go.transform;
            }
            if (dealer && dealer.Dead)
            {
                killedAt = Time.time;
                dealer = null;
                return;
            }
            float d = Vector3.Distance(player.position, transform.position);
            if (!dealer && d < SpawnRange && !DealerDown) SpawnDealer();
            else if (dealer && d > DespawnRange)
            {
                if (NpcPopulation.Instance) NpcPopulation.Instance.Release(dealer);
                else Destroy(dealer.gameObject);
                dealer = null;
            }
        }

        public NpcBrain SpawnDealer()
        {
            var pop = NpcPopulation.Instance;
            var at = post ? post : transform;
            if (!pop) return null;
            dealer = pop.Spawn(Faction.None, NpcRole.Civilian, false, at.position, false, default, at.eulerAngles.y);
            if (dealer)
            {
                dealer.Pinned = true;
                dealer.InitStationary(at.position, at.forward);
            }
            return dealer;
        }

        // ---------- Trato (público para los tests) ----------

        /// <summary>Lo que ofrece ahora por una unidad de la casilla.</summary>
        public int OfferFor(PlayerInventory inv, int slot)
        {
            if (!inv || slot < 0 || slot >= inv.Items.SlotCount || inv.Items[slot].IsEmpty) return 0;
            return MarketMath.Offer(buyer, inv.Items[slot], mood.Mood);
        }

        /// <summary>Vende el montón entero a <paramref name="multiplier"/> veces la oferta. Devuelve lo cobrado.</summary>
        public int SellStack(PlayerInventory inv, int slot, float multiplier = 1f)
        {
            int unit = Mathf.FloorToInt(OfferFor(inv, slot) * multiplier);
            if (unit <= 0) return 0;
            var stack = inv.Items[slot];
            if (stack.Def.Kind == ItemKind.Weapon) inv.UnloadForStorage(slot);
            int n = inv.Items.RemoveAt(slot, inv.Items[slot].Count);
            int total = unit * n;
            inv.AddMoney(total);
            mood.Done();
            StreetRep.OnSale(total);
            return total;
        }

        /// <summary>Le pide <paramref name="factor"/> veces su oferta. Si acepta, vende a ese precio.</summary>
        public HaggleResult Haggle(PlayerInventory inv, int slot, float factor, float roll)
        {
            var r = mood.Ask(factor, StreetRep.Respect, roll);
            if (r == HaggleResult.Accepted) SellStack(inv, slot, factor);
            return r;
        }

        protected override void DrawPanel()
        {
            float w = 640f, h = 520f;
            var area = new Rect((UiTheme.ScreenW - w) / 2f, (UiTheme.ScreenH - h) / 2f, w, h);
            UiTheme.Panel(area, title.ToUpperInvariant());
            if (!inventory) return;
            GUI.Label(new Rect(area.x + 20, area.y + 46, w - 40, 22), $"Llevas ${inventory.Money}   ·   Compra lo robado, la mercancía y las armas. No pregunta.", Text);

            float y = area.y + 80f, x = area.x + 20f;
            GUI.Label(new Rect(x, y, 300, 20), "LO QUE LLEVAS", UiTheme.Header);
            GUI.Label(new Rect(x + 360, y, 220, 20), "TE DA (POR UNIDAD)", UiTheme.Header);
            y += 24f;
            bool any = false;
            for (int i = 0; i < inventory.Items.SlotCount; i++)
            {
                var s = inventory.Items[i];
                if (s.IsEmpty) continue;
                int offer = OfferFor(inventory, i);
                if (offer <= 0) continue;
                any = true;
                var row = new Rect(x, y, w - 40f, 26f);
                if (GUI.Toggle(row, selected == i, GUIContent.none, GUI.skin.button) && selected != i)
                {
                    selected = i;
                    ask = 1f;
                    reply = null;
                }
                ItemGridGui.Swatch(new Rect(row.x + 6, row.y + 6, 14, 14), s.Def.Color);
                GUI.Label(new Rect(row.x + 28, row.y + 3, 320, 22), s.Def.Name + (s.Def.Kind == ItemKind.Weapon ? "" : $" ×{s.Count}"));
                GUI.Label(new Rect(row.x + 360, row.y + 3, 220, 22), $"${offer}   (todo: ${offer * s.Count})");
                y += 29f;
                if (y > area.yMax - 150f) break;
            }
            if (!any) GUI.Label(new Rect(x, y, w - 40, 22), "No llevas nada que le interese.", Text);

            float by = area.yMax - 110f;
            if (selected >= 0 && !inventory.Items[selected].IsEmpty && OfferFor(inventory, selected) > 0)
            {
                var s = inventory.Items[selected];
                int unit = OfferFor(inventory, selected);
                GUI.Label(new Rect(x, by - 26, w - 40, 22), $"{s.Def.Name}: ofrece ${unit * s.Count}" + (mood.Refusals > 0 ? $"  ·  se está cansando ({mood.Refusals}/{MarketMath.MaxRefusals})" : ""), Text);
                if (GUI.Button(new Rect(x, by, 180, 32), $"Aceptar ${unit * s.Count}"))
                {
                    int got = SellStack(inventory, selected);
                    reply = $"«Trato.» +${got}";
                    selected = -1;
                }
                foreach (float f in new[] { 1.15f, 1.3f })
                {
                    float bx = x + (f < 1.2f ? 190f : 400f);
                    int want = Mathf.FloorToInt(unit * f) * s.Count;
                    if (GUI.Button(new Rect(bx, by, 200, 32), $"Pedir ${want} (+{(f - 1f) * 100f:0} %)"))
                    {
                        var r = Haggle(inventory, selected, f, Random.value);
                        reply = r switch
                        {
                            HaggleResult.Accepted => $"«Vale, vale. Llévatelo.» +${want}",
                            HaggleResult.Refused => "«Ni de broma. Eso no lo vale.» (baja la oferta)",
                            _ => "«¿Me estás tomando el pelo? Lárgate.» No quiere tratos un rato",
                        };
                        if (r != HaggleResult.Refused) selected = -1;
                        if (r == HaggleResult.WalkedAway) Close();
                    }
                }
            }
            GUI.Label(new Rect(x, area.yMax - 66f, w - 40, 24), reply ?? "Elige qué venderle.", new GUIStyle(Text) { normal = { textColor = UiTheme.Accent } });
            GUI.Label(new Rect(x, area.yMax - 38f, w - 40, 24), "F / Esc: cerrar", UiTheme.Small);
        }
    }
}
