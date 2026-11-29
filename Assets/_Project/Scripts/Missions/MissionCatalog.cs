using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Qué hay que hacer en un paso de misión.</summary>
    public enum StepKind
    {
        /// <summary>Llegar a pie o en coche y quedarse <see cref="MissionStep.Seconds"/> s en el sitio.</summary>
        GoTo,
        /// <summary>Estar dentro de un coche (robado o no).</summary>
        GetCar,
        /// <summary>Llegar al sitio en coche.</summary>
        DriveTo,
        /// <summary>Acabar con los <see cref="MissionStep.Count"/> que salen en el sitio (salen al acercarse).</summary>
        Eliminate,
        /// <summary>Quitarse de encima a la policía (búsqueda a 0).</summary>
        LoseWanted,
    }

    /// <summary>Dónde: un icono del mapa (<see cref="MapBlip"/>) o el centro de un territorio.</summary>
    public readonly struct MissionPlace
    {
        public readonly MapIcon? Icon;
        public readonly Faction Territory;

        MissionPlace(MapIcon? icon, Faction territory)
        {
            Icon = icon;
            Territory = territory;
        }

        public static MissionPlace At(MapIcon icon) => new(icon, Faction.None);
        public static MissionPlace In(Faction territory) => new(null, territory);
        public bool IsNone => Icon == null && Territory == Faction.None;
    }

    public sealed class MissionStep
    {
        public StepKind Kind;
        public string Text;
        public MissionPlace Place;
        public float Radius = 4f;
        public float Seconds;
        public int Count;
        public Faction Enemy;
        /// <summary>Tiempo para hacerlo (0: sin límite).</summary>
        public float TimeLimit;
    }

    public sealed class MissionDef
    {
        public string Id, Title, Briefing, Done;
        public int Reward, Fame;
        /// <summary>Rango musical mínimo para que Teddy te la dé (<see cref="MusicCareer.RankIndex"/>).</summary>
        public int MinRank;
        public readonly List<MissionStep> Steps = new();
    }

    /// <summary>
    /// Los encargos de Teddy, el mánager (ficticio), en orden: se hacen uno detrás de otro desde el móvil del estudio
    /// (<see cref="PlayerPhone"/>, T). Los sitios son iconos del mapa o territorios, así que no dependen de coordenadas.
    /// </summary>
    public static class MissionCatalog
    {
        public static readonly IReadOnlyList<MissionDef> All = Build();

        static List<MissionDef> Build()
        {
            var list = new List<MissionDef>();

            var m1 = new MissionDef
            {
                Id = "carteles", Title = "Que suene en el barrio", Reward = 250, Fame = 40,
                Briefing = "Teddy: «Tengo los carteles del tema. Pégalos donde pasa la gente: la licorería, la de empeños y la tienda de ropa».",
                Done = "Teddy: «Ya se está hablando de ti. Toma lo tuyo».",
            };
            m1.Steps.Add(new MissionStep { Kind = StepKind.GoTo, Place = MissionPlace.At(MapIcon.Market), Radius = 6f, Seconds = 3f, Text = "Pega un cartel en la FOOD & LIQUOR" });
            m1.Steps.Add(new MissionStep { Kind = StepKind.GoTo, Place = MissionPlace.At(MapIcon.Pawn), Radius = 6f, Seconds = 3f, Text = "Pega un cartel en la casa de empeños" });
            m1.Steps.Add(new MissionStep { Kind = StepKind.GoTo, Place = MissionPlace.At(MapIcon.Clothes), Radius = 6f, Seconds = 3f, Text = "Pega un cartel en la tienda de ropa" });
            list.Add(m1);

            var m2 = new MissionDef
            {
                Id = "videoclip", Title = "Un buga para el videoclip", Reward = 400, Fame = 30,
                Briefing = "Teddy: «Para el videoclip hace falta un coche. Consigue uno y tráelo a la puerta de tu torre. Rápido, que el cámara cobra por horas».",
                Done = "Teddy: «Perfecto, queda de lujo en el plano».",
            };
            m2.Steps.Add(new MissionStep { Kind = StepKind.GetCar, Text = "Consigue un coche (mantén F junto a uno aparcado)" });
            m2.Steps.Add(new MissionStep { Kind = StepKind.DriveTo, Place = MissionPlace.At(MapIcon.Home), Radius = 18f, TimeLimit = 150f, Text = "Lleva el coche a la puerta de tu torre" });
            list.Add(m2);

            var m3 = new MissionDef
            {
                Id = "respuesta", Title = "Respuesta a Dunmore", Reward = 800, Fame = 100, MinRank = 1,
                Briefing = "Teddy: «Los de Dunmore han sacado un tema contra ti y están en su esquina riéndose. Ve y que se enteren. Luego quítate a la policía de encima».",
                Done = "Teddy: «Eso ya es noticia en todo el Southside. Vuelve al estudio cuando quieras, hay que grabar».",
            };
            m3.Steps.Add(new MissionStep { Kind = StepKind.Eliminate, Place = MissionPlace.In(Faction.Dunmore), Radius = 12f, Count = 3, Enemy = Faction.Dunmore, Text = "Acaba con los de Dunmore de su esquina" });
            m3.Steps.Add(new MissionStep { Kind = StepKind.LoseWanted, Text = "Quítate a la policía de encima" });
            list.Add(m3);

            return list;
        }

        public static MissionDef Get(int index) => index >= 0 && index < All.Count ? All[index] : null;
    }

    /// <summary>Lógica pura de las misiones (tests en EditMode).</summary>
    public static class MissionMath
    {
        /// <summary>Si un paso "estar en el sitio" está cumplido: dentro del radio (en plano) el tiempo pedido.</summary>
        public static bool Inside(Vector3 player, Vector3 target, float radius)
        {
            player.y = target.y = 0f;
            return (player - target).sqrMagnitude <= radius * radius;
        }

        /// <summary>Puestos para los enemigos alrededor del sitio, repartidos en un corro.</summary>
        public static Vector3 Ring(Vector3 center, int i, int count, float radius)
        {
            float a = (i + 0.5f) / Mathf.Max(1, count) * Mathf.PI * 2f;
            return center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
        }

        /// <summary>A qué distancia del sitio salen los enemigos (para que estén cuando llegues, no antes).</summary>
        public const float SpawnDistance = 70f;

        /// <summary>Tiempo que queda (o null sin límite).</summary>
        public static float? Remaining(float limit, float elapsed) => limit > 0f ? Mathf.Max(0f, limit - elapsed) : null;
    }
}
