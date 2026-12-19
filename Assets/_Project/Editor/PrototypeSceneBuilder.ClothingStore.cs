using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// CITY FASHIONS, la tienda de ropa de la franja de negocios (issue #80): su fachada, con un escaparate que sale a la
    /// acera y maniquíes vestidos con prendas que se venden dentro, las persianas con grafitis de noche y el pasillo con
    /// maleza que la separa del pollo. Va tras un interruptor (<see cref="ClothingStoreBuilt"/>) hasta que esté su sala.
    /// Coordenadas locales del local: la fachada en z = 0 y la calle hacia −Z.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>
        /// Construye CITY FASHIONS en lugar del solar y del CHECKS CASHED. Apagado: la tienda no abre hasta tener su sala.
        /// Se enciende con <c>-cityfashions</c> al lanzar Unity; al abrirla se quita el interruptor.
        /// </summary>
        public static bool ClothingStoreBuilt { get; set; } = System.Environment.GetCommandLineArgs().Contains("-cityfashions");

        // Pasillo entre el pollo y la tienda.
        static readonly Rect ClothingStorePassage = Rect.MinMaxRect(54f, 93f, 58f, 102f);
        // Caben 4 en corro: la malla de navegación se queda a ~0,6 m de cada pared.
        static readonly Vector3 ClothingStorePassageSpot = new(56f, 0f, 97f);
        const float ClothingStorePassageRadius = 1.2f;

        // Escaparate: sale de la fachada, del extremo izquierdo hasta el hueco de la puerta.
        const float DisplayLeft = -7.7f, DisplayRight = 5.3f, DisplayDepth = 0.9f;
        const float DisplayFloor = 0.55f, DisplayTop = 2.9f, DisplayRoof = 3.1f;
        const int DisplayPanes = 5;

        /// <summary>Lo que lleva cada maniquí del escaparate y dónde está. Solo prendas que se venden dentro.</summary>
        static readonly (float x, float yaw, string[] clothes)[] Mannequins =
        {
            (-7f, 12f, new[] { "plumifero_negro", "vaqueros_oscuros", "botas_trigo" }),
            (-5.8f, -8f, new[] { "camiseta_blanca", "vaqueros_claros", "altas_rojas" }),
            (-4.3f, 10f, new[] { "universitaria_granate", "pitillo_negro", "zapatillas_blancas" }),
            (-1.8f, 14f, new[] { "sudadera_gris", "chandal_negro", "altas_blancas" }),
            (-0.6f, -12f, new[] { "chaqueta_cuero", "pitillo_lavado", "botas_trabajo" }),
            (0.8f, -6f, new[] { "baloncesto_roja", "pantalon_caqui", "altas_negras" }),
        };

        /// <summary>Pares de la balda del escaparate, de arriba abajo y de izquierda a derecha.</summary>
        static readonly string[] DisplayShoes =
        {
            "altas_rojas", "zapatillas_blancas", "altas_negras", "botas_trigo",
            "altas_blancas", "zapatillas_negras", "botas_sin_atar", "altas_rojas",
            "botas_trabajo", "altas_blancas", "zapatillas_blancas", "altas_negras",
        };

        /// <summary>Todas las prendas que se ven en el escaparate.</summary>
        public static IEnumerable<string> ClothingDisplayItems => Mannequins.SelectMany(m => m.clothes).Concat(DisplayShoes).Distinct();

        // ---------- Fachada ----------

        static void ClothingFront(Transform root, float w, float h)
        {
            var paint = Mat("FrenteRopa", new Color(0.1f, 0.14f, 0.3f));
            float width = DisplayRight - DisplayLeft, cx = (DisplayLeft + DisplayRight) / 2f, cz = -DisplayDepth / 2f;

            // Caja del escaparate: base de piedra, techo, fondo claro iluminado y carpintería metálica.
            Box("ZocaloEscaparate", root, new Vector3(cx, DisplayFloor / 2f, cz), new Vector3(width, DisplayFloor, DisplayDepth), stoneTrim, collider: false);
            Box("TechoEscaparate", root, new Vector3(cx, (DisplayTop + DisplayRoof) / 2f, cz), new Vector3(width + 0.1f, DisplayRoof - DisplayTop, DisplayDepth + 0.1f), paint, collider: false);
            Box("FondoEscaparate", root, new Vector3(cx, (DisplayFloor + DisplayTop) / 2f, -0.1f), new Vector3(width, DisplayTop - DisplayFloor, 0.04f),
                EmissiveMat("FondoEscaparateRopa", new Color(0.78f, 0.74f, 0.64f), 0.35f), collider: false);
            Box("TuboEscaparate", root, new Vector3(cx, DisplayTop - 0.04f, -0.3f), new Vector3(width - 0.6f, 0.05f, 0.1f),
                EmissiveMat("Fluorescente", new Color(0.95f, 0.97f, 1f), 2.2f), collider: false);
            float paneH = DisplayTop - DisplayFloor, paneY = (DisplayFloor + DisplayTop) / 2f, paneW = width / DisplayPanes;
            var glass = GlassMat("CristalEscaparate", new Color(0.75f, 0.85f, 0.88f, 0.12f));
            glass.SetShaderPassEnabled("ShadowCaster", false);
            Box("CristalEscaparate", root, new Vector3(cx, paneY, -DisplayDepth), new Vector3(width, paneH, 0.02f), glass, collider: false);
            foreach (float x in new[] { DisplayLeft, DisplayRight })
                Box("CristalEscaparate", root, new Vector3(x, paneY, cz), new Vector3(0.02f, paneH, DisplayDepth), glass, collider: false);
            for (int i = 0; i <= DisplayPanes; i++)
                Box("MontanteEscaparate", root, new Vector3(DisplayLeft + i * paneW, paneY, -DisplayDepth), new Vector3(0.07f, paneH, 0.07f), ironMat, collider: false);
            Box("MontanteEscaparate", root, new Vector3(cx, DisplayFloor + 0.03f, -DisplayDepth), new Vector3(width, 0.06f, 0.07f), ironMat, collider: false);
            // No se entra, no se escala y, al verse a través, no cubre.
            var solid = ColliderBox(root, "ColisionEscaparate", new Vector3(cx, DisplayRoof / 2f, cz), new Vector3(width, DisplayRoof, DisplayDepth));
            solid.AddComponent<SolidVisual>();
            solid.AddComponent<NoClimb>();
            solid.AddComponent<NoCover>();

            ClothingDisplay(root, paneW);

            // Franja del letrero, por encima del escaparate y la puerta.
            var back = new Color(0.1f, 0.16f, 0.42f);
            Box("FranjaLetrero", root, new Vector3(0f, 3.9f, -0.2f), new Vector3(w - 0.3f, 1.5f, 0.3f), Mat("FranjaRopa", back), collider: false);
            FrontSign(root, SignMat("Letrero_Clothes", "CITY FASHIONS", back, new Color(1f, 0.9f, 0.5f), 70 + (int)ShopKind.Clothes, 0.9f), 4.08f, 1f, -0.36f);
            FrontSign(root, SignMat("Letrero_Clothes2", "JEANS · TEES · COATS · GYM SHOES", back, new Color(0.95f, 0.95f, 0.92f), 92, 0.8f), 3.37f, 0.4f, -0.36f);
            var lamp = new GameObject("LuzLetrero").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = new Vector3(0f, 4.4f, -3.2f);
            lamp.type = LightType.Point;
            lamp.color = new Color(0.85f, 0.88f, 1f);
            lamp.range = 8f;
            lamp.intensity = 0.5f;
            lamp.shadows = LightShadows.None;
            lamp.gameObject.AddComponent<NightLight>(); // apagada de día

            // Cornisa vieja con dentículos bajo el pretil.
            Box("Cornisa", root, new Vector3(0f, h - 0.12f, -0.2f), new Vector3(w + 0.4f, 0.24f, 0.5f), stoneTrim, collider: false);
            for (float x = -w / 2f + 0.3f; x < w / 2f; x += 0.7f)
                Box("Denticulo", root, new Vector3(x, h - 0.33f, -0.12f), new Vector3(0.24f, 0.2f, 0.26f), stoneTrim, collider: false);
        }

        static void FrontSign(Transform root, Material sign, float y, float height, float z) =>
            SignQuad(root, new Vector3(0f, y, z), Vector3.back, height * sign.mainTexture.width / sign.mainTexture.height, height, sign);

        /// <summary>Maniquíes, carteles de rebajas pintados a mano y la balda de zapatillas en la luna de la puerta.</summary>
        static void ClothingDisplay(Transform root, float paneW)
        {
            using (var dresser = new MannequinDresser())
            {
                foreach (var (x, yaw, clothes) in Mannequins)
                {
                    var go = dresser.Mannequin(root, clothes);
                    go.transform.localPosition = new Vector3(x, DisplayFloor, -DisplayDepth / 2f);
                    go.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
                }

                const int rows = 3;
                int perRow = DisplayShoes.Length / rows;
                float x0 = DisplayRight - paneW + 0.15f, step = (paneW - 0.3f) / perRow;
                var board = Mat("BaldaEscaparate", new Color(0.82f, 0.8f, 0.75f));
                for (int r = 0; r < rows; r++)
                {
                    float y = DisplayFloor + 1.45f - r * 0.55f;
                    Box("BaldaZapatillas", root, new Vector3(DisplayRight - paneW / 2f, y - 0.02f, -0.36f), new Vector3(paneW - 0.2f, 0.04f, 0.46f), board, collider: false);
                    for (int i = 0; i < perRow; i++)
                    {
                        var pair = dresser.Shoes(root, DisplayShoes[r * perRow + i]);
                        pair.transform.localPosition = new Vector3(x0 + (i + 0.5f) * step, y, -0.36f);
                        pair.transform.localRotation = Quaternion.Euler(0f, 130f, 0f);
                    }
                }
            }

            var sale = TexturedMat("Cartel_Sale", ProceduralTextures.HandPaintedSale("Cartel_Sale", 93));
            foreach (var (x, y, tilt) in new[] { (-3.15f, 1.75f, -3f), (1.95f, 1.6f, 4f) })
            {
                SignQuad(root, new Vector3(x, y, -DisplayDepth + 0.04f), Vector3.back, 1f, 0.6f, sale);
                var poster = root.GetChild(root.childCount - 1);
                poster.name = "CartelSale";
                poster.localRotation *= Quaternion.Euler(0f, 0f, tilt);
            }
        }

        /// <summary>
        /// Persianas de noche: una abraza el escaparate y otra cierra la puerta, con grafitis. Las enciende y apaga
        /// <see cref="ShopHours"/>; la de la puerta lleva collider.
        /// </summary>
        static GameObject ClothingShutters(Transform root, float w, float doorX)
        {
            var group = new GameObject("PersianaCerrada").transform;
            group.SetParent(root, false);
            float width = DisplayRight - DisplayLeft, cx = (DisplayLeft + DisplayRight) / 2f, z = -DisplayDepth - 0.06f;
            void Slats(string name, Vector3 center, Vector3 size, bool collider) =>
                TexturedBox(name, group, center, size, shopShutter, new Vector2(4f, 3f), collider: collider);
            Slats("PersianaEscaparate", new Vector3(cx, DisplayTop / 2f, z), new Vector3(width + 0.12f, DisplayTop, 0.03f), false);
            foreach (float x in new[] { DisplayLeft - 0.06f, DisplayRight + 0.06f })
                Slats("PersianaLado", new Vector3(x, DisplayTop / 2f, z / 2f), new Vector3(0.03f, DisplayTop, -z), false);
            float doorHalf = w / 2f - doorX;
            Slats("PersianaPuerta", new Vector3(doorX, DisplayRoof / 2f, -0.2f), new Vector3(doorHalf * 2f - 0.1f, DisplayRoof, 0.03f), true);

            // Firmas de lado a lado, de manos distintas.
            foreach (var (x, y, size, mat) in new[] { (-5.4f, 1.5f, 4.2f, 0), (-1f, 1.35f, 4.4f, 1), (3.1f, 1.5f, 3.8f, 3) })
                if (graffitiMats[mat]) WallGraffiti(group, new Vector3(x, y, z - 0.015f), Vector3.back, size, graffitiMats[mat]);
            if (graffitiMats[1]) WallGraffiti(group, new Vector3(doorX, 1.3f, -0.215f), Vector3.back, 1.9f, graffitiMats[1]);
            return group.gameObject;
        }

        /// <summary>
        /// Solo la franja de negocios, suelta en la escena abierta, con la tienda o sin ella (para los tests). No toca el
        /// interruptor.
        /// </summary>
        public static GameObject BuildShopsStripAlone(bool clothingStore)
        {
            bool before = ClothingStoreBuilt;
            ClothingStoreBuilt = clothingStore;
            try
            {
                PrepareCars();
                PrepareVegetation();
                PrepareSnowPiles();
                PrepareHouses();
                var root = new GameObject("Franja");
                BuildShopsStrip(root.transform);
                var spots = new GameObject("SitiosNPC").transform;
                spots.SetParent(root.transform, false);
                foreach (var (name, pos, activity, capacity, radius, faction, covered) in CurrentHabitualSpots())
                    if (name is "SolarNegocios" or "PasilloNegocios")
                        Spot(spots, name, pos, 0f, activity, capacity, radius, civilians: false, gang: true, habitual: true, faction: faction, covered: covered);
                return root;
            }
            finally
            {
                ClothingStoreBuilt = before;
            }
        }

        // ---------- Pasillo ----------

        /// <summary>Maleza pegada a las dos paredes y bolsas al fondo: el centro queda libre para pasar y para el corro.</summary>
        static void BuildClothingStorePassage(Transform parent, System.Random rng)
        {
            var group = new GameObject("PasilloMaleza").transform;
            group.SetParent(parent, false);
            var r = ClothingStorePassage;
            for (float z = r.yMin + 0.5f; z < r.yMax - 0.4f; z += 0.55f)
                foreach (float x in new[] { r.xMin + 0.35f, r.xMax - 0.35f })
                    if (rng.NextDouble() < 0.8)
                        Clump(group, rng, new Vector3(x + Range(rng, -0.15f, 0.2f), LawnTop, z + Range(rng, -0.2f, 0.2f)), 0.4f, 1.1f);
            for (int i = 0; i < 2; i++)
                GarbageBag(group, new Vector3(r.xMax - 0.5f, LawnTop, r.yMax - 1f - i * 0.6f), rng);
        }

        /// <summary>Los sitios habituales de hoy: con la tienda, los de Dunmore del solar pasan al pasillo.</summary>
        static IEnumerable<(string name, Vector3 pos, NpcActivity activity, int capacity, float radius, Faction faction, bool covered)> CurrentHabitualSpots()
        {
            foreach (var (name, pos, activity, capacity, faction, covered) in HabitualSpots)
                if (ClothingStoreBuilt && name == "SolarNegocios")
                    yield return ("PasilloNegocios", ClothingStorePassageSpot, activity, capacity, ClothingStorePassageRadius, faction, covered);
                else
                    yield return (name, pos, activity, capacity, activity == NpcActivity.Sell ? 1.4f : 1.8f, faction, covered);
        }

        // ---------- Maniquíes ----------

        /// <summary>
        /// Viste un cuerpo de personaje con <see cref="PlayerOutfit"/> y saca de él una malla fija: sin huesos, sin cabeza y
        /// con la piel de plástico. Al soltarlo borra el cuerpo.
        /// </summary>
        sealed class MannequinDresser : System.IDisposable
        {
            const string LodSuffix = "_LOD1";
            const float ArmSpread = 9f; // grados que se separan los brazos del cuerpo
            static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

            readonly GameObject body;
            readonly PlayerOutfit outfit;
            readonly Transform model;
            readonly Material plastic;

            public MannequinDresser()
            {
                body = new GameObject("CuerpoManiqui");
                model = new GameObject("Modelo").transform;
                model.SetParent(body.transform, false);
                BuildPlayerBody(model);
                BuildSkinnedBody(model);
                outfit = body.AddComponent<PlayerOutfit>();
                outfit.SetTextures(clothTextures, skinTexture);
                foreach (var (name, side) in new[] { ("HombroIzq", -1f), ("HombroDer", 1f) })
                {
                    var shoulder = FindChild(model, name);
                    if (shoulder) shoulder.localRotation *= Quaternion.Euler(0f, 0f, side * ArmSpread);
                }
                plastic = Mat("ManiquiPlastico", new Color(0.86f, 0.84f, 0.8f));
                plastic.SetFloat("_Smoothness", 0.55f);
            }

            public void Dispose() => Object.DestroyImmediate(body);

            /// <summary>Un maniquí de pie, con los pies en y = 0 y mirando a +Z. De lejos, la malla ligera.</summary>
            public GameObject Mannequin(Transform parent, string[] clothes)
            {
                outfit.Wear(clothes);
                var go = new GameObject("Maniqui");
                go.transform.SetParent(parent, false);
                static bool Visible(string n) => n.StartsWith("Ropa_") || n is "Cuerpo_Torso" or "Cuerpo_Cuello" or "Cuerpo_Brazos" or "Cuerpo_Manos";
                var near = Bake(go.transform, "Cerca", false, Visible);
                var far = Bake(go.transform, "Lejos", true, Visible);
                // Remate del cuello, donde iría la cabeza.
                float top = near.bounds.max.y;
                var cap = Primitive(PrimitiveType.Cylinder, "TapaCuello", go.transform, go.transform.InverseTransformPoint(new Vector3(near.bounds.center.x, top - 0.01f, near.bounds.center.z)),
                    new Vector3(0.11f, 0.012f, 0.11f), plastic, keepCollider: false).GetComponent<Renderer>();
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.12f, new[] { near, cap }), new LOD(0.015f, new[] { far, cap }) });
                lod.RecalculateBounds();
                return go;
            }

            /// <summary>Un par suelto, con la suela en y = 0.</summary>
            public GameObject Shoes(Transform parent, string id)
            {
                outfit.Wear(new[] { id });
                var go = new GameObject("ParZapatillas");
                go.transform.SetParent(parent, false);
                Bake(go.transform, "Par", true, n => n.StartsWith("Ropa_"));
                return go;
            }

            /// <summary>Junta en una malla, por material, las piezas puestas, con los huesos como estén ahora.</summary>
            Renderer Bake(Transform parent, string name, bool light, System.Func<string, bool> include)
            {
                var root = model.Find(SkinnedBodyRoot);
                var all = root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => include(r.name)).ToArray();
                var lightNames = new HashSet<string>(all.Select(r => r.name).Where(n => n.EndsWith(LodSuffix)));
                // Las piezas pequeñas no tienen versión ligera: valen para las dos.
                var pieces = all.Where(r => light ? r.name.EndsWith(LodSuffix) || !lightNames.Contains(r.name + LodSuffix) : !r.name.EndsWith(LodSuffix));

                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new Dictionary<Material, List<int>>();
                var block = new MaterialPropertyBlock();
                foreach (var r in pieces)
                {
                    var mesh = r.sharedMesh;
                    int first = vertices.Count;
                    var toModel = r.bones.Select((b, i) => body.transform.worldToLocalMatrix * b.localToWorldMatrix * mesh.bindposes[i]).ToArray();
                    var v = mesh.vertices;
                    var n = mesh.normals;
                    var weights = mesh.boneWeights;
                    for (int i = 0; i < v.Length; i++)
                    {
                        var bw = weights[i];
                        var p = Vector3.zero;
                        var d = Vector3.zero;
                        foreach (var (bone, weight) in new[] { (bw.boneIndex0, bw.weight0), (bw.boneIndex1, bw.weight1), (bw.boneIndex2, bw.weight2), (bw.boneIndex3, bw.weight3) })
                        {
                            if (weight <= 0f) continue;
                            p += toModel[bone].MultiplyPoint3x4(v[i]) * weight;
                            d += toModel[bone].MultiplyVector(n[i]) * weight;
                        }
                        vertices.Add(p);
                        normals.Add(d.normalized);
                    }
                    uvs.AddRange(mesh.uv);
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        var material = r.name.StartsWith("Cuerpo_") ? plastic : Dyed(r, s, block);
                        if (!triangles.TryGetValue(material, out var list)) triangles[material] = list = new List<int>();
                        list.AddRange(mesh.GetTriangles(s).Select(t => t + first));
                    }
                }

                var baked = new Mesh { name = "Maniqui_" + name };
                baked.SetVertices(vertices);
                baked.SetNormals(normals);
                baked.SetUVs(0, uvs);
                baked.subMeshCount = triangles.Count;
                int sub = 0;
                foreach (var list in triangles.Values) baked.SetTriangles(list, sub++);
                baked.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = baked;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = triangles.Keys.ToArray();
                return renderer;
            }

            /// <summary>El material de la pieza con el color de la prenda, que en el personaje va en un MaterialPropertyBlock.</summary>
            static Material Dyed(Renderer r, int index, MaterialPropertyBlock block)
            {
                var source = r.sharedMaterials[index];
                r.GetPropertyBlock(block, index);
                var color = block.HasColor(BaseColorId) ? block.GetColor(BaseColorId) : Color.white;
                var material = Mat($"Maniqui_{source.name}_{ColorUtility.ToHtmlStringRGB(color)}", color);
                material.CopyPropertiesFromMaterial(source);
                material.SetColor(BaseColorId, color);
                EditorUtility.SetDirty(material);
                return material;
            }
        }
    }
}
