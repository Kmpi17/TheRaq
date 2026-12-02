using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// NPC más listos (petición del usuario, 2026-11-28):
    /// <list type="bullet">
    /// <item><b>En grupo</b>: al entrar en pelea con el jugador avisa a voces a los suyos de alrededor
    /// (<see cref="SquadMath.ShoutRadius"/>), que se suman al momento. Con dos o más contra el mismo blanco se reparten:
    /// uno de cada tres flanquea (<see cref="SquadMath.IsFlanker"/>, <see cref="SquadMath.FlankPoint"/>) mientras los
    /// demás cubren; sin armas, le rodean. En su barrio, si cae uno o la pelea se alarga, llaman a refuerzos
    /// (<see cref="NpcPopulation.CallBackup"/>).</item>
    /// <item><b>Memoria</b>: si el jugador ataca o mata a uno de una banda, toda la banda le tiene fichado unos minutos
    /// (<see cref="NpcMemory"/>): aunque fueran neutrales, le buscan. Los civiles que le han visto hacer algo le
    /// reconocen un rato y se apartan si se acerca.</item>
    /// <item><b>Cadáveres</b>: el que ve un cuerpo cerca se asusta (civil: huye y quizá llama a la policía si el jugador
    /// está al lado) o se pone alerta (banda: va a mirar y, si ve al jugador junto a uno de los suyos, va a por él).</item>
    /// <item><b>Huir con sentido</b>: los civiles buscan antes un refugio (portal, marquesina, tienda: un
    /// <see cref="NpcSpot"/> a cubierto lejos del peligro) y se esconden allí.</item>
    /// </list>
    /// </summary>
    public sealed partial class NpcBrain
    {
        static readonly List<NpcBrain> everyone = new();
        static readonly List<NpcBrain> corpses = new();
        /// <summary>Todos los NPC vivos y activos (para los avisos entre ellos).</summary>
        public static IReadOnlyList<NpcBrain> Everyone => everyone;

        Health pendingEngage;
        float pendingEngageAt, lastShout, nextSquadCheck, nextCorpseCheck, witnessedUntil, flankUntil, backupAsked;
        bool flanker;
        Vector3 flankGoal;
        NpcBrain lastCorpse;

        void OnEnable() => everyone.Add(this);

        void OnDisable() => everyone.Remove(this);

        static void PruneCorpses() => corpses.RemoveAll(c => !c);

        void RegisterCorpse()
        {
            PruneCorpses();
            corpses.Add(this);
            if (corpses.Count > 30) corpses.RemoveAt(0);
            // Muerto a manos del jugador: su banda se acuerda (más que de un golpe).
            if (Role == NpcRole.Gang && lastHitByPlayer) NpcMemory.Remember(Faction, NpcMemory.KillSeconds);
        }

        // ---------- Avisos ----------

        /// <summary>Al entrar en pelea con el jugador: grita y los suyos de alrededor se suman (con medio segundo de reacción).</summary>
        void Shout(Health target)
        {
            float now = Time.time;
            if (Role != NpcRole.Gang || !target || now - lastShout < 4f) return;
            lastShout = now;
            // En una trap house el aviso es para la casa: cada uno hace lo suyo (NpcBrain.TrapHouse.cs), no van todos.
            if (House)
            {
                House.Report(target.transform.position, transform.position);
                return;
            }
            var me = transform.position;
            foreach (var b in everyone)
            {
                if (!b || b == this || b.Role != NpcRole.Gang || b.Dead || b.Current == State.Combat || b.House) continue;
                if (FactionCatalog.Relation(Faction, b.Faction) != FactionRelation.Ally && b.Faction != Faction) continue;
                if ((b.transform.position - me).sqrMagnitude > SquadMath.ShoutRadius * SquadMath.ShoutRadius) continue;
                if (!b.Armed && b.Morale < 0.5f) continue;
                b.pendingEngage = target;
                b.pendingEngageAt = now + Random.Range(0.3f, 1f);
            }
        }

        /// <summary>Desde Think: se suma a la pelea a la que le han llamado.</summary>
        void SquadThink(float now)
        {
            if (pendingEngage && now >= pendingEngageAt)
            {
                var t = pendingEngage;
                pendingEngage = null;
                if (Current != State.Combat && Current is not (State.Dead or State.Knocked or State.Downed or State.Surrender) && !t.IsDead)
                {
                    FindPlayer();
                    if (player && t.transform == player && Role == NpcRole.Gang && !HostileToPlayer) Grudge = true;
                    lastShout = now; // llamado por otro: no vuelve a gritar (que no se sume medio barrio en cadena)
                    Engage(t);
                }
            }
            if (now >= nextCorpseCheck)
            {
                nextCorpseCheck = now + 1f;
                LookForCorpses();
            }
            if (Role == NpcRole.Civilian) CivilianMemory(now);
        }

        // ---------- Pelear en grupo ----------

        /// <summary>
        /// En <see cref="ArmedTactics"/>, sin cobertura: el flanqueador va a un lado del blanco (respecto al grupo) y
        /// desde allí pelea normal. True si se está moviendo para flanquear (no hace el resto este turno).
        /// </summary>
        bool FlankTick(float now, Vector3 tp, float dist)
        {
            if (now >= nextSquadCheck)
            {
                nextSquadCheck = now + 3f;
                var squad = Squad(Target, 35f, out var centroid, out int rank);
                bool was = flanker;
                flanker = squad >= 2 && SquadMath.IsFlanker(rank) && Morale > 0.4f;
                if (flanker && (!was || now > flankUntil))
                {
                    flankGoal = SquadMath.FlankPoint(tp, centroid, Mathf.Clamp(dist, 9f, 16f), rank % 2 == 0 ? 1 : -1);
                    flankUntil = now + 10f;
                    if (NavMesh.SamplePosition(flankGoal, out var hit, 4f, NavMesh.AllAreas)) flankGoal = hit.position;
                    else flanker = false;
                }
            }
            if (!flanker || now > flankUntil) return false;
            if ((transform.position - flankGoal).sqrMagnitude < 4f)
            {
                flankUntil = 0f; // ya está en el lado: a pelear desde ahí (cobertura incluida)
                return false;
            }
            agent.speed = runSpeed;
            SetDestination(flankGoal);
            return true;
        }

        /// <summary>Sin armas, varios contra uno: cada uno entra por un lado (le rodean).</summary>
        Vector3 SurroundPoint(Vector3 tp)
        {
            int n = Squad(Target, 12f, out _, out int rank);
            if (n < 2) return tp;
            var from = transform.position - tp;
            from.y = 0f;
            float baseYaw = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            return tp + Quaternion.Euler(0f, baseYaw + SquadMath.SurroundAngle(rank, n), 0f) * Vector3.forward * 1.1f;
        }

        /// <summary>Cuántos de los suyos pelean contra <paramref name="target"/> cerca, su centro y el puesto de este (por id).</summary>
        int Squad(Health target, float radius, out Vector3 centroid, out int rank)
        {
            centroid = transform.position;
            rank = 0;
            if (!target) return 1;
            int n = 0;
            var sum = Vector3.zero;
            int myId = GetInstanceID();
            foreach (var b in everyone)
            {
                if (!b || b.Dead || b.Target != target || b.Current != State.Combat) continue;
                if (b != this && (b.Faction != Faction || b.Role != Role)) continue;
                if ((b.transform.position - transform.position).sqrMagnitude > radius * radius) continue;
                n++;
                sum += b.transform.position;
                if (b.GetInstanceID() < myId) rank++;
            }
            if (n > 0) centroid = sum / n;
            return Mathf.Max(1, n);
        }

        /// <summary>En su barrio, si la cosa se pone fea (cae uno o se alarga), piden refuerzos (una vez por pelea).</summary>
        void MaybeCallBackup(float now)
        {
            if (Role != NpcRole.Gang || Raider || !Owner || !Target || now - backupAsked < 60f) return;
            FindPlayer();
            if (!player || Target.transform != player) return;
            if (FactionCatalog.TerritoryAt(transform.position) != Faction) return;
            bool lostOne = false;
            foreach (var c in NpcAlerts.Casualties)
                if (c.Who && c.Who != gameObject && (c.Position - transform.position).sqrMagnitude < 30f * 30f
                    && c.Who.TryGetComponent<NpcBrain>(out var b) && b.Faction == Faction) lostOne = true;
            if (!lostOne && now - engageSince < SquadMath.BackupAfterSeconds) return;
            backupAsked = now;
            Owner.CallBackup(Faction, transform.position);
        }

        // ---------- Cadáveres ----------

        void LookForCorpses()
        {
            if (IsClerk || Current is State.Combat or State.Flee or State.Cower or State.Leave or State.Dead or State.Knocked) return;
            PruneCorpses();
            var me = transform.position;
            foreach (var c in corpses)
            {
                if (c == lastCorpse) continue;
                var p = c.transform.position;
                if ((p - me).sqrMagnitude > SquadMath.CorpseSightRange * SquadMath.CorpseSightRange) continue;
                if (!CanSee(p + Vector3.up * 0.3f)) continue;
                lastCorpse = c;
                FindPlayer();
                bool playerNear = player && (player.position - p).sqrMagnitude < 10f * 10f && CanSee(player.position + Vector3.up * 1.3f);
                if (Role == NpcRole.Civilian)
                {
                    if (playerNear) Witness(Crime.Murder, p, c.Health);
                    witnessedUntil = Time.time + 120f;
                    Flee(p);
                }
                else if (Role == NpcRole.Gang)
                {
                    bool ours = c.Role == NpcRole.Gang && (c.Faction == Faction || FactionCatalog.Relation(Faction, c.Faction) == FactionRelation.Ally);
                    if (ours && playerNear && Armed && playerHealth)
                    {
                        Grudge = true;
                        Engage(playerHealth);
                        Shout(playerHealth);
                    }
                    else if (ours && House)
                    {
                        House.Noise(p, false); // en la casa: uno o dos van a mirar
                    }
                    else if (ours)
                    {
                        // Va a mirar qué ha pasado.
                        ReleaseSpot();
                        Current = State.Walking;
                        walkingSince = Time.time;
                        agent.speed = runSpeed * 0.8f;
                        SetDestination(p + (me - p).normalized * 1.5f);
                    }
                }
                return;
            }
        }

        // ---------- Civiles con memoria ----------

        /// <summary>Le han visto hacer algo: si se les acerca en los próximos minutos, se apartan.</summary>
        void CivilianMemory(float now)
        {
            if (now > witnessedUntil || !player || Current is State.Flee or State.Cower or State.Leave) return;
            if ((player.position - transform.position).sqrMagnitude < 7f * 7f && CanSee(player.position + Vector3.up * 1.3f))
                Flee(player.position);
        }

        // ---------- Huir a un refugio ----------

        /// <summary>Un sitio a cubierto (portal, marquesina, tienda) a 6–35 m, del lado contrario al peligro.</summary>
        bool TryShelter(Vector3 from)
        {
            if (Role != NpcRole.Civilian) return false;
            var me = transform.position;
            var away = me - from;
            away.y = 0f;
            NpcSpot best = null;
            float bestScore = float.MinValue;
            foreach (var s in NpcSpot.All)
            {
                if (!s || !s.Covered) continue;
                var d = s.transform.position - me;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < 6f || dist > 35f) continue;
                float score = SquadMath.ShelterScore(away, d, Vector3.Distance(s.transform.position, from));
                if (score > bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            if (!best || bestScore < 0f) return false;
            return NavMesh.SamplePosition(best.transform.position, out var hit, 3f, NavMesh.AllAreas) && TryGo(hit.position);
        }
    }

    /// <summary>
    /// Lo que las bandas recuerdan del jugador (estático: dura mientras se juega). Pegar a uno de una banda la tiene
    /// fichada <see cref="HitSeconds"/>; matar a uno, <see cref="KillSeconds"/>. Mientras, sus miembros le tratan como
    /// enemigo aunque la banda fuera neutral o aliada.
    /// </summary>
    public static class NpcMemory
    {
        public const float HitSeconds = 180f, KillSeconds = 480f;
        static readonly Dictionary<Faction, float> until = new();

        public static void Remember(Faction f, float seconds)
        {
            if (f == Faction.None) return;
            float end = Time.time + seconds;
            if (!until.TryGetValue(f, out var old) || old < end) until[f] = end;
        }

        public static bool Remembers(Faction f) => until.TryGetValue(f, out var end) && Time.time < end;

        public static void Clear() => until.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => until.Clear();
    }

    /// <summary>Cuentas de las tácticas de grupo (lógica pura, tests en EditMode).</summary>
    public static class SquadMath
    {
        public const float ShoutRadius = 25f;
        public const float CorpseSightRange = 15f;
        /// <summary>Segundos de pelea en su barrio antes de pedir refuerzos (si no ha caído nadie antes).</summary>
        public const float BackupAfterSeconds = 15f;

        /// <summary>De cada tres del grupo (por puesto), el del medio flanquea.</summary>
        public static bool IsFlanker(int rank) => rank % 3 == 1;

        /// <summary>
        /// Punto para flanquear: a <paramref name="distance"/> m del blanco, girado 75° (a un lado o al otro según
        /// <paramref name="side"/>) respecto a la dirección de la que viene el grupo.
        /// </summary>
        public static Vector3 FlankPoint(Vector3 target, Vector3 groupCenter, float distance, int side)
        {
            var from = groupCenter - target;
            from.y = 0f;
            if (from.sqrMagnitude < 0.01f) from = Vector3.forward;
            var dir = Quaternion.Euler(0f, 75f * Mathf.Sign(side == 0 ? 1 : side), 0f) * from.normalized;
            return target + dir * distance;
        }

        /// <summary>Ángulo de entrada de cada uno al rodear: repartidos en abanico (0, +70, −70, +140…).</summary>
        public static float SurroundAngle(int rank, int count)
        {
            if (rank <= 0 || count <= 1) return 0f;
            int k = (rank + 1) / 2;
            float step = Mathf.Min(70f, 360f / count);
            return (rank % 2 == 1 ? 1f : -1f) * k * step;
        }

        /// <summary>Lo bueno que es un refugio: hacia el lado contrario al peligro y lejos de él; negativo si va hacia el peligro.</summary>
        public static float ShelterScore(Vector3 away, Vector3 toShelter, float shelterToThreat)
        {
            if (away.sqrMagnitude < 0.01f) away = toShelter;
            float align = Vector3.Dot(away.normalized, toShelter.normalized);
            if (align < 0.1f) return -1f;
            return align * 10f + Mathf.Min(shelterToThreat, 40f) * 0.3f - toShelter.magnitude * 0.15f;
        }
    }
}
