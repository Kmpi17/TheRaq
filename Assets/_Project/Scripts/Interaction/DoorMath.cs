using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Curvas de las puertas con bisagras (2026-12-03): cuánto ha girado la hoja (0 cerrada, 1 abierta) a lo largo de cada
    /// movimiento. Lógica pura (tests en <c>DoorTests</c>).
    /// </summary>
    public static class DoorMath
    {
        /// <summary>Abrir de un empujón: sale deprisa, se pasa un poco del tope y vuelve (0.42 s).</summary>
        public const float OpenSeconds = 0.42f;
        /// <summary>Cerrar: arranca despacio, coge velocidad y da un pequeño rebote contra el marco (0.5 s).</summary>
        public const float CloseSeconds = 0.5f;
        /// <summary>Reventada a patadas: golpe seco contra la pared y rebote (0.55 s).</summary>
        public const float SlamSeconds = 0.55f;

        /// <summary>Apertura en la fase <paramref name="u"/> (0–1): ease-out con un 6 % de pasada antes de asentarse.</summary>
        public static float Open(float u)
        {
            u = Mathf.Clamp01(u);
            const float s = 1.6f; // cuánto se pasa (back ease-out)
            float v = u - 1f;
            return 1f + v * v * ((s + 1f) * v + s);
        }

        /// <summary>Cierre en la fase <paramref name="u"/>: de 1 a 0 acelerando y un rebote de 3° al dar contra el marco.</summary>
        public static float Close(float u)
        {
            u = Mathf.Clamp01(u);
            if (u < 0.8f)
            {
                float a = u / 0.8f;
                return 1f - a * a;
            }
            float b = (u - 0.8f) / 0.2f;
            return 0.035f * Mathf.Sin(b * Mathf.PI);
        }

        /// <summary>Reventada: llega al tope casi de golpe y rebota dos veces, cada vez menos.</summary>
        public static float Slam(float u)
        {
            u = Mathf.Clamp01(u);
            if (u < 0.22f) return Mathf.Sin(u / 0.22f * Mathf.PI / 2f);
            float b = (u - 0.22f) / 0.78f;
            return 1f - 0.16f * Mathf.Abs(Mathf.Sin(b * Mathf.PI * 2f)) * (1f - b) * (1f - b);
        }

        /// <summary>
        /// Ángulo (grados sobre el eje vertical de la bisagra) para abrir hacia <paramref name="openToward"/> una hoja que sale
        /// de la bisagra hacia <paramref name="leafDir"/> (ambos en el mismo espacio, en horizontal). Signo: el que lleva
        /// la hoja hacia ese lado; magnitud: <paramref name="degrees"/>.
        /// </summary>
        public static float SignedOpenAngle(Vector3 leafDir, Vector3 openToward, float degrees)
        {
            // En Unity, girar +θ sobre Y lleva +x hacia −z y +z hacia +x: el giro tiene el signo de (leaf × toward).y.
            float cross = leafDir.z * openToward.x - leafDir.x * openToward.z; // (leaf × toward).y
            return cross >= 0f ? degrees : -degrees;
        }
    }
}
