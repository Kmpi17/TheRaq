using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// El armero (2026-12-06, épica «Personalizar las armas de fuego»): un dependiente fijo en su sótano del oeste lejano
    /// (<see cref="ShopInterior.Defends"/>) que no se deja atracar. Si el jugador le apunta con un arma de fuego, dispara
    /// cerca o le pega, deja de atender: saca la escopeta, pelea como uno de Crestline y Crestline se pone en contra
    /// (<see cref="StreetRep.OnGunsmithThreatened"/>).
    /// </summary>
    public sealed partial class NpcBrain
    {
        /// <summary>Se ha vuelto contra el jugador (ya no atiende).</summary>
        public bool DefendingShop { get; private set; }

        /// <summary>Desde ClerkThink: si es el armero y lo amenazan, se defiende. True si ya ha decidido.</summary>
        bool DefendShopThink()
        {
            if (!Shop || !Shop.Defends || Dead) return false;
            bool shotNear = NpcAlerts.Heard(transform.position, 0.5f, gameObject, out var alert) && alert.Gunshot && player
                            && alert.Source && alert.Source.transform == player && (alert.Position - transform.position).sqrMagnitude < 15f * 15f;
            if (!shotNear && !PlayerAimsAtMe()) return false;
            DefendShop();
            return true;
        }

        /// <summary>Deja el mostrador: escopeta, de Crestline, con rencor al jugador, y a pelear.</summary>
        public void DefendShop()
        {
            if (Dead || DefendingShop) return;
            FindPlayer();
            DefendingShop = true;
            Shop = null;
            Stationary = false;
            HandsUp = false;
            Faction = Faction.Crestline;
            Role = NpcRole.Gang;
            Armed = true;
            Grudge = true;
            GiveWeapon(ItemCatalog.Shotgun);
            Morale = 1f;
            if (agent)
            {
                agent.enabled = true;
                agent.Warp(transform.position);
            }
            StreetRep.OnGunsmithThreatened();
            NpcPopulation.Instance?.Toast("El armero saca la escopeta. Crestline no lo va a olvidar.");
            if (playerHealth) Engage(playerHealth);
        }
    }
}
