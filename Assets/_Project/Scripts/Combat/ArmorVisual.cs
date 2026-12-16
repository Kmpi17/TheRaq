using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// El chaleco antibalas a la vista (pendiente del combate: "que el chaleco de los NPC se vea en el modelo"). Lo añade
    /// <see cref="Health"/> a todo personaje con huesos. Monta en el <c>Pecho</c> (o la <c>Columna</c>) un chaleco de placas genérico (placa
    /// delante y detrás, laterales y tirantes, negro mate) y lo enseña mientras quede chaleco (<see cref="HealthPool.Armor"/>).
    /// Se ajusta al ancho de la prenda de arriba (un plumífero lo ensancha: <c>PlayerOutfit</c> escala el torso).
    /// </summary>
    public sealed class ArmorVisual : MonoBehaviour
    {
        Health health;
        Transform spine, chest, torso, vest;
        static Material plateMat, strapMat;
        bool shown;
        float nextCheck;

        void Awake()
        {
            health = GetComponent<Health>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Columna") spine = t;
                else if (t.name == "Pecho") chest = t;
                else if (t.name == "Torso") torso = t;
            }
        }

        void Update()
        {
            if (Time.time < nextCheck || !health || !spine) return;
            nextCheck = Time.time + 0.25f;
            bool want = health.Pool.Armor > 0.5f && !health.IsDead || (health.IsDead && shown);
            if (want == shown) return;
            shown = want;
            if (want && !vest) Build();
            if (vest) vest.gameObject.SetActive(want);
        }

        void Build()
        {
            if (!plateMat)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                plateMat = new Material(shader) { name = "ChalecoAntibalas" };
                plateMat.SetColor("_BaseColor", new Color(0.07f, 0.075f, 0.07f));
                plateMat.SetColor("_Color", new Color(0.07f, 0.075f, 0.07f));
                plateMat.SetFloat("_Smoothness", 0.15f);
                strapMat = new Material(plateMat) { name = "ChalecoTirantes" };
                strapMat.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.11f));
                strapMat.SetColor("_Color", new Color(0.12f, 0.12f, 0.11f));
            }
            vest = new GameObject("ChalecoAntibalasVisible").transform;
            // Va con el pecho (si lo hay), con las medidas en el espacio de la columna, como el torso de piezas.
            vest.SetParent(chest ? chest : spine, false);
            if (chest) vest.localPosition = -chest.localPosition;
            // Más ancho con una prenda gruesa encima (el torso se escala en X y Z para el plumífero o la sudadera).
            var widen = torso ? torso.localScale : Vector3.one;
            vest.localScale = new Vector3(Mathf.Max(1f, widen.x), 1f, Mathf.Max(1f, widen.z));
            int layer = spine.gameObject.layer;
            void Box(string name, Vector3 pos, Vector3 size, Material m)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                Destroy(go.GetComponent<Collider>());
                go.layer = layer;
                go.GetComponent<Renderer>().sharedMaterial = m;
                go.transform.SetParent(vest, false);
                go.transform.localPosition = pos;
                go.transform.localScale = size;
            }
            Box("PlacaDelantera", new Vector3(0f, 0.3f, 0.155f), new Vector3(0.34f, 0.3f, 0.05f), plateMat);
            Box("PlacaTrasera", new Vector3(0f, 0.3f, -0.155f), new Vector3(0.34f, 0.32f, 0.05f), plateMat);
            Box("LateralIzq", new Vector3(-0.2f, 0.22f, 0f), new Vector3(0.035f, 0.14f, 0.3f), strapMat);
            Box("LateralDer", new Vector3(0.2f, 0.22f, 0f), new Vector3(0.035f, 0.14f, 0.3f), strapMat);
            Box("TiranteIzq", new Vector3(-0.115f, 0.475f, 0f), new Vector3(0.075f, 0.03f, 0.31f), strapMat);
            Box("TiranteDer", new Vector3(0.115f, 0.475f, 0f), new Vector3(0.075f, 0.03f, 0.31f), strapMat);
            // Bolsillo de cargador delante, para que se lea como chaleco y no como mochila.
            Box("Bolsillo", new Vector3(0.07f, 0.24f, 0.19f), new Vector3(0.09f, 0.1f, 0.03f), strapMat);
        }
    }
}
