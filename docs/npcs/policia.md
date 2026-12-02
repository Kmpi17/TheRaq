# 5. Policía (2026-11-21)

Diseño de la policía: qué dice la realidad del Chicago de los años 2010, qué ha decidido el usuario y cómo se hace. El código está en [`Scripts/Police/`](../../Assets/_Project/Scripts/Police/README.md). Todo es ficticio: el cuerpo no lleva el nombre, el escudo ni la librea de la policía real (coche blanco con franja azul oscura, sin cuadros ni logotipos).

## Lo que pide el usuario
- «Infórmate de cómo se comporta en Chicago. Que no lleguen al instante, pero que tampoco tarden.»
- «Si coges un coche, te persiguen.»
- «Si te ven, te apuntan y te dicen que te quedes quieto, y te llevan a la cárcel; si sales corriendo, te persiguen a pie; si les disparas, te disparan.»
- «Añade algo más que creas conveniente, como su relación con los civiles. Pregúntame y recomiéndame.»

Respuestas a las preguntas (todas las recomendadas):

| Pregunta | Decisión |
|---|---|
| Tiempo de llegada | **20–40 s según el barrio**: ~20 s en las calles grandes, zonas neutrales y barrio norte; 30–40 s dentro de los bloques y en el polígono |
| Cómo se enteran | **Testigos y detector de disparos**: un civil que te ve llama (se le ve con el móvil unos segundos; si se lo impides, no hay aviso). En algunos barrios los disparos avisan solos, pero la policía va a la zona, no a ti. Los pandilleros nunca llaman |
| Cárcel | **Pierdes las armas, las balas y el 30 % del dinero que llevas** (no lo de la caja fuerte). Sales horas después |
| Niveles | **4**, con helicóptero en el último |
| Extras | **Cacheos en las esquinas**, **las bandas se dispersan** cuando llega la policía y **desconfianza según el barrio**. Las patrullas circulando con el tráfico, de momento no |
| Perder la búsqueda | **Salir de la zona de búsqueda y no ser visto** un rato (más cuanto más alto es el nivel) |
| Coche robado | **Te persiguen si alguien lo ve** (testigo o policía). Si nadie te ve, el coche queda como robado y una patrulla que te cruce puede reconocerlo |
| Comisaría | **Más adelante**, cuando se amplíe el mapa. Mientras tanto, al salir de la cárcel apareces donde reapareces al morir |

## Qué dice la realidad (y qué se toma)
- **Tiempo de respuesta en el Southside:** era de los peores de la ciudad. En 2022, en el peor distrito del Southside, la mediana solo para *mandar* una patrulla a un aviso urgente era de 9,3 minutos (1,6 en el norte), y miles de avisos esperaban más de una hora. Llegar costaba de 12 a 15 minutos. → En el juego (un día dura 20 minutos) se comprime a 20–40 s, más lento dentro de los bloques que en las calles grandes y el barrio norte.
- **Detector de disparos** (desde 2012, en distritos del South y West Side): avisaba de 2 a 3 minutos antes que el 911 y sin que nadie llamara (3 de cada 4 alertas no tenían llamada), pero solo daba la zona y casi nunca encontraba nada. → En el juego, en algunos barrios tus disparos traen a la policía aunque nadie llame, pero buscan por la zona y no saben quién has sido.
- **Persecuciones a pie:** la norma de 2021-22 prohíbe perseguir solo porque alguien huye o por faltas leves, y pide no separarse del compañero. → Solo te persiguen a pie si ya te buscan; van en pareja.
- **Persecuciones en coche:** prohibidas por robo de coche o faltas de tráfico, salvo conducción bajo los efectos; para lo demás, se sopesa el riesgo (velocidad, tráfico, peatones, tiempo y estado de la calle). → Decisión del usuario: aquí sí te persiguen por robar un coche si alguien lo ve (es un juego). La prudencia se refleja en que los coches de policía frenan en las curvas y no te embisten a lo loco.
- **Paradas y cacheos:** la policía rellenaba fichas de contacto y paradas de investigación, sobre todo a chavales negros de 13 áreas del South y West Side, que acumulaban la mitad de las fichas de pandillas. → Cacheos en las esquinas: una patrulla para a un grupo, lo pone contra la pared y lo registra.
- **Desconfianza:** 6 de cada 10 vecinos de los barrios más castigados ven mal a la policía; solo se resolvían el 22 % de los asesinatos con víctima negra, y la policía lo atribuye a que los testigos no colaboran. → En tu bloque y sus aliados casi nadie llama por ti; en los barrios rivales, algo más; en las zonas neutrales (calles grandes, polígono), más.

## Niveles de búsqueda

| Nivel | Qué lo da | Qué viene | Cómo actúan |
|---|---|---|---|
| 1 | Pegar, robar un coche, que vean el coche robado, detector de disparos | 1 patrulla | Te dan el alto y te apuntan; si te quedas quieto, te detienen |
| 2 | Huir del alto, disparar, atracar la tienda de licores (alarma del dependiente) | 2 patrullas | Igual, y te persiguen a pie y en coche |
| 3 | Matar a alguien | 3 patrullas y un coche camuflado de la unidad táctica | Te dan el alto; si sacas el arma, disparan |
| 4 | Disparar o apuntar a la policía, matar a un policía | 4 patrullas, unidad táctica y helicóptero con foco | Disparan al verte |

