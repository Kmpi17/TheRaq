using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Cómo pelea un NPC armado (rehecho el 2026-11-22 a partir de cómo son los tiroteos callejeros de verdad; ver
    /// <c>docs/npcs/combate.md</c>):
    /// <list type="bullet">
    /// <item><b>Arma</b> (<see cref="WeaponId"/>): pistola casi siempre; a veces la automática, el subfusil o la
    /// escopeta (<see cref="NpcMath.RollWeapon"/>). Las automáticas tiran ráfagas largas que se abren; la escopeta busca
    /// la distancia corta.</item>
    /// <item><b>Cobertura</b>: busca un sitio cerca que le tape agachado del blanco y desde el que se pueda asomar de pie
    /// (coches, esquinas, muros), corre allí y alterna esconderse (recarga ahí) y asomarse a disparar. Muy presionado,
    /// a veces dispara a ciegas sin asomarse. Sin cobertura, no se queda plantado: se mueve de lado mientras dispara.</item>
    /// <item><b>Supresión</b> (<see cref="Suppression"/>): las balas que le pasan cerca (<see cref="NpcAlerts.NearMisses"/>)
    /// y las que le dan le hacen fallar más, asomarse menos y buscar cobertura.</item>
    /// <item><b>Moral</b> (<see cref="Morale"/>): baja al recibir, con las balas cerca y al ver caer a uno de los suyos;
    /// sube algo si cae el enemigo. Sin moral, huye; herido y encañonado de cerca por el jugador, se rinde (manos arriba).
    /// La policía casi nunca huye y nunca se rinde.</item>
    /// <item><b>Derribado</b> (<see cref="State.Downed"/>): con la pierna destrozada o muy herido en el tronco cae al suelo;
    /// desde ahí, si tiene arma y ánimo, dispara sentado; si no, se arrastra lejos del peligro. Sigue sangrando.</item>
    /// <item><b>Incursión</b>: los de una incursión pegan y se van (12–20 s de tiroteo como mucho).</item>
    /// </list>
    /// </summary>
    public sealed partial class NpcBrain
    {
        // ---------- Arma ----------

        /// <summary>El arma que lleva (null sin arma).</summary>
        public string WeaponId { get; private set; }
        /// <summary>Piezas del arma (<see cref="ItemStack.Mods"/>; null: de serie). Se quedan en ella si cae en tus manos.</summary>
        public string WeaponMods { get; private set; }
        /// <summary>Arma blanca (bate, navaja, botella), solo de los pandilleros sin pistola; null si pega con los puños.</summary>
        public string MeleeId { get; private set; }
        ItemDef MeleeDef => MeleeId != null ? ItemCatalog.Get(MeleeId) : null;
        float nextBottleThrow;
        ItemDef WeaponDef
        {
            get
            {
                string key = (WeaponId ?? ItemCatalog.Pistol) + "|" + WeaponMods;
                if (key == weaponDefKey) return weaponDefCache;
                weaponDefKey = key;
                weaponDefCache = WeaponParts.Effective(new ItemStack { Id = WeaponId ?? ItemCatalog.Pistol, Count = 1, Mods = WeaponMods });
                return weaponDefCache;
            }
        }

        ItemDef weaponDefCache;
        string weaponDefKey;

        /// <summary>El arma que lleva como casilla de inventario (con sus piezas), para el botín y el desarme.</summary>
        public ItemStack WeaponStack => WeaponId == null ? default : new ItemStack { Id = WeaponId, Count = 1, Mods = WeaponMods };
        int MagazineSize => Mathf.Max(1, WeaponDef?.MagazineSize ?? magazine);
        int burstLength;

        // ---------- Moral, supresión, respingo ----------

        public float Morale { get; private set; } = 0.6f;
        public float Suppression { get; private set; }
        float suppressCheck, casualtyCheck, flinchUntil, raidFightSeconds, engageSince;

        // ---------- Cobertura ----------

        /// <summary>Agachado tras una cobertura (el animador lo agacha; la cápsula se baja).</summary>
        public bool Crouched { get; private set; }
        public bool IsDowned => Current == State.Downed;
        public bool Surrendering => Current == State.Surrender;
        /// <summary>Derribado y moviéndose: se arrastra.</summary>
        public bool Crawling => Current == State.Downed && agent.enabled && agent.velocity.sqrMagnitude > 0.01f;
        bool hasCover, atCover, peeking, blindFire;
        Vector3 coverPoint;
        float coverPhaseUntil, nextCoverSearch, strafeUntil, nextCrawl;
        int strafeSign = 1;
        static readonly List<(NpcBrain who, Vector3 point)> claimedCover = new();

        CapsuleCollider bodyCollider;
        float bodyHeight, bodyRadius;
        Vector3 bodyCenter;
        int bodyDirection;

        void AwakeFight()
        {
            bodyCollider = GetComponent<CapsuleCollider>();
            if (bodyCollider)
            {
                bodyHeight = bodyCollider.height;
                bodyRadius = bodyCollider.radius;
                bodyCenter = bodyCollider.center;
                bodyDirection = bodyCollider.direction;
            }
        }

        /// <summary>Al sacarlo: arma, cargador y ánimo.</summary>
        void InitFight()
        {
            var weapon = Armed ? (Role == NpcRole.Police ? new ItemStack { Id = ItemCatalog.Pistol, Count = 1 } : NpcMath.RollWeaponStack(Random.value, Raider)) : default;
            WeaponId = weapon.IsEmpty ? null : weapon.Id;
            WeaponMods = weapon.Mods;
            rounds = MagazineSize;
            Morale = Mathf.Clamp01(NpcMath.StartMorale(Role, skill, Raider) * PersonalityMath.MoraleFactor(Personality));
            Suppression = 0f;
            suppressCheck = casualtyCheck = Time.time;
            MeleeId = !Armed && Role == NpcRole.Gang ? NpcMath.RollMelee(Random.value) : null;
            nextBottleThrow = Time.time + Random.Range(1f, 3f);
            if (pistolModel && (WeaponId ?? MeleeId) != null) WeaponModels.Show(pistolModel.transform, muzzle, WeaponId ?? MeleeId);
            if (pistolModel && WeaponId != null) WeaponLook.Apply(pistolModel.transform, muzzle, WeaponStack); // sus piezas
        }

        /// <summary>Le da otra arma (los guardias de las trap houses, 2026-12-01), con el cargador lleno.</summary>
        void GiveWeapon(string id)
        {
            if (!Armed || ItemCatalog.Get(id) == null) return;
            WeaponId = id;
            WeaponMods = null;
            rounds = MagazineSize;
            if (pistolModel) WeaponModels.Show(pistolModel.transform, muzzle, id);
        }

        /// <summary>
        /// Enemigos de trap houses, pisos trap y misiones: uno de cada tres lleva 1–2 piezas en el arma
        /// (<see cref="NpcMath.WithEnemyParts"/>), que se quedan en su cuerpo. Con el cargador lleno.
        /// </summary>
        public void MaybeModWeapon()
        {
            if (!Armed || WeaponId == null) return;
            var modded = NpcMath.WithEnemyParts(WeaponStack, new System.Random(Random.Range(0, int.MaxValue)));
            WeaponMods = modded.Mods;
            rounds = MagazineSize;
            if (pistolModel) WeaponLook.Apply(pistolModel.transform, muzzle, WeaponStack);
        }

        /// <summary>Lo que lleva en la mano al pelear: la pistola o el arma blanca.</summary>
        bool HasHeldWeapon => Armed || MeleeId != null;

        /// <summary>La botella se rompe al pegar (queda la rota) o se va al tirarla.</summary>
        void SetMelee(string id)
        {
            MeleeId = id;
            if (!pistolModel) return;
            if (id != null) WeaponModels.Show(pistolModel.transform, muzzle, id);
            else if (!Armed) pistolModel.SetActive(false);
        }

        /// <summary>Con una botella, a media distancia y viéndole, a veces se la tira.</summary>
        bool TryThrowBottle(float now, Vector3 tp, bool see, float dist)
        {
            if (MeleeId != ItemCatalog.Bottle || !see || now < nextBottleThrow) return false;
            if (dist < NpcMath.BottleThrowMin || dist > NpcMath.BottleThrowMax) return false;
            nextBottleThrow = now + Random.Range(2f, 4f);
            if (Random.value > 0.45f) return false;
            var from = transform.position + Vector3.up * 1.6f + transform.forward * 0.3f;
            ThrownBottle.Launch(from, tp + Vector3.up * 1.2f, gameObject);
            punchStart = now; // el brazo hace el gesto
            PunchCount++;
            SetMelee(null);
            return true;
        }

        // ---------- Percepción de combate: supresión, moral y caídos ----------

        void FightPerception(float now)
        {
            var chest = transform.position + Vector3.up * 1.3f;
            int near = NpcAlerts.NearMisses(chest, suppressCheck, gameObject, 2.2f, out var shooter);
            suppressCheck = now;
            if (near > 0)
            {
                Suppression = Mathf.Min(1f, Suppression + 0.25f * near);
                Morale -= 0.02f * near;
                // Un civil o un desarmado al que le silban las balas, se va.
                if (Role == NpcRole.Civilian && Current is not (State.Flee or State.Cower or State.Downed) && shooter) Flee(shooter.transform.position);
            }
            Suppression = Mathf.Max(0f, Suppression - 0.45f * ThinkInterval);

            // Caídos cerca: uno de los míos me baja la moral; el que me tenía de blanco, me la sube.
            foreach (var c in NpcAlerts.Casualties)
            {
                if (c.Time <= casualtyCheck || !c.Who || c.Who == gameObject) continue;
                if ((c.Position - transform.position).sqrMagnitude > 25f * 25f) continue;
                var other = c.Who.GetComponent<NpcBrain>();
                if (Target && c.Who == Target.gameObject) Morale += 0.1f;
                else if (other && Role != NpcRole.Civilian && (other.Role == Role && (Role == NpcRole.Police || FactionCatalog.Relation(Faction, other.Faction) == FactionRelation.Ally)))
                    Morale -= 0.2f;
            }
            casualtyCheck = now;
            if (Suppression < 0.1f) Morale += 0.01f * ThinkInterval;
            Morale = Mathf.Clamp01(Morale);
        }

        /// <summary>Sin ánimo: huye o, herido y encañonado por el jugador de cerca, se rinde. Devuelve si ha dejado de pelear.</summary>
        bool MoraleBreak(Vector3 threat, float dist)
        {
            if (Morale >= NpcMath.FleeMorale(Role) + (Role == NpcRole.Police ? 0f : PersonalityMath.FleeMoraleOffset(Personality))) return false;
            ReleaseCover();
            SetCrouched(false);
            bool byPlayer = Target && Target == playerHealth;
            bool cornered = health.Wounds.Limp > 0.6f || Morale < 0.08f;
            if (Role == NpcRole.Gang && byPlayer && dist < 14f && cornered && playerCombat && playerCombat.IsAiming)
            {
                Surrender();
                return true;
            }
            Target = null;
            Flee(threat);
            return true;
        }

        void Surrender()
        {
            ReleaseSpot();
            Current = State.Surrender;
            HandsUp = true;
            Aiming = false;
            Grudge = true;
            if (agent.enabled) agent.ResetPath();
            if (pistolModel) pistolModel.SetActive(false);
            stateUntil = Time.time + Random.Range(6f, 10f);
        }

        void SurrenderThink(float now)
        {
            // Mientras le apunten de cerca, no se mueve; si dejan de apuntarle un rato, sale corriendo.
            if (player && playerCombat && playerCombat.IsAiming && Vector3.Distance(transform.position, player.position) < 16f)
                stateUntil = Mathf.Max(stateUntil, now + 3f);
            if (now < stateUntil) return;
            HandsUp = false;
            Flee(player ? player.position : transform.position);
        }

        // ---------- Derribado ----------

        bool ShouldGoDown(DamageInfo info)
        {
            if (IsClerk || Current is State.Downed or State.Dead) return false;
            if (health.Wounds.Limp >= 0.85f) return true;
            return info.Kind == DamageKind.Bullet && info.Zone == BodyZone.Torso && health.Pool.Current < 35f && Random.value < 0.45f;
        }

        void GoDown()
        {
            ReleaseSpot();
            ReleaseCover();
            SetCrouched(false);
            HandsUp = false;
            Current = State.Downed;
            if (agent.enabled)
            {
                agent.ResetPath();
                agent.speed = 0.35f;
            }
            nextCrawl = Time.time + Random.Range(0.8f, 2f);
            NpcAlerts.Fell(transform.position, gameObject);
            // Tumbado: la cápsula, a lo largo del cuerpo y a ras de suelo (que no paren balas por encima de él).
            if (bodyCollider)
            {
                bodyCollider.direction = 2;
                bodyCollider.height = 1.7f;
                bodyCollider.radius = 0.25f;
                bodyCollider.center = new Vector3(0f, 0.25f, 0f);
            }
        }

        void DownedThink(float now)
        {
            if (!agent.enabled) return;
            // Con arma y ánimo, sigue disparando desde el suelo a quien le ve; si no, se arrastra lejos.
            bool fight = Armed && Morale > 0.3f && Target && !Target.IsDead;
            if (fight)
            {
                var tp = Target.transform.position;
                if (CanSee(tp + Vector3.up * 1.2f))
                {
                    lastSeenTime = now;
                    lastSeenPos = tp;
                    if (agent.hasPath) agent.ResetPath();
                    return;
                }
            }
            if (now < nextCrawl) return;
            nextCrawl = now + Random.Range(4f, 7f);
            var from = Target ? Target.transform.position : player ? player.position : transform.position - transform.forward;
            var away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            var goal = transform.position + away.normalized * Random.Range(3f, 6f);
            if (NavMesh.SamplePosition(goal, out var hit, 2f, NavMesh.AllAreas)) TryGo(hit.position);
        }

        // ---------- Combate ----------

        void CombatThink(float now)
        {
            if (!Target || Target.IsDead)
            {
                Target = null;
                Suspicion = 0f;
                ReleaseCover();
                SetCrouched(false);
                // Los de una incursión, cumplido el encargo, se van.
                if (Raider && now - engageSince > 4f) Leave();
                else if (Raider) Current = State.Raid;
                else GoIdle();
                return;
            }
            if (DefensiveExpired(now)) return; // NpcBrain.Threat.cs: aguantó sin que le provocaran
            var tp = Target.transform.position;
            bool see = CanSee(tp + Vector3.up * 1.3f) || (Crouched && CanSeeFrom(1.5f, tp + Vector3.up * 1.3f));
            if (see)
            {
                lastSeenPos = tp;
                lastSeenTime = now;
                if (House && player && Target.transform == player) House.Report(tp, transform.position);
            }
            // En una trap house: al perderle de vista no le persigue por todo el barrio; va a mirar donde le vio y vuelve.
            if (House && HouseLostSight(now, see)) return; // NpcBrain.TrapHouse.cs
            if (now - lastSeenTime > 10f)
            {
                Target = null;
                ReleaseCover();
                SetCrouched(false);
                GoIdle();
                return;
            }
            float dist = Vector3.Distance(transform.position, tp);
            if (MoraleBreak(tp, dist)) return;
            // Pegar y largarse: la incursión no se queda a pelear mucho.
            if (Raider && now - engageSince > raidFightSeconds)
            {
                ReleaseCover();
                SetCrouched(false);
                Target = null;
                Leave();
                return;
            }
            MaybeCallBackup(now); // NpcBrain.Squad.cs
            if (Armed) ArmedTactics(now, tp, see, dist);
            else if (TryThrowBottle(now, tp, see, dist)) agent.ResetPath();
            else
            {
                // Varios sin armas: cada uno entra por un lado (le rodean).
                if (dist > 1.3f) SetDestination(dist > 4f ? tp : SurroundPoint(tp));
                else agent.ResetPath();
            }
        }

        void ArmedTactics(float now, Vector3 tp, bool see, float dist)
        {
            var def = WeaponDef;
            bool shotgun = def != null && def.Pellets > 1;
            float wantRange = shotgun ? 8f : 18f;
            agent.speed = runSpeed * 0.9f;

            if (!see)
            {
                // No le ve: tras un cubierto, aguanta un poco (quizá ha salido de la vista un momento); si no, va a buscarle.
                if (atCover && now - lastSeenTime < 4f) return;
                ReleaseCover();
                SetCrouched(false);
                SetDestination(lastSeenPos);
                return;
            }

            // En grupo, uno de cada tres flanquea antes de ponerse a cubierto (NpcBrain.Squad.cs).
            if (!hasCover && FlankTick(now, tp, dist)) return;

            // Buscar cobertura si está lejos para pegarse o si le presionan; la escopeta prefiere acercarse. Amenazado
            // (NpcBrain.Threat.cs: le apuntan y es de los que se cubren), lo primero.
            if (!hasCover && now >= nextCoverSearch && (forceCover || Suppression > 0.35f || (!shotgun && dist > 6f) || (shotgun && dist < 12f && Suppression > 0.2f)))
            {
                nextCoverSearch = now + 1.5f;
                if (FindCover(tp, wantRange, out var cp))
                {
                    hasCover = true;
                    atCover = false;
                    coverPoint = cp;
                    claimedCover.Add((this, cp));
                    SetDestination(cp);
                }
            }

            if (hasCover)
            {
                if (!atCover)
                {
                    if ((transform.position - coverPoint).sqrMagnitude < 0.5f || Arrived())
                    {
                        atCover = true;
                        peeking = false;
                        if (agent.hasPath) agent.ResetPath();
                        coverPhaseUntil = now + Random.Range(0.5f, 1.2f);
                    }
                    return;
                }
                if (!Hidden(tp, coverPoint))
                {
                    ReleaseCover(); // se ha movido: este sitio ya no le tapa
                    return;
                }
                if (now >= coverPhaseUntil)
                {
                    // Alterna: asomarse a disparar y esconderse (más tiempo escondido cuanto más le presionan).
                    peeking = !peeking && (Suppression < 0.85f || Random.value < 0.3f);
                    coverPhaseUntil = now + (peeking ? Random.Range(1.2f, 2.8f) : Random.Range(1f, 2.2f) * (1f + Suppression));
                    blindFire = !peeking && Suppression > 0.55f && Random.value < 0.3f;
                }
                SetCrouched(!peeking);
                // Recarga escondido.
                if (!peeking && rounds < MagazineSize / 2 && !Reloading)
                {
                    rounds = MagazineSize;
                    reloadUntil = now + (def != null ? def.ReloadSeconds * 1.5f : 2.2f);
                }
                return;
            }

            // Aguantando sin cobertura (NpcBrain.Threat.cs): no se acerca ni se pone a dar vueltas; se queda apuntando.
            if (DefensiveHold)
            {
                if (agent.hasPath && !hasCover) agent.ResetPath();
                return;
            }
            // Sin cobertura: no se queda plantado. Se mueve de lado (y se aparta si está encima), o se acerca si está lejos.
            SetCrouched(false);
            if (dist > wantRange + 4f)
            {
                SetDestination(tp);
                return;
            }
            if (now < strafeUntil) return;
            strafeUntil = now + Random.Range(1.4f, 3f);
            strafeSign = -strafeSign;
            var toTarget = tp - transform.position;
            toTarget.y = 0f;
            toTarget.Normalize();
            var lateral = Vector3.Cross(Vector3.up, toTarget) * strafeSign;
            var goal = transform.position + lateral * Random.Range(2.5f, 4.5f) + (dist < 4f ? -toTarget * 2.5f : shotgun && dist > wantRange ? toTarget * 3f : Vector3.zero);
            agent.speed = walkSpeed * 1.5f;
            if (NavMesh.SamplePosition(goal, out var hit, 2f, NavMesh.AllAreas)) SetDestination(hit.position);
            else if (agent.hasPath) agent.ResetPath();
        }

        /// <summary>
        /// Un sitio cercano (a 2.5–8 m) donde, agachado, algo le tape del blanco y de pie se pueda asomar. Se pega a las
        /// paredes (NavMesh.FindClosestEdge). Prefiere lo cercano, a la distancia que le va al arma y sin compañeros encima.
        /// </summary>
        bool FindCover(Vector3 threat, float wantRange, out Vector3 best)
        {
            best = default;
            float bestScore = float.MinValue;
            var pos = transform.position;
            var eye = threat + Vector3.up * 1.5f;
            claimedCover.RemoveAll(c => !c.who || c.who.Dead || !c.who.hasCover);
            foreach (float r in new[] { 2.5f, 5f, 8f })
            for (int a = 0; a < 12; a++)
            {
                var dir = Quaternion.Euler(0f, a * 30f + r * 7f, 0f) * Vector3.forward;
                if (!NavMesh.SamplePosition(pos + dir * r, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                var p = hit.position;
                if (NavMesh.FindClosestEdge(p, out var edge, NavMesh.AllAreas) && edge.distance < 1.2f) p = edge.position;
                if (Mathf.Abs(p.y - pos.y) > 1.5f) continue;
                float toThreat = Vector3.Distance(p, threat);
                if (toThreat < 4f) continue;
                if (!Hidden(threat, p)) continue;
                bool canPeek = !Physics.Linecast(eye, p + Vector3.up * 1.55f, SeeMask, QueryTriggerInteraction.Ignore);
                bool crowded = false;
                foreach (var c in claimedCover)
                    if (c.who != this && (c.point - p).sqrMagnitude < 1.4f * 1.4f) crowded = true;
                if (crowded) continue;
                float score = -Vector3.Distance(pos, p) - 0.3f * Mathf.Abs(toThreat - wantRange) + (canPeek ? 3f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            return bestScore > float.MinValue;
        }

        /// <summary>Agachado en <paramref name="spot"/>, algo (que no sea un personaje) le tapa de <paramref name="threat"/>.</summary>
        static bool Hidden(Vector3 threat, Vector3 spot)
            => Physics.Linecast(threat + Vector3.up * 1.5f, spot + Vector3.up * 0.85f, SeeMask, QueryTriggerInteraction.Ignore);

        bool CanSeeFrom(float height, Vector3 point)
            => !Physics.Linecast(transform.position + Vector3.up * height, point, SeeMask, QueryTriggerInteraction.Ignore);

        void ReleaseCover()
        {
            hasCover = atCover = peeking = blindFire = false;
            claimedCover.RemoveAll(c => c.who == this);
        }

        void SetCrouched(bool crouch)
        {
            if (Crouched == crouch) return;
            Crouched = crouch;
            if (!bodyCollider || Current == State.Downed) return;
            bodyCollider.direction = bodyDirection;
            bodyCollider.radius = bodyRadius;
            bodyCollider.height = crouch ? bodyHeight * 0.7f : bodyHeight;
            bodyCollider.center = crouch ? new Vector3(bodyCenter.x, bodyHeight * 0.35f, bodyCenter.z) : bodyCenter;
        }

        void CombatTick(float now)
        {
            if (!Target)
            {
                Aiming = false;
                return;
            }
            var targetChest = Target.transform.position + Vector3.up * 1.3f;
            bool recentlySeen = now - lastSeenTime < 1.2f;
            var d = Target.transform.position - transform.position;
            d.y = 0f;
            bool runningToCover = hasCover && !atCover && d.magnitude > 6f;
            bool hidden = Crouched && !blindFire;
            Aiming = Armed && recentlySeen && !hidden && !runningToCover && now >= flinchUntil && !Crawling && Current != State.Surrender;
            if (agent.enabled) agent.updateRotation = !Aiming && agent.velocity.sqrMagnitude > 0.5f;
            if (d.sqrMagnitude > 0.01f && (Aiming || agent.velocity.sqrMagnitude < 0.5f) && !Crawling)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 420f * Time.deltaTime);
            LookAt = targetChest;
            Looking = true;
            var chest = transform.position + Vector3.up * (Current == State.Downed ? 0.7f : 1.4f);
            AimPitch = Mathf.Lerp(AimPitch, Mathf.Clamp(-Mathf.Atan2(targetChest.y - chest.y, d.magnitude) * Mathf.Rad2Deg, -50f, 50f), 1f - Mathf.Exp(-10f * Time.deltaTime));

            if (Armed)
            {
                // Dando el alto: apunta, pero no dispara.
                if (Current == State.Order || now < reloadUntil || !Aiming || now < nextShot) return;
                // Aguantando a cubierto sin que le provoquen (NpcBrain.Threat.cs): apunta, no dispara.
                if (DefensiveHold) return;
                if (Vector3.Angle(transform.forward, d) > 14f) return;
                // Solo con línea de vista (2026-12-01): al entrar en combate o al avisarle otro se da por «visto» un
                // momento, y con eso disparaban a través de las paredes de las trap houses. A ciegas, desde la cobertura.
                if (!blindFire && !CanSee(targetChest)) return;
                Shoot(targetChest, d.magnitude);
            }
            else if (d.magnitude < 1.6f + (MeleeDef != null ? MeleeDef.Range - 0.7f : 0f) && now >= nextPunch && Current != State.Downed)
            {
                // Con un arma blanca pega más fuerte y algo más lejos (la navaja y la botella rota cortan).
                var melee = MeleeDef;
                nextPunch = now + (melee != null ? Mathf.Max(0.8f, melee.FireInterval * 1.6f) : 0f) + Random.Range(0.8f, 1.2f);
                punchStart = now;
                PunchCount++;
                float damage = melee != null ? melee.Damage * NpcMath.NpcMeleeFactor * 1.4f : 7f;
                var kind = melee != null && melee.Cuts ? DamageKind.Cut : DamageKind.Melee;
                Target.TakeDamage(new DamageInfo(damage, kind, targetChest, d.normalized, gameObject));
                if (melee != null && melee.BreaksInto != null)
                {
                    SetMelee(melee.BreaksInto);
                    audioSource.PlayOneShot(ProceduralSfx.GlassClip, 0.8f);
                }
                audioSource.PlayOneShot(punchClip, 0.8f);
                NpcAlerts.Hit(transform.position, gameObject, Target.gameObject);
            }
        }

        /// <summary>Cuándo disparó por última vez (para el retroceso del arma en <c>NpcAnimator</c>).</summary>
        public float LastShotTime { get; private set; } = -10f;

        void Shoot(Vector3 aimAt, float distance)
        {
            float now = Time.time;
            LastShotTime = now;
            var def = WeaponDef;
            var origin = muzzle ? muzzle.position : transform.position + Vector3.up * 1.4f + transform.forward * 0.5f;
            bool moving = agent.enabled && agent.velocity.sqrMagnitude > 0.3f;
            // Puntería de la calle (NpcMath.ShotSpread), peor presionado, herido del brazo, desde el suelo, a ciegas y al
            // encadenar una ráfaga automática.
            float spread = NpcMath.ShotSpread(distance, moving, skill) * (1f + 1.2f * Suppression) * health.Wounds.SpreadFactor
                           * (Current == State.Downed ? 1.8f : 1f) * (blindFire ? 3f : 1f)
                           * (def != null && def.Automatic ? 1f + 0.12f * burst : 1f);
            var baseDir = CombatMath.Scatter((aimAt - origin).normalized, spread, Random.insideUnitCircle);
            int pellets = def != null ? Mathf.Max(1, def.Pellets) : 1;
            float damage = def != null ? def.Damage : 50f;
            for (int p = 0; p < pellets; p++)
            {
                var dir = pellets > 1 ? CombatMath.Scatter(baseDir, def.PelletSpread, Random.insideUnitCircle) : baseDir;
                float range = def != null ? def.Range : 80f;
                if (Physics.Raycast(origin, dir, out var hit, range, ~0, QueryTriggerInteraction.Ignore))
                {
                    var h = hit.collider.GetComponentInParent<Health>();
                    if (h && h != health && !h.IsDead) h.TakeDamage(new DamageInfo(damage, DamageKind.Bullet, hit.point, dir, gameObject));
                    if (hit.rigidbody && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(dir * (pellets > 1 ? 1f : 3f), hit.point, ForceMode.Impulse);
                    CarDamage.BulletHit(hit.collider, hit.point, dir);
                    NpcAlerts.Bullet(origin, hit.point, gameObject);
                }
                else NpcAlerts.Bullet(origin, origin + dir * range, gameObject);
            }
            audioSource.PlayOneShot(ProceduralSfx.GunshotFor(WeaponId), 0.9f);
            flashUntil = now + 0.05f;
            NpcAlerts.Gunshot(transform.position, gameObject, Target ? Target.gameObject : null);

            rounds--;
            burst++;
            if (def != null && def.Automatic)
            {
                // Ráfagas largas (3–8 tiros) a la cadencia del arma, con pausa.
                if (burstLength <= 0) burstLength = Random.Range(3, 9);
                bool pause = burst >= burstLength;
                nextShot = now + (pause ? Random.Range(0.6f, 1.3f) : def.FireInterval * 1.15f);
                if (pause) burst = burstLength = 0;
            }
            else if (pellets > 1) nextShot = now + Random.Range(0.8f, 1.3f);
            else
            {
                // Ráfagas de 2–4 tiros con pausa.
                nextShot = now + (burst >= Random.Range(2, 5) ? Random.Range(0.9f, 1.6f) : Random.Range(0.28f, 0.5f));
                if (nextShot - now > 0.8f) burst = 0;
            }
            if (blindFire && burst >= 3) blindFire = false;
            if (rounds <= 0)
            {
                rounds = MagazineSize;
                reloadUntil = now + (def != null ? def.ReloadSeconds * 1.5f : 2.2f);
                burst = burstLength = 0;
            }
        }

        /// <summary>Un golpe o un tiro: moral, supresión, respingo y, si es grave, al suelo.</summary>
        bool FightOnDamaged(DamageInfo info)
        {
            float now = Time.time;
            Morale -= info.Kind == DamageKind.Bullet ? (info.Zone == BodyZone.Torso ? 0.22f : 0.14f) : 0.05f;
            Morale = Mathf.Clamp01(Morale);
            Suppression = Mathf.Min(1f, Suppression + 0.35f);
            flinchUntil = now + (info.Kind == DamageKind.Bullet ? 0.45f : 0.25f);
            if (ShouldGoDown(info))
            {
                // Al que le ha tirado, lo tiene de blanco desde el suelo (si tiene ánimo).
                var src = info.Source ? info.Source.GetComponentInParent<Health>() : null;
                if (src && src != health) Target = src;
                GoDown();
                return true;
            }
            return Current is State.Downed or State.Surrender;
        }
    }
}
