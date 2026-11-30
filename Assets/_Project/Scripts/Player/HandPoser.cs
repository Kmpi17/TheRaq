using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Postura de los dedos de una mano: cuánto se cierra cada grupo (0 reposo, 0.5 agarre, 1 puño) y cuánto se abre.</summary>
    [System.Serializable]
    public struct FingerPose
    {
        public float Index, Fingers, Thumb, Open;

        public FingerPose(float index, float fingers, float thumb, float open = 0f)
        {
            Index = index;
            Fingers = fingers;
            Thumb = thumb;
            Open = open;
        }

        /// <summary>Colgando, suelta (la forma de reposo de la malla: algo doblada, en cascada).</summary>
        public static readonly FingerPose Relaxed = new(0f, 0f, 0f);
        /// <summary>Empuñando un arma: los dedos rodean la empuñadura y el índice va estirado junto al gatillo (bajada).</summary>
        public static readonly FingerPose GunReady = new(0.04f, 0.5f, 0.5f);
        /// <summary>Apuntando: el índice en el gatillo.</summary>
        public static readonly FingerPose GunTrigger = new(0.24f, 0.5f, 0.5f);
        /// <summary>La mano de apoyo: sobre los dedos de la otra o bajo el guardamanos.</summary>
        public static readonly FingerPose Support = new(0.42f, 0.46f, 0.4f);
        /// <summary>Un mango (bate, navaja, botella, el volante, una puerta): todos cerrados alrededor.</summary>
        public static readonly FingerPose Handle = new(0.52f, 0.55f, 0.55f);
        /// <summary>Puño cerrado (puñetazo, guardia).</summary>
        public static readonly FingerPose Fist = new(1f, 1f, 1f);
        /// <summary>Agarrado a un borde: los dedos en gancho y el pulgar suelto.</summary>
        public static readonly FingerPose Edge = new(0.38f, 0.4f, 0.05f);
        /// <summary>Abierta (manos arriba, apoyarse).</summary>
        public static readonly FingerPose Flat = new(0f, 0f, 0f, 1f);

        public static FingerPose Lerp(FingerPose a, FingerPose b, float t) => new(
            Mathf.Lerp(a.Index, b.Index, t), Mathf.Lerp(a.Fingers, b.Fingers, t), Mathf.Lerp(a.Thumb, b.Thumb, t), Mathf.Lerp(a.Open, b.Open, t));
    }

    /// <summary>
    /// Los dedos del personaje de Blender (2026-11-30, petición del usuario: «no defines como tal la mano, lo suyo es que
    /// tuviese un movimiento natural con los dedos»). La malla <c>Cuerpo_Manos</c> trae blend shapes por mano y grupo
    /// (<c>Indice_Izq</c>, <c>Dedos_Izq</c>, <c>Pulgar_Izq</c>, <c>Abrir_Izq</c>… con fotogramas intermedios para que el
    /// dedo gire en arco; ver blender/personajes/manos.py). Los animadores piden cada fotograma la postura de cada mano
    /// (<see cref="Set"/>) y esto la alcanza con suavidad (unos 0,1 s), con un poco de vida en reposo. También guarda
    /// dónde queda el mango en el agarre (<see cref="GripCenter"/>), que usa el IK (<see cref="ArmRig"/>) para poner la
    /// palma, y no la muñeca, en el arma.
    /// </summary>
    public class HandPoser : MonoBehaviour
    {
        /// <summary>Centro del mango en el agarre por defecto, en el espacio del hueso Mano (si falta el de Blender).</summary>
        public static readonly Vector3 DefaultGripCenter = new(0f, -0.057f, 0f);

        [SerializeField] SkinnedMeshRenderer hands;
        /// <summary>Índices de los blend shapes: [mano][Índice, Dedos, Pulgar, Abrir] (0 izquierda, 1 derecha); −1 si falta.</summary>
        [SerializeField] int[] shapeIndex = { -1, -1, -1, -1, -1, -1, -1, -1 };
        [SerializeField] Vector3[] gripCenter = { DefaultGripCenter, DefaultGripCenter };
        [SerializeField] float speed = 11f;

        readonly FingerPose[] target = { FingerPose.Relaxed, FingerPose.Relaxed };
        readonly FingerPose[] current = { FingerPose.Relaxed, FingerPose.Relaxed };
        readonly float[] applied = { -1, -1, -1, -1, -1, -1, -1, -1 };
        float seed;

        static readonly string[] Groups = { "Indice", "Dedos", "Pulgar", "Abrir" };

        /// <summary>Lo monta el generador (<c>PrototypeSceneBuilder.SkinnedBody</c>).</summary>
        public void Setup(SkinnedMeshRenderer handsRenderer, Vector3 gripLeft, Vector3 gripRight)
        {
            hands = handsRenderer;
            gripCenter = new[] { gripLeft, gripRight };
            var mesh = hands ? hands.sharedMesh : null;
            for (int h = 0; h < 2; h++)
                for (int g = 0; g < 4; g++)
                    shapeIndex[h * 4 + g] = mesh ? mesh.GetBlendShapeIndex($"{Groups[g]}_{(h == 0 ? "Izq" : "Der")}") : -1;
        }

        /// <summary>¿Hay dedos que mover? (la malla trae los blend shapes).</summary>
        public bool HasFingers => hands && shapeIndex[1] >= 0;

        /// <summary>Centro del mango en el agarre, en el espacio del hueso Mano de la mano <paramref name="hand"/>.</summary>
        public Vector3 GripCenter(int hand) => gripCenter != null && gripCenter.Length == 2 ? gripCenter[hand] : DefaultGripCenter;

        /// <summary>Postura que tiene que alcanzar la mano <paramref name="hand"/> (0 izquierda, 1 derecha).</summary>
        public void Set(int hand, FingerPose pose) => target[hand] = pose;

        /// <summary>La postura que lleva ahora (para los tests).</summary>
        public FingerPose Current(int hand) => current[hand];

        void Awake() => seed = Random.value * 50f;

        /// <summary>
        /// Lleva los dedos hacia la postura pedida y escribe los pesos. La llaman los animadores al final de su LateUpdate
        /// (cuando ya han decidido la postura de este fotograma).
        /// </summary>
        public void Apply(float dt)
        {
            if (!hands) return;
            float k = 1f - Mathf.Exp(-speed * dt);
            float t = Time.time;
            for (int h = 0; h < 2; h++)
            {
                var goal = target[h];
                // Vida: en reposo los dedos se mueven un poco, despacio y cada mano a su aire (no es una pieza muerta).
                float rest = 1f - Mathf.Clamp01(goal.Fingers * 3f + goal.Open * 3f);
                if (rest > 0f)
                {
                    goal.Fingers += rest * 0.12f * (Mathf.PerlinNoise(seed + h * 7f, t * 0.35f) - 0.35f);
                    goal.Index += rest * 0.10f * (Mathf.PerlinNoise(seed + h * 7f + 3f, t * 0.3f) - 0.4f);
                    goal.Thumb += rest * 0.10f * (Mathf.PerlinNoise(seed + h * 7f + 5f, t * 0.25f) - 0.4f);
                }
                current[h] = FingerPose.Lerp(current[h], goal, k);
                Write(h * 4 + 0, current[h].Index);
                Write(h * 4 + 1, current[h].Fingers);
                Write(h * 4 + 2, current[h].Thumb);
                Write(h * 4 + 3, current[h].Open);
            }
        }

        void Write(int slot, float value)
        {
            int index = shapeIndex[slot];
            if (index < 0) return;
            float w = Mathf.Clamp(value, 0f, 1f) * 100f;
            if (Mathf.Abs(applied[slot] - w) < 0.2f) return;
            applied[slot] = w;
            hands.SetBlendShapeWeight(index, w);
        }
    }
}
