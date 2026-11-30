# v11 — manos con dedos e IK con la mano orientada (2026-11-30)

Petición: «revises y mejores completamente las animaciones de los personajes cuando tienen objetos equipados [...] las manos no quedan correctamente posicionadas».

Grabado con `AnimationCapturePlayTests.RecordWeapons`; desde esta versión graba también dos vistas de cerca de las manos (`manos`, `manos_izq`).

- `antes/`: la mano era una manopla rígida sin dedos; el IK llevaba la muñeca (no la palma) al punto de agarre y dejaba la mano recta con el antebrazo, así que la mano quedaba abierta y atravesaba el arma; apuntando con pistola los brazos no llegaban (iban tiesos y la izquierda se quedaba a 9 cm).
- `despues/`: dedos con posturas (reposo, agarre, gatillo, apoyo, puño) que se mezclan suavemente; la palma va al mango de cada arma con la mano girada para cogerlo (agarres medidos sobre los modelos de Blender) y el antebrazo girado hacia él; la izquierda envuelve la derecha con las pistolas y coge el guardamanos o la empuñadura delantera con las largas; codos algo doblados al apuntar.
- Las manos de cerca, en Blender: `blender/personajes/capturas/v04_manos_dedos/` (con un mango de prueba en el agarre).
