using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// La gente de una trap house (2026-12-01, <see cref="TrapHouse"/>; rehecho el 2026-12-02 a petición del usuario:
    /// «cuando el jugador se acerca a una puerta, los enemigos salen directamente a buscarlo … quiero que tengan un
    /// comportamiento más defensivo»). Cada uno en su puesto (<see cref="NpcSpot"/> de la casa) y con estos estados:
    /// <list type="bullet">
    /// <item><b>Vigilancia</b> (<see cref="State.AtSpot"/>) o <b>ronda</b> (algunos guardias van de un puesto a otro de la
    /// casa y vuelven). Los que trabajan en un piso trap y tienen recorrido (<see cref="WorkRound"/>: el cultivador entre
    /// las filas, el que mueve cajas) van de parada en parada y vuelven a su puesto.</item>
    /// <item><b>Sospecha</b>: te ven poco a poco (campo de visión, distancia, agachado, <see cref="TrapHouseMath.NoticeRate"/>).
    /// Desde fuera (en la puerta, por la ventana) solo te miran y te avisan; nadie sale a por ti. Un ruido hace que uno o
    /// dos vayan a mirar (<see cref="State.Investigate"/>) y los demás se queden atentos con el arma
    /// (<see cref="State.Hold"/>).</item>
    /// <item><b>Alerta</b> (te han visto dentro, han reventado la puerta, tiros): avisan a los demás
    /// (<see cref="TrapHouse.Report"/>); uno o dos te buscan donde te vieron por última vez y el resto aguanta su puesto
    /// (<see cref="TrapHouse.TaskFor"/>). El que duerme tarda en espabilar.</item>
    /// <item><b>Combate</b>: el de siempre (<c>NpcBrain.Fight.cs</c>), pero sin salir de la casa
    /// (<see cref="TrapHouseMath.LeashMargin"/>); si te pierden de vista, van a mirar donde te vieron y vuelven.
    /// En los pisos, el que huye se esconde en otro cuarto.</item>
    /// </list>
    /// </summary>
    public sealed partial class NpcBrain
    {
        public TrapHouse House { get; private set; }
        public OccupantRole HouseRole { get; private set; }
        /// <summary>De 0 a 1: lo que le falta para reconocerte (para tests y depurar).</summary>
        public float HouseSuspicion { get; private set; }

        NpcSpot housePost;
        float houseReactAt = -1f, investigateLookUntil, nextPatrolAt, warnedAt = -100f;
        Vector3 investigatePos, houseFacing;
        bool investigating, investigateArrived, patroller, patrolling;
        WorkRound round;
        int roundStop = -1; // parada del recorrido a la que va o en la que está; -1, su puesto
        static PlayerMovement playerMovement;

        bool AtWorkStop => round && roundStop >= 0;
        Transform WorkStop => round.Stops[roundStop];

        /// <summary>Lo llama la casa al sacarlo: va a su puesto y se queda.</summary>
        public void InitOccupant(TrapHouse house, NpcSpot post, OccupantRole role)
        {
            House = house;
            HouseRole = role;
            housePost = post;
            HouseSuspicion = 0f;
            investigating = patrolling = false;
            round = post ? post.GetComponent<WorkRound>() : null;
            roundStop = -1;
            ReleaseSpot();
            if (post)
            {
                spot = post;
                slot = FreeSlot(post.Claim(this));
                if (agent.enabled && agent.isOnNavMesh) agent.Warp(slot);
                else transform.position = slot;
            }
            Current = State.AtSpot;
            stateUntil = float.MaxValue;
            // Algunos guardias hacen la ronda por la casa.
            patroller = role == OccupantRole.Guard && house.Posts.Length > 2 && Random.value < 0.45f;
            nextPatrolAt = Time.time + (round ? TrapHouseMath.WorkSeconds(role, Random.value) : Random.Range(8f, 20f));
            // El jefe y los guardias, con lo mejor que haya.
            if (Armed && role is OccupantRole.Boss or OccupantRole.Guard && house.Tier >= 2 && Random.value < 0.5f)
                GiveWeapon(house.Tier >= 3 ? ItemCatalog.AkPistol : ItemCatalog.Smg);
            MaybeModWeapon(); // uno de cada tres, con piezas
        }

        /// <summary>¿Ve al jugador a menos de <paramref name="range"/> m (de frente, o muy cerca, y con línea de vista)?</summary>
        public bool CanSeePlayerFrom(float range)
        {
            FindPlayer();
            if (!player || Dead) return false;
            var to = player.position - transform.position;
            if (to.sqrMagnitude > range * range) return false;
            // El que duerme no ve nada.
            if (HouseRole == OccupantRole.Sleeper && Current == State.AtSpot) return false;
            if (!InFieldOfView(to)) return false;
            return CanSee(player.position + Vector3.up * 1.3f);
        }

        bool InFieldOfView(Vector3 to)
        {
            to.y = 0f;
            if (to.sqrMagnitude < 2.5f * 2.5f) return true; // pegado, se nota aunque sea de espaldas
            float half = Current is State.Hold or State.Investigate or State.Combat ? 80f : 60f;
            return Vector3.Angle(transform.forward, to) < half;
        }

        /// <summary>Lo que hace en la casa; true si ya ha decidido (los de la casa no usan la percepción de la calle).</summary>
        bool HouseThink(float now)
        {
            if (!House) return false;
            if (Current is State.Combat or State.Dead or State.Downed or State.Surrender or State.Knocked or State.Flee
                or State.Cower or State.BackOff or State.HeldUp or State.Evade) return false;
            if (!player) return true;

            bool asleep = HouseRole == OccupantRole.Sleeper && Current == State.AtSpot && House.Awareness != HouseAwareness.Alerted;
            if (!asleep && HouseDetect(now)) return true;

            if (House.Alerted && playerHealth && !playerHealth.IsDead)
            {
                HouseAlerted(now);
                return true;
            }
            houseReactAt = -1f;

            if (Current == State.Investigate)
            {
                InvestigateTick(now);
                return true;
            }
            if (Current == State.Hold)
            {
                if (now > stateUntil) ReturnToPost(now);
                return true;
            }
            if (Current == State.Stare)
            {
                // Te miraba desde dentro: si te vas, vuelve a lo suyo.
                if (HouseSuspicion < 0.2f) ReturnToPost(now);
                return true;
            }
            PostOrPatrol(now);
            return true;
        }

        // ---------- Verte ----------

        /// <summary>La sospecha sube mientras te ve; a 1, te ha reconocido. True si ha decidido algo este turno.</summary>
        bool HouseDetect(float now)
        {
            if (!playerHealth || playerHealth.IsDead) return false;
            if (!playerMovement) playerMovement = player.GetComponent<PlayerMovement>();
            var to = player.position - transform.position;
            float dist = to.magnitude;
            bool inside = House.Near(player.position, 0.5f);
            bool sees = PlayerOnFoot() && dist < TrapHouseMath.NoticeRange && InFieldOfView(to) && CanSee(player.position + Vector3.up * 1.3f);
            if (sees)
            {
                bool crouched = playerMovement && playerMovement.Crouching;
                bool running = playerMovement && playerMovement.IsSprinting;
                HouseSuspicion += TrapHouseMath.NoticeRate(dist, inside, House.Awareness, crouched, running)
                                  * PersonalityMath.SuspicionFactor(Personality) * ThinkInterval;
            }
            else HouseSuspicion -= 0.25f * ThinkInterval;
            HouseSuspicion = Mathf.Clamp(HouseSuspicion, 0f, 1.2f);
            if (!sees) return false;

            if (HouseSuspicion >= 1f)
            {
                // Dentro (o con la casa ya en alerta): te ha reconocido. Avisa a los demás y pelea.
                if (inside || House.Alerted)
                {
                    House.Report(player.position, transform.position);
                    if (CanFightPlayer(true)) Engage(playerHealth);
                    else Flee(player.position);
                    return true;
                }
                // Fuera, en la puerta o la ventana: te mira y te avisa, pero no sale a por ti.
                if (Current is State.AtSpot or State.Walking or State.Hold)
                {
                    if (agent.enabled) agent.ResetPath();
                    Current = State.Stare;
                    patrolling = false;
                }
                if (now - warnedAt > 25f && dist < 10f)
                {
                    warnedAt = now;
                    Owner?.Toast(Random.value < 0.5f ? "«Aquí no se te ha perdido nada. Sigue andando»" : "«¿Qué miras? Lárgate»", 2.5f);
                }
                return true;
            }
            if (HouseSuspicion >= 0.45f && Current is State.AtSpot or State.Walking)
            {
                // Algo raro: los guardias se quedan atentos mirando; los demás van a ver qué es (si es dentro).
                if (inside && TrapHouseMath.CanHunt(HouseRole) && HouseRole != OccupantRole.Guard) HouseInvestigate(player.position, false);
                else HouseHold(player.position, 8f);
                return true;
            }
            return false;
        }

        // ---------- Alarma ----------

        void HouseAlerted(float now)
        {
            // Espabilarse (el que duerme, mucho más).
            if (houseReactAt < 0f) houseReactAt = now + TrapHouseMath.ReactionDelay(HouseRole, Random.value);
            if (now < houseReactAt) return;
            if (pistolModel && !pistolModel.activeSelf && HasHeldWeapon) pistolModel.SetActive(true);
            var known = House.LastKnown;
            if (House.TaskFor(this) == HouseTask.Hunt)
            {
                // A buscarle: a donde le vieron por última vez (otra vez si hay noticias nuevas).
                if (Current != State.Investigate || (investigatePos - known).sqrMagnitude > 9f || (investigateArrived && now > investigateLookUntil))
                    HouseInvestigate(known, true);
                else InvestigateTick(now);
                return;
            }
            // Aguantar: en su puesto (vuelve si se había movido), mirando hacia la amenaza.
            if (housePost && (transform.position - housePost.transform.position).sqrMagnitude > 2.5f * 2.5f && (Current != State.Walking || AtWorkStop))
            {
                roundStop = -1; // deja el trabajo
                spot = housePost;
                slot = FreeSlot(housePost.Claim(this));
                agent.speed = runSpeed * 0.8f;
                if (TryGo(slot))
                {
                    Current = State.Walking;
                    walkingSince = now;
                }
                return;
            }
            if (Current == State.Walking && !Arrived()) return;
            Current = State.Hold;
            stateUntil = now + 5f;
            houseFacing = known;
            if (agent.enabled && agent.hasPath) agent.ResetPath();
        }

        /// <summary>Va a mirar <paramref name="where"/> (con la casa en alerta, corriendo y con el arma fuera).</summary>
        public void HouseInvestigate(Vector3 where, bool alerted)
        {
            if (!House || Dead || Current is State.Combat or State.Downed or State.Surrender or State.Knocked) return;
            ReleaseSpot();
            patrolling = false;
            investigating = true;
            investigateArrived = false;
            investigatePos = where;
            houseFacing = where;
            Current = State.Investigate;
            stateUntil = Time.time + 30f;
            agent.speed = alerted ? runSpeed * 0.75f : walkSpeed * 0.9f;
            if (pistolModel && HasHeldWeapon) pistolModel.SetActive(true);
            var goal = where;
            if (NavMesh.SamplePosition(where, out var hit, 2.5f, NavMesh.AllAreas)) goal = hit.position;
            if (!House.Near(goal, TrapHouseMath.LeashMargin) || !TryGo(goal))
            {
                // Fuera de la casa o sin camino: mira hacia allí desde la puerta de su cuarto.
                investigateArrived = true;
                investigateLookUntil = Time.time + TrapHouseMath.InvestigateLookSeconds;
                if (agent.enabled) agent.ResetPath();
            }
        }

        /// <summary>Atento en su puesto, mirando hacia <paramref name="where"/>, durante <paramref name="seconds"/> s.</summary>
        public void HouseHold(Vector3 where, float seconds)
        {
            if (!House || Dead || Current is not (State.AtSpot or State.Walking or State.Hold or State.Stare)) return;
            if (agent.enabled && agent.hasPath && !patrolling) agent.ResetPath();
            patrolling = false;
            Current = State.Hold;
            houseFacing = where;
            stateUntil = Time.time + seconds;
            if (pistolModel && HasHeldWeapon && House.Awareness != HouseAwareness.Calm) pistolModel.SetActive(true);
        }

        void InvestigateTick(float now)
        {
            if (!investigateArrived)
            {
                if (Arrived() || (transform.position - investigatePos).sqrMagnitude < 1.5f * 1.5f || now > stateUntil)
                {
                    investigateArrived = true;
                    investigateLookUntil = now + TrapHouseMath.InvestigateLookSeconds * Random.Range(0.8f, 1.3f);
                    if (agent.enabled) agent.ResetPath();
                }
                return;
            }
            // Mira alrededor: gira poco a poco.
            float yaw = Mathf.Sin(now * 0.9f + GetInstanceID()) * 110f;
            houseFacing = transform.position + Quaternion.Euler(0f, yaw, 0f) * (investigatePos - transform.position + transform.forward * 0.5f).normalized * 3f;
            if (now < investigateLookUntil) return;
            investigating = false;
            if (!House.Alerted) ReturnToPost(now);
        }

        /// <summary>En Update: en guardia o investigando, quieto, mira hacia la amenaza.</summary>
        void HouseFace()
        {
            if (!House) return;
            Face(houseFacing, 220f);
        }

        // ---------- Puesto y ronda ----------

        void ReturnToPost(float now)
        {
            investigating = patrolling = false;
            roundStop = -1;
            if (House.Awareness == HouseAwareness.Calm && pistolModel && !Raider) pistolModel.SetActive(false);
            if (!housePost)
            {
                Current = State.AtSpot;
                stateUntil = float.MaxValue;
                return;
            }
            ReleaseSpot();
            spot = housePost;
            slot = FreeSlot(housePost.Claim(this));
            agent.speed = walkSpeed;
            if (TryGo(slot))
            {
                Current = State.Walking;
                walkingSince = now;
            }
            else Current = State.AtSpot;
        }

        void PostOrPatrol(float now)
        {
            if (Current == State.Walking)
            {
                if (!Arrived() && now - walkingSince < 40f) return;
                if (patrolling)
                {
                    // En un punto de la ronda: se queda un poco y vuelve a su puesto.
                    patrolling = false;
                    Current = State.Hold;
                    houseFacing = transform.position + transform.forward * 3f;
                    stateUntil = now + Random.Range(4f, 8f);
                    return;
                }
                Current = State.AtSpot;
                stateUntil = float.MaxValue;
                if (agent.enabled) agent.ResetPath();
                nextPatrolAt = now + (round ? TrapHouseMath.WorkSeconds(HouseRole, Random.value) : Random.Range(10f, 22f));
                return;
            }
            // De vuelta a su puesto (después de una pelea, o si se ha movido).
            if (housePost && spot != housePost)
            {
                ReturnToPost(now);
                return;
            }
            if (Current is State.Idle)
            {
                Current = State.AtSpot;
                stateUntil = float.MaxValue;
            }
            if (round && Current == State.AtSpot && now > nextPatrolAt)
            {
                NextWorkStop(now);
                return;
            }
            // La ronda: a otro puesto de la casa.
            if (patroller && Current == State.AtSpot && now > nextPatrolAt)
            {
                nextPatrolAt = now + Random.Range(15f, 30f);
                var posts = House.Posts;
                var pick = posts[Random.Range(0, posts.Length)];
                if (pick && pick != housePost && NavMesh.SamplePosition(pick.transform.position, out var hit, 1.5f, NavMesh.AllAreas))
                {
                    ReleaseSpot();
                    agent.speed = walkSpeed * 0.85f;
                    if (TryGo(hit.position))
                    {
                        patrolling = true;
                        Current = State.Walking;
                        walkingSince = now;
                    }
                }
            }
        }

        /// <summary>A la parada siguiente de su recorrido; después de la última, a su puesto (que no suelta mientras tanto).</summary>
        void NextWorkStop(float now)
        {
            int next = roundStop + 1;
            if (next >= round.Stops.Count)
            {
                ReturnToPost(now);
                return;
            }
            nextPatrolAt = now + TrapHouseMath.WorkSeconds(HouseRole, Random.value); // si no hay paso, lo intenta luego
            if (!NavMesh.SamplePosition(round.Stops[next].position, out var hit, 1f, NavMesh.AllAreas) || !TryGo(hit.position)) return;
            roundStop = next;
            agent.speed = walkSpeed * 0.75f;
            Current = State.Walking;
            walkingSince = now;
        }

        // ---------- Pelea en casa ----------

        /// <summary>
        /// En un piso trap no se huye a la calle: se esconde en el sitio del piso más lejos de <paramref name="from"/> al que
        /// llegue; si no hay, se agacha donde está. False si no es de un piso (las casas, como siempre).
        /// </summary>
        bool HouseFlee(Vector3 from)
        {
            if (!House || House.Kind != TrapKind.Apartment) return false;
            var me = transform.position;
            var best = me;
            float bestScore = 0f;
            for (int i = 0; i < 16; i++)
            {
                var local = new Vector3(Random.Range(-0.5f, 0.5f) * House.Size.x, 0f, Random.Range(-0.5f, 0.5f) * House.Size.z);
                var p = House.Center + House.transform.TransformDirection(local);
                p.y = me.y;
                if (!NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas) || !House.Contains(hit.position)) continue;
                // Lejos de la amenaza y mejor sin cruzar todo el piso.
                float score = Vector3.Distance(hit.position, from) - Vector3.Distance(me, from) - 0.3f * Vector3.Distance(hit.position, me);
                if (score <= bestScore || !Reachable(hit.position)) continue;
                best = hit.position;
                bestScore = score;
            }
            if ((bestScore <= 0f || !TryGo(best)) && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
            return true;
        }

        /// <summary>
        /// Desde CombatThink: si ha perdido de vista al jugador más de 3 s, deja de perseguirle; va a mirar donde le vio
        /// (si es en la casa) o se queda en guardia. True si ha dejado el combate.
        /// </summary>
        bool HouseLostSight(float now, bool see)
        {
            if (see || now - lastSeenTime < 3f) return false;
            ReleaseCover();
            SetCrouched(false);
            Target = null;
            if (House.Near(lastSeenPos, TrapHouseMath.LeashMargin)) HouseInvestigate(lastSeenPos, House.Alerted);
            else
            {
                Current = State.Hold;
                houseFacing = lastSeenPos;
                stateUntil = now + 10f;
            }
            return true;
        }

        /// <summary>Los de la casa no salen de ella persiguiendo (lo comprueba SetDestination en combate).</summary>
        bool HouseLeashBlocks(Vector3 goal) => House && Current is State.Combat or State.Investigate && !House.Near(goal, TrapHouseMath.LeashMargin);
    }
}
