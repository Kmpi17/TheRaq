using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Coche de una banda que persigue al jugador (petición del usuario, 2026-11-28: «si huyes en coche, los rivales te
    /// siguen en coche y hacen drive-by»). Lo saca <see cref="NpcPopulation"/> (<c>GangChaseTick</c>) cuando el jugador se
    /// escapa en coche de una pelea con una banda: es una copia de un coche aparcado que conduce sola con
    /// <see cref="VehicleController.SetAutoInput"/> por la red de calles (<see cref="PolicePath"/>) y, cerca, directa.
    /// <list type="bullet">
    /// <item>A menos de <see cref="DriveByRange"/> m y a la vista, se pone a su lado y los de dentro disparan por la
    /// ventanilla en ráfagas (las balas que dan en el coche del jugador le hieren a veces: entran por los
    /// cristales).</item>
    /// <item>Si el jugador va a pie cerca o el coche se queda parado a su lado, bajan (2–3 armados) y pelean a pie.</item>
    /// <item>Lejos y sin verle un rato, se va y desaparece.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class GangCar : MonoBehaviour
    {
        public const float DriveByRange = 24f;
        /// <summary>Probabilidad de que una bala que da en el coche del jugador le hiera a él.</summary>
        public const float ThroughWindowChance = 0.35f;

        VehicleController vehicle;
        NpcPopulation population;
        Transform player;
        Health playerHealth;
        VehicleEntry playerEntry;
        Faction faction;
        string weaponId;
        List<Vector3> path = new();
        int pathIndex, crewSize;
        float repathAt, stuckFor, reverseUntil, reverseSteer, nextShot, lastSeen, burstLeft;
        Vector3 pathGoal;
        bool bailed;
        AudioSource gunAudio;
        static AudioClip shotClip;
        Camera cam;

        public Faction Faction => faction;
        public bool Bailed => bailed;

        public void Init(NpcPopulation owner, Transform target, Faction gang)
        {
            population = owner;
            player = target;
            playerHealth = target ? target.GetComponent<Health>() : null;
            playerEntry = target ? target.GetComponent<VehicleEntry>() : null;
            faction = gang;
            crewSize = Random.Range(2, 4);
            weaponId = NpcMath.RollWeapon(Random.value, true);
            lastSeen = Time.time;
            vehicle = GetComponent<VehicleController>();
            // Que no se pueda robar con F mientras lo llevan ellos (la copia trae la cerradura del aparcado).
            if (TryGetComponent<VehicleLock>(out var carLock)) carLock.enabled = false;
            gunAudio = gameObject.AddComponent<AudioSource>();
            gunAudio.spatialBlend = 1f;
            gunAudio.minDistance = 6f;
            gunAudio.maxDistance = 120f;
            shotClip ??= ProceduralSfx.Gunshot();
            cam = Camera.main;
        }

        void Update()
        {
            if (!player || !vehicle || bailed) return;
            float now = Time.time;
            var target = playerEntry && playerEntry.IsDriving ? playerEntry.CurrentVehicle.transform : player;
            var tp = target.position;
            float dist = Flat(tp - transform.position);
            bool see = dist < 90f && !Physics.Linecast(transform.position + Vector3.up * 1.3f, tp + Vector3.up * 1f, ~((1 << GameLayers.Vehicle) | (1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc)), QueryTriggerInteraction.Ignore);
            if (see) lastSeen = now;

            // Se rinden: lejos y sin verle medio minuto, o la víctima ha muerto.
            if ((now - lastSeen > 30f && dist > 120f) || (playerHealth && playerHealth.IsDead))
            {
                if (!Visible(transform.position) || dist > 200f)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            bool playerOnFoot = !(playerEntry && playerEntry.IsDriving);
            if (playerOnFoot && dist < 30f && vehicle.ForwardSpeed < 6f)
            {
                Bail();
                return;
            }

            // A su lado (por la izquierda del jugador, la ventanilla del copiloto apunta hacia él) para el drive-by.
            Vector3 goal = tp;
            bool close = dist < DriveByRange;
            if (close && !playerOnFoot) goal = tp - target.right * 3.5f + target.forward * 1.5f;
            float cruise = close ? Mathf.Max(8f, (playerEntry && playerEntry.IsDriving ? playerEntry.CurrentVehicle.ForwardSpeed : 0f) + 2f) : 21f;
            if (playerOnFoot && dist < 45f) cruise = 6f;
            Drive(goal, cruise, close || dist < 25f, now);

            if (close && see) DriveByTick(now, target, dist);
        }

        // ---------- Disparos por la ventanilla ----------

        void DriveByTick(float now, Transform target, float dist)
        {
            if (now < nextShot) return;
            var def = ItemCatalog.Get(weaponId) ?? ItemCatalog.Get(ItemCatalog.Pistol);
            if (burstLeft <= 0) burstLeft = def.Automatic ? Random.Range(4, 9) : Random.Range(2, 4);
            burstLeft--;
            nextShot = now + (burstLeft <= 0 ? Random.Range(0.9f, 1.8f) : def.Automatic ? def.FireInterval * 1.3f : Random.Range(0.3f, 0.5f));

            var aim = target.position + Vector3.up * 1f;
            float side = Vector3.Dot(aim - transform.position, transform.right) >= 0f ? 1f : -1f;
            var origin = transform.position + Vector3.up * 1.25f + transform.right * (side * 1f);
            float spread = NpcMath.ShotSpread(dist, true, 0.4f) * 1.4f;
            var dir = CombatMath.Scatter((aim - origin).normalized, spread, Random.insideUnitCircle);
            int pellets = Mathf.Max(1, def.Pellets);
            for (int p = 0; p < pellets; p++)
            {
                var d = pellets > 1 ? CombatMath.Scatter(dir, def.PelletSpread, Random.insideUnitCircle) : dir;
                if (!NearestHit(origin, d, def.Range, out var hit))
                {
                    NpcAlerts.Bullet(origin, origin + d * def.Range, gameObject);
                    continue;
                }
                NpcAlerts.Bullet(origin, hit.point, gameObject);
                var victim = hit.collider.GetComponentInParent<Health>();
                var car = hit.collider.GetComponentInParent<VehicleController>();
                if (victim && !victim.IsDead) victim.TakeDamage(new DamageInfo(def.Damage, DamageKind.Bullet, hit.point, d, gameObject));
                else if (car && playerEntry && playerEntry.CurrentVehicle == car && playerHealth && Random.value < ThroughWindowChance)
                {
                    // Entra por el cristal: le da al jugador en el tronco o en un brazo.
                    var zone = Random.value < 0.7f ? BodyZone.Torso : BodyZone.Arm;
                    var info = new DamageInfo(def.Damage, DamageKind.Bullet, player.position + Vector3.up * 1.1f, d, gameObject) { Zone = zone };
                    playerHealth.TakeDamage(info);
                }
                if (hit.rigidbody && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(d * 2f, hit.point, ForceMode.Impulse);
                CarDamage.BulletHit(hit.collider, hit.point, d);
            }
            NpcAlerts.Gunshot(transform.position, gameObject, player ? player.gameObject : null);
            gunAudio.PlayOneShot(ProceduralSfx.GunshotFor(weaponId), 0.9f);
        }

        readonly RaycastHit[] hits = new RaycastHit[12];

        bool NearestHit(Vector3 origin, Vector3 dir, float range, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(origin, dir, hits, range, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    best = hits[i];
                }
            }
            return bestDist < float.MaxValue;
        }

        // ---------- Bajar ----------

        void Bail()
        {
            bailed = true;
            vehicle.SetAutoInput(Vector2.zero, true);
            if (!population) return;
            if (vehicle) CarDoor.For(vehicle).Pulse();
            for (int i = 0; i < crewSize; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                var p = transform.position + transform.right * (s * 2f) - transform.forward * (i / 2) * 1.2f;
                var b = population.Spawn(faction, NpcRole.Gang, true, p, false, default, transform.eulerAngles.y);
                if (b && playerHealth) b.Engage(playerHealth);
            }
            // El coche se queda ahí, abierto: se puede coger.
            vehicle.ClearAutoInput();
        }

        // ---------- Conducir (como PoliceCar) ----------

        void Drive(Vector3 goal, float cruise, bool direct, float now)
        {
            float dt = Time.deltaTime;
            var net = WantedSystem.Instance ? WantedSystem.Instance.Network : null;
            Vector3 aim;
            float toGoal = Flat(goal - transform.position);
            if (direct || toGoal < 25f || !net) aim = goal;
            else
            {
                if (path.Count == 0 || now > repathAt || Flat(pathGoal - goal) > 25f)
                {
                    path = PolicePath.Find(net, transform.position, transform.forward, goal);
                    pathIndex = 0;
                    repathAt = now + 2.5f;
                    pathGoal = goal;
                }
                while (pathIndex < path.Count)
                {
                    var p = path[pathIndex];
                    float d = Flat(p - transform.position);
                    if (d < 5f || d < 25f && transform.InverseTransformPoint(p).z < 0f && pathIndex + 1 < path.Count) pathIndex++;
                    else break;
                }
                aim = pathIndex < path.Count ? path[pathIndex] : goal;
            }
            var local = transform.InverseTransformPoint(aim);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float speed = vehicle.ForwardSpeed;
            float desired = Mathf.Lerp(cruise, 6f, Mathf.Clamp01(Mathf.Abs(angle) / 70f));
            float steer = Mathf.Clamp(angle / 28f, -1f, 1f);
            float throttle = Mathf.Clamp((desired - speed) * 0.25f, -1f, 1f);
            bool handbrake = Mathf.Abs(angle) > 75f && speed > 9f;
            stuckFor = throttle > 0.3f && Mathf.Abs(speed) < 0.7f ? stuckFor + dt : 0f;
            if (Mathf.Abs(angle) > 110f && Mathf.Abs(speed) < 4f && now >= reverseUntil + 2.5f)
            {
                reverseUntil = now + 1.4f;
                reverseSteer = -Mathf.Sign(angle);
            }
            if (stuckFor > 1.5f)
            {
                stuckFor = 0f;
                reverseUntil = now + 1.6f;
                reverseSteer = -Mathf.Sign(angle == 0f ? 1f : angle);
            }
            if (now < reverseUntil)
            {
                throttle = -0.8f;
                steer = reverseSteer;
                handbrake = false;
            }
            vehicle.SetAutoInput(new Vector2(steer, throttle), handbrake);
        }

        bool Visible(Vector3 p)
        {
            if (!cam) cam = Camera.main;
            if (!cam) return false;
            var v = cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f && v.z < 160f;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
