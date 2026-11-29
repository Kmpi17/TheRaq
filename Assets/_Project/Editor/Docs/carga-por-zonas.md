# Carga por zonas: `PrototypeSceneBuilder.Streaming.cs`
Petición del usuario (2026-11-21): «cargar más o menos la parte del mapa en la que esté y lo de alrededor que use menos recursos, con una niebla para que no se note». Antes, la escena tenía ~98 000 renderers y 333 luces, todo encendido, y la cámara dibujaba hasta 400 m aunque la niebla acaba a 260 m.

- `BuildStreaming(world)` va **al final de `Build()`**, con todo hecho. Crea el objeto `CargaPorZonas` con un `WorldStreaming` (`Scripts/World/`).
- Reparte los renderers **encendidos** de `Mundo` en celdas de 40 m (`StreamingCell`) según el centro de su caja: **pequeños** (lado mayor < `StreamingMath.SmallSize`, 3 m: props, cubos, bolsas, señales bajas) y **grandes**. Lo que mide más de 60 m (suelo, calzadas largas, terraplén) no entra: siempre se dibuja. Cada celda se agranda con las cajas que tiene dentro, para no cortar nada que asome.
- Las luces que no son direccionales van a la celda de su posición.
- En juego (`WorldStreaming`): cada 0.2 s, según la distancia de la cámara a cada celda y el final de la niebla del momento (`RenderSettings.fogEndDistance`, que cambia con la hora y el tiempo):
  - hasta `detail` (55 % de la niebla, entre 60 y 160 m), **todo**;
  - hasta `far` (el final de la niebla más 25 m), **solo lo grande**;
  - más allá, **nada**, ni las luces.
  - La cámara dibuja hasta el final de la niebla más 30 m (`StreamingMath.FarClip`; antes, 400 m fijos).
  - Los cambios se reparten a 4000 renderers por fotograma.
- **Reglas para lo nuevo:** todo lo que se pone en `Mundo` entra solo en la carga. Si un sistema apaga un renderer a propósito en juego (la valla rota), tiene que llamar a `WorldStreaming.Forget(renderer)`; si no, la carga lo vuelve a encender. Las farolas con `NightLight` se apagan con `SetInRange`, que se combina con el día y la noche. Lo que se mueve sigue fuera de `Mundo` y no entra.
- Medición: `PerformancePlayTests` (PlayMode, `[Explicit]`) recorre el mapa a pie y en coche de día y de noche y escribe `ingame/rendimiento/<GTACHIRAQ_CAPTURA>/informe.txt`.

## Medición (2026-11-21) y estado
A/B en la misma ejecución y en el mismo sitio (batchmode, sin gente): apagar los objetos lejanos (de ~98 000 a ~37 000 renderers encendidos) **no bajó el tiempo de CPU** (inicio 11.9 → 12.7 ms, avenida 11.3 → 15.8, plaza norte 13.4 → 14.5): el coste de encender y apagar es mayor que lo que se ahorra. El tiempo de GPU no se puede leer en batchmode. Por eso `hideFarObjects` está **apagado por defecto**: solo se recorta la cámara al final de la niebla y se apagan las luces de detrás. Es una casilla del componente `CargaPorZonas` que se puede marcar en juego para comparar en el editor (ventana *Stats* o *Profiler*). En batchmode el juego va a 75–90 fps; el lag que se nota en el editor viene probablemente del propio editor o de la GPU. Informes en `ingame/rendimiento/` (`v01_antes`, `v02_carga_por_zonas`, `v03_ab`).
