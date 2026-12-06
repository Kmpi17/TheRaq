using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// La calle (petición del usuario, 2026-11-29): el NPC que viene a comprarte en tu esquina
    /// (<see cref="CornerDealing"/>) y el que va contigo en la crew (<see cref="PlayerCrew"/>).
    /// <list type="bullet">
    /// <item><b>Cliente</b> (<see cref="ComeToBuy"/>): va hasta el vendedor, espera a su lado (<see cref="BuyerWaiting"/>)
    /// y, tras comprar (<see cref="FinishBuy"/>), se va. Si se asusta, huye como cualquiera.</item>
    /// <item><b>Crew</b> (<see cref="JoinCrew"/>): no le quita la población (<see cref="Pinned"/>), lleva pistola, te sigue
    /// a unos pasos (o espera donde le digas, <see cref="CrewHold"/>) y pelea con quien vaya a por ti, a por él o a por
    /// los tuyos, y con quien le dispares tú. Acabada la pelea, vuelve a seguirte. Tus tiros no le enfadan.</item>
    /// </list>
    /// </summary>
    public sealed partial class NpcBrain
    {
        Transform buyFrom, crewLeader;
        float buyRepath, crewRepath;
        bool crewHold;
        Vector3 holdPos;
        int crewSlot;

        public bool BuyerWaiting { get; private set; }
        public bool Buying => buyFrom;
        public bool InCrew => crewLeader;
        public bool CrewHolding => crewHold;
        public string CrewName { get; private set; }

        /// <summary>¿Está libre para venir a comprar? (civil, andando o en un sitio, sin miedo).</summary>
        public bool FreeForErrand => Role == NpcRole.Civilian && !Pinned && !IsClerk && !InCrew && !Buying
                                     && Current is State.Idle or State.Walking or State.AtSpot;

        public void ComeToBuy(Transform seller)
        {
            if (!seller) return;
            ReleaseSpot();
            buyFrom = seller;
            BuyerWaiting = false;
            buyRepath = 0f;
            Current = State.Walking;
            walkingSince = Time.time;
            if (agent.enabled) agent.speed = walkSpeed;
        }

        public void FinishBuy()
        {
            buyFrom = null;
            BuyerWaiting = false;
            if (Current is State.Walking or State.Idle or State.AtSpot) Leave();
        }

        /// <summary>Desde Think. True si ha hecho lo suyo de cliente o de crew (no piensa lo demás este turno).</summary>
        bool StreetThink(float now)
        {
            if (InCrew) return CrewThink(now);
            if (!buyFrom) return false;
            // Un tiro o un golpe cerca: se le quitan las ganas (y reacciona como cualquiera).
            if (Current is not (State.Walking or State.Idle or State.AtSpot) || NpcAlerts.Heard(transform.position, 0.5f, gameObject, out _))
            {
                buyFrom = null; // se ha asustado o algo: deja de comprar
                BuyerWaiting = false;
                return false;
            }
            var to = buyFrom.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            BuyerWaiting = d < 2.2f;
            if (BuyerWaiting)
            {
                if (agent.enabled && agent.hasPath) agent.ResetPath();
                if (to.sqrMagnitude > 0.01f) Face(buyFrom.position, 240f);
            }
            else if (now >= buyRepath)
            {
                buyRepath = now + 1f;
                var side = Vector3.Cross(Vector3.up, to.normalized);
                SetDestination(buyFrom.position - to.normalized * 1.3f + side * 0.3f);
            }
            walkingSince = now; // que el Walking normal no se aburra
            return true;
        }

        // ---------- Crew ----------

        public void JoinCrew(Transform leader, int slot, string name)
        {
            crewLeader = leader;
            crewSlot = slot;
            CrewName = name;
            crewHold = false;
            Pinned = true;
            Grudge = false;
            buyFrom = null;
            ReleaseSpot();
            if (!Armed)
            {
                Armed = true;
                WeaponId = ItemCatalog.Pistol;
                WeaponMods = null;
                rounds = MagazineSize;
                MeleeId = null;
                if (pistolModel) WeaponModels.Show(pistolModel.transform, muzzle, WeaponId);
            }
            Morale = Mathf.Max(Morale, 0.9f);
            Current = State.Walking;
            walkingSince = Time.time;
            if (pistolModel) pistolModel.SetActive(false);
        }

        public void LeaveCrew()
        {
            crewLeader = null;
            crewHold = false;
            Pinned = false;
            CrewName = null;
            GoIdle();
        }

        public void CrewHold(bool hold)
        {
            crewHold = hold;
            holdPos = transform.position;
        }

        /// <summary>Lo pone a tu lado (al llamarle desde el móvil o al bajarte del coche).</summary>
        public void WarpNear(Vector3 p)
        {
            if (agent.enabled) agent.Warp(p);
            else transform.position = p;
            crewHold = false;
        }

        bool CrewThink(float now)
        {
            if (Current is State.Combat or State.Downed or State.Surrender or State.Knocked or State.Dead) return false;
            if (Current is State.Flee or State.Cower) Current = State.Walking; // con la crew no se huye
            // Pelea: el que va a por el jefe, a por mí o a por otro de la crew; o al que el jefe está disparando.
            var foe = CrewFoe();
            if (foe)
            {
                Engage(foe);
                return true;
            }
            var leaderPos = crewLeader.position;
            Vector3 goal;
            if (crewHold) goal = holdPos;
            else
            {
                float side = crewSlot % 2 == 0 ? 1f : -1f;
                goal = leaderPos - crewLeader.forward * (1.8f + 0.9f * (crewSlot / 2)) + crewLeader.right * side * 1.3f;
            }
            float d = Vector3.Distance(transform.position, goal);
            if (agent.enabled)
            {
                agent.speed = d > 6f ? runSpeed : walkSpeed;
                if (d > 1.6f && now >= crewRepath)
                {
                    crewRepath = now + 0.5f;
                    SetDestination(goal);
                }
                else if (d <= 1.2f && agent.hasPath) agent.ResetPath();
            }
            if (d <= 1.6f) Face(leaderPos + crewLeader.forward * 6f, 180f);
            Current = State.Walking;
            walkingSince = now;
            return true;
        }

        Health CrewFoe()
        {
            var leaderHealth = crewLeader.GetComponent<Health>();
            Health best = null;
            float bestSqr = 35f * 35f;
            foreach (var b in everyone)
            {
                if (!b || b == this || b.Dead || b.InCrew || !b.Target) continue;
                bool threat = b.Target == leaderHealth || b.Target == health || (b.Target.GetComponent<NpcBrain>() is { InCrew: true });
                if (!threat) continue;
                float sqr = (b.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = b.health;
                }
            }
            if (best) return best;
            // Al que acaba de disparar o pegar el jefe (si no es de la crew).
            if (NpcAlerts.Heard(transform.position, 0.6f, gameObject, out var a) && a.Source && a.Source.transform == crewLeader && a.Target)
            {
                var victim = a.Target.GetComponentInParent<NpcBrain>();
                if (victim && !victim.InCrew && !victim.Dead && victim.Role != NpcRole.Police) return victim.health;
            }
            return null;
        }
    }
}
