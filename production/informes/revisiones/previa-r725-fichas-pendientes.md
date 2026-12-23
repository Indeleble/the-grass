# Previa de `sesion/r725-fichas-pendientes` (r726, solo lectura)

Diff `main...sesion/r725-fichas-pendientes` (`ba94c6fa`): 3 fichas nuevas (render 041, herramientas 091 y 092), enlaces en la 089b y la fila TD-534. Sin código. Contrastado con `a4d581b9`. Sin `dotnet`, Godot ni SimCli: no se ha ejecutado ninguna prueba.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Segundo repaso (`28917cf9`, 2026-12-23)
Leído solo ese commit. El 6 está cerrado, y con él el 4: la 092 depende de la 089b y la 088d (estado y «Dependencias»), ya no tiene el criterio 3 ni los condicionales del muro, y la 088d sale de «En serie con». Ni la 088d ni la 089b dependen de la 092: no hay ciclo. Sigue en 4 archivos.

## Repaso de los arreglos (`ba94c6fa..d9044689`, 2026-12-23)
Leído solo ese diff, más las fichas 088d y 089a y ADR-0017 D6. Cerrados el 1, el 2, el 3 y el 5; el 4, en parte. Quedaba abierto (cerrado en el segundo repaso):

6. **Menor** — `historia-092…md`, criterios 3 y 4 (sale del arreglo del 4): «Si la 092 se hace antes que la 088d, la 088d añade el muro al motivo y su texto» no se puede comprobar al cerrar la 092, y la ficha de la 088d no lo dice. Además no le cabe: la 088d ya tiene 5 archivos de 5 y los dos `tools.po` la llevarían a 7.
   Escenario: se hace la 092 y después la 088d. Su sesión no lee la 092: con un muro pendiente, el clic en Excavar se rechaza sin un texto que hable del muro. Si la lee, se pasa de archivos y tiene que parar.
   Corregir: que la 092 dependa también de la 088d («tras 089b y 088d»), quitar el criterio 3 y los condicionales del 1 y del 4, y sacar la 088d de «En serie con». Sigue en 4 archivos.

| Hallazgo | Estado | Comprobación |
|---|---|---|
| 1 (serio) | Cerrado | La 041 está `Bloqueada`, cita D6 (coincide con el ADR, línea 141), dice que lo contradice y lleva la `[PREGUNTA]` con las dos opciones y el surco. TD-534 y la 089b lo reflejan. Cambiar D6 lo decide el usuario: no es un hallazgo |
| 2 (medio) | Cerrado | La 091 depende de la 089a, en el estado y en «Dependencias» |
| 3 (menor) | Cerrado | El rango está en la `[PREGUNTA]` y la fila de la especificación queda para la principal, con OK del usuario |
| 4 (menor) | En parte | Deshacer: cerrado, con test en el controlador. Muro: pasa al 6 |
| 5 (menor) | Cerrado | La 041 tiene criterio de medida, hueco en Evidencias y qué hacer si no cabe |

## Hallazgos de la primera revisión (`ba94c6fa`)
1. **Serio** — `historia-041…md`, «ADR» y criterio 3: la ficha contradice un ADR aprobado y no lo dice. Cita ADR-0017 D6 solo por «el faldón va a la altura del borde», pero D6 (`docs/40-decisiones/adr-0017-render-del-terreno.md:141`) dice «una malla sencilla y **fija**» y «**Se genera una vez al cargar**». Lo repiten la 020a (`:29`, y CA-H020a-5, `:38`: «con la partida en marcha no se reconstruye»).
   Escenario: la sesión implementa la 041 tal cual y el código incumple D6 sin que el usuario lo sepa. Además hay un efecto visible que no se le cuenta: `MapSkirt` prolonga cada celda del borde hasta `view_distance_m`, así que una zanja que llegue al borde se verá como un surco recto que sigue fuera del mapa hasta esa distancia.
   Corregir: citar la frase entera de D6, marcar el cambio con `[PREGUNTA]`, contar lo del surco (también en «Qué debe mirar el usuario») y sacar la ficha de `Lista` hasta que el usuario acepte cambiar D6. Quitar `Lista (historia … 041)` de TD-534 no hace falta: la historia existe.
2. **Medio** — `historia-091…md`, criterio 4 y «Dependencias»: el criterio pide evaluar «una zanja y un área», pero la ficha solo depende de la 088a y la 088c. El área la añade la 089a, que ni la 088c ni la 091 exigen. Hoy `TrenchPlan.Of` lanza `NotSupportedException` para todo lo que no sea `Excavate` con `Line` (`TerraformingPlanEvaluator.cs`, comentario de 089a y 088d).
   Escenario: se hace la 091 tras la 088c y sin la 089a. El test del área falla siempre, y la ficha manda entonces «subir el mínimo del esquema», que no lo arregla.
   Corregir: depender también de la 089a, o dejar aquí solo la zanja y pasar el área a la 089a o la 089b.
