using System;
using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Vida de cualquier cosa que se pueda herir (jugador, NPC y dianas). Los golpes y disparos buscan este componente
    /// con GetComponentInParent en lo que tocan. En los personajes, el daño depende de dónde da
    /// (<see cref="DamageModel"/>): la zona sale del punto de impacto y de los huesos del modelo (cráneo, columna,
    /// brazos y piernas), así que vale también agachado, cubierto o en mitad de una animación. Los personajes además se
    /// hieren (<see cref="Wounds"/>: sangrado, cojera, brazo), sangran (<see cref="BloodFx"/>) y llevan el chaleco a la
    /// vista (<see cref="ArmorVisual"/>).
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] float maxHealth = 100f;
        [SerializeField] float startArmor;

        HealthPool pool;
        public HealthPool Pool => pool ??= new HealthPool(maxHealth, startArmor);
        public bool IsDead => Pool.IsDead;
        public float LastDamageTime { get; private set; } = -100f;
        public BodyZone LastHitZone { get; private set; }
        /// <summary>Lado del último impacto: −1 izquierda, +1 derecha (0 sin huesos).</summary>
        public int LastHitSide { get; private set; }
        /// <summary>Heridas: sangrado, cojera y brazo (solo en personajes, con huesos).</summary>
        public WoundState Wounds { get; } = new();
        /// <summary>Murió desangrado (no de un golpe o un tiro).</summary>
        public bool BledOut { get; private set; }
        /// <summary>Tiene huesos (es un personaje, no una diana).</summary>
        public bool IsCharacter
        {
            get
            {
                FindBones();
                return head && pelvis;
            }
        }

        public event Action<DamageInfo> Damaged;
        public event Action Died;

        // Huesos del modelo, por nombre (los de BuildPlayerBody; los NPC son copias del mismo cuerpo).
        Transform head, pelvis, spine;
        readonly Transform[] shoulder = new Transform[2], elbow = new Transform[2], hand = new Transform[2];
        readonly Transform[] hip = new Transform[2], knee = new Transform[2], ankle = new Transform[2];
        bool bonesSearched;
        readonly List<BodySegment> segments = new();
        readonly List<Transform> segmentBones = new();
        float nextDrip;

        void Start()
        {
            // El chaleco antibalas se ve en el cuerpo mientras quede (también en los NPC que lo llevan).
            FindBones();
            if (spine && head && !GetComponent<ArmorVisual>()) gameObject.AddComponent<ArmorVisual>();
        }

        public float TakeDamage(DamageInfo info)
        {
            if (Pool.IsDead) return 0f;
            if (info.Kind != DamageKind.Fall && info.Zone == BodyZone.Unknown) info.Zone = ZoneAt(info.Point);
            float dealt = DamageModel.Apply(Pool, info.Amount, info.Kind, info.Zone);
            LastDamageTime = Time.time;
            LastHitZone = info.Zone;
            LastHitSide = info.Kind == DamageKind.Fall ? 0 : SideAt(info.Point);
            if (IsCharacter && info.Kind != DamageKind.Fall)
            {
                Wounds.Hit(info.Zone, info.Kind, info.Zone == BodyZone.Head ? 0f : Mathf.Max(dealt, 0.01f), LastHitSide);
                if (info.Kind == DamageKind.Bullet) BloodFx.BulletHit(this, info.Point, info.Direction, BoneAt(info.Point), info.Zone);
                else if (info.Kind == DamageKind.Cut || (info.Kind == DamageKind.Melee && info.Zone == BodyZone.Head)) BloodFx.MeleeHit(info.Point, info.Direction);
            }
            Damaged?.Invoke(info);
            if (Pool.IsDead) Died?.Invoke();
            return dealt;
        }

        void Update()
        {
            if (!Wounds.Bleeding || Pool.IsDead) return;
            float lost = Wounds.Tick(Time.deltaTime);
            Pool.Damage(lost, armorProtects: false);
            // Gotas en el suelo mientras sangra (más seguidas cuanto más sangra).
            if (Time.time >= nextDrip)
            {
                nextDrip = Time.time + Mathf.Lerp(1.6f, 0.25f, Mathf.Clamp01(Wounds.BleedRate / 3f)) * UnityEngine.Random.Range(0.6f, 1.4f);
                var from = pelvis ? pelvis.position : transform.position + Vector3.up;
                BloodFx.Drip(from + new Vector3(UnityEngine.Random.Range(-0.18f, 0.18f), 0f, UnityEngine.Random.Range(-0.18f, 0.18f)));
            }
            if (Pool.IsDead)
            {
                BledOut = true;
                BloodFx.StartPool(this);
                Died?.Invoke();
            }
        }

        public float Heal(float amount) => Pool.Heal(amount);
        public float AddArmor(float amount) => Pool.AddArmor(amount);

        /// <summary>Vuelve con la vida al máximo (sin chaleco ni heridas).</summary>
        public void Revive()
        {
            pool = new HealthPool(maxHealth, 0f);
            Wounds.Clear();
            BledOut = false;
            BloodFx.ClearStains(this);
        }

        /// <summary>Zona del cuerpo más cercana al punto. Sin huesos (una diana), <see cref="BodyZone.Unknown"/>, que cuenta como tronco.</summary>
        public BodyZone ZoneAt(Vector3 point)
        {
            if (!BuildSegments()) return BodyZone.Unknown;
            return HitZoneMath.Classify(point, segments);
        }

        /// <summary>La articulación del segmento del cuerpo más cercano al punto (para pegarle la mancha de sangre).</summary>
        public Transform BoneAt(Vector3 point)
        {
            if (!BuildSegments()) return transform;
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < segments.Count; i++)
            {
                float d = HitZoneMath.SegmentDistance(point, segments[i].A, segments[i].B) - segments[i].Radius;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return segmentBones[best] ? segmentBones[best] : transform;
        }

        /// <summary>Lado del cuerpo del punto: −1 izquierda, +1 derecha (respecto a la pelvis). 0 sin huesos.</summary>
        public int SideAt(Vector3 point)
        {
            FindBones();
            if (!pelvis) return 0;
            return Vector3.Dot(point - pelvis.position, pelvis.right) < 0f ? -1 : 1;
        }

        bool BuildSegments()
        {
            FindBones();
            if (!head || !pelvis) return false;
            segments.Clear();
            segmentBones.Clear();
            void Add(BodyZone zone, Transform bone, Vector3 a, Vector3 b, float r)
            {
                segments.Add(new BodySegment(zone, a, b, r));
                segmentBones.Add(bone);
            }
            // La cabeza va del cráneo (la articulación está en la base, en el cuello) hasta la coronilla; el tronco, de la
            // pelvis a la altura de los hombros (unos 12 cm por debajo del cráneo), para que el cuello y la cara sean cabeza.
            Add(BodyZone.Head, head, head.position + head.up * 0.03f, head.position + head.up * 0.2f, 0.11f);
            Add(BodyZone.Torso, spine ? spine : pelvis, pelvis.position, head.position - head.up * 0.12f, 0.17f);
            for (int i = 0; i < 2; i++)
            {
                if (shoulder[i] && elbow[i]) Add(BodyZone.Arm, shoulder[i], shoulder[i].position, elbow[i].position, 0.06f);
                if (elbow[i] && hand[i]) Add(BodyZone.Arm, elbow[i], elbow[i].position, hand[i].position, 0.05f);
                if (hip[i] && knee[i]) Add(BodyZone.Leg, hip[i], hip[i].position, knee[i].position, 0.09f);
                if (knee[i] && ankle[i]) Add(BodyZone.Leg, knee[i], knee[i].position, ankle[i].position, 0.07f);
            }
            return true;
        }

        void FindBones()
        {
            if (bonesSearched) return;
            bonesSearched = true;
            string[] sides = { "Izq", "Der" };
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Craneo": head = t; break;
                    case "Cuerpo": pelvis = t; break;
                    case "Columna": spine = t; break;
                }
                for (int i = 0; i < 2; i++)
                {
                    if (t.name == "Hombro" + sides[i]) shoulder[i] = t;
                    else if (t.name == "Codo" + sides[i]) elbow[i] = t;
                    else if (t.name == "Mano" + sides[i]) hand[i] = t;
                    else if (t.name == "Cadera" + sides[i]) hip[i] = t;
                    else if (t.name == "Rodilla" + sides[i]) knee[i] = t;
                    else if (t.name == "Tobillo" + sides[i]) ankle[i] = t;
                }
            }
        }
    }
}
