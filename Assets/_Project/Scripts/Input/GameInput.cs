using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GTAChiraq
{
    /// <summary>
    /// Acciones de input del juego, definidas en código (sin asset .inputactions) para que sean
    /// fáciles de leer y de testear. Se accede siempre a través de <see cref="Actions"/>.
    /// </summary>
    public sealed class GameInput : IDisposable
    {
        static GameInput instance;

        /// <summary>Instancia compartida; se crea y activa la primera vez que se pide.</summary>
        public static GameInput Actions => instance ??= new GameInput();

        public readonly InputAction Move;
        public readonly InputAction LookMouse;
        public readonly InputAction LookStick;
        /// <summary>Escalar o saltar por encima de un obstáculo (el personaje no salta en el sitio).</summary>
        public readonly InputAction Climb;
        public readonly InputAction Sprint;
        /// <summary>
        /// Andar despacio mientras se mantiene Alt, como en los juegos de la época. Se lee la tecla y no una acción: con
        /// una acción en Alt activa, el sistema de input dejaba de dar la C de agacharse (tecla modificadora).
        /// En el mando, el stick a medias ya anda.
        /// </summary>
        public static bool WalkHeld => UnityEngine.InputSystem.Keyboard.current is { } k && k.leftAltKey.isPressed;
        public readonly InputAction Interact;
        public readonly InputAction Handbrake;
        public readonly InputAction Attack;
        public readonly InputAction Aim;
        public readonly InputAction Reload;
        public readonly InputAction Cover;
        /// <summary>Agacharse o levantarse (alterna).</summary>
        public readonly InputAction Crouch;
        public readonly InputAction Inventory;
        /// <summary>Mapa grande (M).</summary>
        public readonly InputAction Map;
        /// <summary>Claxon del coche.</summary>
        public readonly InputAction Horn;
        /// <summary>Eje: positivo, arma siguiente; negativo, la anterior (rueda del ratón o cruceta).</summary>
        public readonly InputAction WeaponScroll;
        /// <summary>Cambiar la cámara de hombro (derecho o izquierdo), a pie.</summary>
        public readonly InputAction SwapShoulder;
        /// <summary>Cambiar de emisora en el coche (CarRadio).</summary>
        public readonly InputAction Radio;
        /// <summary>Sacar y guardar el móvil (PlayerPhone).</summary>
        public readonly InputAction Phone;

        readonly InputAction[] all;

        GameInput()
        {
            Move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            LookMouse = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            LookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");

            Climb = Button("Climb", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            Sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/buttonEast");
            Interact = Button("Interact", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            Handbrake = Button("Handbrake", "<Keyboard>/space", "<Gamepad>/rightShoulder");
            Attack = Button("Attack", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            Aim = Button("Aim", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            Reload = Button("Reload", "<Keyboard>/r", "<Gamepad>/buttonWest");
            Cover = Button("Cover", "<Keyboard>/q", "<Gamepad>/rightShoulder");
            Crouch = Button("Crouch", "<Keyboard>/c", "<Gamepad>/leftStickPress");
            Inventory = Button("Inventory", "<Keyboard>/tab", "<Gamepad>/select");
            Map = Button("Map", "<Keyboard>/m", "<Gamepad>/dpad/up");
            Horn = Button("Horn", "<Keyboard>/h", "<Gamepad>/rightStickPress");
            WeaponScroll = new InputAction("WeaponScroll", InputActionType.Value, expectedControlType: "Axis");
            WeaponScroll.AddBinding("<Mouse>/scroll/y");
            WeaponScroll.AddCompositeBinding("1DAxis").With("Positive", "<Gamepad>/dpad/right").With("Negative", "<Gamepad>/dpad/left");

            SwapShoulder = Button("SwapShoulder", "<Keyboard>/x", "<Gamepad>/dpad/down");
            Radio = Button("Radio", "<Keyboard>/n", "<Gamepad>/dpad/down"); // la cruceta abajo: a pie hombro, en el coche radio
            Phone = Button("Phone", "<Keyboard>/t", "<Gamepad>/start");

            all = new[] { Move, LookMouse, LookStick, Climb, Sprint, Interact, Handbrake, Attack, Aim, Reload, Cover, Crouch, Inventory, Map, Horn, WeaponScroll, SwapShoulder, Radio, Phone };
            foreach (var action in all) action.Enable();
        }

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in bindings) action.AddBinding(path);
            return action;
        }

        public void Dispose()
        {
            foreach (var action in all) action.Dispose();
        }

        /// <summary>Destruye la instancia compartida (la siguiente llamada a <see cref="Actions"/> crea otra).</summary>
        public static void Reset()
        {
            instance?.Dispose();
            instance = null;
        }

        // Necesario si "Enter Play Mode Options" desactiva el domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad()
        {
            Reset();
            GameUi.MenuOpen = false;
        }
    }

    /// <summary>Estado de la interfaz que bloquea el control (por ejemplo, el inventario abierto).</summary>
    public static class GameUi
    {
        public static bool MenuOpen;
        /// <summary>Hay una pantalla entera encima del juego (pausa o menú principal): nada del HUD se dibuja.</summary>
        public static bool Covered => (PauseMenu.Instance && PauseMenu.Instance.IsOpen) || MainMenu.IsOpen;
        /// <summary>Fotograma en el que Esc ya lo usó un menú (el de pausa): la cámara no suelta el ratón por él.</summary>
        public static int EscapeHandledFrame = -1;
    }
}
