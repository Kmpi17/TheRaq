using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// HUD provisional (OnGUI): barras de vida, chaleco y energía; arma, balas y dinero; mira con la dispersión real y
    /// marca de impacto; avisos de escalar y cubrirse; destello rojo al recibir daño y pantalla de hospitalizado.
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
        Camera cam;
        GUIStyle label, big, center;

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

        static void Fill(Rect r, Color c) => UiTheme.Fill(r, c);

        static void Bar(Rect r, float fraction, Color c) => UiTheme.Bar(r, fraction, c);

        void OnGUI()
        {
            if (!health) return;
            // Con el mapa grande o la pausa abiertos, el HUD no se dibuja (se veía por debajo).
            if (PauseMenu.Instance && PauseMenu.Instance.IsOpen) return;
            if (minimap || TryGetComponent(out minimap)) { if (minimap.FullMapOpen) return; }
            UiTheme.Use();
            // Todo el HUD en unidades de 1080 p: se ve igual de grande en cualquier resolución.
            var oldMatrix = GUI.matrix;
            float k = UiTheme.GameHudScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            try { Draw(); }
            finally { GUI.matrix = oldMatrix; }
        }

        Minimap minimap;

        void Draw()
        {
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = false };
            center ??= new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            big ??= new GUIStyle(center) { fontSize = 46 };
            if (!cam) cam = Camera.main;
            float sw = UiTheme.ScreenW, sh = UiTheme.ScreenH;

            // Daño recibido: destello rojo que se apaga, más fuerte en los bordes.
            float since = Time.time - health.LastDamageTime;
            if (since < 0.4f)
            {
                float a = 0.32f * (1f - since / 0.4f);
                Fill(new Rect(0, 0, sw, sh), new Color(0.8f, 0f, 0f, a * 0.5f));
                float e = sh * 0.08f;
                Fill(new Rect(0, 0, sw, e), new Color(0.6f, 0f, 0f, a));
                Fill(new Rect(0, sh - e, sw, e), new Color(0.6f, 0f, 0f, a));
            }
            // Con poca vida, los bordes laten en rojo.
            float life = health.Pool.Current / health.Pool.Max;
            if (!health.IsDead && life < 0.3f)
            {
                float pulse = (0.5f + 0.5f * Mathf.Sin(Time.time * 5f)) * (0.3f - life) / 0.3f * 0.35f;
                float e = sh * 0.06f;
                Fill(new Rect(0, 0, e, sh), new Color(0.6f, 0f, 0f, pulse));
                Fill(new Rect(sw - e, 0, e, sh), new Color(0.6f, 0f, 0f, pulse));
            }

            DrawVitals(sh);
            DrawTopRight(sw);

            // Avisos del juego, arriba en el centro: los de los NPC en ámbar, los de la policía en azul.
            var population = NpcPopulation.Instance;
            if (population && population.Message != null) UiTheme.Banner(sh * 0.14f, population.Message, new Color(1f, 0.78f, 0.38f));
            var wanted = WantedSystem.Instance;
            if (wanted && wanted.OrderActive && !(vitals && vitals.Dead))
                UiTheme.Banner(sh * 0.21f,
                    wanted.OrderIsFrisk ? "POLICÍA: «¡Quieto! Manos donde las vea, es un cacheo» · no te muevas" : "POLICÍA: «¡Quieto! ¡Manos arriba!» · no te muevas para entregarte, corre para huir",
                    new Color(0.5f, 0.68f, 1f));
            if (inventory && !inventory.IsOpen && inventory.Message != null) UiTheme.Banner(sh * 0.7f, inventory.Message, UiTheme.TextColor);

            if (vitals && vitals.Dead)
            {
                Fill(new Rect(0, 0, sw, sh), new Color(0.12f, 0f, 0f, 0.45f));
                Fill(new Rect(0, sh / 2 - 70, sw, 120), new Color(0f, 0f, 0f, 0.6f));
                Fill(new Rect(0, sh / 2 - 70, sw, 3), UiTheme.Danger);
                UiTheme.Outlined(new Rect(0, sh / 2 - 60, sw, 70), "HOSPITALIZADO", big, UiTheme.Danger, 2f);
                float left = Mathf.Max(0f, vitals.RespawnSeconds - (Time.time - vitals.DeathTime));
                UiTheme.Outlined(new Rect(0, sh / 2 + 10, sw, 30), $"Sales en {left:0} s (la factura del hospital se paga sola)", center, UiTheme.TextColor);
                return;
            }
            if (controller && !controller.enabled && !(combat && combat.DriveByAiming)) return; // en el coche, solo la mira del drive-by

            // Mira: el hueco muestra la dispersión real del arma.
            if (combat && combat.ShowCrosshair && cam)
            {
                float px = sh / 2f * Mathf.Tan(combat.CurrentSpread * Mathf.Deg2Rad) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float gap = 4f + px, len = 9f;
                var c = combat.DriveByBlocked ? new Color(1f, 0.3f, 0.3f, 0.7f) : new Color(1f, 1f, 1f, 0.92f);
                if (combat.DriveByBlocked) UiTheme.Outlined(new Rect(0, sh / 2f + 24f, sw, 24), "Por el parabrisas no: apunta a un lado", center, c);
                float cx = sw / 2f, cy = sh / 2f;
                var o = new Color(0f, 0f, 0f, 0.55f * c.a);
                Fill(new Rect(cx - gap - len - 1, cy - 2, len + 2, 4), o);
                Fill(new Rect(cx + gap - 1, cy - 2, len + 2, 4), o);
                Fill(new Rect(cx - 2, cy - gap - len - 1, 4, len + 2), o);
                Fill(new Rect(cx - 2, cy + gap - 1, 4, len + 2), o);
                Fill(new Rect(cx - gap - len, cy - 1, len, 2), c);
                Fill(new Rect(cx + gap, cy - 1, len, 2), c);
                Fill(new Rect(cx - 1, cy - gap - len, 2, len), c);
                Fill(new Rect(cx - 1, cy + gap, 2, len), c);
                Fill(new Rect(cx - 1, cy - 1, 2, 2), c); // punto
                if (Time.time - combat.LastHitTime < 0.15f)
                    UiTheme.Outlined(new Rect(cx - 20, cy - 20, 40, 40), "×", new GUIStyle(big) { fontSize = 30 }, combat.LastHitKilled ? new Color(1f, 0.2f, 0.2f) : Color.white);
            }
            if (combat && combat.Reloading) Bar(new Rect(sw / 2 - 40, sh / 2 + 30, 80, 6), combat.ReloadProgress, Color.white);
            // Subiendo o bajando del coche no hay avisos (salvo forzando: la barra, también de camino a la puerta).
            if (entry && entry.Boarding && !entry.Forcing && !entry.Aligning) return;
            if (controller && !controller.enabled) return; // en el coche no hay avisos

            // Avisos.
            string hint = null;
            if (entry && (entry.Forcing || entry.Aligning))
            {
                hint = entry.Forcing ? "Forzando la cerradura… (mantén F)" : "Yendo a la puerta… (mantén F)";
                Bar(new Rect(sw / 2 - 110, sh - 140, 220, 6), entry.ForceProgress, UiTheme.Accent);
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
            else if (hint == null && entry && entry.Nearby)
                hint = entry.Nearby.TryGetComponent(out VehicleLock carLock) && carLock.Locked ? "Mantén F: forzar la puerta y robar el coche" : "F: subir al coche";
            else if (hint != null && entry && entry.Nearby && !entry.Forcing && !(cover && cover.InCover))
                hint += "  ·  " + (entry.Nearby.TryGetComponent(out VehicleLock nearLock) && nearLock.Locked ? "Mantén F: forzar la puerta" : "F: subir");
            if (hint == null && movement && movement.Crouching && !(cover && cover.InCover)) hint = "C: levantarse";
            if (movement && Time.time - movement.StandBlockedTime < 1.5f) hint = "No hay sitio para levantarse";
            if (climb && Time.time - climb.NoStaminaTime < 1.5f) hint = "Sin fuerzas para escalar";
            // El arma no cabe (pegado a una pared, en medio de una cobertura alta): no se dispara desde aquí.
            if (combat && combat.WeaponBlocked)
                hint = cover && cover.InCover && !cover.LowCover && !cover.AtEdge ? "Sin sitio para apuntar · muévete a la esquina para asomarte" : "Sin sitio para apuntar: apártate de la pared";
            if (hint != null) UiTheme.PromptLine(new Vector2(sw / 2f, sh - 170f), hint);
        }

        // ---------- Piezas del HUD ----------

        GUIStyle barNumber, smallCaps;

        /// <summary>
        /// Abajo a la izquierda: chaleco (fino, azul), vida (gruesa, con el número) y energía (fina), en una tarjeta con la
        /// franja de acento; las heridas, como etiquetas encima.
        /// </summary>
        void DrawVitals(float sh)
        {
            barNumber ??= new GUIStyle(label) { fontSize = 13, alignment = TextAnchor.MiddleRight };
            smallCaps ??= new GUIStyle(label) { fontSize = 11, alignment = TextAnchor.MiddleLeft };
            var pool = health.Pool;
            bool armor = pool.Armor > 0f;
            float w = 300f, pad = 14f, h = pad * 2f + 18f + 10f + (armor ? 14f : 0f);
            var card = new Rect(28f, sh - h - 28f, w, h);
            Fill(card, new Color(0.02f, 0.02f, 0.025f, 0.6f));
            float life = pool.Current / pool.Max;
            bool low = life < 0.3f && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f;
            Fill(new Rect(card.x, card.y, 4f, card.height), low ? UiTheme.Danger : UiTheme.Accent);
            float x = card.x + pad + 4f, bw = w - pad * 2f - 4f, y = card.y + pad;
            if (armor)
            {
                Bar(new Rect(x, y, bw, 6f), pool.Armor / pool.MaxArmor, UiTheme.Armor);
                y += 14f;
            }
            var lifeColor = life < 0.3f ? new Color(1f, 0.15f, 0.12f) : UiTheme.Danger;
            Bar(new Rect(x, y, bw, 18f), life, lifeColor);
            UiTheme.Outlined(new Rect(x + 6f, y, 60f, 18f), "VIDA", smallCaps, new Color(1f, 1f, 1f, 0.85f), 1f);
            UiTheme.Outlined(new Rect(x, y, bw - 6f, 18f), Mathf.CeilToInt(pool.Current).ToString(), barNumber, Color.white, 1f);
            y += 28f;
            if (vitals)
            {
                var st = vitals.Stamina;
                var col = st.Exhausted ? new Color(0.9f, 0.45f, 0.1f) : st.BoostLeft > 0f ? new Color(0.4f, 1f, 0.5f) : UiTheme.Stamina;
                Bar(new Rect(x, y - 4f, bw, 5f), st.Current / st.Max, col);
            }

            // Heridas, encima de la tarjeta: sangrando (parpadea), cojeando, brazo herido.
            var wounds = health.Wounds;
            if (!health.IsDead && (wounds.Bleeding || wounds.Limp > 0.05f || wounds.ArmPenalty > 0.05f))
            {
                float cx = card.x, cy = card.y - 30f;
                bool pulse = Mathf.Repeat(Time.time * 1.5f, 1f) < 0.5f;
                if (wounds.Bleeding)
                    cx += 6f + UiTheme.Chip(new Vector2(cx, cy), wounds.HeavyBleed > 0f ? "SANGRANDO · venda o botiquín" : "SANGRANDO UN POCO",
                        pulse ? new Color(1f, 0.25f, 0.25f) : new Color(0.85f, 0.2f, 0.2f));
                if (wounds.Limp > 0.05f)
                    cx += 6f + UiTheme.Chip(new Vector2(cx, cy), wounds.Limp >= WoundState.NoSprintLimp ? "PIERNA DESTROZADA" : "COJEAS", new Color(1f, 0.6f, 0.3f));
                if (wounds.ArmPenalty > 0.05f)
                    UiTheme.Chip(new Vector2(cx, cy), "BRAZO HERIDO", new Color(1f, 0.6f, 0.3f));
            }
        }

        GUIStyle ammoStyle, reserveStyle, moneyStyle, rightSmall, weaponName;

        /// <summary>
        /// Arriba a la derecha, de arriba abajo: hora y tiempo; tarjeta del arma (nombre y balas grandes); dinero; búsqueda
        /// (cuatro rombos grandes); y el barrio como etiqueta de su color.
        /// </summary>
        void DrawTopRight(float sw)
        {
            ammoStyle ??= new GUIStyle(label) { fontSize = 34, alignment = TextAnchor.MiddleRight };
            reserveStyle ??= new GUIStyle(label) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
            moneyStyle ??= new GUIStyle(label) { fontSize = 30, alignment = TextAnchor.UpperRight };
            rightSmall ??= new GUIStyle(label) { fontSize = 14, alignment = TextAnchor.UpperRight };
            weaponName ??= new GUIStyle(label) { fontSize = 12, alignment = TextAnchor.UpperLeft, normal = { textColor = UiTheme.Accent } };
            float right = sw - 28f, y = 22f;

            var weather = WeatherSystem.Instance;
            if (weather)
            {
                UiTheme.Outlined(new Rect(right - 300f, y, 300f, 20f), weather.Describe(), rightSmall, new Color(0.88f, 0.9f, 0.96f), 1f);
                y += 26f;
            }
            if (inventory)
            {
                var wpn = inventory.EquippedWeapon;
                bool ammo = wpn != null && wpn.UsesAmmo;
                float cw = 230f, ch = ammo ? 64f : 36f;
                var card = new Rect(right - cw, y, cw, ch);
                Fill(card, new Color(0.02f, 0.02f, 0.025f, 0.6f));
                Fill(new Rect(card.xMax - 4f, card.y, 4f, ch), UiTheme.Accent);
                UiTheme.Outlined(new Rect(card.x + 12f, card.y + 8f, cw - 24f, 18f), wpn == null ? "PUÑOS" : wpn.Name.ToUpperInvariant(), weaponName, UiTheme.Accent, 1f);
                if (ammo)
                {
                    int mag = inventory.Magazine(wpn.Id);
                    var magColor = mag == 0 ? UiTheme.Danger : mag <= wpn.MagazineSize / 4 ? new Color(1f, 0.75f, 0.35f) : Color.white;
                    UiTheme.Outlined(new Rect(card.x, card.y + 22f, cw - 78f, 38f), mag.ToString(), ammoStyle, magColor);
                    UiTheme.Outlined(new Rect(card.xMax - 74f, card.y + 30f, 64f, 26f), $"/ {inventory.Items.Count(wpn.AmmoId)}", reserveStyle, UiTheme.Dim, 1f);
                    if (combat && combat.Reloading) Bar(new Rect(card.x + 12f, card.yMax - 6f, cw - 28f, 3f), combat.ReloadProgress, UiTheme.Accent);
                }
                y += ch + 8f;
                UiTheme.Outlined(new Rect(right - 300f, y, 300f, 36f), $"${inventory.Money:N0}".Replace(',', '.'), moneyStyle, UiTheme.Money, 2f);
                y += 40f;
            }

            // Búsqueda de la policía: 4 rombos grandes; parpadean en rojo y azul si te están viendo.
            var wanted = WantedSystem.Instance;
            if (wanted && wanted.Level > 0)
            {
                bool flash = wanted.SeenRecently && Mathf.Repeat(Time.time * 3f, 1f) < 0.5f;
                var starColor = wanted.SeenRecently ? (flash ? new Color(1f, 0.3f, 0.3f) : new Color(0.45f, 0.6f, 1f)) : Color.white;
                // Buscándote sin verte, los rombos laten despacio; investigando un aviso, más apagados.
                if (wanted.Phase == PolicePhase.Searching) starColor.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 2f));
                else if (wanted.Phase == PolicePhase.Investigating) starColor.a = 0.6f;
                for (int i = 0; i < PoliceMath.MaxLevel; i++)
                {
                    var r = new Rect(right - 22f - (PoliceMath.MaxLevel - 1 - i) * 32f, y + 6f, 20f, 20f);
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(45f, r.center);
                    Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0f, 0f, 0f, 0.75f));
                    if (i < wanted.Level) Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), starColor);
                    else Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), new Color(1f, 1f, 1f, 0.12f));
                    GUI.matrix = m;
                }
                y += 36f;
                // Lo que hace la policía (WantedSystem.Phase): investigando el aviso, persiguiéndote o buscándote.
                string phaseText = wanted.Phase switch
                {
                    PolicePhase.Investigating => "La policía va al aviso: no saben que eres tú",
                    PolicePhase.Searching => "Te han perdido: buscan por la zona",
                    _ => null,
                };
                if (phaseText != null)
                {
                    UiTheme.Outlined(new Rect(right - 360f, y, 360f, 20f), phaseText, rightSmall, new Color(0.85f, 0.88f, 1f), 1f);
                    y += 24f;
                }
            }

            var population = NpcPopulation.Instance;
            if (population) UiTheme.Chip(new Vector2(right, y + 2f), population.TerritoryLabel.ToUpperInvariant(), population.TerritoryColor, alignRight: true);
        }
    }
}
