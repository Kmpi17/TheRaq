using UnityEngine;

namespace GTAChiraq
{
    public enum DamageKind { Melee, Bullet, Fall, Cut }

    /// <summary>Dónde da un golpe o un disparo en un personaje. <see cref="Unknown"/>: sin huesos (dianas) o una caída.</summary>
    public enum BodyZone { Unknown, Head, Torso, Arm, Leg }

    /// <summary>Un golpe, un disparo o una caída: cuánto daño, de qué tipo, dónde y desde dónde.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public DamageKind Kind;
        public Vector3 Point;
        public Vector3 Direction;
        public GameObject Source;
        public BodyZone Zone; // la pone Health al recibirlo (si no venía ya)

        public DamageInfo(float amount, DamageKind kind, Vector3 point, Vector3 direction, GameObject source)
        {
            Amount = amount;
            Kind = kind;
            Point = point;
            Direction = direction;
            Source = source;
            Zone = BodyZone.Unknown;
        }
    }

    /// <summary>
    /// Vida y chaleco (lógica pura). El chaleco absorbe el 70 % de los golpes y disparos hasta gastarse;
    /// las caídas no las para el chaleco.
    /// </summary>
    public sealed class HealthPool
    {
        public const float ArmorAbsorb = 0.7f;

        public float Max { get; }
        public float MaxArmor { get; }
        public float Current { get; private set; }
        public float Armor { get; private set; }
        public bool IsDead => Current <= 0f;

        public HealthPool(float max, float armor = 0f, float maxArmor = 100f)
        {
            Max = Mathf.Max(1f, max);
            MaxArmor = Mathf.Max(0f, maxArmor);
            Current = Max;
            Armor = Mathf.Clamp(armor, 0f, MaxArmor);
        }

        /// <summary>Aplica el daño y devuelve cuánta vida se ha perdido.</summary>
        public float Damage(float amount, bool armorProtects = true)
        {
            if (IsDead || amount <= 0f) return 0f;
            float toHealth = amount;
            if (armorProtects && Armor > 0f)
            {
                float absorbed = Mathf.Min(Armor, amount * ArmorAbsorb);
                Armor -= absorbed;
                toHealth -= absorbed;
            }
            float before = Current;
            Current = Mathf.Max(0f, Current - toHealth);
            return before - Current;
        }

        /// <summary>Deja la vida a 0 (un tiro en la cabeza) y devuelve cuánta se ha perdido. El chaleco no cuenta.</summary>
        public float Kill()
        {
            float before = Current;
            Current = 0f;
            return before;
        }

        /// <summary>Cura (sin pasar del máximo) y devuelve lo curado. Muerto no se cura.</summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f) return 0f;
            float before = Current;
            Current = Mathf.Min(Max, Current + amount);
            return Current - before;
        }

        public float AddArmor(float amount)
        {
            if (amount <= 0f) return 0f;
            float before = Armor;
            Armor = Mathf.Min(MaxArmor, Armor + amount);
            return Armor - before;
        }
    }

    /// <summary>
    /// Energía (lógica pura): la gastan esprintar, escalar y pegar. Se recupera sola tras un momento sin gastarla.
    /// Si llega a 0, el personaje queda agotado (no esprinta) hasta recuperar el 30 %.
    /// </summary>
    public sealed class StaminaPool
    {
        public float Max { get; }
        // Más aguante (2026-12-02, petición del usuario: «pierde capacidad para continuar demasiado rápido»): antes 22/s
        // tras 0.9 s y agotado hasta el 30 %.
        public float RegenRate = StaminaMath.RegenPerSecond;
        public float RegenDelay = StaminaMath.RegenDelay;
        public float RecoverFraction = StaminaMath.RecoverFraction;
        public float BoostMultiplier = 2.5f;

        public float Current { get; private set; }
        public bool Exhausted { get; private set; }
        public float BoostLeft { get; private set; }
        float sinceUse;

        public StaminaPool(float max = 100f)
        {
            Max = Mathf.Max(1f, max);
            Current = Max;
            sinceUse = RegenDelay;
        }

        public bool CanSprint => !Exhausted && Current > 0f;

        /// <summary>Gasta <paramref name="amount"/> si no está agotado (aunque no llegue, se queda a 0). Devuelve si pudo.</summary>
        public bool TrySpend(float amount)
        {
            if (Exhausted) return false;
            Drain(amount);
            return true;
        }

        public void Drain(float amount)
        {
            if (amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount);
            sinceUse = 0f;
            if (Current <= 0f) Exhausted = true;
        }

        public void Restore(float amount)
        {
            if (amount <= 0f) return;
            Current = Mathf.Min(Max, Current + amount);
            if (Current >= Max * RecoverFraction - 0.001f) Exhausted = false; // margen: 100 × 0.3f da 30.0000012
        }

        /// <summary>Recuperación más rápida durante <paramref name="seconds"/> (bebida energética).</summary>
        public void Boost(float seconds) => BoostLeft = Mathf.Max(BoostLeft, seconds);

        public void Tick(float dt)
        {
            sinceUse += dt;
            float multiplier = BoostLeft > 0f ? BoostMultiplier : 1f;
            BoostLeft = Mathf.Max(0f, BoostLeft - dt);
            if (sinceUse >= RegenDelay) Restore(RegenRate * multiplier * dt);
        }
    }

    /// <summary>
    /// Números de la energía del jugador (2026-12-02: más aguante). Esprintar gasta <see cref="SprintPerSecond"/> por
    /// segundo de 100: unos 14 s seguidos (antes 8). Se recupera a <see cref="RegenPerSecond"/>/s tras
    /// <see cref="RegenDelay"/> s; agotado, se vuelve a esprintar al llegar a <see cref="RecoverFraction"/>.
    /// </summary>
    public static class StaminaMath
    {
        public const float SprintPerSecond = 7f;
        public const float RegenPerSecond = 30f;
        public const float RegenDelay = 0.6f;
        public const float RecoverFraction = 0.2f;
        /// <summary>Agotado va trotando a esta parte de la velocidad de correr.</summary>
        public const float ExhaustedSpeed = 0.8f;
        /// <summary>Escalar o saltar cuesta esta parte de lo que costaba antes.</summary>
        public const float ClimbCostFactor = 0.65f;

        /// <summary>
        /// Cuánto esprint queda (0 = correr normal, 1 = esprint entero) con <paramref name="fraction"/> de energía: por
        /// encima del 25 %, todo; por debajo se va apagando hasta un 40 %, para no pasar de golpe a jadear.
        /// </summary>
        public static float SprintFade(float fraction) => Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(fraction / 0.25f));
    }

    /// <summary>Cálculos de combate (puros).</summary>
    public static class CombatMath
    {
        /// <summary>
        /// Cuánto hay que recoger el arma (0–1) con la pared a <paramref name="free"/> m del hombro cuando el brazo con el
        /// arma mide <paramref name="need"/> m. Con un 15 % de margen no se nota; sin sitio para la mitad, ya no se dispara
        /// (<see cref="PlayerCombat.ObstructedAt"/>).
        /// </summary>
        public static float WeaponObstruction(float free, float need)
        {
            if (need <= 0f) return 0f;
            return Mathf.Clamp01((need * 1.0f - free) / (need * 0.85f));
        }

        /// <summary>
        /// Dispersión de un disparo en grados: la base del arma más el retroceso acumulado (bloom) y lo que se mueve
        /// el tirador. Sin apuntar (desde la cadera) es 2.5 veces mayor; agachado, un 30 % menor.
        /// </summary>
        public static float Spread(float baseSpread, bool aiming, float speed, float bloom, bool crouched = false)
            => (baseSpread + bloom + speed * 0.35f) * (aiming ? 1f : 2.5f) * (crouched ? CrouchSpreadFactor : 1f);

        public const float CrouchSpreadFactor = 0.7f;

        /// <summary>
        /// Dispersión con las piezas del arma (<see cref="WeaponParts"/>): apuntando y asentado se aplica la mira de
        /// punto rojo; sin apuntar, el láser. Mientras la mira aún no ha asentado, dispara como sin apuntar.
        /// </summary>
        public static float PartSpread(ItemDef weapon, bool aiming, bool aimSettled, float speed, float bloom, bool crouched = false)
        {
            bool settled = aiming && aimSettled;
            return Spread(weapon.Spread, settled, speed, bloom, crouched) * (settled ? weapon.AimSpreadScale : weapon.HipSpreadScale);
        }

        /// <summary>
        /// Dispersión disparando desde el coche (drive-by): algo más que apuntando a pie y crece con la velocidad, pero
        /// con tope (a 20 m/s ya no empeora), para que se pueda acertar pasando despacio por delante.
        /// </summary>
        public static float DriveBySpread(float baseSpread, float carSpeed, float bloom)
            => (baseSpread + bloom + Mathf.Min(Mathf.Abs(carSpeed), 20f) * 0.15f) * 1.3f;

        /// <summary>Por la ventanilla: hacia los lados y atrás, no hacia delante a través del parabrisas (menos de 35°).</summary>
        public const float DriveByMinAngle = 35f;

        public static bool DriveByAllowed(Vector3 aimDirection, Vector3 carForward)
        {
            aimDirection.y = 0f;
            carForward.y = 0f;
            if (aimDirection.sqrMagnitude < 1e-6f || carForward.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(aimDirection, carForward) >= DriveByMinAngle;
        }

        /// <summary>A ciegas desde la cobertura: cuatro veces la dispersión y 6° más (se tira «por si acaso»).</summary>
        public static float BlindFireSpread(float spread) => spread * 4f + 6f;

        /// <summary>
        /// Probabilidad de quitarle el arma de un empujón: 45 % si la lleva bajada, 25 % si te está apuntando (la tiene
        /// bien cogida); cansado, la mitad.
        /// </summary>
        public static float DisarmChance(bool targetAiming, float stamina01) =>
            (targetAiming ? 0.25f : 0.45f) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(stamina01));

        /// <summary>
        /// Velocidad para lanzar algo (la botella) de <paramref name="from"/> a <paramref name="target"/> a
        /// <paramref name="speed"/> m/s en horizontal, con la parábola que hace falta para llegar (hasta 35 m).
        /// </summary>
        public static Vector3 ThrowVelocity(Vector3 from, Vector3 target, float speed)
        {
            var d = target - from;
            var flat = new Vector3(d.x, 0f, d.z);
            float dist = Mathf.Min(flat.magnitude, 35f);
            if (dist < 0.1f) return Vector3.up * 2f;
            float t = dist / Mathf.Max(1f, speed);
            float g = -Physics.gravity.y;
            float vy = d.y / t + 0.5f * g * t;
            return flat.normalized * speed + Vector3.up * vy;
        }

        /// <summary>Desvía <paramref name="direction"/> dentro de un cono de <paramref name="angle"/> grados. <paramref name="disc"/> es un punto del círculo unidad.</summary>
        public static Vector3 Scatter(Vector3 direction, float angle, Vector2 disc)
        {
            if (direction.sqrMagnitude < 1e-8f) return direction;
            float t = Mathf.Tan(Mathf.Clamp(angle, 0f, 89f) * Mathf.Deg2Rad);
            disc = Vector2.ClampMagnitude(disc, 1f);
            return (Quaternion.LookRotation(direction) * new Vector3(disc.x * t, disc.y * t, 1f)).normalized;
        }
    }

    /// <summary>
    /// Daño por zonas (lógica pura), igual para el jugador y para todos los NPC. El daño de un arma es lo que hace
    /// una bala en el pecho: con la 9 mm (50) y 100 de vida, un tiro en la cabeza mata, dos en el pecho matan y en
    /// brazos y piernas hacen falta seis. Con otra arma las cuentas salen solas de su daño. El chaleco solo protege el
    /// tronco; la cabeza y los miembros van al descubierto.
    /// </summary>
    public static class DamageModel
    {
        public const float LimbBulletFactor = 0.34f; // 9 mm: 17 por tiro → 6 tiros en brazos o piernas
        public const float HeadMeleeFactor = 1.5f;   // un puñetazo en la cara duele más, pero no mata de uno
        public const float LimbMeleeFactor = 0.6f;

        public struct Result
        {
            public float Amount;
            public bool ArmorProtects;
            public bool Lethal; // mata sin más (bala en la cabeza)
        }

        public static Result Resolve(float amount, DamageKind kind, BodyZone zone)
        {
            switch (kind)
            {
                case DamageKind.Fall:
                    return new Result { Amount = amount };
                case DamageKind.Bullet:
                    if (zone == BodyZone.Head) return new Result { Amount = amount, Lethal = true };
                    if (zone is BodyZone.Arm or BodyZone.Leg) return new Result { Amount = amount * LimbBulletFactor };
                    return new Result { Amount = amount, ArmorProtects = true };
                default:
                    if (zone == BodyZone.Head) return new Result { Amount = amount * HeadMeleeFactor };
                    if (zone is BodyZone.Arm or BodyZone.Leg) return new Result { Amount = amount * LimbMeleeFactor };
                    return new Result { Amount = amount, ArmorProtects = true };
            }
        }

        /// <summary>Aplica un golpe a la vida y devuelve cuánta se ha perdido.</summary>
        public static float Apply(HealthPool pool, float amount, DamageKind kind, BodyZone zone)
        {
            if (pool.IsDead) return 0f;
            var r = Resolve(amount, kind, zone);
            return r.Lethal ? pool.Kill() : pool.Damage(r.Amount, r.ArmorProtects);
        }

        /// <summary>Cuántas balas de <paramref name="damage"/> hacen falta en esa zona (para tests y documentación).</summary>
        public static int ShotsToKill(float damage, BodyZone zone, float health = 100f, float armor = 0f)
        {
            var pool = new HealthPool(health, armor);
            int shots = 0;
            while (!pool.IsDead && shots < 1000)
            {
                Apply(pool, damage, DamageKind.Bullet, zone);
                shots++;
            }
            return shots;
        }
    }

    /// <summary>Segmento del cuerpo (entre dos articulaciones) con su grosor, para saber a qué zona da un impacto.</summary>
    public struct BodySegment
    {
        public BodyZone Zone;
        public Vector3 A, B;
        public float Radius;

        public BodySegment(BodyZone zone, Vector3 a, Vector3 b, float radius)
        {
            Zone = zone;
            A = a;
            B = b;
            Radius = radius;
        }
    }

    public static class HitZoneMath
    {
        public static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len);
            return Vector3.Distance(p, a + ab * t);
        }

        /// <summary>La zona del segmento más cercano al punto (contando su grosor).</summary>
        public static BodyZone Classify(Vector3 point, System.Collections.Generic.IReadOnlyList<BodySegment> segments)
        {
            var best = BodyZone.Unknown;
            float bestDist = float.MaxValue;
            foreach (var s in segments)
            {
                float d = SegmentDistance(point, s.A, s.B) - s.Radius;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = s.Zone;
                }
            }
            return best;
        }
    }
}
