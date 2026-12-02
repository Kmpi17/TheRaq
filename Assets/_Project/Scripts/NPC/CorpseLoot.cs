namespace GTAChiraq
{
    /// <summary>
    /// Cuerpo de un NPC muerto que se puede registrar con F: abre un panel con lo que llevaba (<see cref="NpcLoot"/>) y su
    /// dinero, y se coge casilla a casilla o todo de golpe. Lo que no cabe en el inventario se queda en el cuerpo.
    /// Lo pone <see cref="NpcBrain"/> al morir; el cuerpo no desaparece hasta que el jugador se aleja (<see cref="NpcPopulation"/>).
    /// El panel y el coger son los de <see cref="LootBox"/> (compartidos con los contenedores de las casas).
    /// </summary>
    public sealed class CorpseLoot : LootBox
    {
        protected override string PanelTitle => "CUERPO";
        public override string Prompt => Empty ? "F: registrar el cuerpo (no lleva nada)" : "F: registrar el cuerpo";

        /// <summary>Lo llama el NPC al morir.</summary>
        public void Fill(Stash contents)
        {
            Contents = contents ?? new Stash(NpcLoot.Slots);
            radius = 1.8f;
        }
    }
}
