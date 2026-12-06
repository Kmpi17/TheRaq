using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Dependiente de una tienda con interior (<see cref="ShopInterior"/>): un civil fijo detrás del mostrador, sin
    /// NavMeshAgent (no anda). Mira al jugador cuando está dentro; con tiros o golpes cerca se agacha tras el mostrador
    /// un rato; en un atraco (<see cref="ShopRobbery"/>) levanta las manos. No se va ni lo quita la población por
    /// distancia: lo saca y lo quita su tienda.
    /// </summary>
    public sealed partial class NpcBrain
    {
        public ShopInterior Shop { get; private set; }
        /// <summary>Fijo en un sitio sin tienda (el perista, 2026-12-01): se porta como un dependiente.</summary>
        public bool Stationary { get; private set; }
        public bool IsClerk => Shop || Stationary;
        /// <summary>No lo quita la población por distancia ni cuenta en sus cupos (enemigos de una misión).</summary>
        public bool Pinned { get; set; }
        /// <summary>Manos arriba (atraco).</summary>
        public bool HandsUp { get; private set; }

        Vector3 clerkPost, clerkFacing;

        /// <summary>Lo llama <see cref="ShopInterior"/> al sacarlo: lo planta en su sitio, mirando a la tienda.</summary>
        public void InitClerk(ShopInterior shop, Vector3 post, Vector3 facing)
        {
            Shop = shop;
            clerkPost = post;
            clerkFacing = facing;
            ReleaseSpot();
            if (agent) agent.enabled = false;
            transform.SetPositionAndRotation(post, Quaternion.LookRotation(facing));
            Current = State.Idle;
        }

        /// <summary>Lo planta fijo en un sitio sin tienda (el perista): mira a quien se acerca y se agacha con los tiros.</summary>
        public void InitStationary(Vector3 post, Vector3 facing)
        {
            Stationary = true;
            clerkPost = post;
            clerkFacing = facing;
            ReleaseSpot();
            if (agent) agent.enabled = false;
            transform.SetPositionAndRotation(post, Quaternion.LookRotation(facing));
            Current = State.Idle;
        }

        /// <summary>Lo usa el atraco.</summary>
        public void SetHandsUp(bool up)
        {
            if (Dead) return;
            HandsUp = up;
            if (up) Current = State.Idle;
        }

        /// <summary>Se agacha tras el mostrador (tiros, golpes, el atraco que sale mal).</summary>
        public void Duck(float seconds)
        {
            if (Dead) return;
            HandsUp = false;
            Current = State.Cower;
            stateUntil = Mathf.Max(stateUntil, Time.time + seconds);
        }

        void ClerkThink(float now)
        {
            if (DefendShopThink()) return; // el armero: no se atraca (NpcBrain.Gunsmith.cs)
            if (NpcAlerts.Heard(transform.position, 0.5f, gameObject, out var alert) && !HandsUp)
            {
                // Con tiros o golpes cerca (o dentro) se agacha; si ha sido el jugador, lo ha visto: avisa a la policía.
                if ((alert.Position - transform.position).sqrMagnitude < 30f * 30f)
                {
                    if (alert.Source && player && alert.Source.transform == player && Shop && Shop.PlayerInside)
                        WantedSystem.Instance?.Report(alert.Gunshot ? Crime.ShotsFired : Crime.Assault, player.position, ReportSource.Witness);
                    Duck(Random.Range(8f, 14f));
                }
            }
            if (Current == State.Cower && now > stateUntil) Current = State.Idle;
        }

        void ClerkFace()
        {
            if (Current == State.Cower) return;
            // Mira al jugador si está dentro; si no, a la puerta.
            bool close = player && (Shop ? Shop.PlayerInside : Stationary && (player.position - transform.position).sqrMagnitude < 7f * 7f);
            var target = close ? player.position : transform.position + clerkFacing;
            Face(target, 240f);
            if (!close) Looking = false;
        }

        void ClerkHurt()
        {
            if (lastHitByPlayer && player) WantedSystem.Instance?.Report(Crime.Assault, player.position, ReportSource.Witness);
            Duck(Random.Range(10f, 16f));
        }
    }
}
