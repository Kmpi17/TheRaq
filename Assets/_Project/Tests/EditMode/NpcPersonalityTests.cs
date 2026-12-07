using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Personalidades, reacciones a que te apunten y cómo te ve la gente de una trap house (2026-12-02).</summary>
    public class NpcPersonalityTests
    {
        static int Count(bool armed, NpcPersonality p, int allies, float dist, ThreatReaction r)
        {
            int n = 0;
            for (int i = 0; i < 200; i++)
                if (PersonalityMath.AimedAt(armed, p, allies, dist, (i + 0.5f) / 200f) == r) n++;
            return n;
        }

        [Test]
        public void UnarmedNeverFightWhenAimedAt()
        {
            foreach (NpcPersonality p in System.Enum.GetValues(typeof(NpcPersonality)))
            foreach (float d in new[] { 1f, 5f, 15f })
            {
                Assert.AreEqual(0, Count(false, p, 3, d, ThreatReaction.DrawWeapon), $"{p} a {d} m saca el arma sin tenerla");
                Assert.AreEqual(0, Count(false, p, 3, d, ThreatReaction.TakeCover), $"{p} a {d} m");
            }
            Assert.IsFalse(PersonalityMath.UnarmedAttacks(NpcPersonality.Confident, true, false), "el seguro de sí sin provocar no ataca");
            Assert.IsFalse(PersonalityMath.UnarmedAttacks(NpcPersonality.Aggressive, false, false), "sin nada en la mano, tampoco el agresivo");
            Assert.IsTrue(PersonalityMath.UnarmedAttacks(NpcPersonality.Aggressive, true, false));
        }

        [Test]
        public void PersonalitiesReactDifferently()
        {
            // Armado: el agresivo saca el arma mucho más que el cobarde, que se rinde o huye.
            Assert.Greater(Count(true, NpcPersonality.Aggressive, 0, 6f, ThreatReaction.DrawWeapon), Count(true, NpcPersonality.Coward, 0, 6f, ThreatReaction.DrawWeapon) + 80);
            Assert.Greater(Count(true, NpcPersonality.Coward, 0, 6f, ThreatReaction.HandsUp), 60);
            // El defensivo se cubre.
            Assert.Greater(Count(true, NpcPersonality.Defensive, 0, 8f, ThreatReaction.TakeCover), 80);
            // El nervioso puede quedarse helado.
            Assert.Greater(Count(false, NpcPersonality.Nervous, 0, 6f, ThreatReaction.Freeze), 30);
        }

        [Test]
        public void OutnumberedSurrendersMoreAndBackupFightsMore()
        {
            int aloneHands = Count(true, NpcPersonality.Confident, 0, 3f, ThreatReaction.HandsUp);
            int groupHands = Count(true, NpcPersonality.Confident, 3, 3f, ThreatReaction.HandsUp);
            Assert.Greater(aloneHands, groupHands, "solo y encañonado de cerca se rinde más");
            Assert.Greater(Count(true, NpcPersonality.Nervous, 3, 8f, ThreatReaction.DrawWeapon), Count(true, NpcPersonality.Nervous, 0, 8f, ThreatReaction.DrawWeapon));
            // Sin arma, de cerca levanta las manos y de lejos corre.
            Assert.Greater(Count(false, NpcPersonality.Coward, 0, 2f, ThreatReaction.HandsUp), Count(false, NpcPersonality.Coward, 0, 14f, ThreatReaction.HandsUp));
            Assert.Greater(Count(false, NpcPersonality.Coward, 0, 14f, ThreatReaction.Flee), Count(false, NpcPersonality.Coward, 0, 2f, ThreatReaction.Flee));
        }

        [Test]
        public void RollCoversAllAndCiviliansAreNotAggressive()
        {
            var seen = new System.Collections.Generic.HashSet<NpcPersonality>();
            for (int i = 0; i < 100; i++)
            {
                seen.Add(PersonalityMath.Roll(NpcRole.Gang, false, i / 100f));
                Assert.AreNotEqual(NpcPersonality.Aggressive, PersonalityMath.Roll(NpcRole.Civilian, false, i / 100f));
            }
            Assert.AreEqual(5, seen.Count, "los de banda tienen de todo");
            Assert.Less(PersonalityMath.MoraleFactor(NpcPersonality.Coward), PersonalityMath.MoraleFactor(NpcPersonality.Aggressive));
            Assert.Greater(PersonalityMath.SuspicionFactor(NpcPersonality.Aggressive), PersonalityMath.SuspicionFactor(NpcPersonality.Coward));
        }

        [Test]
        public void AimConeNeedsToPointAtHim()
        {
            var shooter = Vector3.zero;
            Assert.IsTrue(PersonalityMath.InAimCone(shooter, Vector3.forward, new Vector3(0.5f, 0f, 10f), 18f, 12f));
            Assert.IsFalse(PersonalityMath.InAimCone(shooter, Vector3.forward, new Vector3(6f, 0f, 10f), 18f, 12f), "a un lado");
            Assert.IsFalse(PersonalityMath.InAimCone(shooter, Vector3.forward, new Vector3(0f, 0f, 25f), 18f, 12f), "demasiado lejos");
            Assert.IsTrue(PersonalityMath.InAimCone(shooter, Vector3.forward, new Vector3(0.6f, 0f, 1.5f), 18f, 12f), "de cerca el cono es más ancho");
        }

        // ---------- Trap houses ----------

        [Test]
        public void HouseNoticesGraduallyAndLessFromOutside()
        {
            float close = TrapHouseMath.NoticeRate(2f, true, HouseAwareness.Calm, false, false);
            float far = TrapHouseMath.NoticeRate(12f, true, HouseAwareness.Calm, false, false);
            Assert.Greater(close, far);
            Assert.Greater(1f / far, 2f, "a 12 m se tarda unos segundos en reconocerte");
            Assert.Less(TrapHouseMath.NoticeRate(4f, false, HouseAwareness.Calm, false, false), TrapHouseMath.NoticeRate(4f, true, HouseAwareness.Calm, false, false), "desde fuera, menos");
            Assert.Less(TrapHouseMath.NoticeRate(6f, true, HouseAwareness.Calm, true, false), TrapHouseMath.NoticeRate(6f, true, HouseAwareness.Calm, false, false), "agachado, menos");
            Assert.Greater(TrapHouseMath.NoticeRate(6f, true, HouseAwareness.Alerted, false, false), TrapHouseMath.NoticeRate(6f, true, HouseAwareness.Calm, false, false), "en alerta, más");
            Assert.AreEqual(0f, TrapHouseMath.NoticeRate(TrapHouseMath.NoticeRange + 1f, true, HouseAwareness.Alerted, false, true));
        }

        [Test]
        public void OnlyOneOrTwoGoHuntingAndTheBossStays()
        {
            Assert.AreEqual(1, TrapHouseMath.Hunters(1, 3));
            Assert.AreEqual(2, TrapHouseMath.Hunters(3, 6));
            Assert.AreEqual(0, TrapHouseMath.Hunters(3, 1), "si queda uno, aguanta");
            Assert.IsFalse(TrapHouseMath.CanHunt(OccupantRole.Boss));
            Assert.IsFalse(TrapHouseMath.CanHunt(OccupantRole.Sleeper));
            Assert.IsFalse(TrapHouseMath.CanHunt(OccupantRole.Grower), "casi nunca va armado");
            Assert.IsTrue(TrapHouseMath.CanHunt(OccupantRole.Lounger));
            Assert.IsTrue(TrapHouseMath.CanHunt(OccupantRole.Packer));
        }
    }

    /// <summary>Peatones y coches (2026-12-02: se tiraban al suelo con el coche muy lejos).</summary>
    public class PedestrianEvadeTests
    {
        static EvadeReaction React(Vector3 npc, Vector3 car, Vector3 vel, float reaction = 0.2f, float composure = 1f, float roll = 0.5f)
        {
            NpcMath.CarApproach(npc, car, vel, out float t, out float miss, out _);
            var flat = npc - car;
            flat.y = 0f;
            return NpcMath.Evade(t, miss, flat.magnitude, new Vector3(vel.x, 0f, vel.z).magnitude, reaction, composure, roll);
        }

        [Test]
        public void FastCarFarAwayDoesNotMakeAnyoneJump()
        {
            // El fallo: a 110 km/h (30 m/s) y a 40 m ya se tiraban.
            Assert.AreEqual(EvadeReaction.None, React(new Vector3(0f, 0f, 40f), Vector3.zero, new Vector3(0f, 0f, 30f)));
            // Ni a 30 m, por rápido que venga.
            Assert.AreEqual(EvadeReaction.None, React(new Vector3(0f, 0f, 30f), Vector3.zero, new Vector3(0f, 0f, 45f)));
            // Despacio y a 25 m (3 s): tampoco.
            Assert.AreEqual(EvadeReaction.None, React(new Vector3(0f, 0f, 25f), Vector3.zero, new Vector3(0f, 0f, 8f)));
        }

        [Test]
        public void DiveOnlyWhenItIsReallyOnTopOfYou()
        {
            Assert.AreEqual(EvadeReaction.Dive, React(new Vector3(0f, 0f, 18f), Vector3.zero, new Vector3(0f, 0f, 30f)));
            Assert.AreEqual(EvadeReaction.Freeze, React(new Vector3(0f, 0f, 18f), Vector3.zero, new Vector3(0f, 0f, 30f), composure: 0f, roll: 0.95f), "sin reflejos se queda helado");
            Assert.AreEqual(EvadeReaction.None, React(new Vector3(0f, 0f, 3f), Vector3.zero, new Vector3(0f, 0f, 30f)), "ya no da tiempo");
        }

        [Test]
        public void SlowerOrFurtherCarsGetCalmerReactions()
        {
            Assert.AreEqual(EvadeReaction.RunAside, React(new Vector3(0f, 0f, 15f), Vector3.zero, new Vector3(0f, 0f, 10f)));
            Assert.AreEqual(EvadeReaction.StepAside, React(new Vector3(0f, 0f, 12f), Vector3.zero, new Vector3(0f, 0f, 6f)));
            // Pasará cerca pero sin darle: se echa atrás si ya está encima; si pasa lejos, nada.
            Assert.AreEqual(EvadeReaction.BackOff, React(new Vector3(2f, 0f, 8f), Vector3.zero, new Vector3(0f, 0f, 10f)));
            Assert.AreEqual(EvadeReaction.None, React(new Vector3(3.2f, 0f, 8f), Vector3.zero, new Vector3(0f, 0f, 10f)));
            // Se aleja o va despacio: nada.
            Assert.AreEqual(EvadeReaction.None, React(new Vector3(0f, 0f, -8f), Vector3.zero, new Vector3(0f, 0f, 10f)));
            Assert.AreEqual(EvadeReaction.None, React(new Vector3(0f, 0f, 3f), Vector3.zero, new Vector3(0f, 0f, 2f)));
        }

        [Test]
        public void ReactionTimeMakesPeopleDifferent()
        {
            // Con el coche a 1.5 s, el rápido corre a un lado y el lento (0.9 s de reacción) ya solo puede tirarse.
            var npc = new Vector3(0f, 0f, 15f);
            Assert.AreEqual(EvadeReaction.RunAside, React(npc, Vector3.zero, new Vector3(0f, 0f, 10f), reaction: 0.15f));
            Assert.AreEqual(EvadeReaction.Dive, React(npc, Vector3.zero, new Vector3(0f, 0f, 10f), reaction: 0.9f));
        }
    }
}