- Te detienen si te quedas quieto unos segundos con un policía apuntándote cerca y sin el arma levantada, o si te alcanza corriendo. En el coche, si te cierran y te quedas parado.
- Se pierde saliendo del círculo de búsqueda (centrado donde te vieron por última vez) y sin que te vean un rato.

## Relación con el barrio
- **Testigos:** un civil que ve un delito tuyo puede llamar según el barrio (`PoliceMath.CallChance`). Tarda unos segundos con el móvil; si muere o se le impide antes, no llega el aviso. Si la víctima ha muerto cuando llama, cuenta como asesinato.
- **Bandas:** cuando hay policía cerca, los pandilleros dejan la esquina y se van andando; algunos tiran el arma. La policía responde a los tiroteos entre bandas que oiga.
- **Cacheos:** de vez en cuando una patrulla para a un grupo de una esquina cerca de ti y lo registra. Si te paran a ti con una pistola encima, nivel 1.

## Fuentes
- [Chicago Tribune: tiempos de despacho por distrito (2022)](https://www.pressreader.com/usa/chicago-tribune-sunday/20230101/281500755333569)
- [Sun-Times: el Southside, con demasiados avisos y pocas patrullas (2016)](https://chicago.suntimes.com/2016/6/24/18439699/911-overload-south-side-often-faces-too-many-calls-not-enough-cops)
- [Inspección General: datos de tiempo de respuesta del 911](https://news.wttw.com/sites/default/files/article/file-attachments/Chicago-Police-Department-911-Response-Time-Data-Collection-and-Reporting-1.pdf)
- [ABC7: el detector de disparos llega 2,5 min antes que el 911](https://abc7chicago.com/post/shotspotter-chicago-committee-discuss-effectiveness-contract-to-expire-soon/15281935/)
- [ABC7: el 86 % de las alertas del detector no acaban en delito](https://abc7chicago.com/post/chicago-police-cpd-shotspotter-news/10575861/)
- [NIJ: el detector de disparos en Chicago](https://nij.ojp.gov/library/publications/learning-about-shotspotter-and-gun-violence-chicago)
- [Norma de persecuciones a pie (2021)](https://www.chicagopolice.org/wp-content/uploads/legacy/G03-07_Foot-Pursuits_I26MAY21_E11JUN21.pdf)
- [NPR: no se persigue a pie solo porque alguien huya (2022)](https://www.npr.org/2022/06/22/1106654201/chicago-police-will-no-longer-be-allowed-to-chase-people-on-foot)
- [Stanford: comparativa de normas de persecución en coche](https://www.sf.gov/sites/default/files/2024-01/DPA%20Table%20of%20Vehicle%20Pursuit%20Policies.pdf)
- [OJP: factores que sopesan para perseguir en coche](https://ojp.gov/ncjrs/virtual-library/abstracts/chase-or-not-chase-thats-question-facing-police-departments-around)
- [WBEZ: fichas de contacto y paradas (2016)](https://www.wbez.org/crime/2016/05/04/police-data-cast-doubt-on-chicago-style-stop-and-frisk)
- [Inspección General: la base de datos de pandillas (2019)](https://www.scribd.com/document/669998246/OIG-CPD-Gang-Database-Review)
- [Gallup: poca confianza en la policía (2019)](https://news.gallup.com/poll/257798/low-trust-police-complicates-crime-problem-chicago.aspx)
- [NPR: asesinatos resueltos según la víctima (2019)](https://www.npr.org/local/309/2019/10/09/768552458/chicago-s-dismal-murder-solve-rate-even-worse-when-victims-are-black)

## Fases (2026-12-02)
Petición del usuario: que la policía investigue el aviso y no sepa dónde estás hasta verte. `WantedSystem.Phase` (`PolicePhase`):
- **Investigando**: hay un aviso (testigo, detector de tiros) pero ningún agente te ha visto (`Confirmed` = false). Van 1 coche (2 desde el nivel 3, `PoliceMath.InvestigationCars`) al sitio del aviso, sin unidad táctica; sirena desde el nivel 2. El HUD lo dice («no saben que eres tú») y las estrellas salen apagadas.
- **Persecución**: un agente te ha visto hace menos de `PoliceMath.PursuitMemorySeconds` (4 s). Sirena siempre.
- **Búsqueda**: te han perdido. La zona crece desde la última posición conocida (`PoliceMath.SearchZone`: 30 m + 3.5 m/s, hasta el radio del nivel); los coches dan vueltas por puntos de la zona (`PickSearchPoint`, `PoliceCar.Cruise`, 11 m/s, sin bajar a nadie) y los agentes a pie buscan a la mitad del radio. Si te ven, vuelve a persecución. Las estrellas parpadean.
- Los coches nuevos siguen saliendo fuera de la vista y a más de 60 m. La respuesta sigue escalando con el nivel (gravedad del delito).
