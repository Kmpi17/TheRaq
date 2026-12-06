using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Las piezas y el acabado del arma en la mano (2026-12-06, mapa «personalizar las armas de fuego»). Las piezas son
    /// modelos de Blender (<c>Pieza_&lt;id&gt;</c> dentro de <c>Pistola</c>, los pone el generador; si faltan, primitivas)
    /// que se colocan en el hueco de cada arma (<see cref="Placement"/>). El silenciador lleva la boca del cañón a su
    /// punta (<see cref="MuzzleLocal"/>). El metal (cromo, oro) cambia el material de las partes de metal; la cinta se
    /// pone en la empuñadura; muy sucia, el arma se ve más oscura y mate.
    /// </summary>
    public static class WeaponLook
    {
        public const string PartPrefix = "Pieza_";
        /// <summary>Modelo de la cinta de la empuñadura.</summary>
        public const string TapeModel = "cinta";
        /// <summary>Largo del silenciador (m): la boca del cañón queda en su punta.</summary>
        public const float SuppressorLength = 0.15f;

        /// <summary>Dónde va una pieza en un arma (espacio del arma): posición, giro y estiramiento a lo largo.</summary>
        public readonly struct PartPlace
        {
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly float Stretch;

            public PartPlace(Vector3 position, float pitch = 0f, float stretch = 1f)
            {
                Position = position;
                Rotation = Quaternion.Euler(pitch, 0f, 0f);
                Stretch = stretch;
            }
        }

        /// <summary>
        /// Hueco de cada arma, medido sobre los modelos de blender/armas/armas.py: la boca del cañón, el riel o el lado
        /// (láser), lo alto de la corredera o la tapa (mira), el pozo del cargador y la trasera del cajón. Null si el arma
        /// no tiene ese hueco.
        /// </summary>
        public static PartPlace? Placement(string weaponId, WeaponSlot slot)
        {
            var def = ItemCatalog.Get(weaponId);
            if (def == null || !def.Accepts(slot)) return null;
            switch (weaponId)
            {
                case ItemCatalog.Pistol:
                case ItemCatalog.AutoPistol:
                    return slot switch
                    {
                        WeaponSlot.Muzzle => new PartPlace(new Vector3(0f, 0.051f, 0.178f)),
                        WeaponSlot.Side => new PartPlace(new Vector3(0f, 0.004f, 0.12f)),
                        WeaponSlot.Top => new PartPlace(new Vector3(0f, 0.074f, 0.01f)),
                        WeaponSlot.Magazine => new PartPlace(new Vector3(0f, -0.105f, -0.05f), 10f),
                        _ => null,
                    };
                case ItemCatalog.Revolver:
                    return slot switch
                    {
                        WeaponSlot.Side => new PartPlace(new Vector3(0f, 0.04f, 0.13f)),
                        WeaponSlot.Top => new PartPlace(new Vector3(0f, 0.076f, 0.12f)),
                        _ => null,
                    };
                case ItemCatalog.Smg:
                    return slot switch
                    {
                        WeaponSlot.Muzzle => new PartPlace(new Vector3(0f, 0.05f, 0.29f)),
                        WeaponSlot.Side => new PartPlace(new Vector3(0.036f, 0.07f, 0.1f)),
                        WeaponSlot.Top => new PartPlace(new Vector3(0f, 0.09f, 0.02f)),
                        WeaponSlot.Magazine => new PartPlace(new Vector3(0f, -0.02f, 0.085f), -5f),
                        // El subfusil ya trae culata de varillas: la plegable va encima, con la cantonera sobre la suya.
                        WeaponSlot.Stock => new PartPlace(new Vector3(0f, 0.05f, -0.025f)),
                        _ => null,
                    };
                case ItemCatalog.CheapSmg:
                    return slot switch
                    {
                        WeaponSlot.Muzzle => new PartPlace(new Vector3(0f, 0.05f, 0.312f)),
                        WeaponSlot.Side => new PartPlace(new Vector3(0.031f, 0.062f, 0.2f)),
                        WeaponSlot.Magazine => new PartPlace(new Vector3(0f, -0.02f, 0.072f)),
                        WeaponSlot.Stock => new PartPlace(new Vector3(0f, 0.05f, -0.098f)),
                        _ => null,
                    };
                case ItemCatalog.MachinePistol:
                    return slot switch
                    {
                        WeaponSlot.Muzzle => new PartPlace(new Vector3(0f, 0.052f, 0.152f)),
                        WeaponSlot.Side => new PartPlace(new Vector3(0.036f, 0.07f, 0.06f)),
                        WeaponSlot.Magazine => new PartPlace(new Vector3(0f, -0.11f, -0.041f)),
                        _ => null,
                    };
                case ItemCatalog.AkPistol:
                    return slot switch
                    {
                        WeaponSlot.Side => new PartPlace(new Vector3(0.037f, 0.05f, 0.2f)),
                        WeaponSlot.Top => new PartPlace(new Vector3(0f, 0.092f, 0f)),
                        WeaponSlot.Magazine => new PartPlace(new Vector3(0f, 0.01f, 0.085f), -18f, 1.15f),
                        WeaponSlot.Stock => new PartPlace(new Vector3(0f, 0.04f, -0.125f)),
                        _ => null,
                    };
                case ItemCatalog.Shotgun:
                    return slot == WeaponSlot.Side ? new PartPlace(new Vector3(0.033f, 0.04f, 0.18f)) : null;
            }
            return null;
        }

        /// <summary>Boca del cañón del arma con sus piezas: con silenciador, en su punta.</summary>
        public static Vector3 MuzzleLocal(ItemStack stack)
        {
            if (stack.Mod(WeaponSlot.Muzzle) == ItemCatalog.PartSuppressor && Placement(stack.Id, WeaponSlot.Muzzle) is { } at)
                return at.Position + at.Rotation * Vector3.forward * SuppressorLength;
            return WeaponModels.MuzzleLocal(stack.Id);
        }

        /// <summary>Color de la cinta (null: ninguna).</summary>
        public static Color? TapeColor(string tape) => tape switch
        {
            WeaponParts.TapeBlack => new Color(0.07f, 0.07f, 0.08f),
            WeaponParts.TapeWhite => new Color(0.85f, 0.85f, 0.82f),
            WeaponParts.TapeRed => new Color(0.7f, 0.08f, 0.07f),
            _ => null,
        };

        /// <summary>Inclinación de la cinta: la de la empuñadura, que va hacia atrás por abajo.</summary>
        const float TapeRake = 15f;
        /// <summary>La cinta cubre la empuñadura de arriba abajo: algo más arriba y adelante que el punto de empuñar, y más larga.</summary>
        static readonly Vector3 TapeOffset = new(0f, 0.012f, 0.004f), TapeScale = new(1f, 1.6f, 0.95f);

        /// <summary>Cuánto oscurece la suciedad (1: nada). Se nota a partir de la mitad.</summary>
        public static float DirtDarkening(float dirt) => 1f - 0.45f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, dirt));

        /// <summary>
        /// Pone las piezas, el acabado y la suciedad del arma de <paramref name="stack"/> (que ya enseña
        /// <see cref="WeaponModels.Show"/>) y lleva la boca del cañón a su sitio.
        /// </summary>
        public static void Apply(Transform gun, Transform muzzle, ItemStack stack)
        {
            if (!gun) return;
            var def = stack.Def;
            bool firearm = def != null && def.Kind == ItemKind.Weapon && !def.Melee;
            foreach (WeaponSlot slot in System.Enum.GetValues(typeof(WeaponSlot)))
            {
                string partId = WeaponParts.PartFor(slot);
                var place = firearm && stack.Mod(slot) == partId ? Placement(stack.Id, slot) : null;
                var part = place.HasValue ? PartModel(gun, partId) : gun.Find(PartPrefix + partId);
                if (!part) continue;
                part.gameObject.SetActive(place.HasValue);
                if (!place.HasValue) continue;
                part.localPosition = place.Value.Position;
                part.localRotation = place.Value.Rotation;
                part.localScale = new Vector3(1f, place.Value.Stretch, 1f);
            }

            var tapeColor = firearm ? TapeColor(stack.Tape) : null;
            var tape = tapeColor.HasValue ? PartModel(gun, TapeModel) : gun.Find(PartPrefix + TapeModel);
            if (tape)
            {
                tape.gameObject.SetActive(tapeColor.HasValue);
                if (tapeColor.HasValue)
                {
                    tape.localPosition = WeaponModels.GripLocal + TapeOffset;
                    tape.localRotation = Quaternion.Euler(TapeRake, 0f, 0f);
                    tape.localScale = TapeScale;
                    var tapeRenderer = tape.GetComponentInChildren<Renderer>();
                    if (tapeRenderer) tapeRenderer.sharedMaterial = PlainMaterial(Originals(tapeRenderer)[0], stack.Tape, tapeColor.Value, 0.25f, 0f);
                }
            }

            var model = gun.Find(WeaponModels.GroupPrefix + (stack.Id ?? ItemCatalog.Pistol));
            if (model && firearm) Finish(model.GetComponentInChildren<Renderer>(), stack.Metal, stack.Dirt);
            if (muzzle) muzzle.localPosition = firearm ? MuzzleLocal(stack) : WeaponModels.MuzzleLocal(stack.Id);
        }

        // ---------- Modelos y materiales ----------

        static readonly Dictionary<Renderer, Material[]> originals = new();
        static readonly Dictionary<(Material, string), Material> metalMaterials = new();
        static MaterialPropertyBlock block;

        /// <summary>El modelo de la pieza dentro del arma: el de Blender o, si no está, uno de primitivas.</summary>
        static Transform PartModel(Transform gun, string id)
        {
            var found = gun.Find(PartPrefix + id);
            if (found) return found;
            var go = GameObject.CreatePrimitive(id == ItemCatalog.PartSuppressor ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = PartPrefix + id;
            go.layer = gun.gameObject.layer;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var holder = new GameObject(PartPrefix + id).transform; // la primitiva va dentro, con su forma
            holder.SetParent(gun, false);
            holder.gameObject.layer = gun.gameObject.layer;
            go.name = "Forma";
            go.transform.SetParent(holder, false);
            (go.transform.localPosition, go.transform.localScale, go.transform.localRotation) = id switch
            {
                ItemCatalog.PartSuppressor => (new Vector3(0f, 0f, SuppressorLength / 2f), new Vector3(0.034f, SuppressorLength / 2f, 0.034f), Quaternion.Euler(90f, 0f, 0f)),
                ItemCatalog.PartLaser => (new Vector3(0f, -0.012f, 0f), new Vector3(0.022f, 0.024f, 0.055f), Quaternion.identity),
                ItemCatalog.PartRedDot => (new Vector3(0f, 0.018f, 0f), new Vector3(0.024f, 0.036f, 0.05f), Quaternion.identity),
                ItemCatalog.PartStock => (new Vector3(0f, 0f, -0.12f), new Vector3(0.04f, 0.06f, 0.24f), Quaternion.identity),
                ItemCatalog.PartLongMag => (new Vector3(0f, -0.11f, 0f), new Vector3(0.027f, 0.22f, 0.038f), Quaternion.identity),
                _ => (Vector3.zero, new Vector3(0.038f, 0.06f, 0.052f), Quaternion.identity), // la cinta
            };
            return holder;
        }

        /// <summary>Las partes de metal del arma (pavonado, fosfatado, inoxidable, chapa): las que se cromán o se doran.</summary>
        static bool IsMetal(Material m) => m && (m.name.Contains("Pavonado") || m.name.Contains("Fosfatado") || m.name.Contains("Inox")
                                                || m.name.Contains("Perforada") || m.name.Contains("ArmaMetal") || m.name.Contains("ArmaAcero"));

        static void Finish(Renderer r, string metal, float dirt)
        {
            if (!r) return;
            var mats = (Material[])Originals(r).Clone();
            if (metal is WeaponParts.Chrome or WeaponParts.Gold)
                for (int i = 0; i < mats.Length; i++)
                    if (IsMetal(mats[i]))
                        mats[i] = PlainMaterial(mats[i], metal, metal == WeaponParts.Gold ? new Color(0.95f, 0.74f, 0.3f) : new Color(0.85f, 0.86f, 0.9f), 0.8f, 0.25f);
            r.sharedMaterials = mats;

            // Sucia: más oscura y mate, submalla a submalla (cada una con su color).
            block ??= new MaterialPropertyBlock();
            float dark = DirtDarkening(dirt);
            for (int i = 0; i < mats.Length; i++)
            {
                block.Clear();
                if (dark < 0.999f && mats[i])
                {
                    var c = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : Color.white;
                    block.SetColor("_BaseColor", new Color(c.r * dark, c.g * dark, c.b * dark, c.a));
                    block.SetFloat("_Smoothness", 0f);
                }
                r.SetPropertyBlock(block, i);
            }
        }

        /// <summary>Los materiales de serie del renderer (antes de ponerle ningún acabado).</summary>
        static Material[] Originals(Renderer r)
        {
            if (!originals.TryGetValue(r, out var mats))
            {
                mats = r.sharedMaterials;
                originals[r] = mats;
            }
            return mats;
        }

        /// <summary>
        /// El material liso de un acabado (cromo, oro o el color de la cinta): el mismo, sin textura, con su color y brillo.
        /// Poco metálico: con el cielo gris, un metal del todo sale casi negro.
        /// </summary>
        static Material PlainMaterial(Material source, string finish, Color color, float smoothness, float metallic)
        {
            if (!source) return null;
            if (metalMaterials.TryGetValue((source, finish), out var m) && m) return m;
            m = new Material(source) { name = source.name + "_" + finish };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", null);
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            metalMaterials[(source, finish)] = m;
            return m;
        }
    }
}
