using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Cliente de la ventanilla de un piso trap (2026-12-14, <see cref="TrapCustomers"/>): entra por la escalera del
    /// pasillo del bloque, hace cola, compra unos segundos y se vuelve por donde ha venido. Te mira si te acercas. Con
    /// tiros o la alarma de la casa huye a la escalera; si el peligro está pegado o le corta el paso, se agacha y se
    /// queda. Que le apunten es lo de cualquiera en la calle (<c>NpcBrain.Threat.cs</c>).
    /// </summary>
    public sealed partial class NpcBrain
    {
        enum CustomerStep { Queue, Buying, Going }

        const float CustomerLookRange = 5f;
        TrapCustomers trapQueue;
        CustomerStep customerStep;
        float customerUntil, customerRepath;

        public bool IsTrapCustomer => trapQueue;
        /// <summary>Delante de la ventanilla, comprando.</summary>
        public bool BuyingAtHatch => trapQueue && customerStep == CustomerStep.Buying;
        /// <summary>Sigue en la cola o comprando (no se ha ido ni está asustado).</summary>
        public bool InTrapQueue => trapQueue && !Dead && customerStep != CustomerStep.Going;

        /// <summary>Lo llama <see cref="TrapCustomers"/> al sacarlo.</summary>
        public void InitTrapCustomer(TrapCustomers queue)
        {
            ReleaseSpot();
            trapQueue = queue;
            customerStep = CustomerStep.Queue;
            customerRepath = 0f;
            Current = State.Walking;
            if (agent.enabled) agent.speed = walkSpeed;
        }

        /// <summary>Desde Think, en vez de lo de un civil de la calle. False: no es cliente, o lo lleva otro estado (manos arriba…).</summary>
        bool CustomerThink(float now)
        {
            if (!trapQueue) return false;
            switch (Current)
            {
                case State.Flee:
                    if (trapQueue.AtExit(transform.position)) trapQueue.Gone(this);
                    else if (now > stateUntil) CustomerGoHome();
                    return true;
                case State.Cower:
                    if (trapQueue.Danger) stateUntil = Mathf.Max(stateUntil, now + 2f);
                    else if (now > stateUntil) CustomerGoHome();
                    return true;
                case State.Idle or State.Walking or State.AtSpot or State.Leave:
                    break;
                default:
                    return false;
            }
            if (NpcAlerts.Heard(transform.position, 0.5f, gameObject, out var alert))
            {
                React(alert);
                return true;
            }
            if (trapQueue.Danger)
            {
                Flee(trapQueue.Hatch);
                return true;
            }
            if (customerStep == CustomerStep.Going)
            {
                if (trapQueue.AtExit(transform.position)) trapQueue.Gone(this);
                else if (now > customerRepath) CustomerGoHome();
                return true;
            }
            var place = trapQueue.PlaceFor(this, out bool first);
            var to = place - transform.position;
            to.y = 0f;
            // Con histéresis: una vez parado no se recoloca por unos centímetros.
            if (to.magnitude > (Current == State.AtSpot ? 0.8f : 0.35f))
            {
                customerStep = CustomerStep.Queue;
                Current = State.Walking;
                if (now > customerRepath)
                {
                    customerRepath = now + 1f;
                    SetDestination(place);
                }
                return true;
            }
            if (Current != State.AtSpot)
            {
                Current = State.AtSpot;
                if (agent.enabled) agent.ResetPath();
            }
            if (!first) return true;
            if (customerStep == CustomerStep.Queue)
            {
                customerStep = CustomerStep.Buying;
                customerUntil = now + Random.Range(TrapHouseMath.CustomerBuyMin, TrapHouseMath.CustomerBuyMax);
            }
            else if (now > customerUntil) CustomerGoHome();
            return true;
        }

        /// <summary>De vuelta a la escalera, andando.</summary>
        void CustomerGoHome()
        {
            customerStep = CustomerStep.Going;
            customerRepath = Time.time + 2f;
            Current = State.Leave;
            if (agent.enabled) agent.speed = walkSpeed;
            SetDestination(trapQueue.Exit);
        }

        /// <summary>Desde Flee: a la escalera o, si el peligro está pegado o en medio, al suelo.</summary>
        bool CustomerFlee(Vector3 from)
        {
            if (!trapQueue) return false;
            customerStep = CustomerStep.Going;
            if (TrapHouseMath.CustomerCowers(transform.position, from, trapQueue.Exit))
            {
                Current = State.Cower;
                stateUntil = Time.time + Random.Range(6f, 10f);
                if (agent.enabled) agent.ResetPath();
                return true;
            }
            SetDestination(trapQueue.Exit);
            return true;
        }

        /// <summary>Por fotograma, parado en la cola: mira a la ventanilla, o a ti si estás cerca.</summary>
        void CustomerFace()
        {
            bool near = player && (player.position - transform.position).sqrMagnitude < CustomerLookRange * CustomerLookRange;
            Face(near && !BuyingAtHatch ? player.position : trapQueue.Hatch, 200f);
        }
    }
}
