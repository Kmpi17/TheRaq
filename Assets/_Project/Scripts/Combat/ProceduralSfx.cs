using System;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Sonidos provisionales generados en código (ruido con caída), mientras no haya audio de verdad.</summary>
    public static class ProceduralSfx
    {
        const int Rate = 22050;

        /// <summary>
        /// Beat drill en bucle (2 compases a <paramref name="bpm"/>): bombo en el 1 y el 3 de cada compás largo, caja en
        /// el 3, charles en corcheas con redobles de tresillo y un 808 que se arrastra. El bucle dura 8 negras: con los
        /// golpes del estudio a la mitad de tempo, cada golpe cae en un bombo o una caja.
        /// </summary>
        public static AudioClip DrillBeat(float bpm)
        {
            float q = 60f / Mathf.Max(40f, bpm), s16 = q / 4f, length = q * 8f;
            int[] kicks = { 0, 3, 16, 19, 22 };
            int[] snares = { 8, 24 };
            var hats = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 32; i += 2) hats.Add(i * s16);
            foreach (int roll in new[] { 12, 28 })
                for (int k = 1; k < 3; k++) hats.Add((roll + k * 2f / 3f) * s16); // tresillos
            // 808: (semicorchea, frecuencia de salida, frecuencia final)
            var bass = new[] { (0, 49f, 49f), (6, 49f, 58.3f), (16, 46.2f, 46.2f), (22, 55f, 41.2f) };

            return Make("BeatDrill", length, 20, (t, n) =>
            {
                float x = 0f;
                foreach (int k in kicks)
                {
                    float d = t - k * s16;
                    if (d < 0f || d > 0.35f) continue;
                    x += Mathf.Sin(2f * Mathf.PI * (45f * d + 75f * (1f - Mathf.Exp(-d * 25f)) / 25f)) * Mathf.Exp(-d * 14f) * 0.9f;
                }
                foreach (int k in snares)
                {
                    float d = t - k * s16;
                    if (d < 0f || d > 0.3f) continue;
                    x += (n * 0.55f + Mathf.Sin(2f * Mathf.PI * 190f * d) * 0.35f) * Mathf.Exp(-d * 20f);
                }
                foreach (float h in hats)
                {
                    float d = t - h;
                    if (d < 0f || d > 0.06f) continue;
                    x += n * Mathf.Exp(-d * 95f) * 0.16f;
                }
                for (int i = 0; i < bass.Length; i++)
                {
                    float start = bass[i].Item1 * s16, end = i + 1 < bass.Length ? bass[i + 1].Item1 * s16 : length;
                    float d = t - start;
                    if (d < 0f || t >= end) continue;
                    float f0 = bass[i].Item2, f1 = bass[i].Item3;
                    float phase = f1 * d + (f0 - f1) * (1f - Mathf.Exp(-d * 6f)) / 6f; // se arrastra hacia f1
                    float env = Mathf.Exp(-d * 0.9f) * Mathf.Clamp01((end - t) * 40f);
                    x += (float)Math.Tanh(Mathf.Sin(2f * Mathf.PI * phase) * 1.8f) * 0.45f * env;
                }
                return x * 0.75f;
            });
        }

        static AudioClip Make(string name, float seconds, int seed, Func<float, float, float> sample)
        {
            int n = Mathf.Max(1, (int)(seconds * Rate));
            var data = new float[n];
            var rng = new System.Random(seed);
            for (int i = 0; i < n; i++)
                data[i] = Mathf.Clamp(sample((float)i / Rate, (float)(rng.NextDouble() * 2.0 - 1.0)), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Como <see cref="Make"/>, pasado por un filtro de graves (<paramref name="cut"/>, 0–1) que da dos vueltas al
        /// bucle: la segunda empieza con el estado del final, así que empalma sin chasquido.
        /// </summary>
        static AudioClip MakeLoop(string name, float seconds, int seed, float cut, Func<float, float, float> sample)
        {
            var clip = Make(name, seconds, seed, sample);
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            var filtered = new float[data.Length];
            float low = 0f;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < data.Length; i++) filtered[i] = low += (data[i] - low) * cut;
            clip.SetData(filtered, 0);
            return clip;
        }

        /// <summary>Variantes de cada paso (para que no suenen todos iguales).</summary>
        public const int StepVariants = 3;
        static readonly System.Collections.Generic.Dictionary<int, AudioClip> steps = new();
        static readonly AudioClip[] swishes = new AudioClip[StepVariants];

        /// <summary>
        /// Un paso sobre <paramref name="surface"/> (2026-11-30, <see cref="Footsteps"/>): golpe sordo y roce seco en la
        /// acera, roce blando en el césped, golpe con algo de sonido metálico en la chapa, hueco en la madera, crujido en
        /// la grava y la nieve, salpicadura mojada. Generado una vez por superficie y variante.
        /// </summary>
        public static AudioClip Step(StepSurface surface, int variant)
        {
            variant = Mathf.Abs(variant) % StepVariants;
            int key = (int)surface * StepVariants + variant;
            if (steps.TryGetValue(key, out var clip) && clip) return clip;
            int seed = 100 + key;
            float lp = 0f, hp = 0f, prev = 0f;
            // Filtros de un polo (el muestreo va en orden, así que pueden llevar estado).
            float Low(float x, float a) => lp += (x - lp) * a;
            float High(float x) { hp = 0.85f * (hp + x - prev); prev = x; return hp; }
            float v = 1f + variant * 0.07f;
            clip = surface switch
            {
                StepSurface.Grass => Make("Paso_Cesped", 0.2f, seed, (t, n) =>
                    Low(n, 0.12f) * Mathf.Clamp01(t * 120f) * Mathf.Exp(-t * 16f) * 1.6f),
                StepSurface.Metal => Make("Paso_Chapa", 0.3f, seed, (t, n) =>
                    (n * Mathf.Exp(-t * 90f) * 0.4f + (Mathf.Sin(2f * Mathf.PI * 410f * v * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 1170f * v * t) * 0.12f) * Mathf.Exp(-t * 22f)
                     + Mathf.Sin(2f * Mathf.PI * 85f * t) * Mathf.Exp(-t * 35f) * 0.5f)),
                StepSurface.Wood => Make("Paso_Madera", 0.2f, seed, (t, n) =>
                    Mathf.Sin(2f * Mathf.PI * 150f * v * t) * Mathf.Exp(-t * 30f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 330f * v * t) * Mathf.Exp(-t * 45f) * 0.25f
                    + n * Mathf.Exp(-t * 110f) * 0.3f),
                StepSurface.Gravel => Make("Paso_Grava", 0.24f, seed, (t, n) =>
                    (Mathf.Abs(n) > 0.55f ? n : n * 0.2f) * Mathf.Exp(-t * 14f) * 0.75f + Mathf.Sin(2f * Mathf.PI * 80f * t) * Mathf.Exp(-t * 40f) * 0.3f),
                StepSurface.Snow => Make("Paso_Nieve", 0.26f, seed, (t, n) =>
                    Low(Mathf.Abs(n) > 0.7f ? n : n * 0.3f, 0.35f) * Mathf.Clamp01(t * 60f) * Mathf.Exp(-t * 11f) * 1.3f),
                StepSurface.Soft => Make("Paso_Alfombra", 0.14f, seed, (t, n) =>
                    Low(n, 0.06f) * Mathf.Exp(-t * 30f) * 1.4f + Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 45f) * 0.25f),
                StepSurface.Wet => Make("Paso_Mojado", 0.24f, seed, (t, n) =>
                    High(n) * Mathf.Clamp01(t * 90f) * Mathf.Exp(-t * 17f) * 0.7f + Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-t * 45f) * 0.4f),
                _ => Make("Paso_Acera", 0.16f, seed, (t, n) =>
                    Mathf.Sin(2f * Mathf.PI * 95f * v * t) * Mathf.Exp(-t * 42f) * 0.6f + High(n) * Mathf.Exp(-t * 75f) * 0.45f
                    + n * Mathf.Exp(-Mathf.Abs(t - 0.05f) * 160f) * 0.15f), // talón y luego la punta
            };
            steps[key] = clip;
            return clip;
        }

        /// <summary>El roce de la ropa al correr (sudadera, chaquetón): ruido suave con una campana de 0.18 s.</summary>
        public static AudioClip ClothSwish(int variant)
        {
            variant = Mathf.Abs(variant) % StepVariants;
            if (swishes[variant]) return swishes[variant];
            float lp = 0f;
            return swishes[variant] = Make("Ropa", 0.18f, 200 + variant, (t, n) =>
                (lp += (n - lp) * 0.08f) * Mathf.Sin(Mathf.PI * t / 0.18f) * 1.6f);
        }

        static readonly System.Collections.Generic.Dictionary<string, AudioClip> gunshots = new();
        static AudioClip glass;
        /// <summary>El de cristal, generado una vez.</summary>
        public static AudioClip GlassClip => glass ? glass : glass = Glass();

        /// <summary>
        /// Disparo propio de cada arma (2026-11-28): grave y largo el revólver y la AK, seco y corto el de bolsillo, con
        /// mucho estallido la escopeta (<see cref="GunshotSound"/>). Se genera una vez por arma.
        /// </summary>
        public static AudioClip GunshotFor(string weaponId)
        {
            weaponId ??= ItemCatalog.Pistol;
            if (gunshots.TryGetValue(weaponId, out var clip) && clip) return clip;
            var s = GunshotSound.For(weaponId);
            float low = 0f;
            clip = Make("Disparo_" + weaponId, s.Length, s.Seed, (t, n) =>
            {
                low += (n - low) * 0.14f; // ruido grave: la onda que rebota en las fachadas
                float snap = n * Mathf.Exp(-t * 320f) * 0.9f;
                float blast = n * Mathf.Exp(-t * s.NoiseDecay) * s.Noise;
                // Golpe grave que cae de tono deprisa hasta Body (la fase es la integral de la frecuencia).
                float phase = s.Body * (t + 2.2f * (1f - Mathf.Exp(-t * 35f)) / 35f);
                float thump = Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Exp(-t * s.BodyDecay) * s.BodyGain * 1.5f;
                float echo = Mathf.Exp(-t * 6f) + Slap(t, 0.09f) * 0.8f + Slap(t, 0.19f) * 0.5f;
                float tail = low * echo * Mathf.Clamp01(t * 30f) * s.Tail * 9f;
                // Saturado: más cuerpo con el mismo pico, y los graves se notan también en altavoces pequeños.
                return (float)Math.Tanh((snap + blast + thump + tail) * 1.7f) * 0.95f * Mathf.Clamp01((s.Length - t) * 12f);
            });
            gunshots[weaponId] = clip;
            return clip;
        }

        /// <summary>Un rebote del disparo que llega a los <paramref name="at"/> segundos.</summary>
        static float Slap(float t, float at) => t < at ? 0f : Mathf.Exp(-(t - at) * 14f);

        /// <summary>El disparo con silenciador: un golpe seco y apagado, sin estampido ni eco (2026-12-06).</summary>
        public static AudioClip GunshotFor(string weaponId, bool suppressed)
        {
            if (!suppressed) return GunshotFor(weaponId);
            weaponId ??= ItemCatalog.Pistol;
            string key = weaponId + "_silenciado";
            if (gunshots.TryGetValue(key, out var clip) && clip) return clip;
            var s = GunshotSound.For(weaponId);
            clip = Make("Disparo_" + key, 0.18f, s.Seed + 50, (t, n) =>
                n * Mathf.Exp(-t * 45f) * s.Noise * 0.35f
                + Mathf.Sin(t * 2f * Mathf.PI * s.Body * 1.8f) * Mathf.Exp(-t * 40f) * s.BodyGain * 0.4f);
            gunshots[key] = clip;
            return clip;
        }

        public static AudioClip Gunshot() => Make("Disparo", 0.4f, 1,
            (t, n) => n * Mathf.Exp(-t * 16f) * 0.9f + Mathf.Sin(t * 2f * Mathf.PI * 85f) * Mathf.Exp(-t * 22f) * 0.7f);

        public static AudioClip Punch() => Make("Golpe", 0.14f, 2,
            (t, n) => (n * 0.45f + Mathf.Sin(t * 2f * Mathf.PI * 110f)) * Mathf.Exp(-t * 35f) * 0.8f);

        public static AudioClip Click() => Make("Clic", 0.05f, 3, (t, n) => n * Mathf.Exp(-t * 140f) * 0.6f);

        /// <summary>Alarma de coche: dos tonos que se alternan cada cuarto de segundo. Un segundo, para poner en bucle.</summary>
        public static AudioClip CarAlarm() => Make("Alarma", 1f, 4,
            (t, n) => Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * (t % 0.5f < 0.25f ? 880f : 620f))) * 0.22f);

        /// <summary>Claxon de coche: dos tonos desafinados (como los de verdad), con ataque y caída cortos. Medio segundo.</summary>
        public static AudioClip Horn() => Make("Claxon", 0.5f, 5,
            (t, n) => (Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 415f)) + Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 495f))) * 0.12f
                      * Mathf.Clamp01(t * 60f) * Mathf.Clamp01((0.5f - t) * 25f));

        /// <summary>
        /// Bocina del tren de mercancías al acercarse a un paso a nivel: largo, largo, corto, largo, con un acorde grave
        /// de tres notas. Unos 5 s.
        /// </summary>
        public static AudioClip TrainHorn() => Make("BocinaTren", 5.2f, 6, (t, n) =>
        {
            float[] starts = { 0f, 1.5f, 3f, 3.6f }, lengths = { 1.2f, 1.2f, 0.4f, 1.5f };
            float env = 0f;
            for (int i = 0; i < starts.Length; i++)
            {
                float u = t - starts[i];
                if (u >= 0f && u < lengths[i]) env = Mathf.Clamp01(u * 20f) * Mathf.Clamp01((lengths[i] - u) * 12f);
            }
            float chord = 0f;
            foreach (float f in new[] { 233f, 277f, 349f }) chord += Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * f)) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * f);
            return chord * env * 0.09f;
        });

        // ---------- Coches ----------
        // Los bucles duran 1 s y todas sus frecuencias son números enteros de Hz, para que empalmen sin chasquido.

        /// <summary>
        /// Motor V8 en bucle: 80 explosiones por segundo, cada una un golpe de escape que resuena y se apaga, con los ocho
        /// cilindros desiguales (el gorgoteo). Filtrado para que suene grave y no a zumbido. El coche sube el tono con
        /// <c>AudioSource.pitch</c> según el régimen.
        /// </summary>
        public static AudioClip EngineLoop()
        {
            const int firings = 80;
            float[] cylinder = { 1f, 0.72f, 0.9f, 0.6f, 0.97f, 0.8f, 0.66f, 0.86f };
            float[] late = { 0f, 0.08f, -0.04f, 0.1f, 0.02f, -0.06f, 0.07f, -0.02f };
            return MakeLoop("Motor", 1f, 8, 0.3f, (t, n) =>
            {
                float x = 0f;
                int current = Mathf.FloorToInt(t * firings);
                for (int k = current - 4; k <= current + 1; k++)
                {
                    int c = (k + 8) % 8;
                    float u = t - (k + late[c]) / firings;
                    if (u < 0f) continue;
                    x += cylinder[c] * (Mathf.Sin(2f * Mathf.PI * 62f * u) * Mathf.Exp(-u * 55f)
                                        + Mathf.Sin(2f * Mathf.PI * 170f * u) * Mathf.Exp(-u * 110f) * 0.55f
                                        + n * Mathf.Exp(-u * 190f) * 0.5f);
                }
                return (float)Math.Tanh(x * 1.1f) * 0.62f;
            });
        }

        /// <summary>Chirrido de ruedas en bucle: dos tonos agudos que tiemblan, con algo de ruido.</summary>
        public static AudioClip SkidLoop() => Make("Derrape", 1f, 9, (t, n) =>
        {
            float w = 2f * Mathf.PI * t;
            float wob = Mathf.Sin(w * 6f) * 0.004f;
            return (Mathf.Sin(w * 1180f + Mathf.Sin(w * 13f) * 3f) * 0.5f + Mathf.Sin(w * 1630f + wob * 400f) * 0.3f + n * 0.25f) * 0.35f;
        });

        /// <summary>Variantes de cada choque.</summary>
        public const int CrashVariants = 3;
        static readonly AudioClip[] crashes = new AudioClip[CrashVariants * 2];

        /// <summary>
        /// Choque de coche, generado una vez por variante. Fuerte (<paramref name="hard"/>): golpe grave, chapa que se
        /// arruga a tirones y cristales que caen. Flojo: un toque sordo de parachoques.
        /// </summary>
        public static AudioClip Crash(bool hard, int variant)
        {
            variant = Mathf.Abs(variant) % CrashVariants;
            int key = variant + (hard ? CrashVariants : 0);
            if (crashes[key]) return crashes[key];
            float tune = 1f + (variant - 1) * 0.09f, low = 0f, mid = 0f;
            if (!hard)
                return crashes[key] = Make("Toque_" + variant, 0.4f, 60 + variant, (t, n) =>
                {
                    low += (n - low) * 0.2f;
                    float thump = Mathf.Sin(2f * Mathf.PI * tune * (70f * t + 60f * (1f - Mathf.Exp(-t * 40f)) / 40f)) * Mathf.Exp(-t * 20f);
                    return (float)Math.Tanh(thump * 0.8f + low * Mathf.Exp(-t * 24f) * 1.3f) * 0.6f * Mathf.Clamp01((0.4f - t) * 20f);
                });
            float[] folds = { 0f, 0.045f + 0.01f * variant, 0.12f, 0.2f + 0.02f * variant, 0.33f };
            float[] force = { 1f, 0.75f, 0.55f, 0.4f, 0.22f };
            return crashes[key] = Make("Choque_" + variant, 1.3f, 70 + variant, (t, n) =>
            {
                low += (n - low) * 0.1f;
                mid += (n - mid) * 0.45f;
                float w = 2f * Mathf.PI * tune * t;
                float thump = Mathf.Sin(2f * Mathf.PI * tune * (46f * t + 90f * (1f - Mathf.Exp(-t * 28f)) / 28f)) * Mathf.Exp(-t * 9f) * 1.3f;
                float crunch = 0f;
                for (int i = 0; i < folds.Length; i++)
                    if (t >= folds[i]) crunch += Mathf.Exp(-(t - folds[i]) * 26f) * force[i];
                // Chapa: modos sin relación armónica y que se apagan pronto, para que no suene a campana.
                float sheet = (Mathf.Sin(w * 223f) + Mathf.Sin(w * 387f) * 0.7f + Mathf.Sin(w * 641f) * 0.5f + Mathf.Sin(w * 1093f) * 0.3f)
                              * Mathf.Exp(-t * 13f) * 0.3f;
                float glass = t > 0.08f && Mathf.Abs(n) > 0.965f ? n * Mathf.Exp(-(t - 0.08f) * 4.5f) * 0.45f : 0f;
                float body = thump + mid * crunch * 1.5f + low * Mathf.Exp(-t * 5f) * 1.6f + sheet + glass;
                return (float)Math.Tanh(body * 1.3f) * 0.92f * Mathf.Clamp01((1.3f - t) * 8f);
            });
        }

        /// <summary>Cristal que se rompe (botella).</summary>
        public static AudioClip Glass() => Make("Cristal", 0.5f, 21, (t, n) =>
        {
            float w = 2f * Mathf.PI * t;
            float tinkle = (Mathf.Sin(w * 3100f) + Mathf.Sin(w * 4700f) * 0.7f + Mathf.Sin(w * 6900f) * 0.4f) * Mathf.Exp(-t * 11f) * 0.25f;
            float crack = n * Mathf.Exp(-t * 30f) * 0.9f;
            float bits = n > 0.85f ? n * Mathf.Exp(-t * 6f) * 0.5f : 0f;
            return (tinkle + crack + bits) * 0.8f;
        });

        /// <summary>Claxon sostenido en bucle (mientras se mantiene H).</summary>
        public static AudioClip HornLoop() => Make("ClaxonBucle", 1f, 11,
            (t, n) => (Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 415f)) + Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 495f))) * 0.12f);

        /// <summary>Puerta de coche: un golpe seco y grave.</summary>
        public static AudioClip CarDoor() => Make("Puerta", 0.3f, 12,
            (t, n) => (Mathf.Sin(t * 2f * Mathf.PI * 95f) * 0.8f + n * 0.4f) * Mathf.Exp(-t * 22f) * Mathf.Clamp01(t * 400f));

        /// <summary>Puerta de coche que se abre: el clac del cierre al soltarse, más agudo y flojo que el portazo.</summary>
        public static AudioClip CarDoorOpen() => Make("PuertaCocheAbrir", 0.18f, 24,
            (t, n) => (Mathf.Sin(t * 2f * Mathf.PI * 420f) * 0.4f + n * 0.5f) * Mathf.Exp(-t * 45f) * Mathf.Clamp01(t * 600f) * 0.7f);

        /// <summary>Bisagra de una puerta de casa al abrir: un chirrido corto que sube de tono.</summary>
        public static AudioClip DoorCreak() => Make("Bisagra", 0.4f, 22, (t, n) =>
        {
            float f = 380f + 260f * t / 0.4f + Mathf.Sin(t * 70f) * 30f;
            return (Mathf.Sin(t * 2f * Mathf.PI * f) * 0.25f + n * 0.05f) * Mathf.Sin(Mathf.Clamp01(t / 0.4f) * Mathf.PI) * 0.6f;
        });

        /// <summary>Puerta de casa que cierra: golpe de madera y el pestillo.</summary>
        public static AudioClip DoorLatch() => Make("Pestillo", 0.3f, 23, (t, n) =>
            (Mathf.Sin(t * 2f * Mathf.PI * 120f) * 0.7f * Mathf.Exp(-t * 25f) + n * 0.5f * Mathf.Exp(-t * 60f)
             + (t > 0.06f ? Mathf.Sin(t * 2f * Mathf.PI * 1800f) * 0.25f * Mathf.Exp(-(t - 0.06f) * 120f) : 0f)) * Mathf.Clamp01(t * 500f));

        /// <summary>Hurgando en una cerradura de coche: rasguños metálicos sueltos.</summary>
        public static AudioClip LockScratch() => Make("Cerradura", 0.35f, 25, (t, n) =>
        {
            float grain = Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 23f)) > 0.7f ? 1f : 0.2f;
            return (n * 0.35f * grain + Mathf.Sin(t * 2f * Mathf.PI * 2600f) * 0.08f * grain) * Mathf.Sin(Mathf.Clamp01(t / 0.35f) * Mathf.PI);
        });

        // ---------- Cosas que se rompen ----------

        /// <summary>Poste o señal de metal que se dobla y cae: golpe metálico con su vibración.</summary>
        public static AudioClip MetalClang() => Make("GolpeMetal", 0.9f, 13, (t, n) =>
        {
            float w = 2f * Mathf.PI * t;
            return ((Mathf.Sin(w * 520f) + Mathf.Sin(w * 1390f) * 0.7f + Mathf.Sin(w * 2550f) * 0.4f) * Mathf.Exp(-t * 5f) * 0.35f
                    + n * Mathf.Exp(-t * 30f) * 0.6f) * 0.7f;
        });

        /// <summary>Tablones que se parten: crujidos sueltos y un golpe grave.</summary>
        public static AudioClip WoodBreak() => Make("Madera", 0.7f, 14, (t, n) =>
        {
            float crack = Mathf.Abs(n) > 0.8f ? n * Mathf.Exp(-t * 6f) : n * 0.15f * Mathf.Exp(-t * 10f);
            return (crack + Mathf.Sin(t * 2f * Mathf.PI * 140f) * Mathf.Exp(-t * 18f) * 0.7f) * 0.75f;
        });

        /// <summary>Malla metálica arrancada: tintineo de alambre y chapa.</summary>
        public static AudioClip FenceRattle() => Make("Malla", 0.8f, 15, (t, n) =>
        {
            float w = 2f * Mathf.PI * t;
            float rattle = n * (0.5f + 0.5f * Mathf.Sin(w * 31f)) * Mathf.Exp(-t * 5f);
            return (rattle * 0.6f + (Mathf.Sin(w * 3100f) + Mathf.Sin(w * 4370f)) * Mathf.Exp(-t * 8f) * 0.15f
                    + Mathf.Sin(w * 70f) * Mathf.Exp(-t * 20f) * 0.6f) * 0.7f;
        });

        /// <summary>Chorro de agua de una boca de incendio rota, en bucle (siseo).</summary>
        public static AudioClip WaterSpray() => Make("Chorro", 1f, 16,
            (t, n) => n * (0.8f + 0.2f * Mathf.Sin(t * 2f * Mathf.PI * 9f)) * 0.3f);

        /// <summary>Registrar un cuerpo: roce de ropa.</summary>
        public static AudioClip Rummage() => Make("Registrar", 0.45f, 17,
            (t, n) => n * Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 9f)) * Mathf.Clamp01((0.45f - t) * 8f) * 0.35f);

        /// <summary>Campana del paso a nivel: un golpe metálico agudo con su caída. Medio segundo, para poner en bucle.</summary>
        /// <summary>Sirena de policía: sube y baja cada 2 s (dos tonos para que suene a sirena y no a pitido).</summary>
        public static AudioClip SirenLoop() => Make("Sirena", 4f, 18, (t, n) =>
        {
            // Frecuencia 650 → 1350 Hz → 650 en 2 s; la fase es su integral (sin saltos al cerrar el bucle de 4 s).
            const float lo = 650f, span = 700f;
            float phase = 2f * Mathf.PI * (lo * t + span * (0.5f * t - 0.5f * Mathf.Sin(Mathf.PI * t) / Mathf.PI));
            return (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.15f) * 0.35f + n * 0.01f;
        });

        /// <summary>Rotor del helicóptero: golpes graves a 6 por segundo sobre un zumbido.</summary>
        public static AudioClip RotorLoop() => Make("Rotor", 2f, 19, (t, n) =>
        {
            float beat = Mathf.Repeat(t * 6f, 1f);
            return (n * 0.6f * Mathf.Exp(-beat * 9f) + Mathf.Sin(t * 2f * Mathf.PI * 38f) * 0.15f) * 0.6f;
        });

        public static AudioClip CrossingBell() => Make("CampanaPasoNivel", 0.5f, 7,
            (t, n) => (Mathf.Sin(t * 2f * Mathf.PI * 1250f) + 0.6f * Mathf.Sin(t * 2f * Mathf.PI * 2710f) + n * 0.05f) * Mathf.Exp(-t * 9f) * 0.25f);
    }

    /// <summary>Cómo suena cada arma (lógica pura, tests en EditMode): estallido, cuerpo grave, caídas y eco.</summary>
    public readonly struct GunshotSound
    {
        public readonly float Length, Noise, NoiseDecay, Body, BodyDecay, BodyGain, Tail;
        public readonly int Seed;

        public GunshotSound(int seed, float length, float noise, float noiseDecay, float body, float bodyDecay, float bodyGain, float tail)
        {
            Seed = seed; Length = length; Noise = noise; NoiseDecay = noiseDecay; Body = body; BodyDecay = bodyDecay; BodyGain = bodyGain; Tail = tail;
        }

        public static GunshotSound For(string id) => id switch
        {
            ItemCatalog.Revolver => new GunshotSound(101, 1.1f, 1f, 11f, 62f, 9f, 0.95f, 0.16f),
            ItemCatalog.AkPistol => new GunshotSound(102, 1f, 1f, 13f, 55f, 10f, 1f, 0.17f),
            ItemCatalog.Shotgun => new GunshotSound(103, 1.3f, 1f, 8f, 48f, 7f, 1.1f, 0.2f),
            ItemCatalog.CheapSmg => new GunshotSound(104, 0.5f, 0.85f, 26f, 110f, 20f, 0.7f, 0.08f),
            ItemCatalog.MachinePistol => new GunshotSound(105, 0.45f, 0.8f, 32f, 125f, 24f, 0.6f, 0.07f),
            ItemCatalog.AutoPistol => new GunshotSound(106, 0.55f, 0.85f, 22f, 98f, 17f, 0.75f, 0.09f),
            ItemCatalog.Smg => new GunshotSound(107, 0.55f, 0.85f, 20f, 88f, 16f, 0.75f, 0.09f),
            _ => new GunshotSound(1, 0.8f, 0.9f, 16f, 80f, 14f, 0.85f, 0.12f), // pistola de 9 mm
        };
    }
}
