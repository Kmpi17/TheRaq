using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Lo que cuenta el HUD: lee al jugador, la policía, el barrio y el tiempo cada fotograma y se lo da a
    /// <see cref="HudView"/>, que lo pinta (uGUI, 2026-12-14). Aquí se decide qué se ve y con qué texto: destello al
    /// recibir daño, heridas, arma y balas, búsqueda, avisos, la mira con la dispersión real y las teclas a mano.
    /// </summary>
    public sealed class PlayerHud : MonoBehaviour
    {
        Health health;
        PlayerVitals vitals;
        PlayerCombat combat;
        PlayerInventory inventory;
        PlayerClimb climb;
        PlayerCover cover;
        PlayerMovement movement;
        VehicleEntry entry;
        PlayerInteractor interactor;
        CharacterController controller;
        Minimap minimap;
        Camera cam;
        HudView view;

        void Awake()
        {
            health = GetComponent<Health>();
            vitals = GetComponent<PlayerVitals>();
            combat = GetComponent<PlayerCombat>();
            inventory = GetComponent<PlayerInventory>();
            climb = GetComponent<PlayerClimb>();
            cover = GetComponent<PlayerCover>();
            movement = GetComponent<PlayerMovement>();
            entry = GetComponent<VehicleEntry>();
            interactor = GetComponent<PlayerInteractor>();
            controller = GetComponent<CharacterController>();
        }

        void OnDisable() => view?.Show(false);

        void OnDestroy() => view?.Destroy();

        void LateUpdate()
        {
            if (!health) return;
            // Con el mapa grande, la pausa, el menú principal, el inventario o un panel abiertos, el HUD no se ve.
            bool hidden = GameUi.Covered || MenuInteractable.AnyOpen || (inventory && inventory.IsOpen) || ((minimap || TryGetComponent(out minimap)) && minimap.FullMapOpen);
            view ??= new HudView();
            view.Show(!hidden);
            if (hidden) return;
            view.SetSize(GameSettings.Current.HudSize);
            if (!cam) cam = Camera.main;

            bool dead = vitals && vitals.Dead;
            float left = dead ? Mathf.Max(0f, vitals.RespawnSeconds - (Time.time - vitals.DeathTime)) : 0f;
            view.SetDead(dead ? $"Sales en {left:0} s (la factura del hospital se paga sola)" : null);

            UpdateVitals();
            UpdateTopRight();
            UpdateBanners(dead);
            UpdateCrosshair(dead);
            float progress = -1f;
            view.SetPrompt(dead ? null : Hint(out progress), progress);
        }

        void UpdateVitals()
        {
            var pool = health.Pool;
            float life = pool.Current / pool.Max;
            float since = Time.time - health.LastDamageTime;
            float flash = since < 0.4f ? 0.32f * (1f - since / 0.4f) : 0f;
            // Con poca vida, los bordes laten en rojo.
            float pulse = !health.IsDead && life < 0.3f ? (0.5f + 0.5f * Mathf.Sin(Time.time * 5f)) * (0.3f - life) / 0.3f * 0.35f : 0f;
            view.SetDamage(flash, pulse);

            bool blink = life < 0.3f && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f;
            float stamina = 0f;
            var color = UiKit.Energy;
            if (vitals)
            {
                var st = vitals.Stamina;
                stamina = st.Current / st.Max;
                if (st.Exhausted) color = UiKit.Brick;
                else if (st.BoostLeft > 0f) color = UiKit.Money;
            }
            view.SetVitals(life, Mathf.CeilToInt(pool.Current), blink, pool.Armor / pool.MaxArmor, Mathf.CeilToInt(pool.Armor), stamina, color);

            view.BeginWounds();
            var wounds = health.Wounds;
            if (!health.IsDead)
            {
                if (wounds.Bleeding)
                    view.AddWound(wounds.HeavyBleed > 0f ? "SANGRANDO: VENDA O BOTIQUÍN" : "SANGRANDO UN POCO",
                        Mathf.Repeat(Time.time * 1.5f, 1f) < 0.5f ? UiKit.Brick : UiKit.Snow);
                if (wounds.Limp > 0.05f) view.AddWound(wounds.Limp >= WoundState.NoSprintLimp ? "PIERNA DESTROZADA" : "COJEAS", UiKit.Energy);
                if (wounds.ArmPenalty > 0.05f) view.AddWound("BRAZO HERIDO", UiKit.Energy);
            }
            view.EndWounds();
        }

        void UpdateTopRight()
        {
            var weather = WeatherSystem.Instance;
            view.SetClock(weather ? weather.Describe() : null);
            if (inventory)
            {
                var wpn = inventory.EquippedWeapon;
                bool ammo = wpn != null && wpn.UsesAmmo;
                view.SetWeapon(wpn == null ? "punos" : UiKit.IconFor(wpn), wpn == null ? "PUÑOS" : wpn.Name.ToUpperInvariant(),
                    ammo ? inventory.MagazineAt(inventory.EquippedSlot) : 0, ammo ? wpn.MagazineSize : 0, ammo ? inventory.Items.Count(wpn.AmmoId) : 0,
                    combat && combat.Reloading ? combat.ReloadProgress : -1f);
                view.SetMoney(inventory.Money);
            }

            var wanted = WantedSystem.Instance;
            int level = wanted ? wanted.Level : 0;
            var color = Color.white;
            string phase = null;
            if (level > 0)
            {
                // Viéndote, parpadean en rojo y azul; buscándote sin verte, laten despacio; investigando un aviso, apagadas.
                if (wanted.SeenRecently) color = Mathf.Repeat(Time.time * 3f, 1f) < 0.5f ? UiKit.Brick : UiKit.Badge;
                if (wanted.Phase == PolicePhase.Searching)
                {
                    color.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 2f));
                    phase = "Te han perdido: buscan por la zona";
                }
                else if (wanted.Phase == PolicePhase.Investigating)
                {
                    color.a = 0.6f;
                    phase = "La policía va al aviso: no saben que eres tú";
                }
            }
            view.SetWanted(level, color, phase);
            var population = NpcPopulation.Instance;
            view.SetTerritory(population ? population.TerritoryLabel.ToUpperInvariant() : null, population ? population.TerritoryColor : Color.white);
        }

        void UpdateBanners(bool dead)
        {
            var population = NpcPopulation.Instance;
            view.SetNews(population ? population.Message : null);
            var wanted = WantedSystem.Instance;
            string order = null;
            if (wanted && wanted.OrderActive && !dead)
                order = wanted.OrderIsFrisk
                    ? "POLICÍA: «¡Quieto! Manos donde las vea, es un cacheo» · no te muevas"
                    : "POLICÍA: «¡Quieto! ¡Manos arriba!» · no te muevas para entregarte, corre para huir";
            view.SetOrder(order);
            view.SetMessage(inventory ? inventory.Message : null);
        }

        void UpdateCrosshair(bool dead)
        {
            // En el coche, solo la mira del drive-by.
            bool onFoot = !controller || controller.enabled;
            bool usable = !dead && combat && (onFoot || combat.DriveByAiming);
            bool show = usable && combat.ShowCrosshair && cam;
            view.SetCrosshair(show ? combat.CurrentSpread : -1f, cam ? cam.fieldOfView : 60f, show && combat.DriveByBlocked);
            view.SetHit(show && Time.time - combat.LastHitTime < 0.15f, show && combat.LastHitKilled);
            view.SetReload(usable && combat.Reloading ? combat.ReloadProgress : -1f);
        }

        /// <summary>El aviso de tecla de ahora mismo (null: ninguno) y, si se mantiene una tecla, cuánto lleva (−1: no).</summary>
        string Hint(out float progress)
        {
            progress = -1f;
            // Subiendo o bajando del coche no hay avisos (salvo forzando: la barra, también de camino a la puerta).
            if (entry && entry.Boarding && !entry.Forcing && !entry.Aligning) return null;
            if (controller && !controller.enabled) return null; // en el coche no hay avisos
            if (GameUi.MenuOpen) return null;

            string hint = null;
            if (entry && (entry.Forcing || entry.Aligning))
            {
                hint = entry.Forcing ? "Forzando la cerradura… (mantén F)" : "Yendo a la puerta… (mantén F)";
                progress = entry.ForceProgress;
            }
            else if (entry && Time.time - entry.BlockedAt < 2f) hint = "No hay sitio junto a la puerta del conductor";
            else if (cover && cover.InCover) hint = cover.AtEdge || cover.LowCover ? "Q: salir  ·  Clic dcho: asomarse" : "Q: salir · muévete a la esquina para asomarte";
            else if (climb && climb.Available != ClimbKind.None)
                hint = "Espacio: " + climb.Available switch
                {
                    ClimbKind.Vault => "saltar por encima",
                    ClimbKind.SlideOver => "pasar por encima del coche",
                    ClimbKind.ClimbUp => "subir",
                    _ => "trepar",
                };
            else if (cover && cover.Available) hint = "Q: cubrirse";
            if (hint == null && interactor && interactor.Focused) hint = interactor.Focused.Prompt;
            else if (hint == null && entry && entry.NearbyTraffic)
                hint = "F: sacar al conductor y robar el coche";
            else if (hint == null && entry && entry.Nearby)
                hint = entry.Nearby.TryGetComponent(out VehicleLock carLock) && carLock.Locked ? "Mantén F: forzar la puerta y robar el coche" : "F: subir al coche";
            else if (hint != null && entry && entry.NearbyTraffic && !(cover && cover.InCover))
                hint += "  ·  F: robar el coche";
            else if (hint != null && entry && entry.Nearby && !entry.Forcing && !(cover && cover.InCover))
                hint += "  ·  " + (entry.Nearby.TryGetComponent(out VehicleLock nearLock) && nearLock.Locked ? "Mantén F: forzar la puerta" : "F: subir");
            if (hint == null && movement && movement.Crouching && !(cover && cover.InCover)) hint = "C: levantarse";
            if (movement && Time.time - movement.StandBlockedTime < 1.5f) hint = "No hay sitio para levantarse";
            if (climb && Time.time - climb.NoStaminaTime < 1.5f) hint = "Sin fuerzas para escalar";
            // El arma no cabe (pegado a una pared, en medio de una cobertura alta): no se dispara desde aquí.
            if (combat && combat.WeaponBlocked)
                hint = cover && cover.InCover && !cover.LowCover && !cover.AtEdge ? "Sin sitio para apuntar · muévete a la esquina para asomarte" : "Sin sitio para apuntar: apártate de la pared";
            return hint;
        }
    }
}
