using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Atracar a alguien (2026-12-01): va en cada NPC (lo añade <see cref="NpcBrain"/>). De frente y cerca
    /// (<see cref="MuggingMath.Reach"/>), F le atraca: con una pistola en la mano, a punta de pistola (obedecen mucho
    /// más); sin ella, a lo bruto. Lo que pase lo decide <see cref="NpcBrain"/> (<c>NpcBrain.Mugging.cs</c>). Si obedece
    /// levanta las manos y F otra vez abre lo que lleva (<see cref="MugLoot"/>).
    /// </summary>
    public sealed class MugTarget : Interactable
    {
        /// <summary>Su radio justo (va pegado al NPC que atracas).</summary>
        public override float UseReach => radius;

        NpcBrain brain;

        void Awake()
        {
            brain = GetComponent<NpcBrain>();
            radius = MuggingMath.Reach;
        }

        static bool PlayerHasGun(PlayerInteractor p)
        {
            var inv = p ? p.GetComponent<PlayerInventory>() : null;
            var w = inv ? inv.EquippedWeapon : null;
            return w != null && w.UsesAmmo;
        }

        public override string Prompt
        {
            get
            {
                var p = PlayerInteractor.Instance;
                if (brain && brain.BeingMugged) return "F: «¡Suelta todo!» (quitárselo)";
                return PlayerHasGun(p) ? "F: atracarle a punta de pistola" : "F: atracarle";
            }
        }

        public override bool Available
        {
            get
            {
                if (!brain || !brain.CanBeMugged) return false;
                var p = PlayerInteractor.Instance;
                if (!p) return false;
                var move = p.GetComponent<PlayerMovement>();
                if (move && (move.Crouching || move.Locked)) return false; // agachado por detrás es el asesinato
                if (brain.BeingMugged) return true;
                // De frente o de lado, no por la espalda.
                var toPlayer = p.transform.position - transform.position;
                toPlayer.y = 0f;
                return Vector3.Angle(transform.forward, toPlayer) < 120f;
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!brain) return;
            if (brain.BeingMugged) brain.HandOver(player);
            else brain.StartMugging(PlayerHasGun(player));
        }
    }

    /// <summary>
    /// Lo que te da el atracado (el panel de <see cref="LootBox"/>): coges lo que te quepa. Al cerrar, se va corriendo.
    /// </summary>
    public sealed class MugLoot : LootBox
    {
        NpcBrain victim;
        protected override string PanelTitle => "TE LO DA TODO";
        public override string Prompt => "F: ver lo que te da";
        public override bool Available => false; // solo se abre desde el atraco

        public void Fill(NpcBrain victim, Stash contents)
        {
            this.victim = victim;
            Contents = contents;
            radius = MuggingMath.LeaveDistance;
        }

        protected override void OnClosed()
        {
            if (victim) victim.EndMugging(true);
            Destroy(this);
        }
    }
}
