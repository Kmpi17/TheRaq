using System;
using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>De qué es un piso trap (2026-12-07): hay uno de cada tipo.</summary>
    public enum TrapFlatKind
    {
        /// <summary>Plantación: naves de cultivo y secado.</summary>
        Grow,
        /// <summary>Almacén: estanterías con paquetes, empaquetado y carga.</summary>
        Warehouse,
        /// <summary>Vivienda, limpia o deteriorada (<see cref="TrapFlat.Worn"/>).</summary>
        Home,
        /// <summary>De actividad: venta por la ventanilla y sala de estar con gente.</summary>
        Activity,
    }

    /// <summary>
    /// La planta de un piso trap (junto a su <see cref="TrapHouse"/>; la pone el generador,
    /// <c>PrototypeSceneBuilder.TrapFlats</c>): el tipo, los cuartos, los espacios y los pasos, en coordenadas locales del
    /// piso. También apaga las luces del piso cuando la cámara está lejos: las principales dan sombras, y las de los
    /// cuatro pisos a la vez no caben con detalle en el atlas de sombras.
    /// </summary>
    public sealed class TrapFlat : MonoBehaviour
    {
        /// <summary>Un paso: la puerta del piso, un vano al pasillo o un paso entre cuartos vecinos.</summary>
        [Serializable]
        public struct Passage
        {
            public string name;
            [Tooltip("Centro del paso, a ras de suelo (local).")]
            public Vector3 center;
            [Tooltip("Dirección en la que se cruza (local).")]
            public Vector3 direction;
            public float width;
        }

        /// <summary>Margen alrededor del piso y su pasillo con las luces encendidas (los pisos van cada 40 m).</summary>
        const float LightsHalfX = 20f, LightsHalfZ = 30f;

        [SerializeField] TrapFlatKind kind;
        [SerializeField] bool worn;
        [SerializeField] Rect[] rooms = new Rect[0];
        [SerializeField] Rect[] spaces = new Rect[0];
        [SerializeField] Passage[] passages = new Passage[0];
        [SerializeField] Light[] lights = new Light[0];

        Transform view;
        float nextCheck;
        bool lit = true;

        public TrapFlatKind Kind => kind;
        /// <summary>Solo en la vivienda: deteriorada en vez de limpia (fijo al generar la escena).</summary>
        public bool Worn => worn;
        /// <summary>Los seis cuartos del plano (x, z locales): el cuarto n es <c>Rooms[n − 1]</c>, aunque esté unido a otro.</summary>
        public IReadOnlyList<Rect> Rooms => rooms;
        /// <summary>Los espacios de verdad: el pasillo (el primero) y los cuartos, con los unidos en uno solo.</summary>
        public IReadOnlyList<Rect> Spaces => spaces;
        /// <summary>Todos los pasos; el primero es la puerta del piso.</summary>
        public IReadOnlyList<Passage> Passages => passages;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(TrapFlatKind kind, bool worn, Rect[] rooms, Rect[] spaces, Passage[] passages, Light[] lights)
        {
            this.kind = kind;
            this.worn = worn;
            this.rooms = rooms;
            this.spaces = spaces;
            this.passages = passages;
            this.lights = lights;
        }

        static readonly List<TrapFlat> active = new();

        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);

        /// <summary>
        /// ¿Está el punto en un piso trap o en su pasillo? <see cref="WeatherSystem"/> apaga ahí el sol: Forward+ no hace
        /// caso de la máscara de capas de las luces y el sol iluminaba las paredes de dentro. En el editor (capturas), busca en la escena.
        /// </summary>
        public static bool AnyAround(Vector3 world)
        {
            if (!Application.isPlaying)
                return Array.Exists(FindObjectsByType<TrapFlat>(FindObjectsSortMode.None), f => f.Around(world));
            foreach (var f in active) if (f.Around(world)) return true;
            return false;
        }

        bool Around(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            return Mathf.Abs(p.x) < LightsHalfX && Mathf.Abs(p.z) < LightsHalfZ;
        }

        void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.25f;
            if (!view)
            {
                if (!Camera.main) return;
                view = Camera.main.transform;
            }
            bool near = Around(view.position);
            if (near == lit) return;
            lit = near;
            foreach (var l in lights) if (l) l.enabled = near;
        }
    }
}
