# Tiendas de licores

<!-- Lo escribe comprobar.py desde fichas.json y distribuciones.py: no se edita a mano. -->

![Planos](planos/licores.png)

| Local | Ancho | Puerta | Distribución | Paredes | Suelo | Mostrador |
|---|---|---|---|---|---|---|
| **licores_franja**: Franja de negocios (x 79…99, z 93) | 20 m | izq | A | crema amarillenta `#CFC39A` | linóleo ajedrezado verde y hueso, gastado en el paso `#5E7358` `#CFC8B2` | madera oscura con chapa abollada `#4A3222` |
| **licores_norte**: Barrio norte, calle H con x = −110 (−127,5, 301,5) | 13 m | der | B | verde hospital `#9DB09A` | baldosa gris con losas cambiadas `#8C8C86` `#6F6F6B` | laminado rojo despegado `#8A2A22` |
| **licores_este**: Zona este, Corliss con el bulevar (326, 409) | 16 m | der | B | azul claro a media altura y blanco `#8FA9BD` | terrazo claro `#C9C4B8` `#A9A397` | laminado blanco con canto azul `#D6D6D0` |
| **licores_plaza**: KINGSLEY PLAZA, ala oeste (z 426…438) | 12 m | der | A | ladrillo pintado de ocre `#B88A4A` | cemento pintado de granate, desconchado `#6B3A35` `#4E4A46` | chapa galvanizada `#8E9194` |

| Local | Estado | Carteles | Objeto único | Detalle del barrio |
|---|---|---|---|---|
| **licores_franja** | Gastada pero viva; un tubo parpadea | NO CREDIT · EBT ACCEPTED · NO LOITERING | Acuario turbio con un solo pez, dentro de la jaula | Garabato mostaza junto a las neveras, tachado con gris (Dunmore / Ash Block) |
| **licores_norte** | La más descuidada: goteras en el techo y poca luz al fondo | ONE AT A TIME · NO BILLS OVER $20 · COLD 40s | Nevera muerta, cruzada con cinta y llena de cajas | Pegatinas moradas en el cristal de la jaula (Holloway) |
| **licores_este** | La más cuidada: ordenada y con todos los tubos | WE ACCEPT EBT · FRESH SANDWICHES · SMILE, YOU ARE ON CAMERA | Altar pequeño con velas y flores sobre la caja fuerte | Sin banda: tablón de vecinos con papeles arrancados |
| **licores_plaza** | Apretada y oscura al fondo; cajas de cartón contra la pared | NO REFUNDS · LOTTERY PAYS HERE · 2 STUDENTS MAX | Máquina recreativa rota con el cartel OUT OF ORDER, en el hueco de la lotería (que va sobre el mostrador) | Garabato morado grande en la pared de la puerta (Holloway) |

## Distribución A

Jaula a todo lo ancho del fondo; neveras en la pared lejana y góndolas paralelas a la calle.

La usan: licores_franja, licores_plaza. Medidas en el más estrecho (12 m; 11,56 × 7,06 m por dentro). x, desde la pared lejos de la puerta; z, desde el frente.

| Mueble | x | z | Ancho × fondo |
|---|---|---|---|
| Neveras | 0…0,76 | 0…4,66 | 0,76 × 4,66 |
| Góndola | 2,56…9,16 | 1,84…2,76 | 6,6 × 0,92 |
| Lotería | 10,96…11,56 | 4,06…4,66 | 0,6 × 0,6 |
| Mostrador blindado | 0…11,56 | 4,66…5,36 | 11,56 × 0,7 |
| Licor y tabaco | 0…11,56 | 6,66…7,06 | 11,56 × 0,4 |

## Distribución B

Jaula en la esquina del fondo del lado de la puerta; neveras al fondo y góndolas a lo hondo.

La usan: licores_norte, licores_este. Medidas en el más estrecho (13 m; 12,56 × 7,06 m por dentro). x, desde la pared lejos de la puerta; z, desde el frente.

| Mueble | x | z | Ancho × fondo |
|---|---|---|---|
| Estantería | 0…0,4 | 0…6,3 | 0,4 × 6,3 |
| Neveras | 0…8,36 | 6,3…7,06 | 8,36 × 0,76 |
| Góndola | 2,2…3,1 | 1,8…4,5 | 0,9 × 2,7 |
| Góndola | 4,9…5,8 | 1,8…4,5 | 0,9 × 2,7 |
| Mostrador blindado | 8,36…12,56 | 3…3,7 | 4,2 × 0,7 |
| Mostrador blindado | 8,36…9,06 | 3,7…7,06 | 0,7 × 3,36 |
| Licor y tabaco | 9,06…12,56 | 6,66…7,06 | 3,5 × 0,4 |
