# Gunsmith (armero y mesa de trabajo)

Personalizar las armas de fuego (2026-12-06, épica «Personalizar las armas de fuego»; boceto en `docs/ux/prototypes/panel-armero/`).

- `GunsmithMath.cs`: lógica pura (tests en `GunsmithTests`, EditMode).
  - `Quote`: lo que cuesta dejar el arma como el borrador, o por qué no se puede.
  - `Apply`: monta. Cobra lo que no llevas suelto; las piezas sueltas que llevas se gastan y las que se quitan vuelven al inventario; al quitar el cargador largo, las balas que no caben van al bolsillo.
  - `Clean`: limpia. Cuesta $25 en el armero (`WeaponParts.CleanPrice`) y nada en la mesa.
  - `Stats`: las barras de «cómo dispara» (precisión, retroceso, recarga, silencio, desenfunde), de serie y con las piezas.
- `GunsmithBench.cs`: el panel (`MenuInteractable`, OnGUI con `UiTheme`). Tiene tres columnas: tus armas de fuego; las piezas por hueco y el acabado (metal y cinta); y cómo dispara, la suciedad con Limpiar, el total y Montar. Se maneja con ratón o teclado: W/S eligen fila, A/D cambian la opción, E monta y Esc o F salen.
  - `GunsmithMode.Gunsmith` (el armero): compra piezas y acabados.
  - `GunsmithMode.Workbench` (la mesa de trabajo del piso): solo las piezas que llevas, sin acabados, y gratis.
  - `Configure(mode)` lo usa el generador.

Dónde está: el armero, en el sótano del oeste lejano (`PrototypeSceneBuilder.Gunsmith.cs`). La mesa de trabajo irá en el piso grande (pendiente).
