using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// El personaje hecho en Blender (contenedor "CuerpoPS2" de <c>Modelo</c>, mallas con piel sobre las mismas
    /// articulaciones). Sustituye a las piezas de siempre cuando todo lo que se lleva puesto tiene malla (Ropa_&lt;estilo&gt;
    /// y sus partes Ropa_&lt;estilo&gt;_…), que desde 2026-11-29 es todo el catálogo. Cada prenda se tiñe con su color del
    /// catálogo (sus texturas vienen en gris; solo los materiales marcados en <see cref="SkinnedLooks"/>), la piel con el
    /// tono de <see cref="Wear"/>, y el peinado y la cara salen del aspecto (<c>look</c>). Cada malla tiene su versión
    /// ligera (_LOD1) en un LODGroup: de lejos se ve esa.
    /// </summary>
    public sealed partial class PlayerOutfit
    {
        const string SkinnedRootName = "CuerpoPS2";
        const string LodSuffix = "_LOD1";
        Transform skinnedRoot;
        SkinnedLooks looks;
        readonly HashSet<string> meshStyles = new();
        readonly List<GameObject> pieceObjects = new();
        bool skinnedShown;
        int look;

        /// <summary>¿Se ve el personaje de Blender (y no las piezas)?</summary>
        public bool SkinnedBodyShown => skinnedShown;

        /// <summary>Peinado que se ve ("" = rapado) y cara (índice de <see cref="SkinnedLooks.faces"/>).</summary>
        public string Hair { get; private set; } = "";
        public int Face { get; private set; }

        void InitSkinned(Transform model)
        {
            skinnedRoot = model.Find(SkinnedRootName);
            if (!skinnedRoot) return;
            looks = skinnedRoot.GetComponent<SkinnedLooks>();
            foreach (Transform t in skinnedRoot)
                if (t.name.StartsWith("Ropa_")) meshStyles.Add(PieceKey(t.name, "Ropa_"));
            // Las piezas de siempre: todo lo que se ve menos el personaje nuevo y el arma en la mano.
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(skinnedRoot) && !UnderGun(r.transform, model))
                    pieceObjects.Add(r.gameObject);
        }

        static bool UnderGun(Transform t, Transform model)
        {
            for (; t && t != model; t = t.parent)
                if (t.name == "Pistola") return true;
            return false;
        }

        /// <summary>"Ropa_Hoodie_Mangas_LOD1" → "Hoodie"; "Pelo_Trenzas_Cuero" → "Trenzas".</summary>
        static string PieceKey(string name, string prefix)
        {
            var rest = name.Substring(prefix.Length);
            int cut = rest.IndexOf('_');
            return cut < 0 ? rest : rest.Substring(0, cut);
        }

        bool SkinnedFits(ClothingDef[] worn)
        {
            if (!skinnedRoot || !looks) return false;
            foreach (var def in worn)
                if (def != null && !meshStyles.Contains(def.Style.ToString())) return false;
            return true;
        }

        /// <summary>Antes de pintar: decide qué cuerpo se ve. Si vuelven las piezas, se encienden todas (luego Apply apaga las que no van).</summary>
        bool BeginSkinned(ClothingDef head, ClothingDef torso, ClothingDef legs, ClothingDef feet, ClothingDef face, ClothingDef neck)
        {
            bool want = SkinnedFits(new[] { head, torso, legs, feet, face, neck });
            if (!want && skinnedShown)
                foreach (var go in pieceObjects)
                    if (go) go.SetActive(true);
            if (skinnedRoot) skinnedRoot.gameObject.SetActive(want);
            skinnedShown = want;
            return want;
        }

        /// <summary>Después de pintar las piezas: si va el de Blender, se apagan y se enseña y tiñe lo que toca.</summary>
        void EndSkinned(ClothingDef head, ClothingDef torso, ClothingDef legs, ClothingDef feet, ClothingDef face, ClothingDef neck)
        {
            if (!skinnedShown) return;
            foreach (var go in pieceObjects)
                if (go) go.SetActive(false);

            var worn = new Dictionary<string, ClothingDef>();
            foreach (var def in new[] { head, torso, legs, feet, face, neck })
                if (def != null) worn[def.Style.ToString()] = def;
            var style = torso?.Style;
            bool longSleeves = style is ClothingStyle.Hoodie or ClothingStyle.Puffer or ClothingStyle.Shirt or ClothingStyle.Varsity or ClothingStyle.LeatherJacket or ClothingStyle.Windbreaker or ClothingStyle.HoodieUp or ClothingStyle.TacticalVest;
            bool torsoSkin = style is ClothingStyle.Tee or ClothingStyle.Vest or ClothingStyle.Jersey or ClothingStyle.TeeGraphic or ClothingStyle.TeeMemorial;
            bool uniform = torso is { Uniform: true } || head is { Uniform: true };
            (Hair, Face) = looks.Look(look, uniform);
            var tone = new Color(skinTone, skinTone, skinTone);

            block ??= new MaterialPropertyBlock();
            foreach (var piece in looks.pieces)
            {
                if (piece == null || !piece.renderer) continue;
                var name = piece.renderer.name;
                if (name.EndsWith(LodSuffix)) name = name.Substring(0, name.Length - LodSuffix.Length);
                ClothingDef def = null;
                bool show, skinned = false;
                if (name.StartsWith("Ropa_"))
                    show = worn.TryGetValue(PieceKey(name, "Ropa_"), out def);
                else if (name.StartsWith("Pelo_"))
                    // Lo pegado al cráneo no se ve con nada en la cabeza; lo que cae (trenzas, rastas), sí.
                    // Con la capucha puesta o el pasamontañas no se ve nada del pelo.
                    show = PieceKey(name, "Pelo_") == Hair && !(head != null && name.EndsWith("_Cuero")) && style != ClothingStyle.HoodieUp
                           && head is not { Style: ClothingStyle.Balaclava };
                else
                {
                    skinned = true;
                    show = name switch
                    {
                        "Cuerpo_Brazos" => !longSleeves,
                        "Cuerpo_Torso" => torsoSkin,
                        "Cuerpo_Piernas" or "Cuerpo_Pies" => false, // siempre tapados
                        _ => true,
                    };
                }
                piece.renderer.gameObject.SetActive(show);
                if (!show) continue;
                int count = piece.renderer.sharedMaterials.Length;
                for (int i = 0; i < count; i++)
                {
                    block.Clear();
                    if (skinned) block.SetColor(BaseColor, tone);
                    else if (def != null && i < piece.tinted.Length && piece.tinted[i]) block.SetColor(BaseColor, def.Color);
                    if (i == piece.face && Face < looks.faces.Length && looks.faces[Face]) block.SetTexture(BaseMap, looks.faces[Face]);
                    piece.renderer.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
