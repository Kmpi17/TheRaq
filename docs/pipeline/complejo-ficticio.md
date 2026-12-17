# Primer caso: el complejo residencial ficticio

Petición del usuario (2026-12-17): un complejo residencial **ficticio y original**, con identidad propia, pero con mucha fidelidad arquitectónica y riqueza visual respecto a `img/estructures/oblock.png`. Nada de bloques genéricos. Antes de tocar Unity: analizar, identificar los tipos de edificio, diseñar la distribución, decidir qué va en Blender y qué en módulos, y presentar una propuesta visual y técnica.

**Límites (CLAUDE.md, no se mueven):** `oblock.png` es una captura de un **mod de GTA San Andreas** que recrea un complejo real conocido por hechos reales. De ella se toma solo el **lenguaje arquitectónico**; la distribución y el nombre son nuestros. No se copia el mapa del mod ni el sitio real.

## 1. Análisis de la referencia (`oblock.png`)

| Elemento | Lo que se ve |
|---|---|
| Torres | 3–4 torres de unas 8 plantas al fondo, ladrillo rojo, ventanas en rejilla regular (pares de ventanas por vano), planta alargada, volumen de ascensor en la cubierta, sin balcones |
| Bloques bajos | 3 plantas, planta rectangular alargada, **cubierta a cuatro aguas** gris de poca pendiente con alero que vuela, ventanas por parejas con alféizar, un aparato de aire en la ventana, entradas pequeñas a ras de suelo |
| Distribución | Los bloques bajos flanquean una **calle interior curva** y forman patios de césped con árboles grandes y pelados; las torres cierran el fondo |
| Calle | Doble línea amarilla, sin aceras anchas, ensanche con coches aparcados en batería |
| Cerramientos | Entrada con **valla de hierro negra** de barrotes a los dos lados de la calle, verja abierta, barrera de plástico naranja; postes de madera con cables cruzando |
| Ambiente | Invierno, niebla que borra las torres lejanas, poca gente |

**Lo que la imagen no enseña** y hay que sacar de otras referencias ([referencias.md](referencias.md)): galerías, escaleras exteriores, portales de cerca, zonas comunes (juegos, cancha, lavandería), el interior de los patios y las traseras.

## 2. Tipos de edificio propuestos

| Tipo | Descripción | Cuántos (propuesta) |
|---|---|---|
| **A. Bloque bajo de cuatro aguas** | 3 plantas (8,4 m + tejado), 12 m de fondo, 30–48 m de largo (múltiplos de 1,5 m), dos o tres portales con marquesina de hormigón y escalera interior, ventanas por parejas con dintel y alféizar de piedra, aire acondicionado en algunas, rejas en las bajas | 8–10 |
| **B. Bloque en L o U de patio** | La misma construcción que A doblada en esquina: cierra un patio por dos o tres lados, con su verja en la boca | 2–3 |
| **C. Torre de galerías** | 8 plantas (unos 24 m), estructura de hormigón vista con paños de ladrillo, **galería abierta** en la cara del patio con barandilla y malla metálica en las plantas altas, núcleo de escalera y ascensor saliente con su volumen en la cubierta, portal con marquesina grande y buzones | 2 |
| **D. Caseta de calderas** | 1–2 plantas de ladrillo con **chimenea alta** (hito que se ve de lejos), puertas metálicas y depósito | 1 |
| **E. Centro vecinal y oficina** | Planta baja de ladrillo y vidrio con marquesina, tablón de anuncios, rampa | 1 |

Las torres del complejo deben distinguirse de las de la manzana central (que siguen `thetowers1-3`): más bajas, con galerías y estructura vista.

## 3. Distribución propuesta (esquema, sin sitio en el mapa todavía)

Supermanzana de unos **220 × 160 m** con valla perimetral:

- **Dos entradas** con verja corredera, valla de hierro y garita o barrera; una de ellas con la **calle interior curva** en bucle (doble línea amarilla, sin salida a la otra calle) y ensanches de aparcamiento en batería.
- **Tres patios** de césped gastado con árboles grandes, formados por bloques A y B girados entre sí (no en cuadrícula): uno con **juegos infantiles**, otro con **cancha de baloncesto** y bancos, otro con **tendederos** y atajos de barro.
- Las **dos torres** en el lado más profundo, mirando al patio grande con sus galerías.
- **Caseta de calderas** con la chimenea en una esquina de servicio, con contenedores y el acceso de servicio.
- **Centro vecinal** junto a la entrada principal.
- Caminos de hormigón entre portales, farolas de sodio, contenedores, coches viejos aparcados y nieve apilada en los bordes.

Dónde va en el mapa, su nombre inventado y qué banda lo controla son decisiones abiertas (con el plano `mapa/mapa.png` y la regla *Comprobar que cabe*).

## 4. Qué va en Blender y qué en módulos

| Pieza | Cómo |
|---|---|
| Cajas de ladrillo de los bloques y torres | Generador (como hoy), con la textura de ladrillo existente |
| Cubierta a cuatro aguas con alero | Blender, módulo paramétrico por largo y fondo (familia *fachada de ladrillo*) |
| Marcos, alféizares, dinteles, rejas, aparatos de aire | Blender, módulos de 1,5 m que el generador pone en cada vano |
| Portales con marquesina, buzones, escalones | Blender, módulos (2–3 variantes) |
| Estructura vista y galerías de la torre | Blender, módulo de tramo de galería (con y sin malla) y de esquina, apilado por plantas |
| Núcleo de escalera y volumen de ascensor | Blender, módulo por torre |
| Caseta de calderas con chimenea, centro vecinal | Blender, edificios singulares enteros |
| Valla de hierro, verja corredera, garita, barrera | Blender, familia *cerramientos* (la valla sigue con `FenceSegment` para romperse) |
| Juegos infantiles, canasta, bancos, tendederos | Blender, props |
| Calle curva, caminos, césped, árboles, farolas | Generador (`ArcStrip`, vegetación y farolas existentes) |

## 5. Propuesta visual y técnica (siguiente paso)

Antes de modificar Unity:
1. **Plano del complejo** (vista cenital con medidas, en el estilo de `mapa/mapa.png`).
2. **Renders de prueba en Blender** de un bloque A, un tramo de torre C con su galería y la entrada con la valla, junto al personaje para la escala. Se tiran después si no valen.
3. Decisiones con el usuario (`/wayfinder`): sitio en el mapa y nombre, cuántos bloques, el formato de exportación ([blender-unity.md](blender-unity.md)) y el orden de las familias.
