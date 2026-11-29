using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Esperar al semáforo (petición del usuario, 2026-11-29): un peatón que va andando (o se va) y está a punto de
    /// pisar la calzada (área <see cref="NpcMath.RoadArea"/> de la malla) mira si hay un semáforo cerca
    /// (<see cref="TrafficLight.Nearest"/>, 22 m). Si el muñequito de su dirección no está en verde, se para en el
    /// bordillo hasta que lo esté (como mucho <see cref="NpcMath.CrossingMaxWait"/> s; luego cruza igual, como en
    /// Chicago). Ya en la calzada no se para. Huyendo o peleando no espera.
    /// </summary>
    public partial class NpcBrain
    {
        TrafficLight waitingLight;
        bool waitAlongX, waitingAtLight;
        float waitUntil, nextCrossingCheck;

        /// <summary>Parado en un paso esperando al verde.</summary>
        public bool WaitingAtLight => waitingAtLight;

        bool CrossingWait(float now)
        {
            if (Current is not (State.Walking or State.Leave) || !agent.enabled || !agent.hasPath)
            {
                StopWaitingAtLight();
                return false;
            }
            if (waitingAtLight)
            {
                if (now > waitUntil || !waitingLight || waitingLight.PedestrianSignal(waitAlongX) == WalkSignal.Walk)
                {
                    StopWaitingAtLight();
                    nextCrossingCheck = now + 6f; // ya ha esperado: cruza sin volver a mirar
                    return false;
                }
                return true;
            }
            if (now < nextCrossingCheck) return false;
            nextCrossingCheck = now + 0.4f;
            var pos = transform.position;
            if (OnRoad(pos)) return false; // ya está cruzando
            var dir = agent.steeringTarget - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return false;
            var ahead = dir.magnitude > 2.5f ? pos + dir.normalized * 2.5f : agent.steeringTarget;
            if (!OnRoad(ahead)) return false;
            var light = TrafficLight.Nearest(pos, NpcMath.CrossingLightRange);
            if (!light) return false;
            bool alongX = NpcMath.CrossesAlongX(dir);
            if (light.PedestrianSignal(alongX) == WalkSignal.Walk) return false;
            waitingLight = light;
            waitAlongX = alongX;
            waitingAtLight = true;
            waitUntil = now + NpcMath.CrossingMaxWait;
            agent.isStopped = true;
            return true;
        }

        void StopWaitingAtLight()
        {
            if (!waitingAtLight) return;
            waitingAtLight = false;
            waitingLight = null;
            if (agent.enabled) agent.isStopped = false;
        }

        static bool OnRoad(Vector3 p) => NavMesh.SamplePosition(p, out var hit, 0.5f, 1 << NpcMath.RoadArea) && (hit.position - p).sqrMagnitude < 0.36f;
    }
}
