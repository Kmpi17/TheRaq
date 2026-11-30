using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// La pinta del arma en la mano, montada con primitivas dentro del objeto <c>Pistola</c> del modelo (el que hace el
    /// generador, con su <c>BocaCanon</c>). La pistola usa las piezas del generador; la automática les añade el cargador
    /// largo; el subfusil y la escopeta recortada son grupos propios que se crean la primera vez. Todas se empuñan por el
    /// mismo punto (<see cref="GripLocal"/>), así que el IK de la mano derecha no cambia; las de dos manos dan dónde va la
    /// izquierda (<see cref="SupportLocal"/>). Mueve la boca del cañón a la punta de cada una. Las armas callejeras
    /// (2026-11-28: revólver, AK corta, subfusiles baratos, cargador largo) y las blancas (bate, navaja, botella) también
    /// son grupos propios.
    /// <para>
    /// Desde 2026-11-29 las armas se hacen en Blender (blender/armas/armas.py) y el generador deja un
    /// <c>Modelo_&lt;id&gt;</c> por arma, con su malla, dentro de <c>Pistola</c> (también el de la pistola). Si están, se
    /// usan esos y las primitivas no se montan; las primitivas quedan para cuando falte el modelo de Blender.
    /// </para>
    /// </summary>
    public static class WeaponModels
    {
        /// <summary>Por dónde se empuña (en el espacio del arma): el mismo para todas.</summary>
        public static readonly Vector3 GripLocal = new(0f, -0.07f, -0.04f);

        /// <summary>Nombre del grupo de cada arma dentro de <c>Pistola</c> (más el id).</summary>
        public const string GroupPrefix = "Modelo_";

        static readonly string[] PistolParts = { "Corredera", "Empunadura" };
        static Material woodMat, darkMat, steelMat, glassMat, batMat;

        /// <summary>Las que usan el cuerpo de la pistola del generador (con o sin añadidos).</summary>
        static bool UsesPistolBody(string id) => id is null or ItemCatalog.Pistol or ItemCatalog.AutoPistol or ItemCatalog.LongMagPistol;

        /// <summary>Las que tienen grupo propio (o añadidos a la pistola).</summary>
        static readonly string[] Groups =
        {
            ItemCatalog.AutoPistol, ItemCatalog.Smg, ItemCatalog.Shotgun, ItemCatalog.Revolver, ItemCatalog.AkPistol,
            ItemCatalog.CheapSmg, ItemCatalog.MachinePistol, ItemCatalog.LongMagPistol, ItemCatalog.Bat, ItemCatalog.Knife,
            ItemCatalog.Bottle, ItemCatalog.BrokenBottle,
        };

        /// <summary>Boca del cañón de cada arma (espacio del arma).</summary>
        public static Vector3 MuzzleLocal(string id) => id switch
        {
            ItemCatalog.Smg => new Vector3(0f, 0.05f, 0.29f),
            ItemCatalog.Shotgun => new Vector3(0f, 0.05f, 0.4f),
            ItemCatalog.AkPistol => new Vector3(0f, 0.06f, 0.4f),
            ItemCatalog.CheapSmg => new Vector3(0f, 0.05f, 0.31f),
            ItemCatalog.MachinePistol => new Vector3(0f, 0.05f, 0.15f),
            ItemCatalog.Revolver => new Vector3(0f, 0.06f, 0.2f),
            _ => new Vector3(0f, 0.05f, 0.17f),
        };

        /// <summary>Dónde va la mano izquierda con un arma de dos manos (bajo el cañón). Null en las de una mano.</summary>
        public static Vector3? SupportLocal(string id) => id switch
        {
            ItemCatalog.Smg => new Vector3(0f, -0.03f, 0.17f),
            ItemCatalog.Shotgun => new Vector3(0f, -0.005f, 0.2f),
            ItemCatalog.AkPistol => new Vector3(0f, -0.005f, 0.2f),
            ItemCatalog.CheapSmg => new Vector3(0f, 0.02f, 0.2f),
            ItemCatalog.Bat => new Vector3(0f, -0.07f, 0.06f), // las dos manos juntas en el puño del bate
            _ => null,
        };

        // ---------- Agarres (2026-11-30) ----------
        // Dónde va el centro del mango de cada mano (HandPoser.GripCenter) y cómo va girada la mano, en el espacio del
        // arma, medidos sobre los modelos de Blender (blender/armas/armas.py). La mano se gira con el eje del mango en
        // su +Z (del meñique al índice) y la palma hacia el arma; los dedos salen hacia delante y lo rodean.

        /// <summary>Mano en una empuñadura de pistola cuyo eje sube por <paramref name="gripUp"/>: la palma por el lado
        /// (la derecha por la derecha, la izquierda por la izquierda) y los dedos hacia delante rodeando la parte delantera.</summary>
        static Quaternion PistolGrip(Vector3 gripUp)
        {
            gripUp.Normalize();
            return Quaternion.LookRotation(gripUp, Vector3.Cross(gripUp, Vector3.right));
        }

        /// <summary>La izquierda bajo un guardamanos (el eje del mango es el cañón): palma arriba y algo hacia dentro,
        /// los dedos suben por el otro lado.</summary>
        static readonly Quaternion UnderGuard = Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, new Vector3(0.29f, 0.96f, 0f).normalized));

        /// <summary>Mango a lo largo del arma (bate, navaja, botella): el índice hacia la punta.</summary>
        static readonly Quaternion AlongHandle = Quaternion.identity;

        /// <summary>Agarre de la mano que empuña (la derecha): centro del mango y giro de la mano, en el espacio del arma.</summary>
        public static Pose GripPose(string id) => id switch
        {
            ItemCatalog.Revolver => new Pose(new Vector3(0f, -0.027f, -0.052f), PistolGrip(new Vector3(0f, 0.99f, 0.13f))),
            ItemCatalog.Shotgun => new Pose(new Vector3(0f, -0.027f, -0.054f), PistolGrip(new Vector3(0f, 0.975f, 0.22f))),
            ItemCatalog.Smg or ItemCatalog.CheapSmg => new Pose(new Vector3(0f, -0.027f, -0.035f), PistolGrip(new Vector3(0f, 0.985f, 0.17f))),
            ItemCatalog.AkPistol => new Pose(new Vector3(0f, -0.027f, -0.037f), PistolGrip(new Vector3(0f, 0.99f, 0.15f))),
            ItemCatalog.MachinePistol => new Pose(new Vector3(0f, -0.03f, -0.034f), PistolGrip(new Vector3(0f, 1f, 0.03f))),
            ItemCatalog.Bat => new Pose(new Vector3(0f, -0.07f, -0.065f), AlongHandle),
            ItemCatalog.Knife or ItemCatalog.Bottle or ItemCatalog.BrokenBottle => new Pose(new Vector3(0f, -0.07f, -0.005f), AlongHandle),
            _ => new Pose(new Vector3(0f, -0.026f, -0.033f), PistolGrip(new Vector3(0f, 0.98f, 0.2f))), // pistolas
        };

        /// <summary>
        /// Agarre de la mano de apoyo (la izquierda): bajo el guardamanos, en la empuñadura delantera o, con las de una
        /// mano, por fuera de los dedos de la derecha. Null si no lleva (arma blanca de una mano).
        /// </summary>
        public static Pose? SupportPose(string id)
        {
            switch (id)
            {
                case ItemCatalog.Smg: return new Pose(new Vector3(0f, -0.025f, 0.168f), PistolGrip(new Vector3(0f, 1f, -0.03f))); // empuñadura delantera
                case ItemCatalog.AkPistol: return new Pose(new Vector3(0f, 0.033f, 0.2f), UnderGuard);
                case ItemCatalog.Shotgun: return new Pose(new Vector3(0f, 0.026f, 0.19f), UnderGuard);
                case ItemCatalog.CheapSmg: return new Pose(new Vector3(0f, 0.05f, 0.2f), UnderGuard); // la camisa perforada
                case ItemCatalog.Bat: return new Pose(new Vector3(0f, -0.07f, 0.012f), AlongHandle);   // encima de la derecha
                case ItemCatalog.Knife or ItemCatalog.Bottle or ItemCatalog.BrokenBottle: return null;
            }
            // Pistolas, revólver y subfusil de bolsillo: la izquierda envuelve los dedos de la derecha (algo más abajo y por fuera).
            var g = GripPose(id);
            return new Pose(g.position + new Vector3(-0.012f, -0.016f, 0.012f), g.rotation * Quaternion.Euler(0f, 0f, 0f));
        }

        /// <summary>Enseña el modelo de <paramref name="weaponId"/> dentro de <paramref name="gun"/> y coloca la boca del cañón.</summary>
        public static void Show(Transform gun, Transform muzzle, string weaponId)
        {
            if (!gun) return;
            // Con los modelos de Blender (está el de la pistola), uno por arma; si no, las primitivas de siempre.
            bool baked = gun.Find(GroupPrefix + ItemCatalog.Pistol);
            string shown = weaponId ?? ItemCatalog.Pistol;
            bool pistolBody = !baked && UsesPistolBody(weaponId);
            foreach (var name in PistolParts)
            {
                var part = gun.Find(name);
                if (part && part.gameObject.activeSelf != pistolBody) part.gameObject.SetActive(pistolBody);
            }
            foreach (Transform group in gun)
            {
                if (!group.name.StartsWith(GroupPrefix)) continue;
                bool want = group.name.Length == GroupPrefix.Length + shown.Length && group.name.EndsWith(shown);
                if (group.gameObject.activeSelf != want) group.gameObject.SetActive(want);
            }
            if (!baked && System.Array.IndexOf(Groups, weaponId) >= 0 && !gun.Find(GroupPrefix + weaponId))
                Build(gun, weaponId).gameObject.SetActive(true);
            if (muzzle) muzzle.localPosition = MuzzleLocal(weaponId);
        }

        static Transform Build(Transform gun, string id)
        {
            var baseMat = gun.Find("Corredera")?.GetComponent<Renderer>()?.sharedMaterial;
            if (!darkMat)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                darkMat = baseMat ? new Material(baseMat) : new Material(shader);
                darkMat.name = "ArmaMetal";
                darkMat.SetColor("_BaseColor", new Color(0.08f, 0.08f, 0.09f));
                woodMat = new Material(darkMat) { name = "ArmaMadera" };
                woodMat.SetColor("_BaseColor", new Color(0.3f, 0.17f, 0.08f));
                steelMat = new Material(darkMat) { name = "ArmaAcero" };
                steelMat.SetColor("_BaseColor", new Color(0.62f, 0.64f, 0.67f));
                glassMat = new Material(darkMat) { name = "ArmaCristal" };
                glassMat.SetColor("_BaseColor", new Color(0.18f, 0.38f, 0.16f));
                batMat = new Material(darkMat) { name = "ArmaBate" };
                batMat.SetColor("_BaseColor", new Color(0.62f, 0.46f, 0.27f));
            }
            var group = new GameObject(GroupPrefix + id).transform;
            group.SetParent(gun, false);
            group.gameObject.layer = gun.gameObject.layer;
            var parts = new List<(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Vector3 rot, Material mat)>();
            switch (id)
            {
                case ItemCatalog.AutoPistol:
                    // La pistola del generador más un cargador largo que asoma por debajo de la empuñadura y el selector.
                    parts.Add((PrimitiveType.Cube, "CargadorLargo", new Vector3(0f, -0.17f, -0.07f), new Vector3(0.035f, 0.16f, 0.045f), new Vector3(-15f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Selector", new Vector3(0.028f, 0.055f, -0.05f), new Vector3(0.008f, 0.02f, 0.02f), Vector3.zero, darkMat));
                    break;
                case ItemCatalog.Smg:
                    parts.Add((PrimitiveType.Cube, "Cajon", new Vector3(0f, 0.04f, 0.06f), new Vector3(0.05f, 0.08f, 0.3f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cylinder, "Canon", new Vector3(0f, 0.05f, 0.25f), new Vector3(0.022f, 0.04f, 0.022f), new Vector3(90f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Empunadura", new Vector3(0f, -0.04f, -0.04f), new Vector3(0.042f, 0.12f, 0.055f), new Vector3(-12f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Cargador", new Vector3(0f, -0.08f, 0.09f), new Vector3(0.03f, 0.17f, 0.04f), new Vector3(8f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Culata", new Vector3(0f, 0.03f, -0.13f), new Vector3(0.025f, 0.03f, 0.14f), Vector3.zero, darkMat));
                    break;
                case ItemCatalog.Shotgun:
                    // Recortada de dos cañones paralelos, con la caja y una empuñadura de madera cortada.
                    parts.Add((PrimitiveType.Cylinder, "CanonIzq", new Vector3(-0.014f, 0.05f, 0.2f), new Vector3(0.026f, 0.19f, 0.026f), new Vector3(90f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cylinder, "CanonDer", new Vector3(0.014f, 0.05f, 0.2f), new Vector3(0.026f, 0.19f, 0.026f), new Vector3(90f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Guardamanos", new Vector3(0f, 0.02f, 0.17f), new Vector3(0.05f, 0.03f, 0.14f), Vector3.zero, woodMat));
                    parts.Add((PrimitiveType.Cube, "Caja", new Vector3(0f, 0.04f, -0.01f), new Vector3(0.055f, 0.07f, 0.09f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cube, "EmpunaduraMadera", new Vector3(0f, -0.04f, -0.07f), new Vector3(0.045f, 0.13f, 0.06f), new Vector3(-25f, 0f, 0f), woodMat));
                    break;
                case ItemCatalog.LongMagPistol:
                    // La pistola del generador con un cargador de 30 que asoma un palmo (sin selector: semiautomática).
                    parts.Add((PrimitiveType.Cube, "CargadorLargo", new Vector3(0f, -0.2f, -0.075f), new Vector3(0.033f, 0.22f, 0.042f), new Vector3(-15f, 0f, 0f), darkMat));
                    break;
                case ItemCatalog.Revolver:
                    parts.Add((PrimitiveType.Cylinder, "Canon", new Vector3(0f, 0.06f, 0.11f), new Vector3(0.022f, 0.09f, 0.022f), new Vector3(90f, 0f, 0f), steelMat));
                    parts.Add((PrimitiveType.Cylinder, "Tambor", new Vector3(0f, 0.045f, -0.005f), new Vector3(0.05f, 0.025f, 0.05f), new Vector3(90f, 0f, 0f), steelMat));
                    parts.Add((PrimitiveType.Cube, "Armazon", new Vector3(0f, 0.05f, -0.045f), new Vector3(0.03f, 0.05f, 0.06f), Vector3.zero, steelMat));
                    parts.Add((PrimitiveType.Cube, "Cachas", new Vector3(0f, -0.04f, -0.07f), new Vector3(0.034f, 0.11f, 0.045f), new Vector3(-20f, 0f, 0f), woodMat));
                    break;
                case ItemCatalog.AkPistol:
                    // AK recortada: cajón, guardamanos de madera, cargador curvo (dos piezas) y sin culata.
                    parts.Add((PrimitiveType.Cube, "Cajon", new Vector3(0f, 0.045f, 0.04f), new Vector3(0.05f, 0.07f, 0.26f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cube, "Guardamanos", new Vector3(0f, 0.04f, 0.22f), new Vector3(0.055f, 0.05f, 0.12f), Vector3.zero, woodMat));
                    parts.Add((PrimitiveType.Cylinder, "Canon", new Vector3(0f, 0.06f, 0.33f), new Vector3(0.02f, 0.06f, 0.02f), new Vector3(90f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "CargadorA", new Vector3(0f, -0.04f, 0.1f), new Vector3(0.03f, 0.11f, 0.05f), new Vector3(12f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "CargadorB", new Vector3(0f, -0.13f, 0.135f), new Vector3(0.03f, 0.09f, 0.05f), new Vector3(30f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Empunadura", new Vector3(0f, -0.04f, -0.04f), new Vector3(0.04f, 0.11f, 0.05f), new Vector3(-15f, 0f, 0f), darkMat));
                    break;
                case ItemCatalog.CheapSmg:
                    // De chapa: cajón largo y fino, camisa perforada y el cargador por delante de la empuñadura.
                    parts.Add((PrimitiveType.Cube, "Cajon", new Vector3(0f, 0.045f, 0.05f), new Vector3(0.045f, 0.06f, 0.24f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cylinder, "Camisa", new Vector3(0f, 0.05f, 0.23f), new Vector3(0.04f, 0.07f, 0.04f), new Vector3(90f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Empunadura", new Vector3(0f, -0.04f, -0.04f), new Vector3(0.04f, 0.11f, 0.05f), new Vector3(-10f, 0f, 0f), darkMat));
                    parts.Add((PrimitiveType.Cube, "Cargador", new Vector3(0f, -0.1f, 0.07f), new Vector3(0.028f, 0.2f, 0.04f), Vector3.zero, darkMat));
                    break;
                case ItemCatalog.MachinePistol:
                    // Una caja con el cargador dentro de la empuñadura, que sale por abajo.
                    parts.Add((PrimitiveType.Cube, "Cajon", new Vector3(0f, 0.045f, 0.03f), new Vector3(0.05f, 0.075f, 0.17f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cube, "Empunadura", new Vector3(0f, -0.05f, -0.03f), new Vector3(0.042f, 0.12f, 0.05f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cube, "Cargador", new Vector3(0f, -0.16f, -0.03f), new Vector3(0.032f, 0.1f, 0.04f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cylinder, "Canon", new Vector3(0f, 0.055f, 0.13f), new Vector3(0.018f, 0.02f, 0.018f), new Vector3(90f, 0f, 0f), darkMat));
                    break;
                case ItemCatalog.Bat:
                    // Del puño (donde va la mano) hacia delante, cada vez más gordo.
                    parts.Add((PrimitiveType.Cylinder, "Puno", new Vector3(0f, -0.07f, 0.02f), new Vector3(0.035f, 0.1f, 0.035f), new Vector3(90f, 0f, 0f), batMat));
                    parts.Add((PrimitiveType.Cylinder, "Mango", new Vector3(0f, -0.07f, 0.28f), new Vector3(0.045f, 0.17f, 0.045f), new Vector3(90f, 0f, 0f), batMat));
                    parts.Add((PrimitiveType.Cylinder, "Cabeza", new Vector3(0f, -0.07f, 0.6f), new Vector3(0.065f, 0.17f, 0.065f), new Vector3(90f, 0f, 0f), batMat));
                    break;
                case ItemCatalog.Knife:
                    parts.Add((PrimitiveType.Cube, "Mango", new Vector3(0f, -0.07f, 0.0f), new Vector3(0.025f, 0.03f, 0.1f), Vector3.zero, darkMat));
                    parts.Add((PrimitiveType.Cube, "Hoja", new Vector3(0f, -0.065f, 0.11f), new Vector3(0.006f, 0.025f, 0.12f), Vector3.zero, steelMat));
                    break;
                case ItemCatalog.Bottle:
                    parts.Add((PrimitiveType.Cylinder, "Cuello", new Vector3(0f, -0.07f, 0.0f), new Vector3(0.03f, 0.05f, 0.03f), new Vector3(90f, 0f, 0f), glassMat));
                    parts.Add((PrimitiveType.Cylinder, "Cuerpo", new Vector3(0f, -0.07f, 0.15f), new Vector3(0.075f, 0.1f, 0.075f), new Vector3(90f, 0f, 0f), glassMat));
                    break;
                case ItemCatalog.BrokenBottle:
                    parts.Add((PrimitiveType.Cylinder, "Cuello", new Vector3(0f, -0.07f, 0.0f), new Vector3(0.03f, 0.05f, 0.03f), new Vector3(90f, 0f, 0f), glassMat));
                    parts.Add((PrimitiveType.Cube, "PicoA", new Vector3(0.012f, -0.07f, 0.08f), new Vector3(0.012f, 0.03f, 0.07f), new Vector3(0f, 12f, 0f), glassMat));
                    parts.Add((PrimitiveType.Cube, "PicoB", new Vector3(-0.012f, -0.06f, 0.07f), new Vector3(0.012f, 0.03f, 0.05f), new Vector3(0f, -15f, 0f), glassMat));
                    break;
            }
            foreach (var p in parts)
            {
                var go = GameObject.CreatePrimitive(p.type);
                go.name = p.name;
                Object.Destroy(go.GetComponent<Collider>());
                go.layer = gun.gameObject.layer;
                go.GetComponent<Renderer>().sharedMaterial = p.mat;
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.SetParent(group, false);
                go.transform.localPosition = p.pos;
                go.transform.localScale = p.scale;
                go.transform.localRotation = Quaternion.Euler(p.rot);
            }
            return group;
        }
    }
}
