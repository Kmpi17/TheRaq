using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Salas de tienda hechas en Blender (issue #77). <c>blender/tiendas/</c> escribe <c>Models/Tiendas/&lt;id&gt;.json</c> y
    /// esto las monta dentro del local: mallas, colisiones, luces, dependiente, sitios y el punto de F. Blender pone la
    /// forma; las paredes con collider, el <see cref="IndoorVolume"/> y los componentes los pone el generador. Un local sin
    /// su JSON avisa y se queda con el interior de cajas (<see cref="BuildShopInterior"/>).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        public const string ShopRoomsDir = "Assets/_Project/Models/Tiendas";

        /// <summary>Local con interior: su ficha (docs/estructuras/fichas-tiendas), el centro de su fachada y el lado de la puerta.</summary>
        public sealed class ShopLocal
        {
            public readonly string Id;
            public readonly ShopKind Kind;
            public readonly Vector2 Front;
            /// <summary>La puerta queda a la izquierda vista desde la calle.</summary>
            public readonly bool DoorLeft;

            public ShopLocal(string id, ShopKind kind, float x, float z, bool doorLeft)
            {
                Id = id;
                Kind = kind;
                Front = new Vector2(x, z);
                DoorLeft = doorLeft;
            }
        }

        /// <summary>Los locales con interior de hoy. Uno nuevo necesita su ficha y su fila aquí.</summary>
        public static readonly ShopLocal[] ShopLocals =
        {
            new("licores_franja", ShopKind.Market, 89f, 93f, true),
            new("licores_norte", ShopKind.Market, -127.5f, 301.5f, false),
            new("licores_este", ShopKind.Market, 326f, 409f, false),
            new("licores_plaza", ShopKind.Market, -10f, 432f, false),
            new("gasolinera", ShopKind.GasMart, -149.5f, 113f, true),
            new("pollo_franja", ShopKind.Chicken, 48f, 93f, false),
            new("pollo_este", ShopKind.Chicken, 326f, -9f, false),
            new("pollo_plaza", ShopKind.Chicken, 50f, 462f, true),
            new("alitas_oeste", ShopKind.Wings, -241f, 93f, true),
            new("alitas_norte", ShopKind.Wings, 92.5f, 301.5f, false),
            new("alitas_plaza", ShopKind.Wings, 80f, 414f, true),
            new("alitas_eastgate", ShopKind.Wings, 383f, -164.5f, false),
            new("pizza_norte", ShopKind.Pizza, 38f, 301.5f, false),
            new("pizza_plaza", ShopKind.Pizza, 3f, 462f, false),
            new("pizza_eastgate", ShopKind.Pizza, 383f, -201f, true),
            new("empenos_oeste", ShopKind.Pawn, -224f, 93f, false),
            new("empenos_plaza", ShopKind.Pawn, -10f, 441.5f, true),
            new("dolar_plaza", ShopKind.Dollar, -18f, 462f, false),
            new("dolar_eastgate", ShopKind.Dollar, 383f, -221f, false),
            new("belleza_oeste", ShopKind.Beauty, -208.5f, 93f, false),
            new("belleza_norte", ShopKind.Beauty, -243f, 410f, true),
            new("belleza_plaza", ShopKind.Beauty, 31.5f, 462f, false),
            new("belleza_eastgate", ShopKind.Beauty, 383f, -175.5f, false),
            new("barberia_franja", ShopKind.Barber, 32.5f, 93f, false),
            new("barberia_plaza", ShopKind.Barber, -10f, 422f, true),
            new("barberia_norte", ShopKind.Barber, 128f, 380f, false),
            new("barberia_este", ShopKind.Barber, 388f, 207.5f, false),
            new("bar_lounge", ShopKind.Bar, -168f, 93f, true),
            new("ropa_franja", ShopKind.Clothes, 66f, 93f, false), // solo con ClothingStoreBuilt
        };

        // ---------- Datos (los escribe blender/tiendas/exportar.py) ----------

        /// <summary>
        /// Sala en metros: x a lo ancho (0 en el centro), y hacia arriba (0 en el suelo) y z hacia el fondo (0 en la cara
        /// interior del frente).
        /// </summary>
        [Serializable]
        public class ShopRoomData
        {
            public string id, type;
            public bool doorLeft;
            public float width, depth, height;
            public ShopRoomMaterial[] materials;
            public ShopRoomMesh[] meshes;
            public ShopRoomCollider[] colliders;
            public ShopRoomLamp[] lamps;
            public ShopRoomPoint[] points;

            public ShopRoomPoint Point(string name) => Array.Find(points, p => p.name == name);
        }

        [Serializable]
        public class ShopRoomMaterial
        {
            public string name, texture, color;
            public float glow, alpha, smoothness;
        }

        /// <summary><c>group</c>: «fijo» (paredes, suelo, techo, mostrador) o «detalle».</summary>
        [Serializable]
        public class ShopRoomMesh
        {
            public string group;
            public float[] vertices, normals, uv;
            public int[] triangles, submeshStarts, materials;
        }

        [Serializable]
        public class ShopRoomCollider
        {
            public string name;
            public float[] center, size;
            public bool climb, cover;
        }

        /// <summary><c>flicker</c>: el material del tubo con mal contacto, que parpadea con la luz; vacío, luz fija.</summary>
        [Serializable]
        public class ShopRoomLamp
        {
            public string name, color, flicker;
            public float[] position;
            public float range, intensity;
            public bool shadows;
        }

        /// <summary><c>activity</c> («Sit», «Hangout»): pone un <see cref="NpcSpot"/>; vacía, solo marca el sitio.</summary>
        [Serializable]
        public class ShopRoomPoint
        {
            public string name, activity;
            public float[] position;
            public float yaw;
            public int capacity;
        }

        // ---------- Elegir la sala ----------

        /// <summary>El local de ese tipo con la fachada ahí; null (y avisa) si no tiene ficha.</summary>
        static ShopLocal ShopLocalAt(ShopKind kind, Vector3 front)
        {
            var local = Array.Find(ShopLocals, l => l.Kind == kind && Vector2.Distance(l.Front, new Vector2(front.x, front.z)) < 3f);
            if (local == null) Debug.LogWarning($"El local {kind} de ({front.x:0.#}, {front.z:0.#}) no está en ShopLocals: necesita su ficha y su fila.");
            return local;
        }

        /// <summary>La sala de ese local si está exportada y encaja; si no, avisa y devuelve null.</summary>
        static ShopRoomData ShopRoomFor(ShopLocal local, ShopKind kind, float width, bool doorLeft)
        {
            if (local == null) return null;
            var room = LoadShopRoom(local.Id);
            string problem = room == null ? $"no está {ShopRoomsDir}/{local.Id}.json" : ShopRoomProblem(room, kind, width, doorLeft);
            if (problem == null) return room;
            Debug.LogWarning($"Sala {local.Id}: {problem}. Sale el interior de cajas.");
            return null;
        }

        /// <summary>Lee una sala exportada; null si no existe.</summary>
        public static ShopRoomData LoadShopRoom(string id)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{ShopRoomsDir}/{id}.json");
            return json ? JsonUtility.FromJson<ShopRoomData>(json.text) : null;
        }

        /// <summary>Puntos sin los que el local no funciona (los mismos que exige exportar.py).</summary>
        public static string[] RequiredShopPoints(ShopKind kind) => kind switch
        {
            ShopKind.Barber => new[] { "dependiente" },
            ShopKind.Bar => new[] { "dependiente", "jugador" },
            _ => new[] { "dependiente", "caja", "jugador", "pagar" },
        };

        /// <summary>Por qué esta sala no vale para un local de ese tipo, ancho y puerta; null si vale.</summary>
        public static string ShopRoomProblem(ShopRoomData room, ShopKind kind, float width, bool doorLeft)
        {
            float inside = width - 2f * ShopWallIn;
            if (Mathf.Abs(room.width - inside) > 0.011f) return $"mide {room.width:0.##} m de ancho y el local {inside:0.##}";
            if (room.doorLeft != doorLeft) return "tiene la puerta al otro lado";
            var missing = RequiredShopPoints(kind).Where(n => room.Point(n) == null).ToArray();
            return missing.Length > 0 ? "le faltan los puntos " + string.Join(", ", missing) : null;
        }

        // ---------- Montarla ----------

        /// <summary>Monta la sala en el local: lo mismo que <see cref="BuildShopInterior"/>, con lo que trae el JSON.</summary>
        public static ShopInterior BuildShopRoom(Transform root, ShopRoomData data, float w, float d, float h, float doorX)
        {
            var group = new GameObject("Interior").transform;
            group.SetParent(root, false);

            // Límites de siempre: no dependen del modelo. El de suelo se llama así para que los pasos suenen a suelo duro.
            foreach (var (name, center, size) in ShopWalls(w, d, h, doorX)) ColliderBox(group, name, center, size).AddComponent<SolidVisual>();
            ColliderBox(group, "SueloTienda", new Vector3(0f, ShopFloorTop / 2f, d / 2f), new Vector3(w - 0.04f, ShopFloorTop, d - 0.04f)).AddComponent<SolidVisual>();
            ColliderBox(group, "TejadoCollider", new Vector3(0f, h, d / 2f), new Vector3(w, 0.2f, d));
            OpenShopDoor(group, doorX);
            ShopDoorLink(group, doorX);

            var room = new GameObject("Sala_" + data.id).transform;
            room.SetParent(group, false);
            room.localPosition = new Vector3(0f, ShopFloorTop, ShopWallIn);

            var materials = data.materials.Select(ShopRoomMat).ToArray();
            var renderers = new List<MeshRenderer>();
            foreach (var m in data.meshes)
            {
                var go = new GameObject(m.group == "fijo" ? "Fijo" : "Detalle");
                go.transform.SetParent(room, false);
                go.AddComponent<MeshFilter>().sharedMesh = BlenderMesh($"Sala_{data.id}_{m.group}", m.vertices, m.normals, m.uv, m.triangles, m.submeshStarts);
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = m.materials.Select(i => materials[i]).ToArray();
                renderers.Add(renderer);
            }

            var solids = new GameObject("Colisiones").transform;
            solids.SetParent(room, false);
            foreach (var c in data.colliders)
            {
                var box = ColliderBox(solids, c.name, Vec(c.center), Vec(c.size));
                box.AddComponent<SolidVisual>();
                if (!c.climb) box.AddComponent<NoClimb>();
                if (!c.cover) box.AddComponent<NoCover>();
            }
            SealFurniture(solids); // los muebles cortan la malla de navegación

            foreach (var l in data.lamps)
            {
                var light = new GameObject("Luz_" + l.name).AddComponent<Light>();
                light.transform.SetParent(room, false);
                light.transform.localPosition = Vec(l.position);
                light.type = LightType.Point;
                light.color = HexColor(l.color);
                light.range = l.range;
                light.intensity = l.intensity;
                light.shadows = l.shadows ? LightShadows.Soft : LightShadows.None;
                if (string.IsNullOrEmpty(l.flicker)) continue;
                var tube = materials[Array.FindIndex(data.materials, m => m.name == l.flicker)];
                var lit = renderers.First(r => r.sharedMaterials.Contains(tube));
                light.gameObject.AddComponent<LightFlicker>().Configure(lit, Array.IndexOf(lit.sharedMaterials, tube));
            }

            foreach (var p in data.points)
            {
                if (string.IsNullOrEmpty(p.activity)) ShopPoint(room, "Punto_" + p.name, Vec(p.position), p.yaw);
                else Spot(room, "SitioDentro_" + p.name, Vec(p.position), p.yaw, Enum.Parse<NpcActivity>(p.activity), Mathf.Max(1, p.capacity), 0.4f,
                    civilians: true, gang: true); // ShopLife los ata al horario por el nombre
            }
            // El dependiente y el punto de F, con los nombres que usan ShopInterior y ShopCounterAt.
            var clerk = data.Point("dependiente");
            var post = ShopPoint(group, "PuestoDependiente", room.localPosition + Vec(clerk.position), clerk.yaw);
            var player = data.Point("jugador");
            if (player != null) ShopPoint(group, "PuntoMostrador", room.localPosition + Vec(player.position), player.yaw);

            var roomCenter = new Vector3(0f, 1.6f, d / 2f);
            var roomSize = new Vector3(data.width, 3.2f, data.depth);
            group.gameObject.AddComponent<IndoorVolume>().Configure(roomCenter, roomSize);
            var interior = root.gameObject.AddComponent<ShopInterior>();
            interior.Configure(null, roomCenter, roomSize, post);
            ShopFarSwitch(interior, group, doorX);
            return interior;
        }

        /// <summary>
        /// Paso de los NPC por la puerta: con 1,4 m de hueco, la malla de navegación (radio 0,5 m, vóxel de 0,2) se corta en
        /// el umbral, y este enlace une la acera con la sala.
        /// </summary>
        static void ShopDoorLink(Transform group, float doorX)
        {
            var link = new GameObject("PasoPuerta").AddComponent<NavMeshLink>();
            link.transform.SetParent(group, false);
            link.startPoint = new Vector3(doorX, 0f, -0.9f);
            link.endPoint = new Vector3(doorX, ShopFloorTop, ShopWallIn + 0.9f);
            link.width = 0f;
            link.bidirectional = true;
        }

        /// <summary>Lo que se ve de una sala desde lejos, por la puerta; el resto de «Interior» es detalle y se apaga.</summary>
        static readonly HashSet<string> ShopSeenFromAfar = new()
        {
            "Fijo", "PuertaAbierta",                                                              // salas de Blender
            "ParedIzq", "ParedDer", "ParedFondo", "ParedFrente", "SueloTienda", "Techo", "Fluorescente", // interior de cajas
            "Mostrador", "Encimera",
        };

        /// <summary>Le da a la tienda lo que tiene que apagar de lejos: el detalle y las luces.</summary>
        static void ShopFarSwitch(ShopInterior interior, Transform group, float doorX) =>
            interior.ConfigureFar(group.GetComponentsInChildren<Renderer>(true).Where(r => !ShopSeenFromAfar.Contains(r.name)).ToArray(),
                group.GetComponentsInChildren<Light>(true), new Vector3(doorX, 1f, 0f));

        static Transform ShopPoint(Transform parent, string name, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        static Material ShopRoomMat(ShopRoomMaterial m)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ShopRoomsDir}/{m.texture}.png");
            if (!texture) Debug.LogWarning($"No está {ShopRoomsDir}/{m.texture}.png ({m.name}).");
            var color = HexColor(m.color);
            Material mat;
            if (m.alpha < 1f)
            {
                color.a = m.alpha;
                mat = GlassMat(m.name, color);
                mat.SetShaderPassEnabled("ShadowCaster", false); // el cristal deja pasar la luz
                mat.SetFloat("_SpecularHighlights", 0f);         // sin el redondel blanco de las lámparas
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            else mat = m.glow > 0f ? EmissiveMat(m.name, color, m.glow) : Mat(m.name, color);
            mat.SetTexture("_BaseMap", texture);
            if (m.glow > 0f) mat.SetTexture("_EmissionMap", texture);
            mat.SetFloat("_Smoothness", m.smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Vector3 Vec(float[] v) => new(v[0], v[1], v[2]);

        static Color HexColor(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : throw new FormatException($"Color mal escrito en una sala de tienda: «{hex}»");
    }
}
