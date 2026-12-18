# Barberías

<!-- Lo escribe comprobar.py desde fichas.json y distribuciones.py: no se edita a mano. -->

![Planos](planos/barberia.png)

| Local | Ancho | Puerta | Distribución | Paredes | Suelo | Mostrador |
|---|---|---|---|---|---|---|
| **barberia_franja**: Franja de negocios (x 28…37, z 93) | 9 m | der | única | panel de madera y verde oscuro `#4B5B45` | ajedrezado blanco y negro gastado `#D8D5CC` `#2B2A2A` | repisa de madera `#5B3C24` |
| **barberia_plaza**: KINGSLEY PLAZA, ala oeste (z 418…426) | 8 m | izq | única | azul eléctrico y rojo `#2F5AA8` | goma negra con motas `#2E2E30` `#4A4A4E` | repisa negra con pegatinas `#252528` |
| **barberia_norte**: Barrio norte, junto a la avenida (128, 380) | 14 m | der | única | crema y verde agua `#CFE0D2` | vinilo imitando madera clara `#BFA27C` `#A68A66` | repisa blanca `#E3DFD6` |
| **barberia_este**: Zona este, Vance con Quinlan (388, 207,5) | 10 m | der | única | negro y blanco `#E2E2E2` | gres gris oscuro `#3D3D40` `#55555A` | repisa blanca brillante `#EDEDED` |

| Local | Estado | Carteles | Objeto único | Detalle del barrio |
|---|---|---|---|---|
| **barberia_franja** | De toda la vida: fotos enmarcadas y trofeos | SENIORS $8 · NO CURSING · WALK-INS WELCOME | Radio de madera antigua, siempre encendida | Trapo mostaza en el perchero (Dunmore) |
| **barberia_plaza** | De chavales: altavoces, zapatillas y desorden | DESIGNS $15 · LOSER PAYS · NO FOOD ON CHAIRS | Consola enchufada a una tele de tubo | Garabato morado grande sobre la espera (Holloway) |
| **barberia_norte** | Familiar y clara, con sitio de trenzas | KIDS CUTS $10 · BRAIDS · BACK TO SCHOOL | Cajón de juguetes con un caballito de madera | Dibujo con ceras en naranja tostado pegado al espejo (Merrin Court) |
| **barberia_este** | Nueva, barata y medio vacía | NOW OPEN · BOOK YOUR CHAIR · CHAIR FOR RENT | Aro de luz LED blanca alrededor del espejo central | Sin banda: cajas de muebles sin abrir en la espera |

## Distribución única

La de hoy (`BarberRoom`): sillones ante el espejo de la pared lejana y espera en la de la puerta.

La usan: barberia_franja, barberia_plaza, barberia_norte, barberia_este. Medidas en el más estrecho (8 m; 7,56 × 7,06 m por dentro). x, desde la pared lejos de la puerta; z, desde el frente.

| Mueble | x | z | Ancho × fondo |
|---|---|---|---|
| Espejo y repisa | 0…0,5 | 0,9…6,46 | 0,5 × 5,56 |
| Sillón | 0,85…1,45 | 1,2…1,8 | 0,6 × 0,6 |
| Sillón | 0,85…1,45 | 3,38…3,98 | 0,6 × 0,6 |
| Sillón | 0,85…1,45 | 5,56…6,16 | 0,6 × 0,6 |
| Espera | 6,98…7,56 | 1,9…6,56 | 0,58 × 4,66 |
| Mesita | 6,98…7,44 | 1,28…1,72 | 0,46 × 0,44 |

Es la sala de hoy y no se mueve (#62), así que no pasa por la comprobación de 1,8 m. Medidas aproximadas, del generador.
