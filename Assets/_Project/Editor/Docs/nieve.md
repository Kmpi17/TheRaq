# Nieve apilada: `PrototypeSceneBuilder.Snow.cs`

Petición del usuario (2026-12-16): «la nieve apilada que no sea un cuadrado, un poco más de detalle y textura, guardando la estética y la coherencia en la calle». Antes, la nieve del bordillo de la manzana central y la de las calles grandes eran cajas, y el resto, medias esferas aplastadas.

- **`SnowMound(parent, suelo, tamaño, giro)`**: el montón de siempre (todas las zonas lo llaman). `tamaño` es ancho (X), alto visible (Y) y fondo (Z) antes de girar.
  - Si el lado largo mide 2,2 veces el corto o más (`SnowRidgeAspect`), sale un **cordón** (`SnowRidge`) a lo largo del lado largo.
  - Si no, un **montón redondo**: una de 6 mallas (`SnowDomeMesh`, anillos de 12 lados con bultos que bajan por los costados, cima ladeada y base 6 cm bajo el suelo), escalada a su tamaño. La variante sale de la posición, así que el resultado es siempre el mismo.
  - Los de 45 cm o más dan sombra y llevan un **pedazo suelto** al pie (los que deja la pala).
- **`SnowRidge(parent, suelo, largo, ancho, alto, giro)`**: cordón a lo largo de su X local, con secciones cada ~45 cm (perfil de 7 puntos), bultos a lo largo y puntas que bajan al suelo. Las medidas se redondean (0,5 m, 10 cm, 2,5 cm) para que los parecidos compartan malla (`snowMeshes`, se vacía en cada build).
  - Los de menos de 15 cm (`SnowSlushMaxHeight`) son aguanieve de la calzada: la misma textura más oscura y mojada (`AguanieveCalzada`).
  - La nieve sucia que apartan las quitanieves contra el bordillo de las calles grandes (`MainRoads.cs`) y los montones del bordillo de la manzana central (`BuildSnow`) son cordones.
- **Textura** `MontonNieve` (`ProceduralTextures.SnowPile`, 128 px). La V es la altura del montón: abajo, nieve gris parda empapada con grava; una línea de suciedad ondulada a ~1/3 de la altura, de la que bajan chorretones grises; arriba, nieve blanca azulada con manchas grandes y suaves de costra. Repite en U (alrededor del montón, o cada 1,6 m a lo largo del cordón).
- Las copas nevadas de los árboles y las placas de nieve del césped siguen en `Vegetation.cs`. La nieve del techo de los coches sigue en `Cars.cs`.
- Capturas: `ingame/manzana_central/`, `ingame/calles_grandes/` y `ingame/barrio_viviendas/`, versión `nieve_apilada_con_malla`.
