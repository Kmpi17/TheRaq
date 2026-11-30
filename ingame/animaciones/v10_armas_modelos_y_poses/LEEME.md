# v10 — armas: modelos de Blender y poses por arma (2026-11-29)

Petición: «mejoraria los modelos de las armas y como la cogen cuando corren o de normal y como apuntan dependiendo del arma».

Grabado con `AnimationCapturePlayTests.RecordWeapons` (por arma: reposo, correr, apuntar, apuntar andando; de lado y de frente).

- `antes/`: modelos de primitivas, todas se apuntan igual (brazos estirados) y las largas cuelgan de una mano.
- `despues/`: modelos hechos en Blender (`blender/armas/armas.py`) y poses de `WeaponHold`:
  - pistola y revólver: igual que antes, más retroceso del arma;
  - subfusil de bolsillo: más recogido;
  - subfusil (con culata): culata al hombro, tronco adelante y mejilla en el arma;
  - AK corta, recortada y subfusil barato: delante del pecho, más bajos;
  - las de dos manos bajadas: cruzadas delante del cuerpo con las dos manos; corriendo, sobre el pecho con el cañón arriba;
  - el bate, apoyado en el hombro derecho.
