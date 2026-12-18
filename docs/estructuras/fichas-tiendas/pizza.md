# Pizzerías

<!-- Lo escribe comprobar.py desde fichas.json y distribuciones.py: no se edita a mano. -->

![Planos](planos/pizza.png)

| Local | Ancho | Puerta | Distribución | Paredes | Suelo | Mostrador |
|---|---|---|---|---|---|---|
| **pizza_norte**: Barrio norte, calle H (38, 301,5) | 10 m | der | A | media pared de madera y rojo encima `#8E2F27` | baldosa de barro `#9A5638` `#7F452C` | madera barnizada `#6E4426` |
| **pizza_plaza**: KINGSLEY PLAZA, fila norte (x −2…8) | 10 m | der | B | media pared de madera y crema encima `#D6C7A0` | ajedrezado verde y blanco `#3F6B4A` `#DAD6C8` | formica verde `#3D6146` |
| **pizza_eastgate**: EASTGATE CENTER (z −206…−196) | 10 m | izq | A | media pared de madera clara y ladrillo fingido `#A4553D` | moqueta granate con caminos gastados `#5C2428` `#4A1D21` | mármol falso `#C4BDB0` |

| Local | Estado | Carteles | Objeto único | Detalle del barrio |
|---|---|---|---|---|
| **pizza_norte** | Antigua y cuidada | FAMILY OWNED · PIE OF THE DAY · ASK ABOUT DELIVERY | Mural de una bahía con barcas, pintado por alguien de la casa | Garabato naranja tostado rayado en una mesa (Merrin Court) |
| **pizza_plaza** | Cuidada con poco dinero: bancos rojos remendados con cinta | SLICE + POP $3.50 · BOOTHS FOR CUSTOMERS · NO SKATEBOARDS | Vitrina de pared con trofeos de una liga de bolos inventada | Pegatina naranja tostado en el servilletero (Merrin Court) |
| **pizza_eastgate** | La más arreglada, con plantas de plástico | BIRTHDAY PARTIES · LUNCH 11 TO 3 · KIDS EAT FREE TUESDAY | Acordeón viejo colgado sobre el mostrador | Sin banda: dibujos infantiles pegados junto a la caja |

## Distribución A

Mostrador abierto al fondo con la vitrina de porciones; tres mesas con bancos bajo el escaparate.

La usan: pizza_norte, pizza_eastgate. Medidas en el más estrecho (10 m; 9,56 × 7,06 m por dentro). x, desde la pared lejos de la puerta; z, desde el frente.

| Mueble | x | z | Ancho × fondo |
|---|---|---|---|
| Banco | 0…0,5 | 0…1,2 | 0,5 × 1,2 |
| Mesa | 0,5…1,24 | 0…1,2 | 0,74 × 1,2 |
| Banco | 1,24…1,74 | 0…1,2 | 0,5 × 1,2 |
| Banco | 1,74…2,24 | 0…1,2 | 0,5 × 1,2 |
| Mesa | 2,24…2,98 | 0…1,2 | 0,74 × 1,2 |
| Banco | 2,98…3,48 | 0…1,2 | 0,5 × 1,2 |
| Banco | 3,48…3,98 | 0…1,2 | 0,5 × 1,2 |
| Mesa | 3,98…4,72 | 0…1,2 | 0,74 × 1,2 |
| Banco | 4,72…5,22 | 0…1,2 | 0,5 × 1,2 |
| Mostrador con vitrina | 0…9,56 | 4,4…5,1 | 9,56 × 0,7 |
| Horno y cajas | 0…9,56 | 6,26…7,06 | 9,56 × 0,8 |

## Distribución B

Mostrador de lado en la pared lejos de la puerta; dos mesas con bancos al fondo.

La usan: pizza_plaza. Medidas en el más estrecho (10 m; 9,56 × 7,06 m por dentro). x, desde la pared lejos de la puerta; z, desde el frente.

| Mueble | x | z | Ancho × fondo |
|---|---|---|---|
| Horno y cajas | 0…0,8 | 0…7,06 | 0,8 × 7,06 |
| Mostrador con vitrina | 2,1…2,8 | 0…7,06 | 0,7 × 7,06 |
| Banco | 6,08…6,58 | 5,86…7,06 | 0,5 × 1,2 |
| Mesa | 6,58…7,32 | 5,86…7,06 | 0,74 × 1,2 |
| Banco | 7,32…7,82 | 5,86…7,06 | 0,5 × 1,2 |
| Banco | 7,82…8,32 | 5,86…7,06 | 0,5 × 1,2 |
| Mesa | 8,32…9,06 | 5,86…7,06 | 0,74 × 1,2 |
| Banco | 9,06…9,56 | 5,86…7,06 | 0,5 × 1,2 |
