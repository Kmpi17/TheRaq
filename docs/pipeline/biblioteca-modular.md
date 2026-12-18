# Biblioteca de piezas modulares (reglas propuestas)

## Medidas (la rejilla)

- **Unidad:** metro. En Blender, Z arriba; el exportador lo pasa a los ejes de Unity.
- **Rejilla de fachada:** módulos de **1,5 m** de ancho (un vano de ventana de la textura de ladrillo actual) y plantas de **2,8 m** (vivienda) o **4,1 m** (bajo comercial), para que las piezas encajen con las fachadas pintadas que ya hay (regla *Puertas y ventanas que encajan*).
- **Punto de apoyo:** cada pieza tiene su origen en la base, en el centro del lado que toca la pared (la fachada en z = 0, la pieza hacia fuera, +Z de Unity), para colocarla sin cuentas.
- **Escala humana:** puertas de 1,05 × 2,15 m (casas) o 1,4 × 2,45 m (locales), peldaños de 17 × 28 cm, barandillas de 1,0 m, pasos para NPC de 1,7–1,8 m (reglas de `docs/estructuras/reglas.md`).

## Nombres

`<Familia>_<Pieza>_<Variante>`, por ejemplo `Fachada_Ventana_Doble`, `Fachada_Portal_Marquesina`, `Tienda_Nevera_Puerta3`, `Calle_Banco_Hormigon`. Las formas de colisión propuestas, `COL_<pieza>_<n>` (cajas). Los nombres en el idioma del juego, como los objetos de la escena.

## Texturas y materiales

- Pintadas por código en el script (como `armas.py` y `vestuario.py`), **128 px** (256 en piezas grandes), sRGB, gastadas: suciedad en lo bajo, manchas de agua bajo los alféizares, óxido en el hierro.
- **Atlas por familia:** una textura para toda la familia siempre que se pueda (menos materiales, mejor rendimiento).
- Los materiales grandes que ya existen (ladrillo, acera, asfalto) **se reutilizan por nombre**, no se repintan, para que todo case con lo que hay.

## Presupuesto de triángulos (aire de PS2)

| Tipo | Triángulos |
|---|---|
| Pieza de fachada pequeña (marco, alféizar) | 12–80 |
| Portal, escalera exterior, tramo de galería | 100–600 |
| Mueble de interior | 50–400 |
| Prop de calle | 40–300 |
| Edificio singular entero | hasta 3.000 |
| Sala de tienda entera (decidido en #73; sin personas ni fachada) | hasta 15.000; 25.000 las repletas |

Cantos vivos con sombreado plano y lo redondo con 8–12 lados, como las armas. LOD solo en lo que se ve de lejos (edificios), no en muebles.

## Familias propuestas (orden)

1. **Fachada de ladrillo** (ventanas, alféizares, dinteles, cornisas, portales, escaleras exteriores, galerías): la usa el complejo ficticio y mejora todo el barrio.
2. **Mobiliario de tienda** (mostradores, jaula blindada, neveras, estanterías, vitrinas, percheros): la usan los interiores de tienda (mapa #56).
3. **Cerramientos** (valla de hierro, verja corredera, malla, barrera, garita).
4. **Props de calle** con forma (bancos, cubos, aparatos de aire, contadores).

Cada familia nueva se hace **solo cuando un trabajo concreto la necesita**: nada de generar piezas por si acaso.
