using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// La policía (docs/npcs/policia.md): el objeto "Policia" con <see cref="WantedSystem"/> y dos coches plantilla,
    /// inactivos, de los que salen las patrullas: el coche patrulla (sedán blanco con franja azul oscura y barra de
    /// luces en el techo; sin escudo, cuadros ni letras de la policía real) y el camuflado de la unidad táctica (sedán
    /// oscuro con luces rojas y azules tras el parabrisas). Los agentes salen de la plantilla de los NPC
    /// (<see cref="NpcPopulation.SpawnPolice"/>). Va después del tráfico: usa su red de calles.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static void BuildPolice(GameObject player)
        {
            var root = new GameObject("Policia");
            var wanted = root.AddComponent<WantedSystem>();
            var patrol = PoliceCarTemplate(root.transform, tactical: false);
            var tactical = PoliceCarTemplate(root.transform, tactical: true);
            var network = Object.FindFirstObjectByType<TrafficNetwork>();
            wanted.Configure(patrol, tactical, network, player.transform);
            EditorUtility.SetDirty(wanted);
        }

        static PoliceCar PoliceCarTemplate(Transform parent, bool tactical)
        {
            var spec = Spec(CarStyle.Sedan);
            var rng = new System.Random(tactical ? 911 : 910);
            Material paint;
            if (tactical) paint = carBodyPaints[0]; // negro
            else
            {
                paint = Mat("CarroceriaPolicia", new Color(0.86f, 0.87f, 0.88f));
                paint.SetFloat("_Smoothness", 0.6f);
                paint.SetFloat("_Metallic", 0.1f);
                EditorUtility.SetDirty(paint);
            }
            var model = CarModel(parent, "Modelo", Vector3.zero, 0f, CarStyle.Sedan, paint, rng, weathered: false);

            var red = EmissiveMat("LuzPoliciaRoja", new Color(1f, 0.08f, 0.06f), 4f);
            var blue = EmissiveMat("LuzPoliciaAzul", new Color(0.1f, 0.25f, 1f), 4f);
            Renderer[] reds, blues;
            float roofY = spec.Roof;
            float roofZ = (spec.CabinRearTop + spec.CabinFrontTop) / 2f;
            if (tactical)
            {
                // Luces escondidas tras el parabrisas, sobre el salpicadero.
                float z = spec.CabinFrontBase - 0.2f, y = spec.Belt + 0.08f;
                reds = new[] { Box("LuzSalpicaderoRoja", model, new Vector3(-0.35f, y, z), new Vector3(0.3f, 0.05f, 0.06f), red, collider: false).GetComponent<Renderer>() };
                blues = new[] { Box("LuzSalpicaderoAzul", model, new Vector3(0.35f, y, z), new Vector3(0.3f, 0.05f, 0.06f), blue, collider: false).GetComponent<Renderer>() };
            }
            else
            {
                // Franja azul oscura a los lados y barra de luces.
                var stripe = Mat("FranjaPolicia", new Color(0.07f, 0.12f, 0.3f));
                float hw = spec.Width / 2f + 0.004f;
                Box("FranjaIzq", model, new Vector3(-hw, spec.Belt - 0.22f, -0.1f), new Vector3(0.01f, 0.16f, spec.Length * 0.8f), stripe, collider: false);
                Box("FranjaDer", model, new Vector3(hw, spec.Belt - 0.22f, -0.1f), new Vector3(0.01f, 0.16f, spec.Length * 0.8f), stripe, collider: false);
                Box("BarraLuces", model, new Vector3(0f, roofY + 0.05f, roofZ), new Vector3(1.25f, 0.08f, 0.3f), carPlastic, collider: false);
                reds = new[] { Box("LuzTechoRoja", model, new Vector3(-0.34f, roofY + 0.13f, roofZ), new Vector3(0.52f, 0.1f, 0.26f), red, collider: false).GetComponent<Renderer>() };
                blues = new[] { Box("LuzTechoAzul", model, new Vector3(0.34f, roofY + 0.13f, roofZ), new Vector3(0.52f, 0.1f, 0.26f), blue, collider: false).GetComponent<Renderer>() };
            }

            var car = MakeDrivable(model, CarStyle.Sedan, tactical ? "PlantillaCamuflado" : "PlantillaPatrulla", parent);
            // Destellos que iluminan alrededor (solo se encienden con la búsqueda).
            Light Glow(string name, Color color, float x)
            {
                var l = new GameObject(name).AddComponent<Light>();
                l.transform.SetParent(car.transform, false);
                l.transform.localPosition = new Vector3(x, (tactical ? spec.Belt : roofY) + 0.4f, roofZ);
                l.type = LightType.Point;
                l.color = color;
                l.range = 11f;
                l.intensity = 4f;
                l.shadows = LightShadows.None;
                l.enabled = false;
                return l;
            }
            var redLight = Glow("DestelloRojo", new Color(1f, 0.1f, 0.08f), -0.4f);
            var blueLight = Glow("DestelloAzul", new Color(0.15f, 0.3f, 1f), 0.4f);
            foreach (var r in reds) r.enabled = false;
            foreach (var b in blues) b.enabled = false;

            var police = car.AddComponent<PoliceCar>();
            police.Configure(reds, blues, redLight, blueLight, tactical);
            EditorUtility.SetDirty(police);
            car.SetActive(false);
            return police;
        }
    }
}
