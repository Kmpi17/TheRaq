using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Reacciones cuando el jugador apunta a un NPC (petición del usuario, 2026-12-02: «si el jugador les apunta deberían
    /// asustarse … no deberían atacar automáticamente … dependerá de su personalidad»). Vale para civiles y pandilleros
    /// (también los de las trap houses); la policía y los dependientes tienen lo suyo.
    /// <list type="bullet">
    /// <item>Le apuntas con un arma de fuego (cono de la mira, 18 m, viéndote): tira su reacción una vez
    /// (<see cref="PersonalityMath.AimedAt"/>) según su carácter (<see cref="Personality"/>), si va armado y cuántos de
    /// los suyos armados tiene cerca.</item>
    /// <item>A bocajarro (4.5 m) a quien se puede atracar sigue siendo un atraco (<c>NpcBrain.Mugging.cs</c>).</item>
    /// <item>Manos arriba (<see cref="State.Surrender"/> sin rencor), retroceder mirándote (<see cref="State.BackOff"/>),
    /// quedarse helado (<see cref="State.Cower"/> mientras le apuntes), huir; armado: cubrirse y aguantar sin disparar
    /// (<see cref="DefensiveHold"/>) o sacar el arma.</item>
    /// </list>
    /// </summary>
    public sealed partial class NpcBrain
    {
        public NpcPersonality Personality { get; private set; } = NpcPersonality.Nervous;
        /// <summary>Última reacción a que le apunten (para tests y depurar).</summary>
        public ThreatReaction LastThreatReaction { get; private set; }

        float threatNextRoll, holdFireUntil, defensiveUntil, backOffUntil;
        bool aimSurrender, forceCover;
        static PlayerInventory playerInventory;

        const float ThreatRange = 18f, ThreatCone = 12f, MugRange = 4.5f;

        /// <summary>Armado, a cubierto y sin disparar hasta que le provoquen (le apunten otra vez o le disparen).</summary>
        public bool DefensiveHold => Current == State.Combat && defensiveMode;
        bool defensiveMode;

        /// <summary>Le han provocado (le apuntan otra vez o le disparan): se acabó aguantar, pelea.</summary>
        void Provoke()
        {
            defensiveMode = false;
            forceCover = false;
        }

        /// <summary>Desde CombatThink: aguantando sin que le provoquen; pasado el rato, se calma. True si deja la pelea.</summary>
        bool DefensiveExpired(float now)
        {
            if (!defensiveMode || now < defensiveUntil) return false;
            defensiveMode = false;
            forceCover = false;
            ReleaseCover();
            SetCrouched(false);
            Target = null;
            Current = State.Stare;
            Suspicion = Mathf.Max(Suspicion, NpcMath.StareAt + 0.3f);
            if (agent.enabled) agent.ResetPath();
            return true;
        }

        /// <summary>¿El jugador le apunta con un arma de fuego ahora mismo (y le ve)?</summary>
        bool PlayerAimsAtMe()
        {
            if (!player || !playerCombat || !playerCombat.IsAiming) return false;
            if (!playerInventory) playerInventory = player.GetComponent<PlayerInventory>();
            var w = playerInventory ? playerInventory.EquippedWeapon : null;
            if (w == null || w.Melee) return false;
            if (!PersonalityMath.InAimCone(player.position, player.forward, transform.position, ThreatRange, ThreatCone)) return false;
            return CanSee(player.position + Vector3.up * 1.4f);
        }

        /// <summary>Desde Think: si le apuntan, reacciona. True si ya ha decidido este turno.</summary>
        bool ThreatPerception(float now)
        {
            if (Role is not (NpcRole.Civilian or NpcRole.Gang) || IsClerk || InCrew || Raider) return false;
            if (Current is State.Dead or State.Knocked or State.Downed or State.HeldUp or State.Flee) return false;
            bool aimed = PlayerAimsAtMe();

            // Lo que ya está haciendo por la amenaza.
            switch (Current)
            {
                case State.Surrender when aimSurrender:
                    if (aimed) stateUntil = Mathf.Max(stateUntil, now + 3f);
                    if (aimed && CanBeMuggedFromSurrender && Vector3.Distance(player.position, transform.position) < MugRange)
                    {
                        aimSurrender = false;
                        HandsUp = false;
                        Current = State.Idle;
                        StartMugging(true);
                        return true;
                    }
                    return false; // SurrenderThink decide cuándo se va
                case State.Cower when LastThreatReaction == ThreatReaction.Freeze:
                    if (aimed) stateUntil = Mathf.Max(stateUntil, now + 2.5f);
                    return false;
                case State.BackOff:
                    BackOffThink(now, aimed);
                    return true;
                case State.Combat:
                    // Aguantando a cubierto: si le vuelves a apuntar pasado el primer momento, pelea.
                    if (DefensiveHold && aimed && now > holdFireUntil) Provoke();
                    return false;
            }
            if (Current is State.Cower or State.Surrender || !aimed || now < threatNextRoll) return false;
            threatNextRoll = now + 5f;

            float dist = Vector3.Distance(player.position, transform.position);
            // A bocajarro, a quien se puede atracar: es un atraco (MuggingMath decide qué hace).
            if (dist < MugRange && CanBeMugged)
            {
                LastThreatReaction = ThreatReaction.HandsUp;
                StartMugging(true);
                return true;
            }
            var reaction = PersonalityMath.AimedAt(Armed, Personality, ArmedAlliesNear(15f), dist, Random.value);
            ApplyThreatReaction(reaction, now);
            return true;
        }

        void ApplyThreatReaction(ThreatReaction reaction, float now)
        {
            LastThreatReaction = reaction;
            var from = player ? player.position : transform.position - transform.forward;
            switch (reaction)
            {
                case ThreatReaction.HandsUp:
                    ReleaseSpot();
                    Current = State.Surrender;
                    HandsUp = true;
                    aimSurrender = true;
                    Aiming = false;
                    if (agent.enabled) agent.ResetPath();
                    if (pistolModel) pistolModel.SetActive(false);
                    stateUntil = now + Random.Range(4f, 7f);
                    Owner?.Toast(Role == NpcRole.Gang ? "«Tranquilo, tranquilo… no hay problema»" : "«¡No dispares, por favor!»", 2f);
                    break;
                case ThreatReaction.BackAway:
                    StartBackOff(from, now);
                    break;
                case ThreatReaction.Freeze:
                    ReleaseSpot();
                    Current = State.Cower;
                    if (agent.enabled) agent.ResetPath();
                    stateUntil = now + Random.Range(3f, 5f);
                    break;
                case ThreatReaction.TakeCover:
                    // Le amenazan: se cubre y aguanta con el arma; solo dispara si le siguen apuntando o le disparan.
                    Engage(playerHealth);
                    forceCover = true;
                    defensiveMode = true;
                    holdFireUntil = now + Random.Range(1.2f, 2.2f);
                    defensiveUntil = now + Random.Range(12f, 18f);
                    break;
                case ThreatReaction.DrawWeapon:
                    if (Role == NpcRole.Gang) Grudge = true;
                    Engage(playerHealth);
                    break;
                default:
                    Flee(from);
                    break;
            }
        }

        /// <summary>Rendido al apuntarle (no en una pelea): si te acercas, ya es un atraco.</summary>
        bool CanBeMuggedFromSurrender => aimSurrender && !Dead && Role != NpcRole.Police && !IsClerk && !InCrew && !House && !Pinned && !Buying;

        /// <summary>Armados de su lado a menos de <paramref name="radius"/> m (los que le harían sentirse fuerte).</summary>
        int ArmedAlliesNear(float radius)
        {
            if (Role != NpcRole.Gang) return 0;
            int n = 0;
            var me = transform.position;
            foreach (var b in everyone)
            {
                if (!b || b == this || b.Dead || !b.Armed || b.Role != NpcRole.Gang) continue;
                if (b.Faction != Faction && FactionCatalog.Relation(Faction, b.Faction) != FactionRelation.Ally) continue;
                if ((b.transform.position - me).sqrMagnitude < radius * radius) n++;
            }
            return n;
        }

        // ---------- Retroceder ----------

        void StartBackOff(Vector3 from, float now)
        {
            ReleaseSpot();
            Current = State.BackOff;
            backOffUntil = now + Random.Range(3f, 5f);
            var away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            if (agent.enabled)
            {
                agent.speed = walkSpeed * 0.75f;
                agent.updateRotation = false;
            }
            foreach (float turn in new[] { 0f, 35f, -35f, 70f, -70f })
            {
                var goal = transform.position + Quaternion.Euler(0f, turn, 0f) * away.normalized * Random.Range(3.5f, 5.5f);
                if (NavMesh.SamplePosition(goal, out var hit, 1.5f, NavMesh.AllAreas) && TryGo(hit.position)) return;
            }
        }

        void BackOffThink(float now, bool aimed)
        {
            if (aimed && now > backOffUntil - 1f && Arrived())
            {
                // Sigue apuntándole y ya no tiene dónde ir: huye (o, si es de los que aguantan, otro paso atrás).
                if (PersonalityMath.HoldsGround(Personality) && Random.value < 0.5f) StartBackOff(player.position, now);
                else Flee(player.position);
                return;
            }
            if (now < backOffUntil && !(Arrived() && !aimed)) return;
            if (agent.enabled) agent.updateRotation = true;
            if (aimed) Flee(player.position);
            else if (Role == NpcRole.Civilian) Leave();
            else
            {
                Current = State.Stare;
                Suspicion = Mathf.Max(Suspicion, NpcMath.StareAt + 0.2f);
            }
        }

        /// <summary>Retrocediendo, mira al jugador aunque ande (de espaldas a donde va).</summary>
        void FaceWhileMoving(Vector3 point, float degPerSec)
        {
            var d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            if (agent.enabled) agent.updateRotation = false;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degPerSec * Time.deltaTime);
            LookAt = point + Vector3.up * 1.5f;
            Looking = true;
        }

        /// <summary>Al acabar una pelea o salir de una reacción.</summary>
        void ClearThreat()
        {
            aimSurrender = false;
            forceCover = false;
            defensiveMode = false;
            defensiveUntil = holdFireUntil = 0f;
        }
    }
}
