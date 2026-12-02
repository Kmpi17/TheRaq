using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Atracos a personas (2026-12-01, <see cref="MugTarget"/>). Al atracarle tira su reacción
    /// (<see cref="MuggingMath.React"/>: según si es civil o pandillero, si va armado, si le apuntas con una pistola, el
    /// miedo del barrio y tu respeto):
    /// <list type="bullet">
    /// <item><b>Obedece</b>: manos arriba (<see cref="State.HeldUp"/>) mirándote; F de nuevo y te da lo que lleva
    /// (<see cref="MugLoot"/>). Si dejas de apuntarle y de meterle prisa, o te alejas, se va corriendo.</item>
    /// <item><b>Huye</b>; <b>se resiste</b> (pelea con lo que lleve); o <b>pide ayuda</b> (grita: los de su banda vienen,
    /// los civiles de alrededor huyen y llaman).</item>
    /// </list>
    /// Después, los civiles pueden llamar a la policía (<see cref="Crime.Mugging"/>, más con miedo en el barrio) y los
    /// pandilleros se acuerdan (<see cref="NpcMemory"/>). Todo cuenta para la reputación (<see cref="StreetRep"/>).
    /// </summary>
    public sealed partial class NpcBrain
    {
        public bool BeingMugged => Current == State.HeldUp;
        bool mugGun, mugRobbed;
        float mugPatience;

        public bool CanBeMugged =>
            !Dead && Role != NpcRole.Police && !IsClerk && !InCrew && !House && !Pinned && !Buying
            && Current is State.Idle or State.Walking or State.AtSpot or State.Stare or State.HeldUp or State.Leave;

        /// <summary>Empieza el atraco: decide qué hace.</summary>
        public void StartMugging(bool gun)
        {
            if (!CanBeMugged || BeingMugged) return;
            FindPlayer();
            var territory = FactionCatalog.TerritoryAt(transform.position);
            var r = MuggingMath.React(Role, Armed, gun, StreetRep.Fear(territory), StreetRep.Respect, skill, Random.value);
            mugGun = gun;
            mugRobbed = false;
            NpcAlerts.Report(transform.position, player ? player.gameObject : null, gameObject, 6f);
            switch (r)
            {
                case MugReaction.Comply:
                    ReleaseSpot();
                    if (agent.enabled) agent.ResetPath();
                    Current = State.HeldUp;
                    HandsUp = true;
                    mugPatience = Time.time + MuggingMath.PatienceSeconds;
                    Owner?.Toast(Role == NpcRole.Gang ? "«Vale, vale… tranquilo»" : "«¡No dispares! Toma, toma»", 2.5f);
                    break;
                case MugReaction.Flee:
                    Owner?.Toast("Sale corriendo", 2f);
                    AfterMugging(false);
                    Flee(player ? player.position : transform.position);
                    break;
                case MugReaction.Resist:
                    Grudge = true;
                    Owner?.Toast(Role == NpcRole.Gang ? "«¿A mí? ¿Tú sabes quién soy?»" : "Se te encara", 2.5f);
                    if (Role == NpcRole.Gang) NpcMemory.Remember(Faction, NpcMemory.HitSeconds);
                    Engage(playerHealth);
                    break;
                case MugReaction.CallHelp:
                    Owner?.Toast("«¡SOCORRO! ¡Me están atracando!»", 2.5f);
                    if (Role == NpcRole.Gang && playerHealth)
                    {
                        Grudge = true;
                        NpcMemory.Remember(Faction, NpcMemory.HitSeconds);
                        Shout(playerHealth); // los suyos vienen (NpcBrain.Squad.cs)
                    }
                    // Los de alrededor lo oyen: los civiles huyen y alguno llama.
                    NpcAlerts.Report(transform.position, player ? player.gameObject : null, gameObject, 18f);
                    AfterMugging(false);
                    Flee(player ? player.position : transform.position);
                    break;
            }
        }

        /// <summary>F con las manos arriba: te da lo que lleva.</summary>
        public void HandOver(PlayerInteractor by)
        {
            if (!BeingMugged || mugRobbed) return;
            mugRobbed = true;
            var loot = MuggingMath.Loot(Role, Armed, WeaponId, Armed ? rounds : 0, new System.Random(Random.Range(0, int.MaxValue)));
            // Si te da la pistola, ya no la tiene.
            if (Armed && WeaponId != null && loot.Items.Count(WeaponId) > 0)
            {
                Armed = false;
                if (pistolModel) pistolModel.SetActive(false);
            }
            var box = gameObject.AddComponent<MugLoot>();
            box.Fill(this, loot);
            box.Interact(by);
            StreetRep.OnMugging(FactionCatalog.TerritoryAt(transform.position), Role, Faction);
        }

        /// <summary>Se acabó: se va corriendo (y quizá llama).</summary>
        public void EndMugging(bool robbed)
        {
            if (!BeingMugged) return;
            HandsUp = false;
            Current = State.Idle;
            AfterMugging(robbed || mugRobbed);
            Flee(player ? player.position : transform.position);
        }

        void AfterMugging(bool robbed)
        {
            if (Role != NpcRole.Civilian || !player) return;
            // La víctima llama (según el barrio, y más si hay miedo); el aviso lleva el atraco, no un golpe.
            var territory = FactionCatalog.TerritoryAt(transform.position);
            float chance = PoliceMath.CallChance(territory) + StreetRepMath.FearCallBonus(StreetRep.Fear(territory));
            if (Random.value < chance && callAt <= 0f)
            {
                callAt = Time.time + PoliceMath.CallSeconds(Random.value);
                callCrime = Crime.Mugging;
                callWhere = player.position;
                callVictim = null;
            }
        }

        /// <summary>Con las manos arriba: mira al jugador y aguanta mientras le apunten o esté encima.</summary>
        void MugThink(float now)
        {
            if (!player)
            {
                EndMugging(false);
                return;
            }
            float d = Vector3.Distance(transform.position, player.position);
            bool pressed = (playerCombat && playerCombat.IsAiming && d < 10f) || d < 2.6f || GameUi.MenuOpen;
            if (pressed) mugPatience = Mathf.Max(mugPatience, now + (mugGun ? 2.5f : 1.5f));
            if (d > MuggingMath.LeaveDistance || now > mugPatience) EndMugging(false);
        }
    }
}
