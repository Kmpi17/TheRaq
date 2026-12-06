using UnityEngine;

namespace GTAChiraq
{
    public enum NpcRole { Civilian, Gang, Police }

    /// <summary>Qué se hace en un sitio (<see cref="NpcSpot"/>).</summary>
    public enum NpcActivity
    {
        /// <summary>De pie en grupo, hablando (esquinas, portales, la cancha).</summary>
        Hangout,
        /// <summary>Sentado (bancos, sillas).</summary>
        Sit,
        /// <summary>Vendiendo en la esquina: de pie, vigilando la calle.</summary>
        Sell,
        /// <summary>Recado: entrar y salir de una tienda abierta.</summary>
        Errand,
        /// <summary>Esperando (parada de bus).</summary>
        Wait,
        /// <summary>Recordando en el memorial.</summary>
        Mourn,
        /// <summary>Calentándose alrededor del bidón con fuego.</summary>
        Warm,
    }

    /// <summary>Cómo se aparta un peatón de un coche (<see cref="NpcMath.Evade"/>).</summary>
    public enum EvadeReaction
    {
        None,
        /// <summary>Se aparta andando unos pasos.</summary>
        StepAside,
        /// <summary>Corre hacia un lado.</summary>
        RunAside,
        /// <summary>Se echa atrás (el coche pasa cerca sin darle).</summary>
        BackOff,
        /// <summary>Se tira al suelo (último momento).</summary>
        Dive,
        /// <summary>Se queda helado.</summary>
        Freeze,
    }

    /// <summary>
    /// Números de la vida del barrio (lógica pura, testeable en EditMode): cuánta gente hay según la hora y el tiempo,
    /// cuándo hay incursiones, qué tiendas abren y qué sitio elige cada uno. Las reglas salen de NPCS.md: de día hay
    /// de todo y pocas incursiones; de noche casi no hay civiles, solo abre la tienda de licores y los grupos están
    /// más activos; con lluvia o nieve la gente se refugia (los civiles mucho más que los que venden).
    /// </summary>
    public static class NpcMath
    {
        /// <summary>
        /// Civiles a la vez alrededor del jugador: ~34 de día (antes 22: faltaba gente, 2026-11-21), ~3 de madrugada;
        /// la lluvia y la nieve los vacían.
        /// </summary>
        public static int Civilians(float daylight, float rain, float snow)
            => Mathf.RoundToInt(Mathf.Lerp(3f, 34f, Mathf.Clamp01(daylight)) * (1f - 0.7f * Mathf.Clamp01(rain)) * (1f - 0.6f * Mathf.Clamp01(snow)));

