using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Ir a los sitios sin quedarse atascado (arreglos del informe de salud del mundo, <c>WorldHealthPlayTests</c>):
    /// <list type="bullet">
    /// <item>Antes de ir a un sitio se calcula el camino (<see cref="TryGo"/>): si no se llega del todo (otra isla de la
    /// malla, un patio cerrado, un tejado), se elige otro sitio en vez de quedarse empujando contra una pared.</item>
    /// <item>Si quiere moverse y en 4 s no avanza medio metro, se replantea (<see cref="Watchdog"/>).</item>
    /// <item>El puesto en una plaza (<see cref="NpcSpot"/>) se aparta si cae dentro de algo (<see cref="FreeSlot"/>), y
    /// quien esté en un sitio que se cierra encima (la persiana de una tienda) se va.</item>
    /// <item><see cref="Remaining"/>: con un camino largo Unity da distancia infinita; entonces vale la recta.</item>
    /// </list>
    /// </summary>
    public sealed partial class NpcBrain
    {
        public const float StuckSeconds = 4f, StuckDistance = 0.5f;
        static NavMeshPath probe;
        static readonly int BlockMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc) | (1 << GameLayers.Vehicle));

        Vector3 progressPos;
        float progressTime;
        /// <summary>Veces que se ha replanteado por atasco (para los tests y el informe).</summary>
        public int Unstuck { get; private set; }

        /// <summary>Lo que le falta por andar; si Unity no lo sabe (infinito), la distancia en recta al destino.</summary>
        public float Remaining
        {
            get
            {
                if (!agent.enabled || !agent.hasPath) return 0f;
                float r = agent.remainingDistance;
                if (!float.IsInfinity(r)) return r;
                var d = agent.destination - transform.position;
                d.y = 0f;
                return d.magnitude;
            }
        }

        /// <summary>Si hay camino completo desde donde está hasta <paramref name="p"/>.</summary>
        bool Reachable(Vector3 p)
        {
            if (!agent.enabled || !agent.isOnNavMesh) return false;
            probe ??= new NavMeshPath();
            return NavMesh.CalculatePath(transform.position, p, NavMesh.AllAreas, probe) && probe.status == NavMeshPathStatus.PathComplete;
        }

        /// <summary>Va a <paramref name="p"/> solo si se puede llegar. Devuelve si ha salido.</summary>
        bool TryGo(Vector3 p)
        {
            if (!Reachable(p)) return false;
            agent.SetPath(probe);
            ResetProgress();
            return true;
        }

        void ResetProgress()
        {
            progressPos = transform.position;
            progressTime = Time.time;
        }

        /// <summary>A qué distancia de la pared se pone quien va a apoyarse, y hasta dónde la busca por detrás de su plaza.</summary>
        const float WallSlotGap = 0.45f, WallSlotReach = 1.5f;
        bool slotByWall; // la plaza está pegada a una pared: hay que llegar justo, no a un paso

        /// <summary>
        /// Esperando o vendiendo, si hay una pared cerca por detrás de la plaza, la plaza se arrima a ella: así se apoya
        /// (<c>NpcAnimator</c>, "Leaning Wall") en vez de quedarse a un metro. Devuelve si la ha arrimado.
        /// </summary>
        static bool WallSlot(NpcSpot s, ref Vector3 slot)
        {
            if (s.Activity is not (NpcActivity.Wait or NpcActivity.Sell)) return false;
            var back = -s.FacingFrom(slot);
            if (!Physics.Raycast(slot + Vector3.up * 1.1f, back, out var wall, WallSlotReach, BlockMask, QueryTriggerInteraction.Ignore)
                || Vector3.Dot(wall.normal, -back) < 0.8f) return false;
            var p = slot + back * (wall.distance - WallSlotGap);
            if (!NavMesh.SamplePosition(p, out var hit, 0.25f, NavMesh.AllAreas) || Blocked(hit.position)) return false;
            slot = hit.position;
            return true;
        }

        static bool Blocked(Vector3 p) =>
            Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.4f, 0.16f, BlockMask, QueryTriggerInteraction.Ignore);

        /// <summary>Un punto libre cerca de <paramref name="p"/> (en la malla y sin nada encima); si no hay, el mismo.</summary>
        static Vector3 FreeSlot(Vector3 p)
        {
            if (!Blocked(p)) return p;
            foreach (float r in new[] { 0.6f, 1.2f, 1.8f })
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (NavMesh.SamplePosition(q, out var hit, 0.5f, NavMesh.AllAreas) && !Blocked(hit.position)) return hit.position;
                }
            return p;
        }

        /// <summary>
        /// Quiere andar y no avanza: el paseo o la plaza se dejan, el que se iba busca otra salida, el que huía se
        /// esconde donde está. A la policía, los dependientes y el combate no se les toca (tienen su propia lógica).
        /// </summary>
        void Watchdog(float now)
        {
            if (Current is not (State.Walking or State.Leave or State.Flee) || !agent.enabled || agent.pathPending || !agent.hasPath || Remaining < 1f)
            {
                ResetProgress();
                return;
            }
            var moved = transform.position - progressPos;
            moved.y = 0f;
            if (moved.sqrMagnitude > StuckDistance * StuckDistance)
            {
                ResetProgress();
                return;
            }
            if (now - progressTime < StuckSeconds) return;
            Unstuck++;
            ResetProgress();
            switch (Current)
            {
                case State.Walking:
                    GoIdle();
                    break;
                case State.Leave:
                    Leave();
                    break;
                case State.Flee:
                    Current = State.Cower;
                    agent.ResetPath();
                    stateUntil = now + Random.Range(4f, 9f);
                    break;
            }
        }
    }
}
