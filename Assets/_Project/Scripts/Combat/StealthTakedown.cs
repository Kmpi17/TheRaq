using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Asesinato por la espalda (petición del usuario, 2026-11-28, con la animación «Brutal Assassination»): agachado,
    /// detrás de un NPC que no te ha visto venir y a menos de <see cref="Reach"/> m, F lo mata en silencio. El jugador
    /// se coloca detrás, se bloquea y hace el clip (<see cref="PlayerAnimator.PlayAction"/>); el NPC forcejea (clip
    /// «Hit Reaction» si está) y cae a mitad (<see cref="NpcBrain.BeginExecution"/>). No hay disparo: solo se entera
    /// quien vea el cuerpo caer. Va en cada NPC (lo añade <see cref="NpcBrain"/>); <see cref="Interactable.Available"/>
    /// solo es cierto cuando se puede.
    /// </summary>
    public sealed class StealthTakedown : Interactable
    {
        public const float Reach = 1.3f;
        /// <summary>Justo: solo pegado a su espalda.</summary>
        public override float UseReach => radius;
        /// <summary>Ángulo mínimo entre hacia donde mira el NPC y donde está el jugador (180 = justo detrás).</summary>
        public const float BehindAngle = 115f;
        public const string ClipName = "Brutal Assassination";

        NpcBrain brain;
        static JointClip clip;
        static bool clipLooked;

        void Awake()
        {
            brain = GetComponent<NpcBrain>();
            radius = Reach;
        }

        public override string Prompt => "F: acabar con él en silencio";

        /// <summary>Cuánto dura todo (el clip, o 1.8 s si no está horneado) y en qué momento muere (0…1).</summary>
        public static float Duration => Clip ? Mathf.Clamp(Clip.length, 1.2f, 6f) : 1.8f;
        public const float KillAt = 0.55f;

        static JointClip Clip
        {
            get
            {
                if (!clipLooked)
                {
                    clipLooked = true;
                    clip = JointClips.Get(ClipName);
                }
                return clip;
            }
        }

        public override bool Available
        {
            get
            {
                if (!brain || !brain.CanBeTakenDown) return false;
                var player = PlayerInteractor.Instance;
                if (!player) return false;
                var move = player.GetComponent<PlayerMovement>();
                var combat = player.GetComponent<PlayerCombat>();
                if (!move || !move.Crouching || move.Locked || (combat && combat.IsAiming)) return false;
                return TakedownMath.IsBehind(transform.position, transform.forward, player.transform.position, BehindAngle);
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!Available) return;
            var anim = player.GetComponent<PlayerAnimator>();
            var move = player.GetComponent<PlayerMovement>();
            var cc = player.GetComponent<CharacterController>();
            // Detrás de él, mirando a su espalda.
            var back = transform.position - transform.forward * 0.55f;
            back.y = player.transform.position.y;
            if (cc) cc.enabled = false;
            player.transform.SetPositionAndRotation(back, Quaternion.LookRotation(transform.forward));
            if (cc) cc.enabled = true;
            float duration = Duration;
            if (move) move.Locked = true;
            if (anim && Clip) anim.PlayAction(Clip, duration);
            brain.BeginExecution(player.gameObject, duration * KillAt, duration);
            player.StartCoroutine(Release(move, duration));
        }

        static System.Collections.IEnumerator Release(PlayerMovement move, float after)
        {
            yield return new WaitForSeconds(after);
            if (move) move.Locked = false;
        }
    }

    /// <summary>Cuentas del asesinato por la espalda (lógica pura, tests en EditMode).</summary>
    public static class TakedownMath
    {
        /// <summary>¿Está <paramref name="attacker"/> detrás de quien está en <paramref name="victim"/> mirando a <paramref name="victimForward"/>?</summary>
        public static bool IsBehind(Vector3 victim, Vector3 victimForward, Vector3 attacker, float minAngle)
        {
            var to = attacker - victim;
            to.y = 0f;
            var f = new Vector3(victimForward.x, 0f, victimForward.z);
            if (to.sqrMagnitude < 1e-4f || f.sqrMagnitude < 1e-4f) return false;
            return Vector3.Angle(f, to) >= minAngle;
        }
    }
}
