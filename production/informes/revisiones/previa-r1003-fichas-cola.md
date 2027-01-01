# Revisión previa: r1003-fichas-cola

Revisor: r1004 (independiente, solo lectura, sin compilar) · 2026-12-27 · Diff `main...sesion/r1003-fichas-cola` (`5ca75e99c`..`aa71d52e4`): 9 fichas, sin código.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Primera pasada (`aa71d52e4`): CON DEFECTOS, cuatro hallazgos. Repaso en `9b89fcc39`: los cuatro, cerrados. Las líneas citadas en «Hallazgos» son las de `aa71d52e4`.

## Repaso de los arreglos (2026-12-27, `aa71d52e4`..`9b89fcc39`: 5 fichas, sin código ni compilar)
- **1, cerrado.** La 031 vuelve a exigir el vaciado antes del día siguiente, con la cuota leída de `data/`. Cuentas comprobadas: 15.625 / 32 da 489, más 4 regiones, 493 fotogramas frente a 720 (12 s a 60 fps). `UploadScheduler` pasa a la segunda región cuando la primera no llena la cuota, así que el margen de uno por región basta. La 032b repite la condición si baja la cuota; el mínimo de 22 es correcto (715; con 21 salen 749).
- **2, cerrado.** En la 038, la presa y el año 10 están escritos para el mapa pequeño, sin contradicción con las notas, y la ficha dice qué no comprueba y cita la diferencia con `pruebas.md`. La 039 recoge la ribera del río real; los días 15 y 75 son los finales de primavera de los años 1 y 2 (15 días por estación).
- **3, cerrado.** La 056 desbloquea solo la 076 y va en serie con la 083.
- **4, cerrado.** La 032b cita la cuota de la 030b, y con un sexto archivo para y se parte.

Queda apuntado, porque no se puede resolver ahora:
- Vaciado a 8 km y 50x: no cabe (ADR-0017, H2). Disparador, en la 031: cuando el juego ofrezca mapas de 8 km.
- Valle real más allá del año 2: decisión del usuario, `[PREGUNTA: aplicada la recomendada]` en la 039 (unas 13 h de simulación hasta el año 10).

## Hallazgos

**1. Medio. La 031 pierde «sin dejar trozos atrás al llegar el día siguiente».** `historia-031-cola-del-tinte-verde.md:30`
- Antes: un día que cambia todo el mapa se reparte sin dejar trozos atrás al llegar el siguiente. Ahora: todos suben «en como mucho tantos fotogramas como trozos había», y el total solo «se anota».
- La cota nueva casi no exige nada: la cumple una cola que suba un trozo por fotograma. A 4 km son 15.625 fotogramas, unos 260 s a 60 fps, y a 50x el día dura 12 s (`presentation.jsonc:13` y `:22`: 600 s / 50).
- Escenario: a 50x el verde cambia cada día, lo cercano vuelve a entrar antes de que salga lo lejano y el fondo del valle no se actualiza nunca. ADR-0017 (`:444`) ya avisa de ello a 8 km; a 4 km calcula 488 fotogramas, unos 8 s, que sí caben.
- La 032b (`:34`) puede bajar la cuota y tampoco vigila el vaciado.
- Arreglo: exigir a 4 km, con la cuota de `data/`, un número de fotogramas cercano a trozos / cuota (más un margen por regiones) y menor que los de un día a 50x. Repetirlo en la 032b si baja la cuota. El caso de 8 km queda anotado, con ADR-0017.

**2. Medio. En la 038, el criterio del año 10 queda casi vacío con el agua fijada.** `historia-038-zanja-presa-y-verano-seco.md:50`, frente a los criterios de `:29` y `:34`
- La nota fija el agua de los años 5 y 10 con una foto del test. Con la misma agua cada año, «el 90 % de la superficie del año 2» solo puede fallar por deriva de la propia hierba; ya no ve la del río. La ficha no lo dice.
- El criterio de la presa sigue pidiendo «el mismo valle, con la misma semilla», y la nota lo cambia por un cauce de pocas celdas. Quien la implemente no puede cumplir las dos cosas.
- Arreglo: reescribir los dos criterios para el mapa pequeño (mismo mapa con y sin presa; fotos distintas por estación), y decir qué deja de comprobarse y quién lo recoge (la 039 o un soak largo).

