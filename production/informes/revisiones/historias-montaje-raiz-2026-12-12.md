---
titulo: Revisión de diseño — historias de montaje de la raíz (010a a 020)
sistema: transversal
estado: borrador
fecha: 2026-12-12
relacionados: [docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/20-arquitectura/manifiesto-de-control.md, production/informes/revisiones/codigo-montaje-2026-12-12.md]
---

# Revisión de diseño — historias de montaje de la raíz

Sesión `r36-revision-raiz`, sin usuario delante, solo lectura de código (sin compilar ni ejecutar tests). Historias: 010a, 010b, 011, 012, 013, 014, 015, 017, 018, 019 y 020. Fuera: 007 y 008a (en curso en otra sesión). Referencias: ADR-0029 (2026-12-12), ADR-0012, ADR-0002, ADR-0021, manifiesto 2026-12-12b y la revisión de código del montaje del mismo día.

## Veredicto
**CONCERNS, sin bloqueos.** Dos defectos de diseño arrastraban a lo posterior y se han corregido en las historias (I-1, I-2). Quedan cuatro decisiones (abajo); todas tienen la recomendada aplicada, así que ninguna historia queda parada por ellas.

Ninguna historia pasa de 6 archivos de `src`/`tools` (010a está justo en 6). Ninguna cita un ADR sustituido. Las de 010a a 017 citaban el manifiesto 2026-12-08b «sin ADR-0029»: el vigente, 2026-12-12b, ya lo incluye; corregido en todas (y 018 a 020, de 2026-12-12 a 2026-12-12b).

## Importantes (corregidos en las historias)

### I-1. El anfitrión de mods no se podía iniciar al cargar con la raíz (010a → 011)
- ADR-0029 D3/D6: `ModHost` se inicia antes de construir el mundo, y al cargar con el paso de la cabecera. `ModHost.SaveSections` lanza si no está iniciado (`ModHost.cs:126-128`), así que el mundo no se puede construir antes.
- 010a no tenía ese contador en la petición: `Build` iniciaría siempre con 0, y 011 tendría que reabrir la firma de `Build` o iniciar el anfitrión fuera de la raíz.
- Además, `WorldLoader.Load` llama a la fábrica del mundo sin pasarle nada (`WorldLoader.cs:20-23`): la fábrica no puede saber ni el paso de la cabecera ni el tamaño del terreno guardado, y `TerrainGrid` (estado `world.terrain`) no existe sin `InitialTerrain`.
- **Aplicado:** 010a CA-9 (la petición trae el contador; 0 al crear). 011: la fábrica de `WorldLoader` recibe lo leído del guardado; si el terreno no se puede montar sin regenerarlo, se para y se consulta.

### I-2. Criterios de 010a que no se podían probar sin un segundo montaje
- CA-2 (estado sin envoltorio, códec que falta) y CA-5 (otro orden de registro) piden variar lo que monta la raíz, pero D2 prohíbe que un test escriba otro montaje.
- CA-4 exigía hashes distintos con dos semillas tras un día: `KeyedRandom` no tiene estado y, sin terreno distinto, ningún sorteo tiene por qué cambiar el estado en un día. El criterio podía fallar sin defecto.
- **Aplicado:** las comprobaciones de D3 son funciones internas que reciben sus listas; el orden se varía por una costura interna. CA-4 prueba la semilla por los sorteos y el mismo hash; «semillas distintas, hash distinto» pasa a 010b (CA-6), donde el terreno sí cambia.

