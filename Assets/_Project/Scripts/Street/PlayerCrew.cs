using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Tu crew (petición del usuario, 2026-11-29): hasta 3 chavales de tu bloque que te siguen y pelean contigo. Va en
    /// el jugador. Se recluta con F a un pandillero de tu bando (<see cref="CrewRecruit"/>); las plazas dependen de tu
    /// rango (<see cref="StreetMath.CrewSlots"/>: «Del bloque» 1, «Conocido en el barrio» 2, luego 3). Desde el móvil se
    /// les dice que te sigan o que esperen, se les llama y se les despide. Al subirte al coche se suben contigo (se
    /// ocultan) y bajan al bajarte. Si muere uno, se pierde. No se guarda en la partida.
    /// </summary>
    public sealed class PlayerCrew : MonoBehaviour
    {
        readonly List<NpcBrain> members = new();
        VehicleEntry entry;
        bool wasDriving;
        int recruited;

        public IReadOnlyList<NpcBrain> Members => members;
        public int Capacity => StreetMath.CrewSlots(MusicCareer.Shared.RankIndex);
        public bool HasRoom => members.Count < Capacity;

        void Awake() => entry = GetComponent<VehicleEntry>();

        public bool Recruit(NpcBrain b)
        {
            if (!b || b.InCrew || !HasRoom) return false;
            string name = StreetMath.CrewName(recruited++);
            b.JoinCrew(transform, members.Count, name);
            members.Add(b);
            PlayerPhone.Send(name, "Cuenta conmigo. Donde vayas, voy.");
            return true;
        }

        public void Dismiss(NpcBrain b)
        {
            if (!members.Remove(b) || !b) return;
            b.LeaveCrew();
        }

        public void HoldAll(bool hold)
        {
            foreach (var b in members) if (b) b.CrewHold(hold);
        }

        /// <summary>Los que estén lejos aparecen a tu lado (como si llegaran corriendo).</summary>
        public void CallAll()
        {
            int i = 0;
            foreach (var b in members)
            {
                if (!b) continue;
                b.CrewHold(false);
                if (Vector3.Distance(b.transform.position, transform.position) > StreetMath.CrewTeleportDistance) b.WarpNear(SpotNear(i));
                i++;
            }
        }

        void Update()
        {
            for (int i = members.Count - 1; i >= 0; i--)
            {
                var b = members[i];
                if (b && !b.Dead) continue;
                members.RemoveAt(i);
                if (b) PlayerPhone.Send("Tu bloque", $"Han matado a {b.CrewName}. Descansa en paz.");
            }
            bool driving = entry && entry.IsDriving;
            if (driving != wasDriving)
            {
                wasDriving = driving;
                int i = 0;
                foreach (var b in members)
                {
                    if (!b) continue;
                    // Se suben contigo y bajan contigo (no hay asientos: van dentro, sin verse).
                    b.gameObject.SetActive(!driving);
                    if (!driving) b.WarpNear(SpotNear(i++));
                }
            }
        }

        Vector3 SpotNear(int i)
        {
            var p = transform.position - transform.forward * 1.5f + transform.right * (i % 2 == 0 ? 1.4f : -1.4f) - transform.forward * (i / 2);
            return NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) ? hit.position : transform.position;
        }
    }

    /// <summary>
    /// F a un pandillero de tu bloque: «¿Te vienes conmigo?». Si tu rango no da para más, te lo dice
    /// (<see cref="PlayerCrew"/>).
    /// </summary>
    public sealed class CrewRecruit : Interactable
    {
        NpcBrain brain;

        void Awake()
        {
            brain = GetComponent<NpcBrain>();
            radius = 1.8f;
        }

        PlayerCrew Crew => PlayerInteractor.Instance ? PlayerInteractor.Instance.GetComponent<PlayerCrew>() : null;

        public override bool Available
        {
            get
            {
                if (!brain || brain.Dead || brain.InCrew || brain.Raider || brain.Pinned || brain.Role != NpcRole.Gang) return false;
                if (brain.Faction != FactionCatalog.PlayerFaction || brain.HostileToPlayer) return false;
                if (brain.Current is NpcBrain.State.Combat or NpcBrain.State.Flee or NpcBrain.State.Downed or NpcBrain.State.Knocked or NpcBrain.State.Surrender) return false;
                var p = PlayerInteractor.Instance;
                var move = p ? p.GetComponent<PlayerMovement>() : null;
                if (move && move.Crouching) return false; // agachado, F es para acabar con alguien
                return Crew;
            }
        }

        public override string Prompt
        {
            get
            {
                var crew = Crew;
                if (!crew) return "";
                if (crew.Capacity == 0) return $"«Tú aún no eres nadie. Vuelve cuando seas {MusicCareer.RankNames[1]}»";
                if (!crew.HasRoom) return $"«Ya llevas a {crew.Members.Count}. Con más fama, te sigo» ({MusicCareer.RankNames[Mathf.Min(crew.Capacity + 1, MusicCareer.RankNames.Length - 1)]})";
                return "F: «¿Te vienes conmigo?» (reclutar para tu crew)";
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            var crew = Crew;
            if (crew && crew.HasRoom) crew.Recruit(brain);
        }
    }
}
