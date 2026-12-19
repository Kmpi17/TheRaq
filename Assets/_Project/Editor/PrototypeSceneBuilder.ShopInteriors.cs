using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Interiores de las tiendas que venden algo (petición del usuario, 2026-11-21). Siguiendo la regla de
    /// <c>reglas.md</c> (*Interiores dentro del edificio*), el interior va dentro de la propia caja de <see cref="Storefront"/>,
    /// que se deja hueca solo en ese local: muros sin la cara de la fachada (<see cref="ProceduralMeshes.Box"/> con
    /// <c>openBack</c>), frente pintado en trozos alrededor de un hueco de puerta de verdad y paredes interiores con
    /// collider. Dentro: suelo de baldosas, techo con fluorescentes y luz, mostrador al fondo con el dependiente detrás
    /// (<see cref="ShopInterior"/>) y el género según el tipo. En la de licores y en las de comida, mampara antibalas de
    /// suelo a techo sobre el mostrador con ventanilla giratoria (en el Southside de la época era lo normal): no se
    /// puede disparar al dependiente a través de ella. Coordenadas locales del local: x ∈ [−w/2, w/2], la fachada en
    /// z = 0 mirando a −Z y el fondo en z = d.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const float ShopDoorWidth = 1.4f, ShopDoorHeight = 2.45f;
        const float ShopFloorTop = 0.17f, ShopCeiling = 3.3f;
        const float ShopWallIn = 0.22f; // grosor de muro hasta la cara interior

        static bool HasInterior(ShopKind kind) =>
            kind is ShopKind.Chicken or ShopKind.Wings or ShopKind.Pizza or ShopKind.Market or ShopKind.GasMart
                or ShopKind.Pawn or ShopKind.Dollar or ShopKind.Beauty or ShopKind.Clothes
                or ShopKind.Barber or ShopKind.Bar; // con gente dentro (PrototypeSceneBuilder.Interiors.cs, 2026-11-29)

        /// <summary>
        /// Muros del local con la fachada abierta: caja sin la cara −Z (sin collider), la franja de ladrillo de la
        /// fachada por encima del frente pintado (con los mismos UV que tendría la caja entera) y el frente pintado en
        /// tres trozos alrededor del hueco de la puerta.
        /// </summary>
        static void ShopShell(Transform root, float w, float d, float h, Material facade, Material paint, float doorX)
        {
            var size = new Vector3(w, h, d);
            var tile = new Vector2(ProceduralTextures.FacadeBay, ProceduralTextures.FacadeFloor);
            var walls = new GameObject("Muros");
            walls.transform.SetParent(root, false);
            walls.transform.localPosition = new Vector3(0f, h / 2f, d / 2f);
            walls.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Box("Muros", size, tile, sidesOnly: true, openBack: true);
            walls.AddComponent<MeshRenderer>().sharedMaterial = facade;

            float hw = w / 2f;
            float tilesU = Mathf.Max(1f, Mathf.Round(w / tile.x)), tilesV = Mathf.Max(1f, Mathf.Round(h / tile.y));
            FacadeQuad(root, "MurosFrenteAlto", -hw, hw, 4.1f, h, 0f, facade, x => (x + hw) / w * tilesU, y => y / h * tilesV);

            float dl = doorX - ShopDoorWidth / 2f, dr = doorX + ShopDoorWidth / 2f;
            if (dl > -hw + 0.01f) Box("Frente", root, new Vector3((-hw + dl) / 2f, 2.05f, -0.04f), new Vector3(dl + hw, 4.1f, 0.08f), paint, collider: false);
            if (dr < hw - 0.01f) Box("Frente", root, new Vector3((dr + hw) / 2f, 2.05f, -0.04f), new Vector3(hw - dr, 4.1f, 0.08f), paint, collider: false);
            Box("Frente", root, new Vector3(doorX, (ShopDoorHeight + 4.1f) / 2f, -0.04f), new Vector3(ShopDoorWidth, 4.1f - ShopDoorHeight, 0.08f), paint, collider: false);
            // Jambas: tapan el canto del hueco entre el frente y la pared de dentro.
            foreach (float x in new[] { dl - 0.03f, dr + 0.03f })
                Box("Jamba", root, new Vector3(x, ShopDoorHeight / 2f, 0.07f), new Vector3(0.06f, ShopDoorHeight, 0.32f), ironMat, collider: false);
            Box("Dintel", root, new Vector3(doorX, ShopDoorHeight + 0.03f, 0.07f), new Vector3(ShopDoorWidth + 0.12f, 0.06f, 0.32f), ironMat, collider: false);
        }

        /// <summary>Quad vertical en z mirando a −Z, con los UV que digan <paramref name="u"/> y <paramref name="v"/> (en coordenadas locales).</summary>
        static GameObject FacadeQuad(Transform parent, string name, float x0, float x1, float y0, float y1, float z, Material material,
            System.Func<float, float> u, System.Func<float, float> v)
        {
            if (y1 <= y0 + 0.01f) return null;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(new[] { new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z) });
            mesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetUVs(0, new[] { new Vector2(u(x0), v(y0)), new Vector2(u(x1), v(y0)), new Vector2(u(x1), v(y1)), new Vector2(u(x0), v(y1)) });
            mesh.SetTriangles(new[] { 0, 3, 2, 0, 2, 1 }, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Quad con la textura repetida cada <paramref name="tileW"/> × <paramref name="tileH"/> m, visible desde <paramref name="normal"/>.</summary>
        static GameObject TiledQuad(Transform parent, string name, Vector3 center, Vector3 normal, float width, float height, Material material,
            float tileW, float tileH, bool emissive = false)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = center;
            holder.transform.localRotation = Quaternion.LookRotation(-normal);
            float hw = width / 2f, hh = height / 2f;
            float tu = width / tileW, tv = height / tileH;
            // Mirando a −Z local del holder (que es «normal» en el padre).
            var q = FacadeQuad(holder.transform, name, -hw, hw, -hh, hh, 0f, material, x => (x + hw) / width * tu, y => (y + hh) / height * tv);
            q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return holder;
        }

        /// <summary>
        /// Paredes, suelo, techo, luz, mostrador y género. Devuelve el componente <see cref="ShopInterior"/> (el horario lo
        /// pone <see cref="ShopLife"/>) y deja un hijo «PuntoMostrador» donde va el <see cref="ShopCounter"/>.
        /// </summary>
        static ShopInterior BuildShopInterior(Transform root, ShopKind kind, float w, float d, float h, float doorX)
        {
            var p = root.position;
            var rng = new System.Random(4100 + (int)kind * 37 + Mathf.RoundToInt(p.x * 7f + p.z * 13f));
            var group = new GameObject("Interior").transform;
            group.SetParent(root, false);
            float hw = w / 2f;
            float ix0 = -hw + ShopWallIn, ix1 = hw - ShopWallIn, iz0 = ShopWallIn, iz1 = d - ShopWallIn;
            float iw = ix1 - ix0;
            bool food = kind is ShopKind.Chicken or ShopKind.Wings or ShopKind.Pizza;
            bool liquor = kind is ShopKind.Market or ShopKind.GasMart;

            // ---------- Cáscara: paredes con collider, suelo, techo y luz ----------
            var wallColor = kind switch
            {
                ShopKind.Beauty => new Color(0.86f, 0.74f, 0.8f),
                ShopKind.Pawn => new Color(0.62f, 0.6f, 0.52f),
                ShopKind.Dollar => new Color(0.82f, 0.86f, 0.78f),
                ShopKind.Barber => new Color(0.88f, 0.88f, 0.86f),
                ShopKind.Bar => new Color(0.32f, 0.17f, 0.12f),
                _ when food => new Color(0.86f, 0.8f, 0.62f),
                _ => new Color(0.84f, 0.82f, 0.74f),
            };
            var wall = Mat($"ParedTienda_{kind}", wallColor);
            float dl = doorX - ShopDoorWidth / 2f, dr = doorX + ShopDoorWidth / 2f;
            foreach (var (name, center, size) in ShopWalls(w, d, h, doorX)) Box(name, group, center, size, wall);
            ColliderBox(group, "TejadoCollider", new Vector3(0f, h, d / 2f), new Vector3(w, 0.2f, d));

            var (fa, fb) = kind switch
            {
                ShopKind.Pawn => (new Color(0.55f, 0.5f, 0.42f), new Color(0.35f, 0.32f, 0.28f)),
                ShopKind.Beauty => (new Color(0.92f, 0.9f, 0.88f), new Color(0.55f, 0.3f, 0.42f)),
                ShopKind.Barber => (new Color(0.92f, 0.92f, 0.9f), new Color(0.08f, 0.08f, 0.09f)),
                ShopKind.Bar => (new Color(0.3f, 0.19f, 0.11f), new Color(0.22f, 0.13f, 0.08f)),
                _ when food => (new Color(0.75f, 0.2f, 0.15f), new Color(0.9f, 0.88f, 0.82f)),
                _ => (new Color(0.88f, 0.87f, 0.82f), new Color(0.45f, 0.45f, 0.44f)),
            };
            var floorMat = TexturedMat($"SueloTienda_{kind}", ProceduralTextures.FloorTiles($"SueloTienda_{kind}", fa, fb, 90 + (int)kind));
            TexturedBox("SueloTienda", group, new Vector3(0f, ShopFloorTop / 2f, d / 2f), new Vector3(w - 0.04f, ShopFloorTop, d - 0.04f), floorMat,
                Vector2.one * ProceduralTextures.FloorTileSize);
            Box("Techo", group, new Vector3(0f, ShopCeiling + 0.05f, d / 2f), new Vector3(iw, 0.1f, iz1 - iz0), Mat("TechoTienda", new Color(0.8f, 0.79f, 0.75f)), collider: false);
            var tube = EmissiveMat("Fluorescente", new Color(0.95f, 0.97f, 1f), 2.2f);
            for (float x = ix0 + 1.2f; x < ix1 - 0.8f; x += 2.4f)
                for (float z = iz0 + 1.3f; z < iz1 - 0.6f; z += 2.6f)
                    Box("Fluorescente", group, new Vector3(x, ShopCeiling - 0.02f, z), new Vector3(1.2f, 0.04f, 0.3f), tube, collider: false);
            int lights = w > 12f ? 2 : 1;
            for (int i = 0; i < lights; i++)
            {
                var l = new GameObject("LuzTienda").AddComponent<Light>();
                l.transform.SetParent(group, false);
                l.transform.localPosition = new Vector3(lights == 1 ? 0f : (i == 0 ? -w / 4f : w / 4f), ShopCeiling - 0.35f, d * 0.45f);
                l.type = LightType.Point;
                l.color = kind == ShopKind.Bar ? new Color(1f, 0.72f, 0.45f) : new Color(0.92f, 0.96f, 1f); // el bar, cálido y en penumbra
                l.range = Mathf.Max(w / lights, d) * 0.95f;
                l.intensity = kind == ShopKind.Bar ? 1.2f : 1.8f;
                l.shadows = LightShadows.None;
            }

            OpenShopDoor(group, doorX);

            // La barbería no tiene mostrador: sillones, espejo y sillas de espera (PrototypeSceneBuilder.Interiors.cs).
            if (kind == ShopKind.Barber)
            {
                var barber = BarberRoom(group, rng, ix0, ix1, iz0, iz1, doorX);
                var room = root.gameObject.AddComponent<ShopInterior>();
                room.Configure(null, new Vector3(0f, 1.6f, (iz0 + iz1) / 2f), new Vector3(iw, 3.2f, iz1 - iz0), barber);
                ShopFarSwitch(room, group, doorX);
                return room;
            }

            // ---------- Mostrador al fondo, a lo ancho; el dependiente detrás ----------
            float cz = iz1 - 2.3f;              // cara de los clientes
            float serviceX = Mathf.Clamp(-doorX * 0.25f, ix0 + 1.5f, ix1 - 1.5f);
            var counterMat = kind is ShopKind.Pawn or ShopKind.Bar ? Mat("MostradorMadera", new Color(0.3f, 0.2f, 0.12f)) : Mat("MostradorLaminado", new Color(0.55f, 0.52f, 0.48f));
            float counterH = kind == ShopKind.Pawn ? 0.85f : 1.04f;
            Box("Mostrador", group, new Vector3(0f, ShopFloorTop + counterH / 2f, cz + 0.35f), new Vector3(iw, counterH, 0.7f), counterMat);
            if (kind == ShopKind.Pawn)
            {
                // Vitrina de cristal encima: joyas y relojes.
                var glass = GlassMat("CristalVitrina", new Color(0.8f, 0.88f, 0.9f, 0.18f));
                var vitrine = Box("Vitrina", group, new Vector3(0f, ShopFloorTop + counterH + 0.17f, cz + 0.35f), new Vector3(iw, 0.34f, 0.7f), glass);
                vitrine.AddComponent<NoCover>();
                var gold = EmissiveMat("JoyaOro", new Color(0.95f, 0.75f, 0.25f), 0.6f);
                var silver = EmissiveMat("JoyaPlata", new Color(0.82f, 0.83f, 0.86f), 0.4f);
                for (float x = ix0 + 0.4f; x < ix1 - 0.3f; x += 0.35f)
                    Box("Joya", group, new Vector3(x, ShopFloorTop + counterH + 0.03f, cz + 0.2f + (float)rng.NextDouble() * 0.3f), new Vector3(0.14f, 0.03f, 0.1f), rng.Next(2) == 0 ? gold : silver, collider: false);
            }
            else Box("Encimera", group, new Vector3(0f, ShopFloorTop + counterH + 0.02f, cz + 0.33f), new Vector3(iw, 0.04f, 0.8f), Mat("EncimeraGris", new Color(0.38f, 0.38f, 0.4f)), collider: false);
            float topY = ShopFloorTop + counterH + (kind == ShopKind.Pawn ? 0.34f : 0.04f);
            Box("Caja", group, new Vector3(serviceX + 0.55f, topY + 0.13f, cz + 0.4f), new Vector3(0.4f, 0.26f, 0.35f), Mat("CajaRegistradora", new Color(0.15f, 0.15f, 0.16f)), collider: false);

            if (food || liquor)
            {
                // Mampara antibalas de la encimera al techo, con la ventanilla giratoria delante del dependiente.
                var plexi = GlassMat("MamparaAntibalas", new Color(0.78f, 0.86f, 0.86f, 0.2f));
                var pane = Box("MamparaAntibalas", group, new Vector3(0f, (topY + ShopCeiling) / 2f, cz + 0.08f), new Vector3(iw, ShopCeiling - topY, 0.04f), plexi);
                pane.AddComponent<NoClimb>();
                pane.AddComponent<NoCover>();
                for (float x = ix0 + 1.5f; x < ix1 - 0.5f; x += 1.5f)
                    Box("MamparaMarco", group, new Vector3(x, (topY + ShopCeiling) / 2f, cz + 0.08f), new Vector3(0.05f, ShopCeiling - topY, 0.07f), ironMat, collider: false);
                Primitive(PrimitiveType.Cylinder, "VentanillaGiratoria", group, new Vector3(serviceX, topY + 0.18f, cz + 0.08f), new Vector3(0.55f, 0.18f, 0.55f), Mat("Cromado", new Color(0.8f, 0.8f, 0.82f)), keepCollider: false);
            }

            // Sitio del dependiente (mirando a la tienda) y del mostrador interactivo (delante, del lado del cliente).
            var post = new GameObject("PuestoDependiente").transform;
            post.SetParent(group, false);
            post.localPosition = new Vector3(serviceX, ShopFloorTop, iz1 - 1.05f);
            post.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var service = new GameObject("PuntoMostrador").transform;
            service.SetParent(group, false);
            service.localPosition = new Vector3(serviceX, 0.2f, cz - 0.55f);

            // ---------- Género ----------
            float farSide = doorX > 0f ? -1f : 1f;           // la pared lateral lejos de la puerta
            float farWallX = farSide < 0f ? ix0 : ix1;
            // Zona de clientes: z de iz0 a cz. Góndola en medio, en el lado contrario a la puerta.
            float gx0 = doorX > 0f ? ix0 + 1.3f : dr + 0.9f, gx1 = doorX > 0f ? dl - 0.9f : ix1 - 1.3f;
            float midZ = (iz0 + cz) / 2f;

            switch (kind)
            {
                case ShopKind.Bar:
                    BarRoom(group, rng, ix0, ix1, iz0, iz1, cz, doorX, serviceX);
                    break;
                case ShopKind.Market:
                case ShopKind.GasMart:
                    BackShelf(group, ProceduralTextures.ShelfKind.Bottles, $"Estante_Botellas", ix0, ix1, iz1, 1.15f, 3.05f);
                    if (gx1 - gx0 > 1.2f) Gondola(group, ProceduralTextures.ShelfKind.Groceries, gx0, gx1, midZ, 1.6f);
                    Cooler(group, farWallX, farSide, iz0 + 0.5f, cz - 0.4f);
                    WallSign(group, "Cartel_NoLoiteringTienda", new[] { "NO LOITERING" }, new Vector3(doorX, 2.85f, iz0 + 0.01f), Vector3.forward, 1.6f);
                    WallSign(group, "Cartel_Loteria", new[] { "LOTTERY", "CIGARETTES" }, new Vector3(serviceX - 1.6f, 2.6f, cz + 0.12f), Vector3.back, 1.4f);
                    break;

                case ShopKind.Chicken:
                case ShopKind.Wings:
                case ShopKind.Pizza:
                {
                    // Cocina detrás: freidoras, horno o calentador; la carta iluminada encima.
                    var steel = Mat("ChapaGalvanizada", new Color(0.55f, 0.56f, 0.57f));
                    for (float x = ix0 + 0.6f; x < ix1 - 0.6f; x += 1.1f)
                    {
                        Box(kind == ShopKind.Pizza ? "Horno" : "Freidora", group, new Vector3(x, ShopFloorTop + 0.45f, iz1 - 0.4f), new Vector3(0.9f, 0.9f, 0.7f), steel, collider: false);
                        Box("Aceite", group, new Vector3(x, ShopFloorTop + 0.91f, iz1 - 0.4f), new Vector3(0.7f, 0.02f, 0.5f), Mat("AceiteFreidora", new Color(0.35f, 0.22f, 0.05f)), collider: false);
                    }
                    var menu = kind switch
                    {
                        ShopKind.Pizza => new[] { "SLICE 2.50", "WHOLE PIE 12", "WINGS 6 PC 5.99", "POP 1.50" },
                        ShopKind.Wings => new[] { "WINGS 6 PC 5.99", "WINGS 10 PC 8.99", "FRIES 2.50", "POP 1.50" },
                        _ => new[] { "4 PC CHICKEN 5.99", "FISH DINNER 7.99", "FRIES 2.50", "POP 1.50" },
                    };
                    WallSign(group, $"Carta_{kind}", menu, new Vector3(0f, 2.6f, iz1 - 0.01f), Vector3.back, Mathf.Min(4f, iw - 1f), 1.1f, maxHeight: 1.1f);
                    // Calentador iluminado encima del mostrador, detrás de la mampara.
                    Box("Calentador", group, new Vector3(serviceX - 1.3f, topY + 0.3f, cz + 0.45f), new Vector3(1f, 0.55f, 0.5f), EmissiveMat("CalentadorLuz", new Color(1f, 0.7f, 0.35f), 1.2f), collider: false);
                    // Repisa con taburetes en la pared lateral.
                    Box("Repisa", group, new Vector3(farWallX - farSide * 0.2f, ShopFloorTop + 1.05f, midZ), new Vector3(0.4f, 0.05f, cz - iz0 - 1.2f), counterMat, collider: false);
                    for (float z = iz0 + 1f; z < cz - 0.8f; z += 1.1f)
                        Primitive(PrimitiveType.Cylinder, "Taburete", group, new Vector3(farWallX - farSide * 0.65f, ShopFloorTop + 0.37f, z), new Vector3(0.36f, 0.37f, 0.36f), Mat("TapizadoRojo", new Color(0.55f, 0.08f, 0.06f)), keepCollider: true);
                    break;
                }

                case ShopKind.Pawn:
                {
                    // Pared del fondo: panel de fieltro con pistolas, guitarras y teles.
                    Box("PanelArmas", group, new Vector3(serviceX, 1.9f, iz1 - 0.03f), new Vector3(2.2f, 1.1f, 0.04f), Mat("FieltroRojo", new Color(0.4f, 0.06f, 0.06f)), collider: false);
                    var gunMat = Mat("PistolaExpuesta", new Color(0.08f, 0.08f, 0.09f));
                    for (int i = 0; i < 6; i++)
                    {
                        float gx = serviceX - 0.75f + (i % 3) * 0.75f, gy = 2.2f - (i / 3) * 0.5f;
                        Box("Pistola", group, new Vector3(gx, gy, iz1 - 0.07f), new Vector3(0.32f, 0.1f, 0.04f), gunMat, collider: false);
                        Box("Culata", group, new Vector3(gx - 0.1f, gy - 0.1f, iz1 - 0.07f), new Vector3(0.08f, 0.16f, 0.04f), gunMat, collider: false);
                    }
                    var guitarColors = new[] { new Color(0.6f, 0.15f, 0.08f), new Color(0.08f, 0.08f, 0.1f), new Color(0.75f, 0.55f, 0.25f) };
                    for (float x = ix0 + 0.6f; x < serviceX - 1.5f; x += 0.7f)
                    {
                        int gc = rng.Next(3);
                        var gm = Mat($"Guitarra_{gc}", guitarColors[gc]);
                        Box("Guitarra", group, new Vector3(x, 1.7f, iz1 - 0.08f), new Vector3(0.38f, 0.5f, 0.08f), gm, collider: false);
                        Box("Mastil", group, new Vector3(x, 2.25f, iz1 - 0.08f), new Vector3(0.06f, 0.65f, 0.04f), Mat("MaderaOscura", new Color(0.2f, 0.12f, 0.06f)), collider: false);
                    }
                    var tv = Mat("CarcasaTele", new Color(0.12f, 0.12f, 0.13f));
                    var screen = Mat("PantallaApagada", new Color(0.05f, 0.06f, 0.07f));
                    for (float x = serviceX + 1.6f; x < ix1 - 0.4f; x += 0.85f)
                        for (int row = 0; row < 2; row++)
                        {
                            float y = 1.45f + row * 0.7f;
                            Box("Tele", group, new Vector3(x, y, iz1 - 0.3f), new Vector3(0.7f, 0.5f, 0.45f), tv, collider: false);
                            Box("Pantalla", group, new Vector3(x, y, iz1 - 0.53f), new Vector3(0.6f, 0.4f, 0.01f), screen, collider: false);
                        }
                    Box("BaldaTeles", group, new Vector3((serviceX + 1.6f + ix1) / 2f, 1.18f, iz1 - 0.3f), new Vector3(Mathf.Max(0.5f, ix1 - serviceX - 1.6f), 0.04f, 0.5f), Mat("MetalGris", new Color(0.4f, 0.4f, 0.42f)), collider: false);
                    // Estanterías de cachivaches en el lado de los clientes.
                    if (gx1 - gx0 > 1.2f) JunkShelf(group, gx0, gx1, midZ, rng);
                    WallSign(group, "Cartel_CompramosOro", new[] { "WE BUY GOLD", "LOANS" }, new Vector3(farWallX - farSide * 0.01f, 2.5f, midZ), Vector3.right * -farSide, 1.8f);
                    break;
                }

                case ShopKind.Dollar:
                case ShopKind.Clothes: // hasta que tenga su sala
                {
                    BackShelf(group, ProceduralTextures.ShelfKind.Groceries, "Estante_Dolar", ix0, ix1, iz1, 1.1f, 3.0f);
                    // Burras de ropa colgada en la zona de clientes y estante de ropa doblada en la pared lateral.
                    if (gx1 - gx0 > 1.2f)
                    {
                        ClothesRack(group, gx0, gx1, midZ - 0.8f, rng);
                        ClothesRack(group, gx0, gx1, midZ + 0.8f, rng);
                    }
                    BackShelfSide(group, ProceduralTextures.ShelfKind.Groceries, "Estante_Lateral", farWallX, farSide, iz0 + 0.4f, cz - 0.3f);
                    break;
                }

                case ShopKind.Beauty:
                {
                    BackShelf(group, ProceduralTextures.ShelfKind.Beauty, "Estante_Belleza", ix0, ix1, iz1, 1.1f, 3.0f);
                    BackShelfSide(group, ProceduralTextures.ShelfKind.Beauty, "Estante_BellezaLateral", farWallX, farSide, iz0 + 0.4f, cz - 0.3f);
                    if (gx1 - gx0 > 1.2f) Gondola(group, ProceduralTextures.ShelfKind.Beauty, gx0, gx1, midZ, 1.5f);
                    // Cabezas de maniquí con peluca sobre el mostrador.
                    var skin = Mat("Maniqui", new Color(0.55f, 0.38f, 0.28f));
                    var wig = Mat("Peluca", new Color(0.08f, 0.06f, 0.05f));
                    for (int i = 0; i < 3; i++)
                    {
                        float x = serviceX - 1.8f + i * 0.5f;
                        Primitive(PrimitiveType.Sphere, "Maniqui", group, new Vector3(x, topY + 0.2f, cz + 0.4f), new Vector3(0.18f, 0.24f, 0.2f), skin, keepCollider: false);
                        Primitive(PrimitiveType.Sphere, "Peluca", group, new Vector3(x, topY + 0.27f, cz + 0.43f), new Vector3(0.21f, 0.22f, 0.22f), wig, keepCollider: false);
                    }
                    break;
                }
            }

            // Carteles en las paredes.
            var posters = new[] { Mat("CartelAmarillo", new Color(0.9f, 0.8f, 0.2f)), Mat("CartelRojo", new Color(0.75f, 0.12f, 0.1f)), Mat("CartelBlanco", new Color(0.9f, 0.9f, 0.86f)) };
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(ix0 + 0.5f, ix1 - 0.5f, (float)rng.NextDouble());
                if (Mathf.Abs(x - doorX) < 1.1f) continue;
                Box("CartelInterior", group, new Vector3(x, 1.6f + (float)rng.NextDouble() * 0.8f, iz0 + 0.01f), new Vector3(0.5f + (float)rng.NextDouble() * 0.3f, 0.7f, 0.01f), posters[rng.Next(posters.Length)], collider: false);
            }

            var interior = root.gameObject.AddComponent<ShopInterior>();
            interior.Configure(null, new Vector3(0f, 1.6f, (iz0 + iz1) / 2f), new Vector3(iw, 3.2f, iz1 - iz0), post);
            ShopFarSwitch(interior, group, doorX);
            return interior;
        }

        /// <summary>Paredes de dentro del local, con el hueco de la puerta (las de cajas y las de las salas de Blender).</summary>
        static List<(string name, Vector3 center, Vector3 size)> ShopWalls(float w, float d, float h, float doorX)
        {
            const float t = ShopWallIn - 0.02f, fz = 0.02f + t / 2f;
            float hw = w / 2f, dl = doorX - ShopDoorWidth / 2f, dr = doorX + ShopDoorWidth / 2f;
            var walls = new List<(string, Vector3, Vector3)>
            {
                ("ParedIzq", new Vector3(-hw + 0.02f + t / 2f, h / 2f, d / 2f), new Vector3(t, h, d - 0.04f)),
                ("ParedDer", new Vector3(hw - 0.02f - t / 2f, h / 2f, d / 2f), new Vector3(t, h, d - 0.04f)),
                ("ParedFondo", new Vector3(0f, h / 2f, d - 0.02f - t / 2f), new Vector3(w - 0.04f, h, t)),
                ("ParedFrente", new Vector3(doorX, (ShopDoorHeight + h) / 2f, fz), new Vector3(ShopDoorWidth, h - ShopDoorHeight, t)),
            };
            if (dl > -hw + ShopWallIn) walls.Add(("ParedFrente", new Vector3((-hw + 0.02f + dl) / 2f, h / 2f, fz), new Vector3(dl - (-hw + 0.02f), h, t)));
            if (dr < hw - ShopWallIn) walls.Add(("ParedFrente", new Vector3((dr + hw - 0.02f) / 2f, h / 2f, fz), new Vector3(hw - 0.02f - dr, h, t)));
            return walls;
        }

        /// <summary>Puerta de cristal abierta hacia dentro, pegada a la pared del frente.</summary>
        static void OpenShopDoor(Transform group, float doorX)
        {
            float swing = doorX > 0f ? -1f : 1f, hinge = doorX - swing * ShopDoorWidth / 2f;
            Box("PuertaAbierta", group, new Vector3(hinge + swing * 0.04f, ShopDoorHeight / 2f, ShopWallIn + 0.55f),
                new Vector3(0.04f, ShopDoorHeight - 0.05f, 1.05f), darkGlass, collider: false);
        }

        // ---------- Muebles ----------

        static Material ShelfMat(ProceduralTextures.ShelfKind kind, bool lit = false)
        {
            string name = $"Genero_{kind}";
            var m = TexturedMat(name, ProceduralTextures.ShelfStock(name, kind, 600 + (int)kind));
            if (lit)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", m.mainTexture);
                m.SetColor("_EmissionColor", Color.white * 0.7f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(m);
            }
            return m;
        }

        /// <summary>Estantería en la pared del fondo (detrás del mostrador), con el género de frente.</summary>
        static void BackShelf(Transform parent, ProceduralTextures.ShelfKind kind, string name, float x0, float x1, float wallZ, float y0, float y1)
        {
            float w = x1 - x0 - 0.2f, cx = (x0 + x1) / 2f;
            Box(name, parent, new Vector3(cx, (y0 + y1) / 2f, wallZ - 0.18f), new Vector3(w, y1 - y0, 0.36f), Mat("MetalGris", new Color(0.4f, 0.4f, 0.42f)), collider: false);
            TiledQuad(parent, name + "_Genero", new Vector3(cx, (y0 + y1) / 2f, wallZ - 0.365f), Vector3.back, w, y1 - y0, ShelfMat(kind),
                ProceduralTextures.ShelfTileW, ProceduralTextures.ShelfTileH);
            Box(name + "_Bajo", parent, new Vector3(cx, (ShopFloorTop + y0) / 2f, wallZ - 0.3f), new Vector3(w, y0 - ShopFloorTop, 0.6f), Mat("MostradorLaminado", new Color(0.55f, 0.52f, 0.48f)), collider: false);
        }

        /// <summary>Estantería alta contra una pared lateral (x = <paramref name="wallX"/>, el interior hacia −side).</summary>
        static void BackShelfSide(Transform parent, ProceduralTextures.ShelfKind kind, string name, float wallX, float side, float z0, float z1)
        {
            if (z1 - z0 < 1f) return;
            float cz = (z0 + z1) / 2f, len = z1 - z0;
            Box(name, parent, new Vector3(wallX - side * 0.2f, ShopFloorTop + 1f, cz), new Vector3(0.4f, 2f, len), Mat("MetalGris", new Color(0.4f, 0.4f, 0.42f))).AddComponent<NoClimb>();
            TiledQuad(parent, name + "_Genero", new Vector3(wallX - side * 0.405f, ShopFloorTop + 1f, cz), Vector3.right * -side, len, 2f, ShelfMat(kind),
                ProceduralTextures.ShelfTileW, ProceduralTextures.ShelfTileH);
        }

        /// <summary>Góndola de dos caras en medio de la tienda.</summary>
        static void Gondola(Transform parent, ProceduralTextures.ShelfKind kind, float x0, float x1, float cz, float height)
        {
            float w = x1 - x0, cx = (x0 + x1) / 2f;
            Box("Gondola", parent, new Vector3(cx, ShopFloorTop + height / 2f, cz), new Vector3(w, height, 0.9f), Mat("MetalGris", new Color(0.4f, 0.4f, 0.42f))).AddComponent<NoClimb>();
            var mat = ShelfMat(kind);
            foreach (float s in new[] { -1f, 1f })
                TiledQuad(parent, "Gondola_Genero", new Vector3(cx, ShopFloorTop + height / 2f, cz + s * 0.455f), Vector3.forward * s, w, height, mat,
                    ProceduralTextures.ShelfTileW, ProceduralTextures.ShelfTileH);
        }

        /// <summary>Neveras de bebidas con puertas de cristal iluminadas, contra una pared lateral.</summary>
        static void Cooler(Transform parent, float wallX, float side, float z0, float z1)
        {
            if (z1 - z0 < 1.2f) return;
            float cz = (z0 + z1) / 2f, len = z1 - z0;
            Box("Nevera", parent, new Vector3(wallX - side * 0.35f, ShopFloorTop + 1.1f, cz), new Vector3(0.7f, 2.2f, len), Mat("NeveraBlanca", new Color(0.85f, 0.86f, 0.86f))).AddComponent<NoClimb>();
            TiledQuad(parent, "Nevera_Puertas", new Vector3(wallX - side * 0.705f, ShopFloorTop + 1.05f, cz), Vector3.right * -side, len - 0.1f, 1.9f,
                ShelfMat(ProceduralTextures.ShelfKind.Cooler, lit: true), ProceduralTextures.ShelfTileW * 0.75f, ProceduralTextures.ShelfTileH * 0.95f);
        }

        static void ClothesRack(Transform parent, float x0, float x1, float z, System.Random rng)
        {
            var chrome = Mat("Cromado", new Color(0.8f, 0.8f, 0.82f));
            float len = Mathf.Min(x1 - x0, 3f), cx = (x0 + x1) / 2f;
            var rack = Box("Burra", parent, new Vector3(cx, ShopFloorTop + 1.45f, z), new Vector3(len, 0.04f, 0.04f), chrome, collider: false);
            foreach (float s in new[] { -1f, 1f })
                Box("BurraPata", parent, new Vector3(cx + s * len / 2f, ShopFloorTop + 0.73f, z), new Vector3(0.04f, 1.46f, 0.5f), chrome, collider: false);
            var colors = new[] { new Color(0.1f, 0.1f, 0.12f), new Color(0.5f, 0.5f, 0.52f), new Color(0.85f, 0.85f, 0.82f), new Color(0.15f, 0.25f, 0.5f), new Color(0.55f, 0.1f, 0.1f), new Color(0.75f, 0.6f, 0.15f) };
            for (float x = cx - len / 2f + 0.15f; x < cx + len / 2f - 0.1f; x += 0.12f + (float)rng.NextDouble() * 0.05f)
            {
                int c = rng.Next(colors.Length);
                Box("Prenda", parent, new Vector3(x, ShopFloorTop + 1.03f, z), new Vector3(0.05f, 0.8f, 0.5f), Mat($"PrendaColgada_{c}", colors[c]), collider: false);
            }
            // Un collider para toda la burra (no se cruza).
            var rackCollider = ColliderBox(parent, "BurraCollider", new Vector3(cx, ShopFloorTop + 0.75f, z), new Vector3(len, 1.5f, 0.5f));
            rackCollider.AddComponent<SolidVisual>();
            rackCollider.AddComponent<NoClimb>();
        }

        static void JunkShelf(Transform parent, float x0, float x1, float cz, System.Random rng)
        {
            float w = x1 - x0, cx = (x0 + x1) / 2f;
            var metal = Mat("MetalGris", new Color(0.4f, 0.4f, 0.42f));
            Box("EstanteCachivaches", parent, new Vector3(cx, ShopFloorTop + 0.9f, cz), new Vector3(w, 1.8f, 0.6f), metal).AddComponent<NoClimb>();
            var colors = new[] { new Color(0.1f, 0.1f, 0.11f), new Color(0.6f, 0.6f, 0.6f), new Color(0.3f, 0.2f, 0.12f), new Color(0.75f, 0.7f, 0.6f) };
            foreach (float s in new[] { -1f, 1f })
                for (int shelf = 0; shelf < 3; shelf++)
                    for (float x = x0 + 0.2f; x < x1 - 0.25f; x += 0.35f + (float)rng.NextDouble() * 0.3f)
                    {
                        float bh = 0.15f + (float)rng.NextDouble() * 0.3f;
                        int c = rng.Next(colors.Length);
                        Box("Cachivache", parent, new Vector3(x, ShopFloorTop + 0.42f + shelf * 0.55f + bh / 2f, cz + s * 0.33f), new Vector3(0.25f, bh, 0.12f), Mat($"Cachivache_{c}", colors[c]), collider: false);
                    }
        }

        /// <summary>Cartel de texto (Placard) en una pared, legible desde <paramref name="normal"/>.</summary>
        static void WallSign(Transform parent, string name, string[] lines, Vector3 center, Vector3 normal, float width, float glow = 0f, float maxHeight = 99f)
        {
            var tex = ProceduralTextures.Placard(name, lines, new Color(0.95f, 0.94f, 0.9f), new Color(0.12f, 0.12f, 0.14f), 700 + name.Length);
            var mat = TexturedMat(name, tex);
            if (glow > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.white * glow);
                EditorUtility.SetDirty(mat);
            }
            float height = width * tex.height / tex.width;
            if (height > maxHeight)
            {
                width *= maxHeight / height;
                height = maxHeight;
            }
            SignQuad(parent, center + normal * 0.012f, normal, width, height, mat);
        }
    }
}