## Medios (corregidos)
- **M-1. 013 dependía de 010b sin decirlo:** amplía su test de arquitectura y comparte el camino provisional del terreno. Añadida la dependencia; ya no va en paralelo con 010b.
- **M-2. Entrega al crear (013 CA-1):** la pausa a 1x y la primera publicación (`StandAt`) son de ADR-0024 D5 y las conecta 011. Anotado que 013 no escribe otra entrega: si va antes que 011, las pide por `RunBetweenSteps`.
- **M-3. Soak tras 017:** 018, 019, 020 y 012 cambian el hash a propósito, así que su «sin regresiones» no puede ser «mismo hash». Anotado en 017 y en cada historia cómo se cierra (ver D-4).
- **M-4. «water» en `AbsentSystems`:** nombra el puerto de necesidades (`IWaterSource`), no la hidrología. Tras 018 la cabecera diría «agua ausente» con el agua corriendo. 018 lo renombra (`needs_water_source`, recomendada aplicada; va al glosario por la principal).
- **M-5. 020 CA-3, decisión escondida:** «los acopios entran en la auditoría de conservación». Esa auditoría solo cuenta los sitios de recursos y ningún acopio lo es. Se cambia por el balance de tierra propio de terraformación (ver D-3).
- **M-6. Datos fechados o vagos:** 018 a 020 decían que `src/Simulation/Session/` no existía (existe desde 009). 018 suponía «publicación en la fase 2» sin decir que `StepPhase` no tiene fase de publicación. 019 CA-2 nombraba procesos por descripción: ahora se fijan por el ID que declaren caminos. Dependencias y conflictos de `GameSession.cs`, `SessionPorts.cs`, `AbsentPorts.cs` y `WorldLoader.cs` completados en 011, 013 y 018.

## Menores (corregidos)
- 010a: CA-7 y CA-8 estaban desordenados. CA-8 pedía «el fallo del mod en el destino», pero tras 021 el comando sale rechazado y el mod no falla: corregido.
- 010b CA-5: con cero mods no se podía probar por SimCli; ahora se prueba sobre `RunReport`.
- 013: el test de arquitectura recorre las fuentes de `src/Game` (como ya hace `ArchitectureTests`), no su ensamblado. Se anota también la ruta de `data/` en el juego exportado, sin decidir.
- 014: la lista dorada de ModApi es `ModApiSurfaceGolden`. Comprobado que `SubscriberPhase` no la usa nada fuera de su test.
- 015: ADR-0029 D10 dice `registro-ordenes`, pero el nombre vigente es `command-log`. Anotado cómo copiar el registro en la frontera.
- 012: punto 5 añadido a lo que debe decidir el ADR del puente: puerto, origen en la tabla de emisores y envoltorio de guardado.

## Comprobado sin hallazgos
- Orden de D3 frente a las historias: coherente; la única grieta era I-1.
- Mods: una sola vía (`mods.host`, fase 4). 014 no toca `ModApi`. Las secciones de mods y el arranque al cargar quedan cubiertos por 010a CA-9 y 011 CA-1/CA-3.
- Determinismo: semilla solo por la raíz; los procesos se ordenan por ID (ADR-0002 D4). No hay iteración de diccionarios en lo que piden las historias.
- Cadena 018 → 020 → 019, sin ciclos. 012 sigue bloqueada (no existe el ADR del puente).

## Decisiones para el usuario
- **D-1. Terreno en la petición de la raíz** (010a, ya marcada). La raíz no puede devolver un mundo «vacío del todo», porque el terreno no existe sin generarlo. Recomendada (aplicada): la petición trae el terreno ya hecho (generado al crear, leído del guardado al cargar).
- **D-2. Un solo camino provisional del terreno para SimCli y el juego** (010b, 013). Recomendada (aplicada): la generación provisional vive una vez en `src/Simulation/Session/` y la llaman los dos, hasta que exista el orquestador. Alternativa: hacer que 010b y 013 esperen al orquestador (estado-de-la-partida 004) y no haya camino provisional.
- **D-3. Acopios y cuenta de recursos** (020). Recomendada (aplicada): la tierra de los acopios se comprueba con el balance propio de terraformación, no con la auditoría de recursos. Meterla en la cuenta de recursos sería un cambio de diseño de terraformación y recursos.
- **D-4. Línea base del soak cuando entra un sistema** (017 a 020). Recomendada (aplicada en las notas): al montar un sistema nuevo, se comprueba que la lista de ausentes cambia como se espera y que dos ejecuciones coinciden, y se renueva la línea base con tu OK. Cada historia de integración pediría ese OK.
- Ya marcadas y sin cambios: 013, autoload `SessionHost` (permiso); 017, carpeta `tests/Simulation.Tests/soak/` (permiso); 020, partir en 020a/020b; 011 y 015, formato de IDs (TD-430).

## Para la principal
- ADR-0029: nota posterior sobre D10 (`registro-ordenes` → `command-log`) y sobre D2 (la petición lleva terreno y contador de pasos de mods), si se confirma D-1.
- Glosario: `needs_water_source` (si se acepta M-4).
- `/soak-test`: confirmar que su línea base guarda sistemas ausentes y mods (017 CA-2).
