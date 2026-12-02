using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Radio del coche (petición del usuario, 2026-11-28: «que la radio ponga tus temas»). Va en el jugador (la añade
    /// <see cref="VehicleEntry"/>); solo suena conduciendo. N (cruceta abajo en el coche) cambia de emisora:
    /// <list type="bullet">
    /// <item><b>Tus temas</b>: los que has grabado en el estudio (<see cref="MusicCareer.Tracks"/>), cada uno con su
    /// tempo (<see cref="RadioMath.TrackBpm"/>), de uno en uno. Sin temas, avisa de que no hay nada grabado.</item>
    /// <item><b>Radio del barrio</b>: beats de otros, en bucle.</item>
    /// <item>Apagada.</item>
    /// </list>
    /// Los beats salen de <see cref="ProceduralSfx.DrillBeat"/> mientras no haya audio de verdad.
    /// </summary>
    public sealed class CarRadio : MonoBehaviour
    {
        public enum Station { Off, YourTracks, Block }

        VehicleEntry entry;
        AudioSource source;
        float songEnds, labelUntil;
        int songIndex;
        string label = "";

        public Station Current { get; private set; } = Station.YourTracks;
        public string NowPlaying { get; private set; } = "";

        void Awake()
        {
            entry = GetComponent<VehicleEntry>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0.45f;
        }

        void Update()
        {
            bool driving = entry && entry.IsDriving;
            source.volume = 0.45f * GameSettings.Current.RadioVolume;
            if (!driving)
            {
                if (source.isPlaying) source.Stop();
                return;
            }
            if (!GameUi.MenuOpen && GameInput.Actions.Radio.WasPressedThisFrame())
            {
                Current = RadioMath.Next(Current);
                songEnds = 0f;
                ShowLabel();
            }
            if (Current == Station.Off)
            {
                if (source.isPlaying) source.Stop();
                return;
            }
            if (!source.isPlaying || Time.time >= songEnds) NextSong();
        }

        void NextSong()
        {
            var career = MusicCareer.Shared;
            int tracks = career != null ? career.Tracks : 0;
            float bpm;
            if (Current == Station.YourTracks)
            {
                if (tracks <= 0)
                {
                    NowPlaying = "Aún no has grabado nada";
                    source.Stop();
                    songEnds = Time.time + 5f;
                    ShowLabel();
                    return;
                }
                songIndex = (songIndex + 1) % tracks;
                bpm = RadioMath.TrackBpm(songIndex);
                NowPlaying = $"Tu tema #{songIndex + 1} ({Mathf.RoundToInt(bpm)} bpm)";
            }
            else
            {
                songIndex++;
                bpm = RadioMath.TrackBpm(songIndex * 3 + 11);
                NowPlaying = $"Radio del barrio: beat #{songIndex % 40 + 1}";
            }
            if (source.clip) Destroy(source.clip); // cada beat se genera: el anterior se suelta
            source.clip = ProceduralSfx.DrillBeat(bpm);
            source.Play();
            songEnds = Time.time + RadioMath.SongSeconds;
            ShowLabel();
        }

        void ShowLabel()
        {
            label = Current switch
            {
                Station.Off => "Radio apagada",
                Station.YourTracks => "TUS TEMAS — " + NowPlaying,
                _ => "RADIO DEL BARRIO — " + NowPlaying,
            };
            labelUntil = Time.time + 3f;
        }

        void OnGUI()
        {
            UiTheme.Use();
            if (Time.time > labelUntil || !(entry && entry.IsDriving)) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var r = new Rect(Screen.width / 2f - 250f, 24f, 500f, 28f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), label, style);
            GUI.color = new Color(1f, 0.85f, 0.4f);
            GUI.Label(r, label, style);
            GUI.color = Color.white;
        }
    }

    /// <summary>Cuentas de la radio (lógica pura, tests en EditMode).</summary>
    public static class RadioMath
    {
        /// <summary>Lo que dura cada tema antes de pasar al siguiente (el beat va en bucle).</summary>
        public const float SongSeconds = 45f;

        /// <summary>Tempo de cada tema: entre 128 y 158 bpm, distinto para temas seguidos.</summary>
        public static float TrackBpm(int index) => 128f + (Mathf.Abs(index) * 7 % 31);

        public static CarRadio.Station Next(CarRadio.Station s) => s switch
        {
            CarRadio.Station.YourTracks => CarRadio.Station.Block,
            CarRadio.Station.Block => CarRadio.Station.Off,
            _ => CarRadio.Station.YourTracks,
        };
    }
}
