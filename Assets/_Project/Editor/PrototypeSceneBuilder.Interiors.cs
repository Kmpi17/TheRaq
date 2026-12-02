using UnityEngine;
using UnityEngine.Rendering;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Más interiores con gente (petición del usuario, 2026-11-29): la **barbería** y el **bar** (locales de
    /// <see cref="Storefront"/> con la cáscara y las paredes de <c>ShopInteriors.cs</c>) y **casas de vecinos** abiertas
    /// en los barrios de casas (<see cref="House"/>). Siguen la regla *Interiores dentro del edificio* de
    /// <c>reglas.md</c>: el edificio se deja hueco solo ahí, la puerta es un hueco de verdad y las paredes de dentro
    /// llevan collider. La gente sale de <see cref="NpcSpot"/> dentro (sillas, sofá, taburetes, el sillón del barbero).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // ---------- Barbería ----------

        /// <summary>
        /// Tres sillones frente al espejo de la pared lejos de la puerta, sillas de espera en la otra pared, tele en el
        /// fondo y el barbero (el «dependiente» de <see cref="ShopInterior"/>) detrás del primer sillón. Los clientes se
        /// sientan en los sillones y en las sillas de espera; un segundo barbero, de pie detrás de otro sillón.
        /// </summary>
        static Transform BarberRoom(Transform group, System.Random rng, float ix0, float ix1, float iz0, float iz1, float doorX)
        {
            float farSide = doorX > 0f ? -1f : 1f;
            float farWallX = farSide < 0f ? ix0 : ix1, nearWallX = farSide < 0f ? ix1 : ix0;
            float faceYaw = farSide < 0f ? 270f : 90f; // mirando a la pared del espejo
            var leather = Mat("CueroSillon", new Color(0.45f, 0.06f, 0.05f));
            var chrome = Mat("Cromado", new Color(0.8f, 0.8f, 0.82f));
            var mirror = EmissiveMat("Espejo", new Color(0.62f, 0.7f, 0.74f), 0.25f);
            var shelfMat = Mat("EncimeraGris", new Color(0.38f, 0.38f, 0.4f));

            // Espejo corrido y repisa con botes y máquinas.
            float wallFace = farWallX - farSide * 0.01f;
            float zA = iz0 + 0.9f, zB = iz1 - 0.6f;
            Box("Espejo", group, new Vector3(wallFace - farSide * 0.02f, 1.75f, (zA + zB) / 2f), new Vector3(0.03f, 1.1f, zB - zA), mirror, collider: false);
            Box("Repisa", group, new Vector3(farWallX - farSide * 0.25f, ShopFloorTop + 0.9f, (zA + zB) / 2f), new Vector3(0.5f, 0.06f, zB - zA), shelfMat);
            Box("MuebleRepisa", group, new Vector3(farWallX - farSide * 0.25f, ShopFloorTop + 0.43f, (zA + zB) / 2f), new Vector3(0.48f, 0.86f, zB - zA), Mat("MuebleBlanco", new Color(0.85f, 0.85f, 0.82f)));
            var bottles = new[] { Mat("BoteAzul", new Color(0.15f, 0.35f, 0.75f)), Mat("BoteVerde", new Color(0.2f, 0.6f, 0.3f)), Mat("BoteAmbar", new Color(0.7f, 0.45f, 0.1f)) };
            for (float z = zA + 0.2f; z < zB - 0.1f; z += 0.22f + (float)rng.NextDouble() * 0.2f)
                Box("Bote", group, new Vector3(farWallX - farSide * (0.15f + (float)rng.NextDouble() * 0.2f), ShopFloorTop + 1.03f, z), new Vector3(0.07f, 0.2f, 0.07f), bottles[rng.Next(bottles.Length)], collider: false);

            // Sillones: base cromada, asiento y respaldo de cuero, reposapiés. El cliente se sienta mirando al espejo.
            int chairs = Mathf.Clamp(Mathf.FloorToInt((zB - zA - 0.4f) / 1.9f) + 1, 1, 3);
            float step = chairs > 1 ? (zB - zA - 1.2f) / (chairs - 1) : 0f;
            float chairX = farWallX - farSide * 1.15f;
            Transform post = null;
            for (int i = 0; i < chairs; i++)
            {
                float z = zA + 0.6f + step * i;
                var c = new Vector3(chairX, ShopFloorTop, z);
                Primitive(PrimitiveType.Cylinder, "BaseSillon", group, c + Vector3.up * 0.12f, new Vector3(0.5f, 0.12f, 0.5f), chrome, keepCollider: false);
                Primitive(PrimitiveType.Cylinder, "PieSillon", group, c + Vector3.up * 0.32f, new Vector3(0.14f, 0.1f, 0.14f), chrome, keepCollider: false);
                Box("AsientoSillon", group, c + Vector3.up * 0.48f, new Vector3(0.6f, 0.14f, 0.6f), leather, collider: false);
                Box("RespaldoSillon", group, c + new Vector3(-farSide * 0.3f, 0.85f, 0f), new Vector3(0.12f, 0.75f, 0.58f), leather, collider: false);
                Box("Cabecero", group, c + new Vector3(-farSide * 0.3f, 1.32f, 0f), new Vector3(0.1f, 0.18f, 0.3f), leather, collider: false);
                foreach (float s in new[] { -0.32f, 0.32f })
                    Box("Brazo", group, c + new Vector3(0f, 0.68f, s), new Vector3(0.5f, 0.06f, 0.08f), chrome, collider: false);
                Box("Reposapies", group, c + new Vector3(farSide * 0.45f, 0.15f, 0f), new Vector3(0.12f, 0.04f, 0.45f), chrome, collider: false);
                Spot(group, "SitioDentro_Sillon", c, faceYaw, NpcActivity.Sit, 1, 0.4f, civilians: true, gang: true);

                // El barbero, detrás del sillón (de pie, mirando al cliente y al espejo).
                var behind = new Vector3(chairX - farSide * 0.85f, ShopFloorTop, z + 0.15f);
                if (i == 0)
                {
                    post = new GameObject("PuestoDependiente").transform;
                    post.SetParent(group, false);
                    post.localPosition = behind;
                    post.localRotation = Quaternion.Euler(0f, faceYaw, 0f);
                }
                else if (i == 1)
                    Spot(group, "SitioDentro_Barbero", behind, faceYaw, NpcActivity.Hangout, 1, 0.3f, civilians: true, gang: false);
            }

            // Sillas de espera en la pared de la puerta, mirando a los sillones.
            float waitZ0 = iz0 + 1.9f, waitZ1 = iz1 - 0.5f;
            if (waitZ1 - waitZ0 > 1.4f)
            {
                float seatX = nearWallX + farSide * 0.35f;
                var plastic = Mat("SillaPlastico", new Color(0.12f, 0.12f, 0.14f));
                Box("BancoEspera", group, new Vector3(seatX, ShopFloorTop + 0.44f, (waitZ0 + waitZ1) / 2f), new Vector3(0.45f, 0.06f, waitZ1 - waitZ0), plastic, collider: false);
                Box("RespaldoEspera", group, new Vector3(nearWallX + farSide * 0.12f, ShopFloorTop + 0.75f, (waitZ0 + waitZ1) / 2f), new Vector3(0.06f, 0.55f, waitZ1 - waitZ0), plastic, collider: false);
                for (float z = waitZ0 + 0.1f; z < waitZ1; z += 1.2f)
                    Box("PataEspera", group, new Vector3(seatX, ShopFloorTop + 0.21f, z), new Vector3(0.4f, 0.42f, 0.04f), chrome, collider: false);
                int cap = Mathf.Clamp(Mathf.FloorToInt((waitZ1 - waitZ0) / 0.7f), 1, 4);
                Spot(group, "SitioDentro_Espera", new Vector3(seatX, ShopFloorTop, (waitZ0 + waitZ1) / 2f), farSide < 0f ? 270f : 90f,
                    NpcActivity.Sit, cap, 0.5f, civilians: true, gang: true);
                // Revistas en una mesita al final.
                Box("Mesita", group, new Vector3(seatX, ShopFloorTop + 0.25f, waitZ0 - 0.4f), new Vector3(0.45f, 0.5f, 0.45f), Mat("MaderaOscura", new Color(0.25f, 0.16f, 0.1f)));
            }

            // Tele en lo alto de la pared del fondo y carteles de cortes de pelo.
            float tvX = (ix0 + ix1) / 2f;
            Box("SoporteTele", group, new Vector3(tvX, 2.55f, iz1 - 0.08f), new Vector3(0.3f, 0.3f, 0.12f), shelfMat, collider: false);
            Box("Tele", group, new Vector3(tvX, 2.5f, iz1 - 0.2f), new Vector3(1.1f, 0.65f, 0.1f), Mat("TeleNegra", new Color(0.05f, 0.05f, 0.06f)), collider: false);
            Box("Pantalla", group, new Vector3(tvX, 2.5f, iz1 - 0.26f), new Vector3(1.0f, 0.56f, 0.01f), EmissiveMat("PantallaTele", new Color(0.35f, 0.5f, 0.7f), 1.2f), collider: false);
            WallSign(group, "CartelCortes", new[] { "FADES", "LINE UPS", "BRAIDS" }, new Vector3(nearWallX + farSide * 0.01f, 2.2f, iz0 + 1.0f),
                new Vector3(farSide, 0f, 0f), 0.9f);
            // Poste de barbería dentro, junto a la puerta.
            Primitive(PrimitiveType.Cylinder, "PosteBarberiaDentro", group, new Vector3(doorX + farSide * 1.1f, 1.6f, iz0 + 0.25f), new Vector3(0.16f, 0.35f, 0.16f),
                Mat("PosteBarberia", new Color(0.9f, 0.9f, 0.9f)), keepCollider: false);
            return post;
        }

        // ---------- Bar ----------

        /// <summary>
        /// La barra es el mostrador de siempre (botellas detrás, el camarero detrás de la barra); delante, taburetes
        /// (de pie, acodados), un billar, una mesa con sillas, una gramola y carteles de neón genéricos.
        /// </summary>
        static void BarRoom(Transform group, System.Random rng, float ix0, float ix1, float iz0, float iz1, float cz, float doorX, float serviceX)
        {
            float farSide = doorX > 0f ? -1f : 1f;
            float farWallX = farSide < 0f ? ix0 : ix1;
            var wood = Mat("MaderaOscura", new Color(0.25f, 0.16f, 0.1f));
            var chrome = Mat("Cromado", new Color(0.8f, 0.8f, 0.82f));
            var vinyl = Mat("CueroSillon", new Color(0.45f, 0.06f, 0.05f));

            BackShelf(group, ProceduralTextures.ShelfKind.Bottles, "Estante_Bar", ix0, ix1, iz1, 1.2f, 2.6f);
            WallSign(group, "NeonCerveza", new[] { "COLD BEER" }, new Vector3((ix0 + ix1) / 2f + 1.6f, 2.85f, iz1 - 0.05f), Vector3.back, 1.3f, glow: 2f, maxHeight: 0.4f);

            // Taburetes a lo largo de la barra; los que beben, de pie acodados (Hangout de 2).
            float stoolZ = cz - 0.4f;
            int n = 0;
            for (float x = ix0 + 0.7f; x < ix1 - 0.5f; x += 0.75f)
            {
                if (Mathf.Abs(x - serviceX) < 0.6f) continue; // el sitio del que pide (PuntoMostrador)
                Primitive(PrimitiveType.Cylinder, "Taburete", group, new Vector3(x, ShopFloorTop + 0.38f, stoolZ), new Vector3(0.05f, 0.38f, 0.05f), chrome, keepCollider: false);
                Primitive(PrimitiveType.Cylinder, "AsientoTaburete", group, new Vector3(x, ShopFloorTop + 0.77f, stoolZ), new Vector3(0.36f, 0.04f, 0.36f), vinyl, keepCollider: false);
                if (n++ % 2 == 1)
                    Spot(group, "SitioDentro_Barra", new Vector3(x - 0.37f, ShopFloorTop, stoolZ - 0.15f), 0f, NpcActivity.Hangout, 2, 0.5f, civilians: true, gang: true);
            }

            // Billar en el lado lejos de la puerta, a lo largo.
            float poolX = farWallX - farSide * 1.65f, poolZ = Mathf.Min(iz0 + 2.3f, cz - 1.9f);
            Box("Billar", group, new Vector3(poolX, ShopFloorTop + 0.4f, poolZ), new Vector3(1.25f, 0.8f, 2.25f), wood);
            Box("Tapete", group, new Vector3(poolX, ShopFloorTop + 0.81f, poolZ), new Vector3(1.05f, 0.02f, 2.05f), Mat("TapeteVerde", new Color(0.1f, 0.42f, 0.2f)), collider: false);
            var ballColors = new[] { Color.white, new Color(0.9f, 0.8f, 0.1f), new Color(0.75f, 0.1f, 0.1f), new Color(0.1f, 0.2f, 0.7f), Color.black };
            for (int i = 0; i < 6; i++)
                Primitive(PrimitiveType.Sphere, "Bola", group, new Vector3(poolX + ((float)rng.NextDouble() - 0.5f) * 0.8f, ShopFloorTop + 0.85f, poolZ + ((float)rng.NextDouble() - 0.5f) * 1.7f),
                    Vector3.one * 0.06f, Mat($"Bola{i % ballColors.Length}", ballColors[i % ballColors.Length]), keepCollider: false);
            var lamp = EmissiveMat("LamparaBillar", new Color(1f, 0.85f, 0.5f), 1.5f);
            Box("LamparaBillar", group, new Vector3(poolX, ShopCeiling - 0.55f, poolZ), new Vector3(0.35f, 0.15f, 1.3f), lamp, collider: false);
            Strut("CableLampara", group, new Vector3(poolX, ShopCeiling, poolZ), new Vector3(poolX, ShopCeiling - 0.48f, poolZ), 0.015f, chrome);
            Spot(group, "SitioDentro_Billar", new Vector3(poolX + farSide * 1.05f, ShopFloorTop, poolZ), farSide < 0f ? 270f : 90f, NpcActivity.Hangout, 2, 0.6f,
                civilians: true, gang: true);

            // Mesa con dos sillas entre el billar y la puerta.
            float tableX = (poolX + doorX) / 2f, tableZ = poolZ - 0.3f;
            if (Mathf.Abs(tableX - doorX) > 1.4f && Mathf.Abs(tableX - poolX) > 1.6f)
            {
                Primitive(PrimitiveType.Cylinder, "Mesa", group, new Vector3(tableX, ShopFloorTop + 0.73f, tableZ), new Vector3(0.75f, 0.02f, 0.75f), wood, keepCollider: false);
                Primitive(PrimitiveType.Cylinder, "PieMesa", group, new Vector3(tableX, ShopFloorTop + 0.36f, tableZ), new Vector3(0.08f, 0.36f, 0.08f), chrome, keepCollider: true);
                foreach (float s in new[] { -1f, 1f })
                {
                    var c = new Vector3(tableX + s * 0.65f, ShopFloorTop, tableZ);
                    Chair(group, c, s > 0f ? 270f : 90f, wood);
                    Spot(group, "SitioDentro_Mesa", c, s > 0f ? 270f : 90f, NpcActivity.Sit, 1, 0.35f, civilians: true, gang: true);
                }
            }

            // Gramola en la esquina del frente, del lado lejos de la puerta.
            var jx = farWallX - farSide * 0.35f;
            Box("Gramola", group, new Vector3(jx, ShopFloorTop + 0.7f, iz0 + 0.45f), new Vector3(0.6f, 1.4f, 0.55f), wood);
            Box("GramolaLuz", group, new Vector3(jx - farSide * 0.31f, ShopFloorTop + 0.95f, iz0 + 0.45f), new Vector3(0.02f, 0.7f, 0.45f),
                EmissiveMat("GramolaLuz", new Color(1f, 0.45f, 0.75f), 2f), collider: false);
        }

        /// <summary>Silla de madera mirando a <paramref name="yaw"/> (sin collider: el NPC se sienta en ella).</summary>
        static void Chair(Transform parent, Vector3 floor, float yaw, Material wood)
        {
            var chair = new GameObject("Silla").transform;
            chair.SetParent(parent, false);
            chair.localPosition = floor;
            chair.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box("AsientoSilla", chair, new Vector3(0f, 0.45f, 0f), new Vector3(0.44f, 0.05f, 0.42f), wood, collider: false);
            Box("RespaldoSilla", chair, new Vector3(0f, 0.75f, -0.2f), new Vector3(0.44f, 0.55f, 0.04f), wood, collider: false);
            foreach (var (x, z) in new[] { (-0.19f, -0.18f), (0.19f, -0.18f), (-0.19f, 0.18f), (0.19f, 0.18f) })
                Box("PataSilla", chair, new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.44f, 0.04f), wood, collider: false);
        }

        // ---------- Casas de vecinos ----------

        /// <summary>
        /// ¿Se abre esta casa? Unas pocas (~12 %) de las que no están tapiadas y tienen sitio. Con su propia semilla
        /// (por posición), para no cambiar el azar del resto del barrio.
        /// </summary>
        static bool OpenHouse(Transform row, float cx, float s, float w, float hd)
        {
            if (w < 6.4f || hd < 7.5f) return false;
            var p = row.TransformPoint(new Vector3(cx, 0f, s));
            var r = new System.Random(Mathf.RoundToInt(p.x * 3.1f) * 7919 + Mathf.RoundToInt(p.z * 1.7f) * 104729 + 17);
            return r.NextDouble() < 0.12;
        }

        /// <summary>
        /// Muros de la casa con la fachada abierta (sin collider): la caja sin la cara de delante y la fachada en cuatro
        /// trozos alrededor del hueco de la puerta, con los mismos UV que tendría la caja entera.
        /// </summary>
        static void OpenHouseShell(Transform root, float cx, float w, float s, float hd, float h, Material facade, float doorX, float landing, float doorW, float doorH)
        {
            var tile = new Vector2(ProceduralTextures.FacadeBay, ProceduralTextures.FacadeFloor);
            var walls = new GameObject("Muros");
            walls.transform.SetParent(root, false);
            walls.transform.localPosition = new Vector3(cx, h / 2f, s + hd / 2f);
            walls.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Box("Muros", new Vector3(w, h, hd), tile, sidesOnly: true, openBack: true);
            walls.AddComponent<MeshRenderer>().sharedMaterial = facade;

            float hw = w / 2f, x0 = cx - hw, x1 = cx + hw;
            float tilesU = Mathf.Max(1f, Mathf.Round(w / tile.x)), tilesV = Mathf.Max(1f, Mathf.Round(h / tile.y));
            System.Func<float, float> u = x => (x - x0) / w * tilesU, v = y => y / h * tilesV;
            float dl = doorX - doorW / 2f, dr = doorX + doorW / 2f;
            FacadeQuad(root, "Fachada", x0, dl, 0f, h, s, facade, u, v);
            FacadeQuad(root, "Fachada", dr, x1, 0f, h, s, facade, u, v);
            FacadeQuad(root, "Fachada", dl, dr, landing + doorH, h, s, facade, u, v);
            FacadeQuad(root, "Fachada", dl, dr, 0f, landing, s, facade, u, v);
        }

        /// <summary>
        /// Marco de la puerta en trozos (como <see cref="FacadeDoor"/>, pero hueco), jambas, la hoja abierta hacia dentro y
        /// el interior: salón delante (sofá, tele, mesita) y cocina detrás (encimera, nevera, mesa con sillas), con un
        /// tabique con paso entre los dos. La planta de arriba es maciza (collider).
        /// </summary>
        static void HouseInterior(Transform root, float cx, float w, float s, float hd, float h, float doorX, float landing, float doorW, float doorH,
            float frameW, float frameTop, Material leafMat)
        {
            var g = new GameObject("Interior").transform;
            g.SetParent(root, false);
            var rng = new System.Random(Mathf.RoundToInt(root.position.x * 5f + root.position.z * 11f + cx * 3f) + 5100);
            float dl = doorX - doorW / 2f, dr = doorX + doorW / 2f;

            // Marco en trozos, jambas y la hoja abierta.
            OpenDoorFrame(root, doorX, landing, s, doorW, doorH, frameW, frameTop);
            Box("PuertaAbierta", root, new Vector3(dl + 0.05f, landing + doorH / 2f, s + 0.27f + doorW / 2f), new Vector3(0.05f, doorH - 0.02f, doorW - 0.05f), leafMat, collider: false);

            // Paredes con collider, suelo, techo y la planta de arriba maciza.
            const float t = 0.2f;
            float ceil = Mathf.Min(h - 0.3f, landing + 2.75f);
            int pk = rng.Next(3);
            var plaster = Mat($"ParedCasa_{pk}", pk switch
            {
                0 => new Color(0.82f, 0.76f, 0.62f),
                1 => new Color(0.7f, 0.76f, 0.72f),
                _ => new Color(0.84f, 0.8f, 0.76f),
            });
            float hw = w / 2f;
            float ix0 = cx - hw + 0.02f + t, ix1 = cx + hw - 0.02f - t, iz0 = s + 0.02f + t, iz1 = s + hd - 0.02f - t;
            Box("ParedIzq", g, new Vector3(cx - hw + 0.02f + t / 2f, ceil / 2f, s + hd / 2f), new Vector3(t, ceil, hd - 0.04f), plaster);
            Box("ParedDer", g, new Vector3(cx + hw - 0.02f - t / 2f, ceil / 2f, s + hd / 2f), new Vector3(t, ceil, hd - 0.04f), plaster);
            Box("ParedFondo", g, new Vector3(cx, ceil / 2f, s + hd - 0.02f - t / 2f), new Vector3(w - 0.04f, ceil, t), plaster);
            float fz = s + 0.02f + t / 2f;
            Box("ParedFrente", g, new Vector3((cx - hw + 0.02f + dl) / 2f, ceil / 2f, fz), new Vector3(dl - (cx - hw + 0.02f), ceil, t), plaster);
            Box("ParedFrente", g, new Vector3((dr + cx + hw - 0.02f) / 2f, ceil / 2f, fz), new Vector3(cx + hw - 0.02f - dr, ceil, t), plaster);
            Box("ParedFrente", g, new Vector3(doorX, (landing + doorH + ceil) / 2f, fz), new Vector3(doorW, ceil - landing - doorH, t), plaster);
            var floorMat = TexturedMat("SueloParquet", ProceduralTextures.FloorTiles("SueloParquet", new Color(0.45f, 0.3f, 0.18f), new Color(0.4f, 0.26f, 0.15f), 131));
            TexturedBox("SueloCasa", g, new Vector3(cx, landing / 2f, s + hd / 2f), new Vector3(w - 0.04f, landing, hd - 0.04f), floorMat, Vector2.one * 1.2f);
            Box("TechoCasa", g, new Vector3(cx, ceil + 0.05f, s + hd / 2f), new Vector3(ix1 - ix0, 0.1f, iz1 - iz0), Mat("TechoCasa", new Color(0.86f, 0.85f, 0.82f)), collider: false);
            ColliderBox(g, "PlantaAltaCollider", new Vector3(cx, (ceil + h) / 2f, s + hd / 2f), new Vector3(w, h - ceil, hd));

            // Tabique entre el salón y la cocina, con un paso del lado de la puerta.
            float zp = iz0 + (iz1 - iz0) * 0.55f;
            float px = Mathf.Clamp(doorX, ix0 + 0.75f, ix1 - 0.75f);
            float pl = px - 0.5f, pr = px + 0.5f;
            if (pl > ix0) Box("Tabique", g, new Vector3((ix0 + pl) / 2f, ceil / 2f, zp), new Vector3(pl - ix0, ceil, 0.12f), plaster);
            if (pr < ix1) Box("Tabique", g, new Vector3((pr + ix1) / 2f, ceil / 2f, zp), new Vector3(ix1 - pr, ceil, 0.12f), plaster);
            Box("Tabique", g, new Vector3(px, (landing + 2.15f + ceil) / 2f, zp), new Vector3(1f, ceil - landing - 2.15f, 0.12f), plaster);

            float farSide = doorX > cx ? -1f : 1f;
            float farWallX = farSide < 0f ? ix0 : ix1;
            int fk = rng.Next(3);
            var fabric = Mat($"SofaTela_{fk}", fk switch
            {
                0 => new Color(0.35f, 0.22f, 0.15f),
                1 => new Color(0.2f, 0.25f, 0.35f),
                _ => new Color(0.4f, 0.38f, 0.3f),
            });
            var wood = Mat("MaderaOscura", new Color(0.25f, 0.16f, 0.1f));
            float y = landing;

            // ---------- Salón ----------
            float sofaLen = Mathf.Min(2f, Mathf.Abs(px - farWallX) - 1.2f);
            if (sofaLen >= 1.2f)
            {
                float sx = farWallX - farSide * (0.3f + sofaLen / 2f), sz = zp - 0.06f - 0.45f;
                Box("SofaAsiento", g, new Vector3(sx, y + 0.22f, sz), new Vector3(sofaLen, 0.42f, 0.8f), fabric, collider: false);
                Box("SofaRespaldo", g, new Vector3(sx, y + 0.45f, zp - 0.17f), new Vector3(sofaLen, 0.85f, 0.22f), fabric);
                foreach (float e in new[] { -1f, 1f })
                    Box("SofaBrazo", g, new Vector3(sx + e * (sofaLen / 2f - 0.1f), y + 0.32f, sz), new Vector3(0.2f, 0.62f, 0.8f), fabric, collider: false);
                Spot(g, "SitioCasa_Sofa", new Vector3(sx, y, sz - 0.05f), 180f, NpcActivity.Sit, sofaLen >= 1.8f ? 2 : 1, 0.5f, civilians: true, gang: true);

                // Tele en un mueble bajo contra la fachada, mesita y alfombra en medio.
                Box("MuebleTele", g, new Vector3(sx, y + 0.25f, iz0 + 0.25f), new Vector3(1.2f, 0.5f, 0.42f), wood);
                Box("Tele", g, new Vector3(sx, y + 0.82f, iz0 + 0.25f), new Vector3(0.9f, 0.62f, 0.4f), Mat("TeleNegra", new Color(0.05f, 0.05f, 0.06f)), collider: false);
                Box("Pantalla", g, new Vector3(sx, y + 0.84f, iz0 + 0.46f), new Vector3(0.72f, 0.5f, 0.01f), EmissiveMat("PantallaTele", new Color(0.35f, 0.5f, 0.7f), 1.2f), collider: false);
                float mid = (iz0 + 0.5f + sz - 0.45f) / 2f;
                Box("Mesita", g, new Vector3(sx, y + 0.2f, mid), new Vector3(0.9f, 0.4f, 0.5f), wood);
                int ak = rng.Next(2);
                Box("Alfombra", g, new Vector3(sx, y + 0.005f, mid), new Vector3(sofaLen + 0.4f, 0.01f, 1.8f), Mat($"Alfombra_{ak}", ak == 0 ? new Color(0.45f, 0.12f, 0.1f) : new Color(0.2f, 0.22f, 0.3f)), collider: false);
                if (rng.NextDouble() < 0.6)
                    Box("Lata", g, new Vector3(sx + 0.2f, y + 0.46f, mid), new Vector3(0.07f, 0.12f, 0.07f), Mat("CartelRojo", new Color(0.75f, 0.12f, 0.1f)), collider: false);
            }
            // Lámpara de pie en la esquina del salón.
            Primitive(PrimitiveType.Cylinder, "PieLampara", g, new Vector3(farWallX - farSide * 0.3f, y + 0.75f, iz0 + 0.3f), new Vector3(0.04f, 0.75f, 0.04f), wood, keepCollider: false);
            Primitive(PrimitiveType.Cylinder, "Pantalla", g, new Vector3(farWallX - farSide * 0.3f, y + 1.55f, iz0 + 0.3f), new Vector3(0.35f, 0.14f, 0.35f),
                EmissiveMat("PantallaLampara", new Color(1f, 0.85f, 0.6f), 1.2f), keepCollider: false);

            // ---------- Cocina ----------
            var white = Mat("NeveraBlanca", new Color(0.9f, 0.9f, 0.88f));
            float counterLen = ix1 - ix0 - 1.0f;
            float counterX = farSide < 0f ? ix0 + counterLen / 2f : ix1 - counterLen / 2f; // la nevera, en la esquina de la puerta
            Box("Encimera", g, new Vector3(counterX, y + 0.45f, iz1 - 0.3f), new Vector3(counterLen, 0.9f, 0.6f), Mat("MuebleCocina", new Color(0.55f, 0.42f, 0.28f)));
            Box("EncimeraTapa", g, new Vector3(counterX, y + 0.92f, iz1 - 0.31f), new Vector3(counterLen, 0.04f, 0.62f), Mat("EncimeraGris", new Color(0.38f, 0.38f, 0.4f)), collider: false);
            Box("Armarios", g, new Vector3(counterX, y + 1.85f, iz1 - 0.18f), new Vector3(counterLen, 0.7f, 0.35f), Mat("MuebleCocina", new Color(0.55f, 0.42f, 0.28f)), collider: false);
            Box("Fogones", g, new Vector3(counterX - farSide * (counterLen / 2f - 0.5f), y + 0.95f, iz1 - 0.32f), new Vector3(0.6f, 0.02f, 0.5f), Mat("TeleNegra", new Color(0.05f, 0.05f, 0.06f)), collider: false);
            float fridgeX = farSide < 0f ? ix1 - 0.42f : ix0 + 0.42f;
            Box("Nevera", g, new Vector3(fridgeX, y + 0.88f, iz1 - 0.38f), new Vector3(0.75f, 1.75f, 0.7f), white);

            float tz = (zp + iz1 - 0.6f) / 2f, tx = (ix0 + ix1) / 2f + farSide * 0.3f;
            if (iz1 - 0.6f - zp > 2.2f)
            {
                Box("MesaCocina", g, new Vector3(tx, y + 0.38f, tz), new Vector3(0.95f, 0.76f, 0.75f), wood);
                foreach (float e in new[] { -1f, 1f })
                {
                    var c = new Vector3(tx + e * 0.8f, y, tz);
                    Chair(g, c, e > 0f ? 270f : 90f, wood);
                    Spot(g, "SitioCasa_Cocina", c, e > 0f ? 270f : 90f, NpcActivity.Sit, 1, 0.35f, civilians: true, gang: false);
                }
            }

            // Una luz cálida para toda la casa (sin sombras; dentro siempre encendida).
            var l = new GameObject("LuzCasa").AddComponent<Light>();
            l.transform.SetParent(g, false);
            l.transform.localPosition = new Vector3(cx, ceil - 0.3f, zp);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.82f, 0.6f);
            l.range = Mathf.Max(w, hd) * 0.6f;
            l.intensity = 1.4f;
            l.shadows = LightShadows.None;
            Box("Plafon", g, new Vector3(cx, ceil - 0.03f, zp - 0.4f), new Vector3(0.4f, 0.06f, 0.4f), EmissiveMat("PantallaLampara", new Color(1f, 0.85f, 0.6f), 1.2f), collider: false);
        }

        /// <summary>Marco de una puerta hueca en la fachada (z = <paramref name="s"/>): trozos alrededor, jambas y dintel.</summary>
        static void OpenDoorFrame(Transform root, float doorX, float landing, float s, float doorW, float doorH, float frameW, float frameTop)
        {
            float dl = doorX - doorW / 2f, dr = doorX + doorW / 2f;
            Box("MarcoPuerta", root, new Vector3((doorX - frameW / 2f + dl) / 2f, (landing + frameTop) / 2f, s - 0.03f), new Vector3(dl - (doorX - frameW / 2f), frameTop - landing, 0.06f), stoneTrim, collider: false);
            Box("MarcoPuerta", root, new Vector3((dr + doorX + frameW / 2f) / 2f, (landing + frameTop) / 2f, s - 0.03f), new Vector3(doorX + frameW / 2f - dr, frameTop - landing, 0.06f), stoneTrim, collider: false);
            Box("MarcoPuerta", root, new Vector3(doorX, (landing + doorH + frameTop) / 2f, s - 0.03f), new Vector3(frameW, frameTop - landing - doorH, 0.06f), stoneTrim, collider: false);
            foreach (float x in new[] { dl - 0.03f, dr + 0.03f })
                Box("Jamba", root, new Vector3(x, landing + doorH / 2f, s + 0.1f), new Vector3(0.06f, doorH, 0.32f), stoneTrim, collider: false);
            Box("Dintel", root, new Vector3(doorX, landing + doorH + 0.03f, s + 0.1f), new Vector3(doorW + 0.12f, 0.06f, 0.32f), stoneTrim, collider: false);
        }
    }
}