**3. Menor. La 056 dice que desbloquea la 083, y no es así.** `historia-056-calculo-incremental-de-las-piezas.md:30`
- La 083 no nombra la 056 en su estado ni en sus dependencias. Solo comparten `RoadPlanJunctions.cs` y `RoadPlanPieces.cs`.
- Escenario: `/repartir` deja la 083 esperando a una historia M que no necesita. Arreglo: «Desbloquea: 076. En serie con la 083 (mismos archivos)».

**4. Menor. La cuota de la 032b tiene dos cabos sueltos.** `historia-032b-la-orilla-reverdece.md:34`, `:41` y `:4`
- El criterio cita «la cifra de la 031», que ya no fija ninguna: es la de la 030b.
- Si a la vez hay que bajar la cuota y sacar el enlace con el sombreador a su archivo, son 6 de producción, no 5. «Contarlo entonces» no dice qué hacer. Arreglo: escribir que en ese caso se para o se parte.

## Comprobado y correcto
- **021b, memoria:** no se rebaja. Con humedad real no se crea `WaterProximityMoisture` (`SessionVegetation.cs:36-39`) y `MoistureToday` devuelve la real (`:76-86`), así que las dos memorias no conviven y no hay nada que soltar. Sin ella se conserva, y se piden los dos tests. Cambiar `HerbaceousLayer.cs` por `HerbaceousDayStep.cs` es coherente: `_goals` está ahí y la capa ya ofrece `FollowMoisture` y `Grow`.
- **031, cuota propia (R21):** se conserva. Los valores existen (`terrain_view.jsonc:59-60`; `GrassView`) y la medida del coste pasa a la 032b, que ya la tenía. Quitar el `.jsonc` deja 3 archivos.
- **Estados `Lista`:** 021b (029 y 040), 031 (030 y 030b) y 056 (038, 074, 078, 079b y 079c) tienen sus dependencias `Hecha`. La 112 esperaba a `r691-079b`, integrada (`b3fb17d52`).
- **Bloqueadas:** la 032, la 032b, la 038, la 076 y la 088d2 esperan a historias que siguen sin cerrar.
- **Referencias archivo:línea:** contrastadas contra `5ca75e99c` las nuevas de 021b, 031, 056, 076, 088d2 y 112; ciertas. `d2f6b581a` está en `main`.
- **Archivos contados:** 021b 4, 031 3, 032 4, 056 5, 088d2 4 y 112 4; existen los que no son nuevos. `RoadPlanSurface.WorkOf` tiene un solo llamador, así que la 112 no necesita un quinto.
- **`[PREGUNTA]` de la 038:** los mapas pequeños no contradicen la especificación aprobada, que no fija el mapa de prueba. `pruebas.md` (borrador) sí nombra la semilla `veg-01` (CA-40) y SimCli (CA-38): la ficha ya cita la diferencia.

## Para la principal (no son hallazgos de la rama)
- Tablas de las épicas por actualizar: `vegetacion.md:77` y `:80` (031 y 021b siguen `Bloqueada`), `:140` y `:145` (conflictos antiguos), y `herramientas-de-trazado.md:123` (076).
- `r1001-052a` tiene reclamado `tests/Simulation.Tests/Roads/*`: la 056 y la 112 escriben tests ahí, así que se lanzan al integrarla o cediendo sus archivos.
- El comentario de `terrain_view.jsonc:46-50` dice que la medida de la 031 fija la cuota; lo corrige la 032b cuando toque ese archivo.
