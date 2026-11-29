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
            clip = Make("Disparo_" + weaponId, s.Length, s.Seed, (t, n) =>
                n * Mathf.Exp(-t * s.NoiseDecay) * s.Noise
                + Mathf.Sin(t * 2f * Mathf.PI * s.Body * (1f + 0.6f * Mathf.Exp(-t * 40f))) * Mathf.Exp(-t * s.BodyDecay) * s.BodyGain
                + (s.Tail > 0f ? n * Mathf.Exp(-t * 4f) * s.Tail * Mathf.Clamp01(t * 20f) : 0f)); // eco de la calle
            gunshots[weaponId] = clip;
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
        /// Motor de gasolina en bucle: una base grave de 40 Hz con sus armónicos y pulsos de explosión. El coche sube el tono
        /// con <c>AudioSource.pitch</c> según el régimen.
        /// </summary>
        public static AudioClip EngineLoop() => Make("Motor", 1f, 8, (t, n) =>
        {
            float w = 2f * Mathf.PI * t;
            float firing = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(w * 80f), 6f);      // pulsos (V8 a ralentí)
            float body = Mathf.Sin(w * 40f) * 0.6f + Mathf.Sin(w * 80f) * 0.35f + Mathf.Sin(w * 120f) * 0.2f
                         + Mathf.Sign(Mathf.Sin(w * 160f)) * 0.06f;
            float wobble = 1f + 0.15f * Mathf.Sin(w * 7f);
            return (body * wobble + firing * 0.5f) * 0.32f;
        });

        /// <summary>Chirrido de ruedas en bucle: dos tonos agudos que tiemblan, con algo de ruido.</summary>
        public static AudioClip SkidLoop() => Make("Derrape", 1f, 9, (t, n) =>
        {
            float w = 2f * Mathf.PI * t;
            float wob = Mathf.Sin(w * 6f) * 0.004f;
            return (Mathf.Sin(w * 1180f + Mathf.Sin(w * 13f) * 3f) * 0.5f + Mathf.Sin(w * 1630f + wob * 400f) * 0.3f + n * 0.25f) * 0.35f;
        });

        /// <summary>Choque de coche: golpe sordo, chapa que tiembla y cristales.</summary>
        public static AudioClip Crash() => Make("Choque", 0.9f, 10, (t, n) =>
        {
            float w = 2f * Mathf.PI * t;
            float thump = Mathf.Sin(w * 55f) * Mathf.Exp(-t * 14f);
            float crunch = n * Mathf.Exp(-t * 9f) * 0.8f;
            float metal = (Mathf.Sin(w * 430f) + Mathf.Sin(w * 1170f) * 0.6f + Mathf.Sin(w * 2210f) * 0.4f) * Mathf.Exp(-t * 6f) * 0.3f;
            float glass = t > 0.05f && n > 0.93f ? n * Mathf.Exp(-(t - 0.05f) * 5f) * 0.6f : 0f;
            return (thump + crunch + metal + glass) * 0.7f;
        });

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
            ItemCatalog.Revolver => new GunshotSound(101, 0.6f, 1f, 11f, 62f, 14f, 0.9f, 0.12f),
            ItemCatalog.AkPistol => new GunshotSound(102, 0.55f, 1f, 13f, 55f, 16f, 0.95f, 0.14f),
            ItemCatalog.Shotgun => new GunshotSound(103, 0.7f, 1f, 8f, 48f, 10f, 1f, 0.16f),
            ItemCatalog.CheapSmg => new GunshotSound(104, 0.25f, 0.85f, 26f, 120f, 30f, 0.55f, 0.05f),
            ItemCatalog.MachinePistol => new GunshotSound(105, 0.2f, 0.8f, 32f, 140f, 36f, 0.45f, 0.04f),
            ItemCatalog.AutoPistol => new GunshotSound(106, 0.28f, 0.85f, 22f, 105f, 26f, 0.6f, 0.06f),
            ItemCatalog.Smg => new GunshotSound(107, 0.3f, 0.85f, 20f, 95f, 24f, 0.6f, 0.06f),
            ItemCatalog.LongMagPistol => new GunshotSound(108, 0.38f, 0.9f, 17f, 88f, 21f, 0.7f, 0.08f),
            _ => new GunshotSound(1, 0.4f, 0.9f, 16f, 85f, 22f, 0.7f, 0.08f), // pistola de 9 mm
        };
    }
}
