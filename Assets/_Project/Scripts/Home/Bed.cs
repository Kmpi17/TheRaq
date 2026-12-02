using System.Collections;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// La cama del piso: F para dormir 8 h y guardar la partida (<see cref="SaveGame"/>). Al dormir te curas del todo.
    /// Con la policía buscándote no se puede. Al empezar el juego, si hay partida guardada, la carga y te despiertas
    /// junto a la cama. Lo pone el generador (<c>PrototypeSceneBuilder.Apartment</c>) con el sitio donde te despiertas.
    /// </summary>
    public sealed class Bed : Interactable
    {
        [SerializeField] Transform wakePoint;

        /// <summary>Días que lleva la partida (se guarda).</summary>
        public static int Day { get; private set; } = 1;
        public static Bed Instance { get; private set; }
        public bool Sleeping { get; private set; }
        /// <summary>Último día en que se cobraron regalías (una vez por día).</summary>
        public static int LastPaidDay { get; private set; }

        public void Configure(Transform wake, float range)
        {
            wakePoint = wake;
            radius = range;
        }

        public override string Prompt => Wanted ? "No puedes dormir con la policía buscándote" : "F: dormir y guardar la partida (8 h)";

        static bool Wanted => WantedSystem.Instance && WantedSystem.Instance.Level > 0;

        protected override void OnEnable()
        {
            base.OnEnable();
            Instance = this;
        }

        void Start()
        {
            Day = 1;
            LastPaidDay = 1;
            MissionRunner.Completed = 0;
            var data = SaveGame.Load();
            if (data == null) return;
            var player = GameObject.FindWithTag("Player");
            if (!player) return;
            Apply(data, player);
            if (wakePoint)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                player.transform.SetPositionAndRotation(wakePoint.position, Quaternion.Euler(0f, wakePoint.eulerAngles.y, 0f));
                Physics.SyncTransforms();
                if (cc) cc.enabled = true;
                var cam = FindAnyObjectByType<ThirdPersonCamera>();
                if (cam) cam.SetYaw(wakePoint.eulerAngles.y);
            }
            NpcPopulation.Instance?.Toast($"Partida cargada: día {Day}", 4f);
        }

        /// <summary>Pone la partida en el jugador y en el mundo (público para los tests).</summary>
        public static void Apply(SaveData data, GameObject player)
        {
            Day = data.Day;
            LastPaidDay = data.Day;
            MissionRunner.Completed = data.Missions;
            TurfSystem.Restore(data.Corners);
            TrapHouse.Restore(data.TrapHouses);
            StreetRep.Restore(data.Reputation);
            player.GetComponent<PlayerInventory>()?.Restore(data);
            var health = player.GetComponent<Health>();
            if (health && data.Armor > 0f) health.AddArmor(data.Armor - health.Pool.Armor);
            if (WeatherSystem.Instance) WeatherSystem.Instance.SetHour(data.Hour);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Wanted || Sleeping || !player) return;
            StartCoroutine(Sleep(player));
        }

        IEnumerator Sleep(PlayerInteractor player)
        {
            Sleeping = true;
            player.Teleport(wakePoint ? wakePoint : player.transform);
            yield return new WaitForSecondsRealtime(0.5f); // ya en negro
            SleepNow(player.gameObject);
            Sleeping = false;
        }

        /// <summary>Duerme 8 h, cura y guarda (sin fundido; lo usan los tests). Devuelve si se ha guardado.</summary>
        public bool SleepNow(GameObject player)
        {
            var w = WeatherSystem.Instance;
            if (w)
            {
                w.SetHour(SaveData.WakeHour(w.Hour, out bool nextDay));
                if (nextDay) Day++;
            }
            // Cada noche que pasa, los temas grabados pagan regalías (según el rango de la carrera musical).
            string royalties = "";
            var inventory = player.GetComponent<PlayerInventory>();
            int paid = MusicCareer.Shared.DailyRoyalties;
            if (w && inventory && paid > 0 && LastPaidDay < Day)
            {
                LastPaidDay = Day;
                inventory.AddMoney(paid);
                royalties = $" · regalías +{paid} $";
            }
            var health = player.GetComponent<Health>();
            if (health) health.Heal(health.Pool.Max);
            bool saved = SaveGame.Save(SaveGame.Capture(inventory, health, Day));
            NpcPopulation.Instance?.Toast((saved ? $"Partida guardada (día {Day})" : "Has dormido (la partida no se guarda en los tests)") + royalties, 5f);
            return saved;
        }
    }
}
