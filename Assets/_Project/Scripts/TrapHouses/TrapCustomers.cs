using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Los clientes de la ventanilla del piso trap de actividad (2026-12-14; junto a su <see cref="TrapHouse"/>, lo pone
    /// el generador): con el piso funcionando, contigo cerca y el vendedor en su puesto, llega uno cada 20–40 s por la
    /// escalera del pasillo, hasta tres a la vez. Con la alarma, o con el piso saqueado o rehaciéndose, no viene nadie.
    /// Lo que hace cada uno está en <c>NpcBrain.TrapCustomer.cs</c>.
    /// </summary>
    [RequireComponent(typeof(TrapHouse))]
    public sealed class TrapCustomers : MonoBehaviour
    {
        [Tooltip("Por dónde entran y salen (la puerta de la escalera, local).")]
        [SerializeField] Vector3 exit;
        [Tooltip("La ventanilla, adonde miran (local).")]
        [SerializeField] Vector3 hatch;
        [Tooltip("Los sitios de la cola; el primero, delante de la ventanilla (local).")]
        [SerializeField] Vector3[] places = new Vector3[0];

        readonly List<NpcBrain> customers = new();
        TrapHouse house;
        float nextArrival, nextCheck;

        public IReadOnlyList<NpcBrain> Customers => customers;
        public Vector3 Exit => transform.TransformPoint(exit);
        public Vector3 Hatch => transform.TransformPoint(hatch);
        /// <summary>Alarma en la casa: huyen y no llega nadie.</summary>
        public bool Danger => house && house.Alerted;
        /// <summary>¿Se vende ahora? Funcionando, sin alarma, con gente dentro y el vendedor vivo.</summary>
        public bool Selling
        {
            get
            {
                if (!house || house.Alerted || house.State is not (TrapState.Available or TrapState.Discovered)) return false;
                foreach (var o in house.Occupants) if (o && !o.Dead && o.HouseRole == OccupantRole.Seller) return true;
                return false;
            }
        }

        /// <summary>Lo usa el generador.</summary>
        public void Configure(Vector3 exit, Vector3 hatch, Vector3[] places)
        {
            this.exit = exit;
            this.hatch = hatch;
            this.places = places;
        }

        void Awake() => house = GetComponent<TrapHouse>();

        void OnDisable()
        {
            foreach (var c in customers) if (c) c.Pinned = false;
            customers.Clear();
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            for (int i = customers.Count - 1; i >= 0; i--)
            {
                var c = customers[i];
                if (c && !c.Dead) continue;
                if (c) c.Pinned = false; // el cuerpo lo quita la población
                customers.RemoveAt(i);
            }
            if (house.Occupants.Count == 0)
            {
                // Te has ido lejos (o está saqueado y vacío): fuera los que queden y, al volver, el primero llega pronto.
                if (house.State != TrapState.Looted) while (customers.Count > 0) Gone(customers[0]);
                nextArrival = Time.time + TrapHouseMath.CustomerFirst;
                return;
            }
            if (!Selling)
            {
                nextArrival = Mathf.Max(nextArrival, Time.time + TrapHouseMath.CustomerGapMin);
                return;
            }
            if (Time.time < nextArrival || customers.Count >= places.Length) return;
            nextArrival = Time.time + Random.Range(TrapHouseMath.CustomerGapMin, TrapHouseMath.CustomerGapMax);
            Arrive();
        }

        void Arrive()
        {
            var pop = NpcPopulation.Instance;
            if (!pop) return;
            var b = pop.Spawn(Faction.None, NpcRole.Civilian, false, Exit, false, default, transform.eulerAngles.y + 90f);
            if (!b) return;
            b.Pinned = true;
            b.InitTrapCustomer(this);
            customers.Add(b);
        }

        /// <summary>Su sitio en la cola, por orden de llegada; <paramref name="first"/>, el de la ventanilla.</summary>
        public Vector3 PlaceFor(NpcBrain customer, out bool first)
        {
            int ahead = 0;
            foreach (var c in customers)
            {
                if (c == customer) break;
                if (c && c.InTrapQueue) ahead++;
            }
            first = ahead == 0;
            return transform.TransformPoint(places[Mathf.Min(ahead, places.Length - 1)]);
        }

        public bool AtExit(Vector3 world)
        {
            var d = world - Exit;
            d.y = 0f;
            return d.sqrMagnitude < 1f;
        }

        /// <summary>Ha salido por la escalera: se quita.</summary>
        public void Gone(NpcBrain customer)
        {
            customers.Remove(customer);
            if (!customer) return;
            customer.Pinned = false;
            var pop = NpcPopulation.Instance;
            if (pop) pop.Release(customer);
            else Destroy(customer.gameObject);
        }
    }
}
