# Guía visual de los personajes (2026-12-15)

Dirección artística común para el jugador y los NPC: **Chicago drill 2011-2014 con el acabado de un juego de PS2 tipo San Andreas** (low-poly, texturas pintadas que hacen casi todo el trabajo, materiales mate). No es un remake de GTA: personajes inventados, sin caras ni parecidos reales (`CLAUDE.md`). Ropa de la época: [ropa_epoca.md](ropa_epoca.md).

Referencia: `img/gang.png` (la única de personajes del proyecto). Qué se toma de ella, clasificado:

| Tema | Lo que se repite en la referencia |
|---|---|
| Ropa | Camiseta blanca lisa y larga (hasta la entrepierna), con caída recta desde el hombro y manga hasta encima del codo; no es una caja. Vaquero claro lavado, recto y ancho, algo amontonado. Chaleco negro, chaqueta oscura abierta, polo o sudadera de rayas como notas de color. Botas color trigo o zapatillas blancas. Cinturón oscuro a veces visible. |
| Peinados | Degradado corto o rapado (lo más común), pañuelo atado, gorro de pescador, gorro de lana de rayas, rastas bajo el gorro, gorra. |
| Complexiones | Delgados a normales, hombros naturales, cuello fuerte; alguno más corpulento. Nadie musculado de gimnasio. |
| Caras | Piel marrón media y cálida (no casi negra), con **luz pintada en frente, nariz y pómulos**; ojos, cejas, nariz ancha y labios que se leen a 10 m; perilla o barba corta. Expresión seria. |
| Accesorios | Gafas de sol oscuras, cadena, muletas (una vez). Poco brillo: todo mate. |

## Reglas de estilo
- **Silueta primero:** cada prenda tiene que reconocerse en negro a 20 m (camiseta larga recta, vaquero ancho, calzado grande).
- **Proporciones:** unos 7 cabezas de alto (la cabeza un poco grande, como en PS2); manos y calzado algo grandes; cuello fuerte.
- **Detalle en la textura, no en la malla:** pliegues, costuras, luz y sombra pintadas (256 px por pieza, 512 px la cara si hace falta). La malla da la forma grande.
- **Paleta:** piel marrón cálida; blancos rotos (nunca blanco puro); azules lavados; negro carbón; colores de banda (`FactionCatalog`) solo en una prenda.
- **Presupuesto:** jugador ≤ 9.500 triángulos de cerca y ≤ 3.500 de lejos (LOD1), como hoy; un material por prenda.
- **Esqueleto intocable:** los 15 huesos de `BuildPlayerBody` y los 11 auxiliares, con los mismos nombres y posiciones. Así los clips de animación siguen valiendo sin rehornear. La malla puede crecer alrededor de las articulaciones, pero estas no se mueven.

## Personaje de prueba: el jugador
El conjunto de inicio de siempre (`Clothing.StarterOutfit`: camiseta blanca, vaqueros claros, zapatillas blancas, trenzas), que es el chico de delante a la derecha de `gang.png`, rehecho:

1. **Cabeza** algo mayor (≈ +8 %, creciendo alrededor de `Craneo`), mandíbula y pómulos marcados.
2. **Cara** repintada más clara y con contraste: luz en frente, nariz y pómulos; ojos con blanco visible, cejas gruesas, labios gruesos, perilla. Cuello del mismo tono que la cara.
3. **Camiseta XL** con caída recta desde hombros naturales (hoy es una caja de unos 48 cm de ancho, con mangas como tablas); manga hasta encima del codo, bajo a la altura de la entrepierna, ribete oscuro en el pico.
4. **Vaquero** claro lavado, recto y ancho, con muslo y rodilla legibles y desgaste pintado.
5. **Zapatillas** blancas algo más grandes.
6. **Trenzas** como ahora (ya funcionan con las animaciones).

Se comprueba en Blender (vistas de frente, lado, tres cuartos y posturas con `prueba_posturas.py`) y en el juego (capturas de cerca y de lejos y el grabador `AnimationCapturePlayTests`).
