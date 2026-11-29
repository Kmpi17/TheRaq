using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// La fama en la calle: con rango «Del bloque» o más, la gente que pasa cerca a veces te reconoce y lo dice
    /// (aviso en pantalla y el NPC te mira). Cuanto más rango, más a menudo. Lo añade <see cref="NpcPopulation"/>.
    /// </summary>
    public sealed class StreetFame : MonoBehaviour
    {
        public const float CheckSeconds = 2f, CooldownSeconds = 40f, Range = 7f;

        static readonly string[][] lines =
        {
            new string[0],
            new[] { "«Eh, ¿tú no eres el del bloque que rapea?»", "«Te he visto grabando en el sótano, ¿no?»" },
            new[] { "«¡Ese es el que suena por el barrio!»", "«Tu último tema está sonando en todos los coches, fam»" },
            new[] { "«¡No me lo creo, eres tú! ¿Me firmas?»", "«Mi primo tiene tu tema de tono de llamada»", "«Toda la ciudad está con lo tuyo»" },
            new[] { "«¡LEYENDA! ¡Una foto, por favor!»", "«El Southside es tuyo, bro»", "«Eres el más grande que ha salido de aquí»" },
        };

        /// <summary>Probabilidad de que te reconozcan en cada comprobación según el rango (0: nunca).</summary>
        public static float Chance(int rank) => rank <= 0 ? 0f : Mathf.Min(0.08f * rank, 0.35f);

        public static string Line(int rank, float roll)
        {
            var l = lines[Mathf.Clamp(rank, 0, lines.Length - 1)];
            return l.Length == 0 ? null : l[Mathf.Clamp((int)(roll * l.Length), 0, l.Length - 1)];
        }

        NpcPopulation population;
        Transform player;
        float nextCheck, lastGreet = -1000f;

        public void Configure(NpcPopulation pop, Transform playerTransform)
        {
            population = pop;
            player = playerTransform;
        }

        void Update()
        {
            if (!population || !player || Time.time < nextCheck) return;
            nextCheck = Time.time + CheckSeconds;
            if (Time.time - lastGreet < CooldownSeconds) return;
            var cc = player.GetComponent<CharacterController>();
            if (cc && !cc.enabled) return; // en el coche no te ven la cara
            int rank = MusicCareer.Shared.RankIndex;
            if (Random.value >= Chance(rank)) return;

            NpcBrain best = null;
            float bestSqr = Range * Range;
            foreach (var b in population.Active)
            {
                if (!b || b.Dead || b.IsClerk || b.Role == NpcRole.Police || b.HostileToPlayer) continue;
                if (b.Current != NpcBrain.State.Idle && b.Current != NpcBrain.State.Walking && b.Current != NpcBrain.State.AtSpot) continue;
                float sqr = (b.transform.position - player.position).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = b; }
            }
            if (!best) return;
            lastGreet = Time.time;
            population.Toast(Line(rank, Random.value), 4f);
            var to = player.position - best.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) best.transform.rotation = Quaternion.LookRotation(to);
        }
    }
}