3. **Menor** — `historia-091…md`, criterio 1: `min_terrain_point_spacing_m` y su rango (0,1–10) son nuevos y no están en la tabla «Parámetros» de la especificación aprobada (`especificacion.md:565-585`), que sí tiene los demás límites de la zanja y del área. La ficha dice que la especificación no fija el valor, pero no propone añadirlo, y la `[PREGUNTA]` cubre el 2 y no el rango.
   Escenario: `data/` gana un parámetro de diseño que la especificación no conoce.
   Corregir: incluir el rango en la `[PREGUNTA]` y dejar «Para la principal: fila en la tabla de parámetros, con OK del usuario».
4. **Menor** — `historia-092…md`, criterios 1 y 4: quedan dos casos sin cubrir.
   - Deshacer: el mensaje se quita con el siguiente clic admitido, al cambiar de herramienta o subherramienta, al confirmar y al descartar. Escenario: zanja de un trazo, clic rechazado en Rellenar y deshacer hasta vaciar el plano; el mensaje sigue diciendo que hay una zanja pendiente, y ya no es verdad. Corregir: quitarlo también cuando el motivo deja de cumplirse.
   - Muro: la 088d añade `Wall` al mismo `ToolPlan` de terreno y no dice qué pasa al mezclar; la 092 está «en serie» con ella, sin orden. Escenario: con la 088d integrada, un muro pendiente y un clic en Excavar. Corregir: que el motivo valga para cualquier acción pendiente, o sacar el muro de forma expresa a «Fuera de alcance» diciendo qué historia lo cubre.
5. **Menor** — `historia-041…md`, criterios 2 y 3: no hay medida del coste de rehacer el faldón. Son unos 16.000 vértices (4 tiras, unas 2.048 celdas por lado, 2 vértices por celda), con listas, copias y malla nuevas en el hilo principal. `.claude/rules/game.md` pide medir lo costoso.
   Escenario: un relleno largo junto al borde cambia trozos en muchos fotogramas seguidos y el faldón se rehace entero en cada uno. La marca solo agrupa los trozos del mismo fotograma.
   Corregir: añadir un criterio de medida (tiempo de una reconstrucción, contra `docs/20-arquitectura/rendimiento.md`; pendiente en reposo si la sesión no puede) y decir qué se hace si no cabe.

## Comprobado y correcto
- **041:** `ValleyView.cs:192-201`, `MapSkirt.cs:83-95` y `ViewMirror.cs:42-60` dicen lo que cita la ficha. Volver a llamar a `Create` da el faldón al día, porque lee la réplica. Los `LayerId` de relieve y sustrato ya están en `Presentation` (`ValleyTerrainFeed.cs:45-46`), así que `SkirtStaleness` no necesita más archivos: 2.
- **041, margen de D125:** por lectura, `TerrainRenderGrid.BlockOf` y `FillBlock` vuelven a subir el margen con el trozo del borde. La comprobación por captura está bien pedida.
- **091:** `ValleyView.cs:216-219` y `ToolPlan.cs:178-184` son ciertos. 4 archivos. Los datos de presentación quedan fuera del hash, como dice. `DrawingToolDataTests` es el test que hay que tocar: compara el registro entero y escribe su propio JSON.
- **092:** la cita del caso límite es fiel (`especificacion.md:513`). 4 archivos; con un temporizador en `data/` serían 7, como razona la `[PREGUNTA]`. Todavía no existen `TerrainPlanController.cs` ni `TerrainToolNode.cs`: los crean la 088b y la 088c, que van antes.
- **TD-534:** `Lista (historia …)` en la columna Prioridad con Estado `Abierta` es una forma ya usada (TD-142, TD-426, TD-497) y `comprobar-deuda.ps1` la sigue leyendo. Pasado con los archivos de las tres fichas: ninguna EXACTA aparte de TD-534.
- **089b:** solo cambian los dos enlaces, y las rutas son correctas.
- ADR-0007, 0010, 0016, 0017, 0026 y 0027 están aprobados. Los números 041 (render), 091 y 092 estaban libres.

## Para la principal (no son hallazgos de la rama)
- La 088c sigue diciendo «por crear» (hallazgo heredado) y «necesita historia propia» (TD-534). El informe de r725 ya lo avisa.
- Las filas de épica, el glosario y la fila 17 de r322 en `hallazgos-abiertos.md` están pendientes, como dice el informe. La fila de la 041 depende del hallazgo 1.