        /// <summary>En coche, el anillo donde sale la gente se adelanta lo que se recorre en 4 s (como mucho 70 m).</summary>
        public static Vector3 SpawnLead(Vector3 velocity) => Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z) * 4f, 70f);

        /// <summary>En coche, puede salir gente a la vista a partir de esta distancia: allí ya la tapa algo la niebla y mide pocos píxeles.</summary>
        public const float FogSpawnDistance = 80f;

        /// <summary>Pandilleros a la vez alrededor del jugador: ~8 de día y ~15 de noche; con mal tiempo, algo menos.</summary>
        public static int GangMembers(float daylight, float rain, float snow)
            => Mathf.RoundToInt(Mathf.Lerp(15f, 8f, Mathf.Clamp01(daylight)) * (1f - 0.3f * Mathf.Clamp01(rain)) * (1f - 0.25f * Mathf.Clamp01(snow)));

        /// <summary>Probabilidad de que un pandillero lleve pistola: la mitad de día, casi todos de noche.</summary>
        public static float ArmedChance(float daylight) => Mathf.Lerp(0.85f, 0.45f, Mathf.Clamp01(daylight));

        /// <summary>
        /// Probabilidad de que un NPC lleve chaleco antibalas: los civiles nunca; los pandilleros armados, el 20 %;
        /// los desarmados, el 5 %; los que vienen a una incursión, el 40 %.
        /// </summary>
        public static float VestChance(NpcRole role, bool armed, bool raider) =>
            role != NpcRole.Gang ? 0f : raider ? 0.4f : armed ? 0.2f : 0.05f;

        /// <summary>Lo que trae el chaleco de un NPC (el máximo): con él aguanta unos cinco tiros de 9 mm en el pecho en vez de dos.</summary>
        public const float VestArmor = 100f;

        /// <summary>
        /// Probabilidad de incursión rival en cada tirada (una por minuto): ~4 % de día (una cada ~25 min) y ~22 % de
        /// noche (una cada ~4–5 min); con lluvia o nieve, algo menos.
        /// </summary>
        public static float RaidChance(float daylight, float rain, float snow)
            => Mathf.Lerp(0.22f, 0.04f, Mathf.Clamp01(daylight)) * (1f - 0.25f * Mathf.Clamp01(Mathf.Max(rain, snow)));

        /// <summary>Segundos mínimos entre una incursión y la siguiente.</summary>
        public const float RaidCooldown = 150f;

        /// <summary>Horario de las tiendas (la de licores, siempre abierta).</summary>
        public const int ShopOpensAt = 8, ShopClosesAt = 21;

        /// <summary>Tiendas: de 8:00 a 21:00; la de licores, siempre.</summary>
        public static bool ShopOpen(float hour, bool liquor) => liquor || OpenBetween(hour, ShopOpensAt, ShopClosesAt);

        /// <summary>Abierto de <paramref name="opens"/> a <paramref name="closes"/> (si cierra antes de abrir, pasa la medianoche: el armero, de 14:00 a 4:00).</summary>
        public static bool OpenBetween(float hour, int opens, int closes)
        {
            hour = Mathf.Repeat(hour, 24f);
            return opens <= closes ? hour >= opens && hour < closes : hour >= opens || hour < closes;
        }

        /// <summary>
        /// Puntuación de un sitio para un NPC (más es mejor; 0 o menos, descartado). Cuenta si el sitio es de su
        /// grupo (los habituales pesan mucho), si está a cubierto cuando llueve o nieva, la distancia, lo lleno que
        /// está y si el sitio sirve a esa hora. <paramref name="noise"/> (0.75–1.25) da algo de azar.
        /// </summary>
        public static float SpotScore(NpcRole role, Faction npcFaction, Faction spotFaction, bool habitual, bool covered, bool open,
            float precipitation, float distance, int occupants, int capacity, float noise = 1f)
        {
            if (!open || occupants >= capacity) return 0f;
            float s = 1f;
            if (role == NpcRole.Gang)
            {
                if (spotFaction == npcFaction) s *= habitual ? 6f : 3f;
                else if (FactionCatalog.Hostile(npcFaction, spotFaction)) return 0f; // no se mete en sitios del enemigo
                else if (spotFaction != Faction.None) s *= 0.6f;                      // de un aliado: poco
            }
            precipitation = Mathf.Clamp01(precipitation);
            if (covered) s *= 1f + 4f * precipitation;
            else s *= 1f - 0.6f * precipitation;
            s *= 1f / (1f + distance / 40f);
            s *= 1f - 0.5f * occupants / Mathf.Max(1f, capacity);
            return s * noise;
        }

        /// <summary>
        /// Sospecha de un pandillero enemigo que ve al jugador en su territorio: cuánto sube por segundo según la
        /// distancia (más cerca, antes) y la hora (de noche, más). A 1 se queda mirando; a <see cref="ConfrontAt"/> se
        /// le acerca y le encara; a <see cref="AttackAt"/> saca el arma.
        /// </summary>
        public static float SuspicionRate(float distance, float daylight)
            => Mathf.Clamp01(1f - distance / 32f) * Mathf.Lerp(1.3f, 0.7f, Mathf.Clamp01(daylight)) + 0.12f;

        public const float StareAt = 1f, ConfrontAt = 2.5f, AttackAt = 4f;

        /// <summary>Distancia a la que un pandillero reconoce al jugador: 22 m de día, 30 m de noche (con farolas).</summary>
        public static float SightRange(float daylight) => Mathf.Lerp(30f, 22f, Mathf.Clamp01(daylight));

        /// <summary>
        /// Dispersión de los disparos de un NPC (grados), ajustada a los aciertos de los tiroteos reales (2026-11-22, ver
        /// docs/npcs/combate.md): con pericia media y parado, ~35 % de balas en el cuerpo a 5 m, ~22 % a 10 m y ~10 % a
        /// 20 m (la policía de Nueva York acierta un 18 % cuando le disparan y algo más del 30 % a menos de 7 m). El ángulo
        /// es grande de cerca (se dispara deprisa y sin apuntar) y se cierra poco de lejos. Moviéndose, ×1.6; la pericia
        /// va de ×1.35 (malo) a ×0.75 (bueno). La supresión, las heridas y el arma lo empeoran aparte (NpcBrain.Shoot).
        /// </summary>
        public static float ShotSpread(float distance, bool moving, float skill)
            => (2.6f + 24f / (Mathf.Max(0f, distance) + 0.5f)) * (moving ? 1.6f : 1f) * Mathf.Lerp(1.35f, 0.75f, Mathf.Clamp01(skill));

        /// <summary>
        /// El arma de un pandillero armado (<paramref name="roll"/> en 0–1). Casi todo pistolas: 9 mm el 42 % (28 % en
        /// incursión), cargador largo el 10 %, revólver el 8 %; automáticas: la pistola automática el 12 % (20 % en
        /// incursión), el subfusil de bolsillo y el barato el 6 % cada uno; escopeta recortada el 7 %, subfusil el 5 % y la
        /// AK corta el 4 % (10 % en incursión).
        /// </summary>
        public static string RollWeapon(float roll, bool raider) => RollWeaponStack(roll, raider).Id;

        /// <summary>
        /// Enemigos que llevan piezas en el arma (2026-12-06): uno de cada tres de las trap houses, los pisos trap y las
        /// misiones, con 1 o 2 piezas al azar de las que acepta su arma y sin acabado. Los de la calle, ninguna.
        /// </summary>
        public const float EnemyPartsChance = 1f / 3f;

        /// <summary>El arma con 1–2 piezas al azar (las que acepta), o igual que estaba (2 de cada 3). Mismo <paramref name="rng"/>, mismo resultado.</summary>
        public static ItemStack WithEnemyParts(ItemStack weapon, System.Random rng)
        {
            var def = weapon.Def;
            if (def == null || def.Kind != ItemKind.Weapon || def.PartSlots.Length == 0) return weapon;
            if (rng.NextDouble() >= EnemyPartsChance) return weapon;
            var free = new System.Collections.Generic.List<WeaponSlot>();
            foreach (var slot in def.PartSlots)
                if (weapon.Mod(slot) == null) free.Add(slot);
            int count = System.Math.Min(free.Count, 1 + rng.Next(2));
            for (int i = 0; i < count; i++)
            {
                int k = rng.Next(free.Count);
                weapon = weapon.WithMod(free[k], WeaponParts.PartFor(free[k]));
                free.RemoveAt(k);
            }
            return weapon;
        }

        /// <summary>Como <see cref="RollWeapon"/>, con las piezas que trae el arma (el cargador largo de la pistola).</summary>
        public static ItemStack RollWeaponStack(float roll, bool raider)
        {
            var table = raider ? RaidWeapons : StreetWeapons;
            float acc = 0f;
            string picked = table[^1].id;
            foreach (var (id, share) in table)
            {
                acc += share;
                if (roll < acc)
                {
                    picked = id;
                    break;
                }
            }
            var stack = new ItemStack { Id = picked == LongMagPistol ? ItemCatalog.Pistol : picked, Count = 1 };
            return picked == LongMagPistol ? stack.WithMod(WeaponSlot.Magazine, ItemCatalog.PartLongMag) : stack;
        }

        /// <summary>
        /// Arma blanca de un pandillero sin pistola (2026-11-28): bate, navaja, botella o nada. <paramref name="roll"/> en 0–1.
        /// </summary>
        public static string RollMelee(float roll) => roll < 0.18f ? ItemCatalog.Bat : roll < 0.42f ? ItemCatalog.Knife : roll < 0.62f ? ItemCatalog.Bottle : null;

        /// <summary>Lo que hace de daño un NPC con un arma blanca: la mitad que el jugador (pegan más flojo y más a menudo).</summary>
        public const float NpcMeleeFactor = 0.5f;
        /// <summary>Distancia (m) a la que un NPC con una botella puede tirarla.</summary>
        public const float BottleThrowMin = 4.5f, BottleThrowMax = 14f;

        /// <summary>La pistola 9 mm con el cargador largo (antes, la «pistola con cargador largo»).</summary>
        const string LongMagPistol = "pistola+cargador_largo";

        static readonly (string id, float share)[] StreetWeapons =
        {
            (ItemCatalog.Pistol, 0.42f), (LongMagPistol, 0.10f), (ItemCatalog.Revolver, 0.08f),
            (ItemCatalog.AutoPistol, 0.12f), (ItemCatalog.MachinePistol, 0.06f), (ItemCatalog.CheapSmg, 0.06f),
            (ItemCatalog.Shotgun, 0.07f), (ItemCatalog.Smg, 0.05f), (ItemCatalog.AkPistol, 0.04f),
        };

        static readonly (string id, float share)[] RaidWeapons =
        {
            (ItemCatalog.Pistol, 0.28f), (LongMagPistol, 0.10f), (ItemCatalog.Revolver, 0.08f),
            (ItemCatalog.AutoPistol, 0.20f), (ItemCatalog.MachinePistol, 0.06f), (ItemCatalog.CheapSmg, 0.06f),
            (ItemCatalog.Shotgun, 0.07f), (ItemCatalog.Smg, 0.05f), (ItemCatalog.AkPistol, 0.10f),
        };

        /// <summary>Ánimo al empezar: pandilleros de 0.45 a 0.85 según su pericia (+0.1 en incursión), policía 0.9, civiles 0.2.</summary>
        public static float StartMorale(NpcRole role, float skill, bool raider) => role switch
        {
            NpcRole.Police => 0.9f,
            NpcRole.Gang => Mathf.Clamp01(Mathf.Lerp(0.45f, 0.85f, Mathf.Clamp01(skill)) + (raider ? 0.1f : 0f)),
            _ => 0.2f,
        };

        /// <summary>Por debajo de este ánimo deja de pelear (huye o se rinde). La policía aguanta casi hasta el final.</summary>
        public static float FleeMorale(NpcRole role) => role == NpcRole.Police ? 0.06f : 0.25f;

        /// <summary>
        /// Áreas de la malla de navegación (2026-11-28): la calzada cuesta <see cref="RoadCost"/> veces más que la acera,
        /// así que los peatones cruzan por los pasos de cebra (área normal) si los tienen cerca. Los costes se ponen al
        /// empezar (<see cref="NpcPopulation"/>).
        /// </summary>
        public const int RoadArea = 3, CrosswalkArea = 4;

        /// <summary>Esperar al semáforo (2026-11-29): a cuánto miran el semáforo y cuánto esperan como mucho.</summary>
        public const float CrossingLightRange = 22f, CrossingMaxWait = 40f;

        /// <summary>
        /// Qué muñequito mira quien anda en <paramref name="walk"/>: el de los peatones que cruzan en paralelo a los coches
        /// que van a lo largo de X si anda más en X que en Z.
        /// </summary>
        public static bool CrossesAlongX(Vector3 walk) => Mathf.Abs(walk.x) >= Mathf.Abs(walk.z);
        public const float RoadCost = 5f;

        /// <summary>Segundos entre dos llamadas de refuerzos de la misma banda.</summary>
        public const float BackupCooldown = 90f;

        /// <summary>Segundos entre dos coches de banda que salen a perseguir al jugador.</summary>
        public const float GangCarCooldown = 120f;

        // ---------- Coches: atropellos y esquivar (2026-11-28) ----------

        /// <summary>Por debajo de esta velocidad (m/s) el coche solo le empuja: choca como con una pared.</summary>
        public const float RunOverMinSpeed = 2f;

        /// <summary>
        /// Daño de un atropello según la velocidad del coche (m/s), sin chaleco: despacio (10 km/h) un golpe que solo le
        /// tira; a 30 km/h (8 m/s) unos 35; a 50 km/h (14 m/s) casi siempre mata; a 70 km/h, seguro.
        /// </summary>
        public static float RunOverDamage(float speed)
        {
            float s = Mathf.Max(0f, speed - RunOverMinSpeed);
            return s * s * 0.62f + s * 2f;
        }

        /// <summary>
        /// Cómo sale despedido: casi a la velocidad del coche y un poco hacia arriba (más cuanto más rápido), apartado
        /// hacia el lado en el que estaba (<paramref name="side"/>, −1 izquierda, 1 derecha del coche).
        /// </summary>
        public static Vector3 KnockVelocity(Vector3 carVelocity, Vector3 carRight, float side)
        {
            var flat = new Vector3(carVelocity.x, 0f, carVelocity.z);
            float speed = flat.magnitude;
            var v = flat * 0.8f + carRight * (side * Mathf.Min(3f, speed * 0.15f));
            v.y = Mathf.Lerp(1.2f, 5.5f, Mathf.Clamp01((speed - RunOverMinSpeed) / 18f));
            return v;
        }

        /// <summary>Segundos tirado en el suelo tras un atropello antes de levantarse (más cuanto peor ha quedado).</summary>
        public static float KnockLieSeconds(float healthLeft01) => Mathf.Lerp(5f, 1.8f, Mathf.Clamp01(healthLeft01));

        /// <summary>
        /// ¿Le va a atropellar ese coche? Mira si en menos de <paramref name="horizon"/> segundos pasa a menos de
        /// <paramref name="width"/> m de él. Devuelve el tiempo que falta (o infinito) y hacia dónde apartarse.
        /// </summary>
        public static float TimeToImpact(Vector3 npc, Vector3 car, Vector3 carVelocity, float width, float horizon, out Vector3 away)
        {
            away = Vector3.zero;
            var v = new Vector3(carVelocity.x, 0f, carVelocity.z);
            float v2 = v.sqrMagnitude;
            if (v2 < 25f) return float.PositiveInfinity; // a menos de 18 km/h no se tira nadie
            var rel = new Vector3(npc.x - car.x, 0f, npc.z - car.z);
            float t = Vector3.Dot(rel, v) / v2;
            if (t <= 0f || t > horizon) return float.PositiveInfinity;
            var closest = rel - v * t;
            if (closest.magnitude > width) return float.PositiveInfinity;
            away = closest.sqrMagnitude > 0.01f ? closest.normalized : Vector3.Cross(Vector3.up, v).normalized;
            return t;
        }

        /// <summary>
        /// Cómo viene un coche respecto a un peatón (en el plano): segundos hasta el punto de paso más cercano
        /// (<paramref name="time"/>, infinito si se aleja o va despacio), a qué distancia de él pasará el centro del coche
        /// (<paramref name="miss"/>) y hacia dónde apartarse (<paramref name="away"/>, lejos de la línea del coche).
        /// </summary>
        public static void CarApproach(Vector3 npc, Vector3 car, Vector3 carVelocity, out float time, out float miss, out Vector3 away)
        {
            time = float.PositiveInfinity;
            miss = float.PositiveInfinity;
            away = Vector3.zero;
            var v = new Vector3(carVelocity.x, 0f, carVelocity.z);
            float v2 = v.sqrMagnitude;
            if (v2 < EvadeMinSpeed * EvadeMinSpeed) return;
            var rel = new Vector3(npc.x - car.x, 0f, npc.z - car.z);
            float t = Vector3.Dot(rel, v) / v2;
            if (t <= 0f) return;
            var closest = rel - v * t;
            time = t;
            miss = closest.magnitude;
            away = closest.sqrMagnitude > 0.01f ? closest.normalized : Vector3.Cross(Vector3.up, v).normalized;
        }

        /// <summary>Por debajo de esta velocidad (m/s) nadie se aparta de un coche.</summary>
        public const float EvadeMinSpeed = 4f;
        /// <summary>A más de esta distancia real (m) nadie reacciona, vaya el coche como vaya (2026-12-02: se tiraban lejos).</summary>
        public const float EvadeMaxDistance = 28f;
        /// <summary>Segundos hasta el paso del coche a partir de los cuales se empieza a reaccionar.</summary>
        public const float EvadeHorizon = 2.2f;
        /// <summary>Si el centro del coche pasa a menos de esto (m) del peatón, le da (medio coche y medio cuerpo, con margen).</summary>
        public const float HitWidth = 1.45f;
        /// <summary>Si pasa a menos de esto (m) pero sin darle, el peatón se echa atrás.</summary>
        public const float CloseCallWidth = 2.6f;

        /// <summary>
        /// Qué hace un peatón con un coche que viene (petición del usuario, 2026-12-02: «solo deberían reaccionar cuando
        /// exista un riesgo real de colisión … diferentes reacciones»). <paramref name="time"/> y <paramref name="miss"/>
        /// de <see cref="CarApproach"/>; <paramref name="distance"/>, la real; <paramref name="reaction"/>, lo que tarda en
        /// reaccionar este peatón (s); <paramref name="composure"/> 0–1 (reflejos y sangre fría).
        /// <list type="bullet">
        /// <item>Lejos (más de <see cref="EvadeMaxDistance"/> m o más de <see cref="EvadeHorizon"/> s) o pasando de largo: nada.</item>
        /// <item>Pasará cerca sin darle: se echa atrás si ya está encima.</item>
        /// <item>Le va a dar con tiempo: se aparta andando (coche lento) o corriendo.</item>
        /// <item>Encima (menos de 0.75 s): se tira (si tiene reflejos) o se queda helado.</item>
        /// </list>
        /// </summary>
        public static EvadeReaction Evade(float time, float miss, float distance, float carSpeed, float reaction, float composure, float roll01)
        {
            if (float.IsInfinity(time) || distance > EvadeMaxDistance || miss > CloseCallWidth) return EvadeReaction.None;
            float t = time - Mathf.Max(0f, reaction); // lo que le queda cuando por fin reacciona
            if (time > EvadeHorizon || t < 0.2f) return EvadeReaction.None; // aún lejos, o ya no da tiempo
            if (miss > HitWidth) return t < 1.1f ? EvadeReaction.BackOff : EvadeReaction.None;
            if (t <= 0.75f)
                return roll01 < Mathf.Lerp(0.45f, 0.9f, Mathf.Clamp01(composure)) ? EvadeReaction.Dive : EvadeReaction.Freeze;
            if (t <= 1.4f || carSpeed >= 9f) return EvadeReaction.RunAside;
            return EvadeReaction.StepAside;
        }

        /// <summary>Probabilidad de verlo venir y tirarse a tiempo: más con buena vista (de día) y reflejos.</summary>
        public static float DodgeChance(float skill, float daylight, bool distracted) =>
            Mathf.Clamp01((0.55f + 0.3f * skill) * Mathf.Lerp(0.8f, 1f, daylight) * (distracted ? 0.6f : 1f));
    }
}
