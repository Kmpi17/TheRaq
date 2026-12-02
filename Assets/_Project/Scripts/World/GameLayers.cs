namespace GTAChiraq
{
    /// <summary>Capas de física que usa el juego. Los coches van en su propia capa: la cámara no choca con ellos, pero la escalada, la cobertura y las balas sí.</summary>
    public static class GameLayers
    {
        /// <summary>"Ignore Raycast": el jugador.</summary>
        public const int IgnoreRaycast = 2;
        /// <summary>"Vehiculo": todos los coches que se pueden conducir (el del jugador y los aparcados).</summary>
        public const int Vehicle = 6;
        /// <summary>"Personaje": los NPC (la cámara los atraviesa; no tapan la vista de otros NPC).</summary>
        public const int Npc = 7;
        /// <summary>"InteriorSinSol": los interiores lejos del mapa (pisos trap). El sol no los ilumina: sin techo de edificio
        /// encima, se colaba por los bordes de la sombra y el suelo salía a manchas.</summary>
        public const int FarInterior = 8;
    }
}
