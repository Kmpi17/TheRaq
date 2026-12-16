using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Animación procedural de un NPC, con el mismo cuerpo de piezas que el jugador (<c>BuildPlayerBody</c>) y la misma
    /// matemática (<see cref="AnimationMath"/>): ciclo de paso según la velocidad del NavMeshAgent, peso en una pierna y
    /// mirar alrededor estando quieto, y poses de lo que hace en su sitio (<see cref="NpcActivity"/>): sentado, de
    /// corro con los brazos cruzados o gesticulando, vendiendo con las manos en el bolsillo de la sudadera, calentándose
    /// las manos en el bidón; agachado con las manos en la cabeza (asustado), apuntando con la pistola con las dos
    /// manos, puñetazo y muerto en el suelo. Más simple que <see cref="PlayerAnimator"/>: sin escalar ni cobertura.
    /// Encima van los clips de Mixamo (<see cref="ClipLocomotion"/>: andar, correr, de lado y hacia atrás apuntando,
    /// cojeando; y morir) y las poses del combate (2026-11-22): agachado tras una cobertura, derribado (sentado apoyado
    /// en una mano, disparando desde el suelo, o boca abajo arrastrándose), rendido de rodillas con las manos arriba y el
    /// respingo al recibir (<see cref="HitReaction"/>).
    /// También coloca la pistola (al jugador se la coloca el combate).
    /// </summary>
    public sealed class NpcAnimator : MonoBehaviour
    {
        [SerializeField] float sharpness = 10f;

        Transform model, pelvis, spine, chest, neck, head, pistol;
        readonly Transform[] hip = new Transform[2], knee = new Transform[2], ankle = new Transform[2];
        readonly Transform[] clavicle = new Transform[2], shoulder = new Transform[2], elbow = new Transform[2], hand = new Transform[2];
        Vector3 pelvisRest, modelRest;
        NpcBrain brain;

        bool twoHandCarry, onShoulder;
        HandPoser poser;
        readonly float[] ikW = new float[2];
        readonly bool[] handIk = new bool[2]; // arma de dos manos bajada: cruzada delante del cuerpo; el bate, al hombro (WeaponHold)
        float twoHandW;
        float phase, moveBlend, jogBlend, weight, weightTarget = 1f, nextWeightSwap, lookYaw, lookTarget, nextLook, fall, gestureSeed;

        // Clips de Mixamo, respingo y combate.
        ClipLocomotion clips;
        JointClip clipDie, clipWalkDie, deathClip;
        readonly JointPose clipPose = new();
        float deathStart, lastSpeed, crawlPhase, proneBlend;
        FootIk footIk;
        Vector3 hitPelvis;
        // Reposo y comportamientos (2026-11-30, fase 5): «Breathing Idle» desfasado y a su ritmo, fumar, apoyarse en
        // la pared y asentir hablando. Y LOD de animación: lejos o fuera de cámara se anima uno de cada N fotogramas.
        JointClip clipBreath;
        // Hechos a mano en Blender (2026-12-14): apoyado en la pared, hablar (dos) y una calada. Sin ellos, lo procedural.
        JointClip clipLean, clipSmoke, talkClip;
        readonly JointClip[] clipTalk = new JointClip[2];
        readonly JointPose spotPose = new();
        float leanW, leanDist, talkW, talkStart, smokeHold;
        bool talking;
        int talkTurn;
        /// <summary>De la espalda a la pelvis: a esta distancia de la pared va la pelvis en "Leaning Wall".</summary>
        const float LeanPelvisGap = 0.165f;
        /// <summary>Con la pared más lejos no se apoya: tendría que resbalar hasta ella.</summary>
        const float LeanMaxWall = 0.62f;
        float breathOffset, breathRate = 1f, nextPuff, puffStart = -10f, wallDist = -1f, nextWallCheck, lodDt;
        bool smoker;
        int lodPhase;
        Transform cigarette;
        Renderer[] renderers;
        static Material cigaretteMat, emberMat;
        const float PuffSeconds = 2.4f;
        /// <summary>A partir de aquí (de la cámara) se anima cada 2 fotogramas; desde <see cref="LodFar"/>, cada 4; sin verse, cada 8.</summary>
        public const float LodNear = 40f, LodFar = 70f;
        /// <summary>Hasta dónde (de la cámara) llevan IK de pies los NPC.</summary>
        public const float FootIkRange = 25f;
        bool diedDowned, wasDowned, wasKnocked;
        Health health;
        readonly HitReaction hitReaction = new();
        readonly JointPose boxPose = new();
        bool boxing;

        void Awake()
        {
            model = transform.Find("Modelo");
            Transform Find(string name)
            {
                if (!model) return null;
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
                return null;
            }
            pelvis = Find("Cuerpo");
            spine = Find("Columna");
            chest = Find("Pecho");
            neck = Find("Cuello");
            head = Find("Craneo");
            pistol = Find("Pistola");
            poser = model ? model.GetComponentInChildren<HandPoser>(true) : null;
            string[] sides = { "Izq", "Der" };
            for (int i = 0; i < 2; i++)
            {
                hip[i] = Find("Cadera" + sides[i]);
                knee[i] = Find("Rodilla" + sides[i]);
                ankle[i] = Find("Tobillo" + sides[i]);
                clavicle[i] = Find("Clavicula" + sides[i]);
                shoulder[i] = Find("Hombro" + sides[i]);
                elbow[i] = Find("Codo" + sides[i]);
                hand[i] = Find("Mano" + sides[i]);
            }
            brain = GetComponent<NpcBrain>();
            if (!pelvis || !spine || !hip[0] || !hip[1] || !shoulder[0] || !shoulder[1] || !brain)
            {
                enabled = false;
                return;
            }
            pelvisRest = pelvis.localPosition;
            modelRest = model.localPosition;
            footIk = new FootIk(transform, pelvis, hip, knee, ankle);
            if (!GetComponent<Footsteps>()) gameObject.AddComponent<Footsteps>();
            gestureSeed = Random.Range(0f, 100f);
            clips = new ClipLocomotion();
            clipDie = JointClips.First("Dying", "Falling Back Death", "Death From The Back");
            clipWalkDie = JointClips.Get("Walking To Dying");
            health = GetComponent<Health>();
            if (health) health.Damaged += OnDamaged;
            nextWeightSwap = Random.Range(1f, 6f);
            phase = Random.Range(0f, Mathf.PI * 2f);
            clipBreath = JointClips.Get("Breathing Idle");
            clipLean = JointClips.Get("Leaning Wall");
            clipSmoke = JointClips.Get("Smoking");
            clipTalk[0] = JointClips.Get("Talking");
            clipTalk[1] = JointClips.Get("Talking (1)");
            talkTurn = Random.Range(0, 2);
            breathOffset = Random.value;
            breathRate = Random.Range(0.8f, 1.2f);
            smoker = Random.value < 0.35f;
            nextPuff = Time.time + Random.Range(2f, 9f);
            lodPhase = Random.Range(0, 8);
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        }

        /// <summary>El cigarro en los dedos de la derecha (se crea la primera vez que fuma).</summary>
        void ShowCigarette(bool show)
        {
            if (!show)
            {
                if (cigarette) cigarette.gameObject.SetActive(false);
                return;
            }
            if (!cigarette && hand[1])
            {
                if (!cigaretteMat)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit");
                    if (!shader) shader = Shader.Find("Unlit/Color");
                    cigaretteMat = new Material(shader) { color = new Color(0.93f, 0.92f, 0.88f) };
                    emberMat = new Material(shader) { color = new Color(1f, 0.45f, 0.12f) };
                    if (cigaretteMat.HasProperty("_BaseColor")) cigaretteMat.SetColor("_BaseColor", cigaretteMat.color);
                    if (emberMat.HasProperty("_BaseColor")) emberMat.SetColor("_BaseColor", emberMat.color);
                }
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(c.GetComponent<Collider>());
                c.name = "Cigarro";
                c.GetComponent<Renderer>().sharedMaterial = cigaretteMat;
                c.transform.SetParent(hand[1], false);
                // Entre el índice y el corazón, saliendo por el dorso de la mano.
                // Con la palma hacia la cara, la brasa queda hacia fuera.
                c.transform.localPosition = GripCenter(1) + new Vector3(0.022f, -0.058f, 0.012f);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                c.transform.localScale = new Vector3(0.009f, 0.03f, 0.009f);
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(e.GetComponent<Collider>());
                e.GetComponent<Renderer>().sharedMaterial = emberMat;
                e.transform.SetParent(c.transform, false);
                e.transform.localPosition = new Vector3(0f, 1f, 0f);
                e.transform.localScale = new Vector3(1.1f, 0.25f, 1.1f);
                cigarette = c.transform;
            }
            if (cigarette) cigarette.gameObject.SetActive(true);
        }

        /// <summary>Por dónde va la calada (0–1; fuera de ahí, no está dando ninguna). Una cada 6–14 s, de lo que dure el clip "Smoking" o <see cref="PuffSeconds"/>.</summary>
        float PuffTime(float t)
        {
            float seconds = clipSmoke ? clipSmoke.length : PuffSeconds;
            if (t > nextPuff)
            {
                puffStart = t;
                nextPuff = t + seconds + Random.Range(6f, 14f);
            }
            return (t - puffStart) / seconds;
        }

        /// <summary>0–1: cuánto lleva la mano a la boca (sin el clip "Smoking").</summary>
        float Puff(float t)
        {
            float u = PuffTime(t);
            if (u < 0f || u > 1f) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.3f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.35f));
        }

        /// <summary>Lo que hace en su sitio que admite fumar o apoyarse (de pie, sin arma).</summary>
        static bool Loitering(NpcActivity a) => a is NpcActivity.Hangout or NpcActivity.Wait or NpcActivity.Sell;

        /// <summary>Distancia a una pared justo detrás (para apoyarse), o −1. Se mira cada 2–3 s.</summary>
        float WallBehind(float t)
        {
            if (t < nextWallCheck) return wallDist;
            nextWallCheck = t + 2f + Random.value;
            wallDist = -1f;
            var from = transform.position + Vector3.up * 1.1f;
            if (Physics.Raycast(from, -transform.forward, out var hit, 0.85f, FootIk.Mask, QueryTriggerInteraction.Ignore)
                && Vector3.Dot(hit.normal, transform.forward) > 0.8f && !hit.collider.GetComponentInParent<VehicleController>())
                wallDist = hit.distance;
            return wallDist;
        }

        /// <summary>
        /// Lo que hace de pie en su sitio, encima de «Breathing Idle»: apoyarse en la pared, hablar por turnos en el corro y
        /// fumar (el brazo derecho, y en cada calada también la cabeza y el tronco). Deja la pose en <see cref="clipPose"/>.
        /// </summary>
        void SpotClips(float t, ref float legsW, ref float torsoW, ref float armsW, float idle)
        {
            if (leanW > 0.001f)
            {
                float w = Mathf.SmoothStep(0f, 1f, leanW);
                spotPose.Sample(clipLean, t * breathRate / clipLean.length + breathOffset);
                clipPose.BlendTowards(spotPose, w);
                legsW = torsoW = armsW = Mathf.Lerp(legsW, idle, w);
            }
            if (talkW > 0.001f && talkClip)
            {
                float w = Mathf.SmoothStep(0f, 1f, talkW);
                spotPose.Sample(talkClip, (t - talkStart) * Mathf.Lerp(0.95f, 1.05f, breathRate - 0.5f) / talkClip.length);
                clipPose.BlendTowards(spotPose, w);
                legsW = torsoW = armsW = Mathf.Lerp(legsW, idle, w);
            }
            if (smokeHold > 0.001f)
            {
                float u = PuffTime(t);
                float puff = u > 0f && u < 1f ? Mathf.SmoothStep(0f, 1f, u / 0.08f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.15f) : 0f;
                spotPose.Sample(clipSmoke, Mathf.Clamp01(u));
                // Entre caladas la derecha cuelga con el cigarro, salvo si gesticula al hablar.
                float arm = Mathf.Max(puff, 1f - talkW) * smokeHold;
                foreach (var b in SmokeArm) clipPose.Rot[(int)b] = Quaternion.Slerp(clipPose.Rot[(int)b], spotPose.Rot[(int)b], arm);
                float body = puff * smokeHold * (1f - 0.6f * leanW); // apoyado, la espalda sigue en la pared
                clipPose.Rot[(int)Bone.Spine] = Quaternion.Slerp(clipPose.Rot[(int)Bone.Spine], spotPose.Rot[(int)Bone.Spine], body);
                clipPose.Rot[(int)Bone.Head] = Quaternion.Slerp(clipPose.Rot[(int)Bone.Head], spotPose.Rot[(int)Bone.Head], puff * smokeHold);
                armsW = Mathf.Lerp(armsW, idle, arm);
            }
            clipPose.Pelvis = new Vector3(pelvisRest.x, clipPose.Pelvis.y, pelvisRest.z);
        }

        static readonly Bone[] SmokeArm = { Bone.ShoulderR, Bone.ElbowR, Bone.HandR };

        /// <summary>En el corro, unos escuchan con los brazos cruzados y no gesticulan.</summary>
        bool ArmsCrossed => Mathf.Repeat(gestureSeed, 2f) < 1f && !smoker;

        bool Visible()
        {
            foreach (var r in renderers)
                if (r && r.isVisible) return true;
            return renderers.Length == 0;
        }

        void OnDestroy()
        {
            if (health) health.Damaged -= OnDamaged;
        }

        void OnDamaged(DamageInfo info)
        {
            if (model && health) hitReaction.OnHit(info, model, health.LastHitSide);
        }

        Quaternion Mix(Bone b, Quaternion procedural, float w) => w <= 0f ? procedural : Quaternion.Slerp(procedural, clipPose.Rot[(int)b], w);

        static Bone Side(Bone left, int i) => (Bone)((int)left + i);

        void OnEnable()
        {
            fall = 0f;
            if (model) model.localRotation = Quaternion.identity;
        }

        void LateUpdate()
        {
            // LOD de animación: lejos o fuera de cámara no se anima todos los fotogramas (el tiempo se acumula).
            lodDt += Time.deltaTime;
            var lodCam = Camera.main;
            if (lodCam && !brain.Dead)
            {
                float d2 = (lodCam.transform.position - transform.position).sqrMagnitude;
                int every = !Visible() ? 8 : d2 > LodFar * LodFar ? 4 : d2 > LodNear * LodNear ? 2 : 1;
                if (every > 1 && (Time.frameCount + lodPhase) % every != 0) return;
            }
            footIk?.Restore();
            float dt = Mathf.Max(Mathf.Min(lodDt, 0.25f), 1e-4f);
            lodDt = 0f;
            float k = 1f - Mathf.Exp(-sharpness * dt);
            float t = Time.time;
            hitReaction.Tick(dt);
            bool dead = brain.Dead;
            bool downed = brain.IsDowned;
            bool knocked = brain.Knocked;
            var action = dead ? null : brain.ActionClip;
            bool surrender = brain.Surrendering;
            bool crouched = brain.Crouched && !downed && !dead;
            bool crawling = downed && brain.Crawling;
            bool aiming = brain.Aiming && brain.PistolOut;
            bool cower = brain.Cowering;
            var velocity = brain.Velocity;
            velocity.y = 0f;
            float speed = dead ? 0f : velocity.magnitude;
            if (!dead) lastSpeed = speed;
            if (!dead) wasDowned = downed;
            if (!dead) wasKnocked = knocked && !brain.BeingExecuted;
            bool atSpot = brain.AtSpot && speed < 0.3f;
            var activity = brain.Activity;
            bool sitting = atSpot && activity == NpcActivity.Sit;

            moveBlend = Mathf.MoveTowards(moveBlend, Mathf.Clamp01(speed / 1.1f), 5f * dt);
            jogBlend = Mathf.MoveTowards(jogBlend, aiming ? 0f : Mathf.Clamp01((speed - 2.4f) / 1.6f), 3f * dt);
            phase = AnimationMath.AdvancePhase(phase, speed, jogBlend, 0f, dt);
            var g = AnimationMath.Gait(phase, moveBlend, jogBlend, 0f);
            float idle = 1f - moveBlend;
            var local = speed > 0.2f ? transform.InverseTransformDirection(velocity).normalized : Vector3.forward;
            float ahead = Mathf.Clamp(local.z, -1f, 1f);

            // Muerto: con el clip de Mixamo (de pie o andando) cae solo; si no, o si ya estaba en el suelo, se tumba de
            // espaldas en medio segundo. Boca abajo (arrastrándose): el cuerpo gira 90° hacia delante sobre la pelvis.
            if (dead && !deathClip && !diedDowned)
            {
                diedDowned = wasDowned || wasKnocked; // ya estaba en el suelo: no hay que caer otra vez
                if (!diedDowned && (clipDie || clipWalkDie))
                {
                    deathStart = t;
                    deathClip = lastSpeed > 1.5f && clipWalkDie ? clipWalkDie : clipDie ? clipDie : clipWalkDie;
                }
            }
            if (!dead)
            {
                deathClip = null;
                diedDowned = false;
            }
            // Tirado por un coche (sin clip): de espaldas enseguida; al levantarse vuelve a estar de pie en 0.7 s.
            bool tumble = (dead && !deathClip && proneBlend < 0.5f) || (knocked && !action && !brain.BeingExecuted);
            fall = tumble ? Mathf.MoveTowards(fall, 1f, dt / (knocked ? 0.3f : 0.55f)) : Mathf.MoveTowards(fall, 0f, dt / 0.7f);
            float f = Mathf.SmoothStep(0f, 1f, fall);
            proneBlend = Mathf.MoveTowards(proneBlend, crawling || (dead && proneBlend > 0.5f) ? 1f : 0f, dt / 0.6f);
            float pr = Mathf.SmoothStep(0f, 1f, proneBlend);
            model.localRotation = Quaternion.Euler(-88f * f + 90f * pr, 0f, 0f);
            model.localPosition = modelRest + new Vector3(0f, 0.18f * f + 0.17f * pr, -0.15f * f - 0.92f * pr);

            // Quieto: el peso en una pierna y mirar alrededor (o a quien tiene delante).
            bool relaxed = !dead && !aiming && !cower && !sitting && !downed && !surrender && !crouched;
            if (t > nextWeightSwap)
            {
                weightTarget = -weightTarget;
                nextWeightSwap = t + Random.Range(4f, 10f);
            }
            weight = Mathf.Lerp(weight, relaxed ? weightTarget * idle : 0f, 1f - Mathf.Exp(-2f * dt));
            AnimationMath.WeightShift(weight, out float wSway, out float wRoll, out float looseKnee);
            if (t > nextLook)
            {
                bool away = Mathf.Approximately(lookTarget, 0f);
                lookTarget = away ? Random.Range(15f, 40f) * (Random.value < 0.5f ? -1f : 1f) : 0f;
                nextLook = t + (away ? Random.Range(1f, 3f) : Random.Range(2.5f, 7f));
            }
            float headYawTarget = relaxed ? lookTarget : 0f;
            if (brain.Looking && !dead)
            {
                // Mira a quien le interesa (el jugador al que vigila, el blanco) girando el cuello hasta 60°.
                var to = transform.InverseTransformPoint(brain.LookAt);
                headYawTarget = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -60f, 60f);
            }
            lookYaw = Mathf.Lerp(lookYaw, headYawTarget, 1f - Mathf.Exp(-4f * dt));
            float breathe = Mathf.Sin(t * 1.6f + gestureSeed) * 1.2f * idle;

            // ---------- Piernas, pelvis, tronco ----------
            float[] hipA = { g.HipL * ahead, g.HipR * ahead };
            float[] kneeA = { g.KneeL, g.KneeR };
            float[] ankleA = new float[2];
            float[] spread = { 3f * idle, 3f * idle };
            float drop = g.Bob, swayX = g.SwayX, roll = g.PelvisRoll * 1.3f, leanBack = 0f;
            float lean = g.Lean * Mathf.Max(0f, ahead) + breathe + 2f;
            float headPitch = -g.Lean * 0.7f * Mathf.Max(0f, ahead) - 2f;
            bool locomotion = false;
            if ((dead && deathClip) || action)
            {
                // El clip manda (abajo); aquí la pose de base no importa.
                swayX = roll = 0f;
            }
            else if (downed && proneBlend > 0.5f)
            {
                // Boca abajo arrastrándose: los brazos tiran por delante (arriba en el espacio del cuerpo) y una rodilla
                // empuja, alternando; la cabeza, levantada para mirar al frente.
                crawlPhase += speed / 0.55f * Mathf.PI * 2f * dt;
                swayX = roll = 0f;
                drop = 0f;
                for (int i = 0; i < 2; i++)
                {
                    float c = Mathf.Max(0f, Mathf.Sin(crawlPhase + i * Mathf.PI));
                    hipA[i] = -40f * c;
                    kneeA[i] = 15f + 75f * c;
                    ankleA[i] = 30f;
                    spread[i] = 10f + 6f * c;
                }
                lean = 0f;
                headPitch = -50f;
            }
            else if (downed)
            {
                // En el suelo, sentado y echado hacia atrás sobre una mano, con las piernas por delante.
                swayX = roll = 0f;
                drop = -0.78f;
                hipA = new[] { -78f, -88f };
                kneeA = new[] { 22f, 34f };
                ankleA = new[] { -10f, -6f };
                spread = new[] { 10f, 6f };
                lean = aiming ? -12f : -26f;
                headPitch = aiming ? brain.AimPitch * 0.4f + 10f : 18f;
            }
            else if (surrender)
            {
                // De rodillas, el cuerpo recto (las manos arriba van por IK).
                swayX = roll = 0f;
                drop = -0.4f;
                hipA = new[] { -4f, 2f };
                kneeA = new[] { 92f, 96f };
                ankleA = new[] { -10f, -10f };
                spread = new[] { 7f, 7f };
                lean = 4f;
                headPitch = 8f;
            }
            else if (crouched)
            {
                // Agachado tras una cobertura, listo para asomarse; a ciegas, el arma por encima.
                swayX = roll = 0f;
                drop = -0.36f;
                hipA = new[] { -82f, -72f };
                kneeA = new[] { 120f, 110f };
                ankleA = new[] { -38f, -36f };
                spread = new[] { 8f, 8f };
                lean = aiming ? 6f + brain.AimPitch * 0.35f : 16f + breathe;
                headPitch = aiming ? brain.AimPitch * 0.4f : -4f;
            }
            else if (sitting)
            {
                swayX = roll = 0f;
                drop = -0.46f;
                hipA = new[] { -85f, -80f };
                kneeA = new[] { 88f, 84f };
                ankleA = new[] { -4f, -2f };
                spread = new[] { 9f, 11f };
                lean = 10f + breathe;
                headPitch = -4f;
            }
            else if (cower)
            {
                // Agachado de cuclillas con las manos en la cabeza.
                swayX = roll = 0f;
                drop = -0.5f;
                hipA = new[] { -100f, -92f };
                kneeA = new[] { 135f, 130f };
                ankleA = new[] { -35f, -38f };
                spread = new[] { 12f, 12f };
                lean = 38f;
                headPitch = 20f;
            }
            else if (!dead)
            {
                locomotion = true;
                if (Mathf.Abs(weight) > 0.01f)
                {
                    int loose = weight < 0f ? 1 : 0;
                    hipA[loose] -= looseKnee * 0.45f;
                    kneeA[loose] += looseKnee;
                    spread[loose] += 3f * Mathf.Abs(weight);
                    swayX += wSway;
                    roll += wRoll;
                }
                if (aiming)
                {
                    hipA[0] -= 9f * idle;
                    hipA[1] += 6f * idle;
                    kneeA[0] += 8f * idle;
                    kneeA[1] += 8f * idle;
                    lean += 3f + brain.AimPitch * 0.35f;
                    headPitch = brain.AimPitch * 0.4f;
                }
                else if (atSpot && activity == NpcActivity.Warm) lean += 10f; // inclinado sobre el fuego
                else if (atSpot && activity == NpcActivity.Mourn) headPitch = 22f; // cabeza gacha
                bool loiter = relaxed && atSpot && !brain.PistolOut && Loitering(activity);
                float wall = loiter ? WallBehind(t) : -1f;
                // Apoyado en la pared ("Leaning Wall"): la espalda contra ella, la suela derecha en la pared y las manos en
                // los bolsillos. La pelvis va hasta la pared con el mismo peso que la pose.
                bool leaning = clipLean && wall > 0f && wall < LeanMaxWall;
                if (leaning) leanDist = Mathf.Max(0f, wall - LeanPelvisGap);
                leanW = clipLean ? Mathf.MoveTowards(leanW, leaning ? 1f : 0f, dt / (locomotion && speed > 0.3f ? 0.25f : 0.9f)) : 0f;
                leanBack = leanDist * Mathf.SmoothStep(0f, 1f, leanW);
                // Hablar por turnos en el corro: empieza el clip desde el principio, alternando los dos.
                float voice = Mathf.PerlinNoise(t * 0.35f, gestureSeed);
                bool canTalk = clipTalk[0] && loiter && !leaning && activity == NpcActivity.Hangout && !ArmsCrossed;
                if (!canTalk || voice < 0.42f) talking = false;
                else if (!talking && voice > 0.52f && talkW <= 0f)
                {
                    talking = true;
                    talkClip = clipTalk[1] && ++talkTurn % 2 == 1 ? clipTalk[1] : clipTalk[0];
                    talkStart = t;
                }
                talkW = Mathf.MoveTowards(talkW, talking ? 1f : 0f, dt / (speed > 0.3f ? 0.2f : 0.5f));
                smokeHold = clipSmoke ? Mathf.MoveTowards(smokeHold, loiter && smoker ? 1f : 0f, dt / 0.4f) : 0f;
                if (loiter)
                {
                    // Sin el clip: la espalda hacia la pared y un pie en ella (el derecho).
                    if (wall > 0f && !clipLean)
                    {
                        leanBack = Mathf.Clamp(wall - 0.32f, 0f, 0.35f);
                        lean -= 7f;
                        hipA[1] = -28f;
                        kneeA[1] = 88f;
                    }
                    // Fumando: en cada calada la cabeza se echa un poco atrás.
                    if (smoker && !clipSmoke) headPitch -= 7f * Puff(t);
                    // Hablando en corro: asiente al hablar.
                    if (activity == NpcActivity.Hangout && !clipTalk[0] && Mathf.PerlinNoise(t * 0.7f, gestureSeed) >= 0.5f)
                        headPitch += Mathf.Sin(t * 5.3f + gestureSeed) * 3.5f;
                }
                for (int i = 0; i < 2; i++)
                {
                    float foot = (i == 0 ? g.FootL : g.FootR) * ahead;
                    ankleA[i] = foot - (hipA[i] + kneeA[i]);
                }
            }
            else
            {
                swayX = roll = 0f;
                hipA = new[] { -4f, 8f };
                kneeA = new[] { 14f, 5f };
                lean = 0f;
                headPitch = 12f;
            }

            // ---------- Clips de Mixamo encima: andar/correr/de lado/atrás (y cojear) o morir ----------
            float legsW = 0f, torsoW = 0f, armsW = 0f;
            if (deathClip)
            {
                clipPose.Sample(deathClip, (t - deathStart) / Mathf.Max(0.1f, deathClip.length));
                legsW = torsoW = armsW = 1f;
            }
            else if (action)
            {
                // Clip de acción (tirarse para esquivar un coche...): manda entero y se queda en el último fotograma.
                clipPose.Sample(action, Mathf.Clamp01((t - brain.ActionStart) / Mathf.Max(0.1f, action.length)), brain.ActionMirror);
                // El clip lleva su desplazamiento en la pelvis (la estirada del portero se va 2,6 m): el cuerpo ya se mueve
                // con la física del NPC, así que solo se usa la altura.
                clipPose.Pelvis = new Vector3(pelvisRest.x, clipPose.Pelvis.y, pelvisRest.z);
                legsW = torsoW = armsW = 1f;
            }
            else if (locomotion && clips.Available && moveBlend > 0.001f && speed > 0.05f)
            {
                var wounds = health ? health.Wounds : null;
                var dir = new Vector3(local.x, 0f, local.z);
                if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
                bool weaponUp = brain.PistolOut && (aiming || brain.Current == NpcBrain.State.Combat);
                clips.Update(dir.normalized, speed, jogBlend, 0f, weaponUp, wounds != null ? wounds.Limp : 0f, wounds != null ? wounds.LimpSide : 0, dt,
                    relaxed: !weaponUp && !aiming);
                clipPose.CopyFrom(clips.Pose);
                legsW = Mathf.Max(moveBlend, clips.LimpWeight * Mathf.Clamp01(speed / 0.4f));
                torsoW = aiming ? 0.3f * moveBlend : moveBlend;
                armsW = aiming || cower || brain.HandsUp || brain.PunchExtend > 0.01f ? 0f : moveBlend;
            }
            else if (locomotion && relaxed && clipBreath && !(atSpot && activity == NpcActivity.Warm))
            {
                // Quieto: «Breathing Idle» por debajo (respira, carga el peso), cada uno en su punto y a su ritmo; encima
                // siguen mirar alrededor y lo que hagan las manos en su sitio.
                clipPose.Sample(clipBreath, Mathf.Repeat(t * breathRate / Mathf.Max(0.1f, clipBreath.length) + breathOffset, 1f));
                clipPose.Pelvis = new Vector3(pelvisRest.x, clipPose.Pelvis.y, pelvisRest.z);
                float w = idle * (leanBack > 0f && !clipLean ? 0.3f : 0.75f);
                legsW = w;
                torsoW = w;
                armsW = w;
                SpotClips(t, ref legsW, ref torsoW, ref armsW, idle);
            }
            // Puñetazo: un golpe de los clips de boxeo en el tronco y los brazos, alternando las manos.
            boxing = false;
            if (!deathClip && !action && brain.Punching
                && BoxingStrikes.Sample(boxPose, brain.PunchCount % 2 == 0 ? 1 : 0, brain.PunchCount / 2, brain.PunchProgress))
            {
                clipPose.CopyUpperFrom(boxPose);
                torsoW = 0.85f;
                armsW = 1f;
                boxing = true;
            }
            float kLegs = Mathf.Lerp(k, 1f, legsW * 0.7f), kTorso = Mathf.Lerp(k, 1f, torsoW * 0.7f);

            var pelvisTarget = Vector3.Lerp(pelvisRest + new Vector3(swayX, drop, -leanBack), clipPose.Pelvis + new Vector3(0f, 0f, -leanBack), legsW);
            // El tambaleo del golpe va aparte del suavizado: se quita el del fotograma anterior y se pone el de ahora.
            pelvis.localPosition = Vector3.Lerp(pelvis.localPosition - hitPelvis, pelvisTarget, kLegs) + hitReaction.Pelvis;
            hitPelvis = hitReaction.Pelvis;
            Blend(pelvis, Mix(Bone.Pelvis, Quaternion.Euler(0f, g.PelvisYaw * Mathf.Abs(ahead), roll), legsW), kLegs);
            // Apuntando, cada arma a su manera (WeaponHold): con la de culata, el tronco adelante y la mejilla en el arma.
            var hold = WeaponHold.Style(brain.WeaponId);
            float headRoll = roll * 0.4f;
            if (aiming)
            {
                var (aimLean, aimHead, aimRoll) = WeaponHold.AimBody(hold);
                lean += aimLean;
                headPitch += aimHead;
                headRoll += aimRoll;
            }
            // Tronco en dos tramos (columna y pecho) y cabeza sobre el cuello (2026-12-16): el giro procedural se reparte.
            var torsoBend = Quaternion.Euler(lean, g.SpineYaw * Mathf.Abs(ahead), -roll * 1.5f);
            float chestShare = chest ? SkeletonLayout.ChestShare : 0f;
            Blend(spine, hitReaction.Spine * Mix(Bone.Spine, SkeletonLayout.Part(torsoBend, 1f - chestShare), torsoW), kTorso);
            if (chest) Blend(chest, Mix(Bone.Chest, SkeletonLayout.Part(torsoBend, chestShare), torsoW), kTorso);
            var headTurn = Quaternion.Euler(headPitch, lookYaw - g.SpineYaw * Mathf.Abs(ahead), headRoll);
            float neckShare = neck ? SkeletonLayout.NeckShare : 0f;
            if (neck) Blend(neck, Mix(Bone.Neck, SkeletonLayout.Part(headTurn, neckShare), torsoW * 0.6f), kTorso);
            if (head) Blend(head, hitReaction.Head * Mix(Bone.Head, SkeletonLayout.Part(headTurn, 1f - neckShare), torsoW * 0.6f), kTorso);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Blend(hip[i], Mix(Side(Bone.HipL, i), Quaternion.Euler(hipA[i], 0f, side * spread[i] - roll), legsW), kLegs);
                if (knee[i]) Blend(knee[i], Mix(Side(Bone.KneeL, i), Quaternion.Euler(kneeA[i], 0f, 0f), legsW) * Quaternion.Euler(hitReaction.KneeBend(i), 0f, 0f), kLegs);
                if (ankle[i]) Blend(ankle[i], Mix(Side(Bone.AnkleL, i), Quaternion.Euler(ankleA[i], 0f, 0f), legsW), kLegs);
            }

            // Pies en el suelo (bordillos, escalones): solo de pie y cerca de la cámara (dos rayos por NPC y fotograma).
            var cam = Camera.main;
            bool nearCam = cam && (cam.transform.position - transform.position).sqrMagnitude < FootIkRange * FootIkRange;
            footIk?.Apply(nearCam && !dead && !downed && !knocked && !sitting && action == null && fall < 0.01f && proneBlend < 0.01f ? 1f : 0f, dt);

            // ---------- Pistola: levantada a la altura del hombro al apuntar; si no, en la mano, hacia el suelo ----------
            bool pistolOut = pistol && pistol.gameObject.activeInHierarchy && !dead && proneBlend < 0.5f;
            twoHandCarry = pistolOut && !aiming && !brain.Reloading && WeaponHold.TwoHandCarry(hold);
            onShoulder = pistolOut && !aiming && !brain.Punching && brain.WeaponId == null && WeaponHold.ShoulderCarry(brain.MeleeId);
            if (pistolOut)
            {
                float shoulderY = shoulder[1] ? model.InverseTransformPoint(shoulder[1].position).y + 0.03f : 1.45f;
                var pivot = new Vector3(0.1f, shoulderY, 0f);
                // Al disparar, el arma salta atrás y arriba y vuelve.
                var (kickBack, kickDeg) = WeaponHold.Recoil(hold, brain.WeaponId);
                float kick = Mathf.Clamp01(1f - (Time.time - brain.LastShotTime) * 7f);
                kick *= kick;
                var pose = aiming
                    ? pivot + Quaternion.Euler(brain.AimPitch, 0f, 0f) * (WeaponHold.AimOffset(hold) + Vector3.back * (kickBack * kick))
                    : new Vector3(0.3f, shoulderY - 0.47f, 0.16f);
                if (brain.Reloading) pose += Vector3.down * 0.25f;
                float follow = 1f - Mathf.Exp(-16f * dt);
                pistol.localPosition = Vector3.Lerp(pistol.localPosition, pose, follow);
                pistol.localRotation = Quaternion.Slerp(pistol.localRotation, Quaternion.Euler(aiming ? brain.AimPitch - kickDeg * kick : 55f, 0f, 0f), follow);
            }
            // Las de dos manos bajadas: cruzadas delante del cuerpo (corriendo, sobre el pecho), con la columna.
            twoHandW = Mathf.MoveTowards(twoHandW, twoHandCarry || onShoulder ? 1f : 0f, 6f * dt);
            if (pistolOut && twoHandW > 0f && spine)
            {
                WeaponHold.Carry(jogBlend, out var carryPos, out var carryRot);
                if (onShoulder)
                {
                    carryPos = WeaponHold.ShoulderPos;
                    carryRot = Quaternion.Euler(WeaponHold.ShoulderEuler);
                }
                pistol.SetPositionAndRotation(Vector3.Lerp(pistol.position, spine.TransformPoint(carryPos), twoHandW),
                    Quaternion.Slerp(pistol.rotation, spine.rotation * carryRot, twoHandW));
            }

            // ---------- Brazos ----------
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                // La clavícula (2026-12-16): el hombro sube y baja con el clip; apuntando o con el arma en la mano, en reposo.
                if (clavicle[i]) Blend(clavicle[i], Mix(Side(Bone.ClavicleL, i), Quaternion.identity, aiming || (i == 1 && pistolOut) ? 0f : armsW), k);
                float swing = (i == 0 ? g.ShoulderL : g.ShoulderR) * Mathf.Max(0.25f, Mathf.Abs(ahead));
                var sh = Quaternion.Euler(swing + Mathf.Sin(t * 1.6f + i) * 2f * idle, 0f, side * 7f);
                var el = Quaternion.Euler((i == 0 ? g.ElbowL : g.ElbowR) - 14f * idle, 0f, 0f);
                if (i == 1 && pistolOut && !aiming && !twoHandCarry && !onShoulder)
                {
                    // El brazo del arma bajada: menos balanceo y el codo menos cerrado (el arma, baja al costado).
                    sh = Quaternion.Euler(swing * 0.55f + Mathf.Sin(t * 1.6f + i) * 2f * idle, 0f, side * 7f);
                    el = Quaternion.Euler(Mathf.Max(((i == 0 ? g.ElbowL : g.ElbowR) - 14f * idle) * 0.55f, -42f), 0f, 0f);
                }
                bool ik = false;
                if (dead)
                {
                    sh = Quaternion.Euler(-10f, 0f, side * 65f);
                    el = Quaternion.Euler(-10f, 0f, 0f);
                }
                else if (downed && proneBlend > 0.5f)
                {
                    // Arrastrándose: el brazo tira por delante (por encima de la cabeza en el espacio del cuerpo).
                    float c = Mathf.Sin(crawlPhase + i * Mathf.PI);
                    sh = Quaternion.Euler(-150f + 28f * c, 0f, side * 14f);
                    el = Quaternion.Euler(-25f - 35f * Mathf.Max(0f, -c), 0f, 0f);
                }
                else if (HandTarget(i, aiming, cower, atSpot, sitting, activity, pistolOut, downed, surrender, out var target, out var handRot))
                {
                    // IK con la mano orientada (ArmRig): con un arma, la palma al mango.
                    ArmRig.Solve(shoulder[i], elbow[i], hand[i], side, target, handRot, ArmRig.DefaultPole(side), out sh, out el, out var hl);
                    handLocalIk = handRot.HasValue ? hl : Quaternion.identity;
                    ik = true;
                }
                handIk[i] = ik;
                bool lowered = i == 1 && pistolOut && !aiming && !ik;
                float armW = lowered ? 0f : armsW;
                if (armW > 0f && !ik)
                {
                    sh = Mix(Side(Bone.ShoulderL, i), sh, armW);
                    el = Mix(Side(Bone.ElbowL, i), el, armW);
                }
                sh = hitReaction.Shoulder(i) * sh;
                var handLocal = ik ? handLocalIk : armW <= 0f ? Quaternion.identity : Mix(Side(Bone.HandL, i), Quaternion.identity, armW);

                ikW[i] = Mathf.MoveTowards(ikW[i], ik ? 1f : 0f, 7f * dt);
                float kArm = Mathf.Min(1f, Mathf.Lerp(k * 1.6f, 1f, armW * 0.7f));
                if (ik) kArm = Mathf.Lerp(kArm, 1f, ikW[i]); // con IK, clavado al objetivo (la mano no se suelta del arma)
                Blend(shoulder[i], sh, kArm);
                if (elbow[i]) Blend(elbow[i], el, kArm);
                // El arma bajada, con el cañón adelante y abajo, se balancee como se balancee el brazo.
                if (lowered && elbow[i])
                    handLocal = WeaponHold.LoweredHand(elbow[i].rotation, WeaponHold.LoweredGun(model.rotation, jogBlend),
                        WeaponModels.GripPose(brain.WeaponId ?? brain.MeleeId).rotation);
                if (hand[i]) Blend(hand[i], handLocal, kArm);
            }

            // Arma bajada: en la mano derecha, empuñada por su agarre (las de dos manos van cruzadas, con las dos manos).
            if (pistolOut && !aiming && !twoHandCarry && !onShoulder && hand[1] && !handIk[1])
            {
                var gripPose = WeaponModels.GripPose(brain.WeaponId ?? brain.MeleeId);
                var rot = hand[1].rotation * Quaternion.Inverse(gripPose.rotation);
                pistol.rotation = rot;
                pistol.position = hand[1].TransformPoint(GripCenter(1)) - rot * gripPose.position;
            }
            ShowCigarette(smoker && atSpot && Loitering(activity) && !pistolOut && !dead && !cower && !brain.HandsUp);
            UpdateFingers(dead, aiming, pistolOut, cower, activity, atSpot, dt);
        }

        Quaternion handLocalIk = Quaternion.identity;

        Vector3 GripCenter(int i) => poser ? poser.GripCenter(i) : HandPoser.DefaultGripCenter;

        bool GripGoal(int i, Pose grip, out Vector3 wrist, out Quaternion? rotation)
        {
            var rot = pistol.rotation * grip.rotation;
            rotation = rot;
            wrist = ArmRig.WristFor(pistol.TransformPoint(grip.position), rot, GripCenter(i));
            return true;
        }

        /// <summary>Postura de los dedos (HandPoser): el arma empuñada, la de apoyo, puños, manos arriba, calentándose…</summary>
        void UpdateFingers(bool dead, bool aiming, bool pistolOut, bool cower, NpcActivity activity, bool atSpot, float dt)
        {
            if (!poser) return;
            string held = brain.WeaponId ?? brain.MeleeId;
            bool melee = held != null && WeaponHold.Style(held) == HoldStyle.Melee;
            var loose = new FingerPose(0.3f * jogBlend, 0.42f * jogBlend, 0.3f * jogBlend); // corriendo, el puño suelto
            for (int i = 0; i < 2; i++)
            {
                FingerPose pose = loose;
                if (dead) pose = new FingerPose(0f, 0f, 0f, 0.3f);
                else if (boxing || brain.PunchExtend > 0.01f && !pistolOut) pose = FingerPose.Fist;
                else if (pistolOut && i == 1)
                {
                    float kick = Mathf.Clamp01(1f - (Time.time - brain.LastShotTime) * 7f);
                    pose = melee ? FingerPose.Handle
                        : aiming ? FingerPose.Lerp(FingerPose.GunTrigger, FingerPose.Fist, 0.12f * kick)
                        : FingerPose.GunReady;
                }
                else if (pistolOut && i == 0 && handIk[i]) pose = melee ? FingerPose.Handle : FingerPose.Support;
                else if (brain.HandsUp) pose = FingerPose.Flat;
                else if (i == 1 && cigarette && cigarette.gameObject.activeSelf) pose = new FingerPose(0.3f, 0.55f, 0.35f); // el cigarro entre los dedos
                else if (talkW > 0.5f) pose = new FingerPose(0f, 0.08f, 0f, 0.35f); // gesticula con la mano abierta
                else if (cower) pose = new FingerPose(0.2f, 0.25f, 0.1f, 0.3f);
                else if (atSpot && activity == NpcActivity.Warm) pose = new FingerPose(0f, 0f, 0f, 0.7f);
                else if (atSpot && activity is NpcActivity.Sell or NpcActivity.Wait) pose = new FingerPose(0.3f, 0.35f, 0.3f);
                poser.Set(i, pose);
            }
            poser.Apply(dt);
        }

        bool HandTarget(int i, bool aiming, bool cower, bool atSpot, bool sitting, NpcActivity activity, bool pistolOut, bool downed, bool surrender,
            out Vector3 target, out Quaternion? handRot)
        {
            target = default;
            handRot = null;
            float side = i == 0 ? -1f : 1f;
            float t = Time.time;
            if (onShoulder && i == 1) return GripGoal(i, WeaponModels.GripPose(brain.MeleeId), out target, out handRot);
            if ((aiming || twoHandCarry) && pistolOut)
            {
                // La derecha empuña; la izquierda, bajo el guardamanos, en la empuñadura delantera o envolviendo la derecha.
                if (i == 1) return GripGoal(i, WeaponModels.GripPose(brain.WeaponId), out target, out handRot);
                if (downed && !WeaponModels.SupportLocal(brain.WeaponId).HasValue)
                {
                    target = model.TransformPoint(new Vector3(-0.3f, 0.04f, -0.22f)); // apoyado en el suelo
                    return true;
                }
                var support = WeaponModels.SupportPose(brain.WeaponId);
                if (support.HasValue) return GripGoal(i, support.Value, out target, out handRot);
                return false;
            }
            if (downed)
            {
                // Sentado en el suelo: la izquierda apoyada detrás; la derecha, apretando la herida.
                target = i == 0 ? model.TransformPoint(new Vector3(-0.3f, 0.04f, -0.22f)) : model.TransformPoint(new Vector3(0.06f, 0.5f, 0.12f));
                return true;
            }
            if (boxing) return false; // el puñetazo lo lleva el clip de boxeo
            if (brain.PunchExtend > 0.01f)
            {
                float e = brain.PunchExtend;
                target = i == 1
                    ? model.TransformPoint(new Vector3(Mathf.Lerp(0.2f, 0.06f, e), 1.35f, 0.2f + 0.48f * e))
                    : model.TransformPoint(new Vector3(-0.14f, 1.42f, 0.24f));
                return true;
            }
            if (brain.HandsUp)
            {
                // Manos arriba (atraco): por encima de la cabeza, abiertas a los lados.
                target = model.TransformPoint(new Vector3(side * 0.24f, surrender ? 1.56f : 1.98f, 0.06f)); // de rodillas, más bajo
                return true;
            }
            if (cower)
            {
                // Las manos sobre la cabeza.
                target = head ? head.TransformPoint(new Vector3(side * 0.09f, 0.12f, -0.02f)) : model.TransformPoint(new Vector3(side * 0.1f, 1.2f, 0.2f));
                return true;
            }
            if (sitting)
            {
                // Los antebrazos sobre los muslos.
                target = model.TransformPoint(new Vector3(side * 0.16f, 0.6f, 0.38f));
                return true;
            }
            if (!atSpot || pistolOut && i == 1) return false;
            // Apoyado, hablando o con el cigarro, las manos las lleva el clip.
            if (leanW > 0f || talkW > 0f || i == 1 && smokeHold > 0f) return false;
            if (i == 1 && smoker && Loitering(activity))
            {
                // Fumando: el cigarro abajo, en la mano suelta, y en cada calada a la boca.
                float puff = Puff(t);
                if (puff < 0.01f || !head) return false;
                var low = model.TransformPoint(new Vector3(0.2f, 0.95f, 0.12f));
                var mouth = head.TransformPoint(new Vector3(0.03f, -0.06f, 0.14f));
                target = Vector3.Lerp(low, mouth, puff);
                return true;
            }
            switch (activity)
            {
                case NpcActivity.Warm:
                    // Las palmas hacia el fuego, delante.
                    target = model.TransformPoint(new Vector3(side * 0.16f, 1.05f + Mathf.Sin(t * 2f + i) * 0.02f, 0.5f));
                    return true;
                case NpcActivity.Sell:
                case NpcActivity.Wait:
                    // Manos en el bolsillo de la sudadera (o cruzadas delante, esperando).
                    target = model.TransformPoint(new Vector3(side * 0.07f, 1.02f, 0.2f));
                    return true;
                case NpcActivity.Mourn:
                    target = model.TransformPoint(new Vector3(side * 0.05f, 1.0f, 0.22f));
                    return true;
                case NpcActivity.Hangout:
                    // En corro: unos con los brazos cruzados; otros gesticulan con una mano al hablar.
                    if (ArmsCrossed)
                    {
                        target = model.TransformPoint(new Vector3(-side * 0.12f, 1.22f, 0.2f));
                        return true;
                    }
                    if (i == 1 && !clipTalk[0])
                    {
                        float talk = Mathf.PerlinNoise(t * 0.7f, gestureSeed);
                        if (talk < 0.5f) return false;
                        target = model.TransformPoint(new Vector3(0.22f + Mathf.Sin(t * 3.1f) * 0.06f, 1.2f + Mathf.Sin(t * 4.3f) * 0.08f, 0.38f));
                        return true;
                    }
                    return false;
            }
            return false;
        }

        static void Blend(Transform t, Quaternion target, float k)
        {
            if (t) t.localRotation = Quaternion.Slerp(t.localRotation, target, k);
        }
    }
}
