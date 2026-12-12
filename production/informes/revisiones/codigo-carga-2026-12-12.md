---
titulo: Revisión de código — carga por la raíz (montaje 011, 024, 025 y 026)
sistema: transversal
estado: borrador
fecha: 2026-12-12
relacionados: [production/stories/montaje/historia-011-crear-y-cargar-por-la-raiz.md, production/stories/montaje/historia-024-raiz-apta-para-cargar.md, production/stories/montaje/historia-025-neutros-de-salud-y-suministro.md, production/stories/montaje/historia-026-muerte-por-privacion-en-el-cierre-del-dia.md, docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/20-arquitectura/manifiesto-de-control.md]
---

# Revisión de código — carga por la raíz (montaje 011, 024, 025 y 026)

Sesión `r54-revision-carga`, sin usuario delante. Revisión independiente con los criterios de `/revisar-codigo`, **solo lectura**: no se ha compilado ni ejecutado nada. Foco: estado que no se guarda o no se restaura, objetos retenidos, diferencias entre crear y cargar, guardados de otra versión o con otros mods, y datos guardados que pierden frente a `data/`.

## Veredicto
**APPROVED WITH SUGGESTIONS** para 024, 025 y 026. **CHANGES SUGGESTED** para 011: dos importantes (I-1, I-2) que hoy dejan cargar «bien» una partida que ya no es la guardada, sin que el hash del pie lo detecte.

Arquitectura limpia (sin Godot, sin `Random`/`DateTime`, una sola composición). Lo que se revisó y está bien: la cola de comandos descarta lo que los mods envían en `Initialize` al cargar (`CommandQueueSaving.cs:127-128`), así que crear y cargar no duplican órdenes; las vistas `OnNeeds` reconstruyen sobre las partes cargadas y no retienen las de antes (`SessionNeedsViews.cs:191`); `Drawn` de `lifecycle.daily` solo se lee en el mismo paso; R sale de la cabecera (`SessionLoad.cs:51`); los nombres de colonos ausentes en `data/` se conservan; el reloj de los mods arranca en el paso de la cabecera.

## Importantes

**I-1. La cabecera de mods se ignora, y un comentario dice que se comprueba.** `SessionLoad.cs:48-54` no compara `Header.Mods` (conjunto, versión, orden) con `request.Mods`; `ModSaveSection.cs:64` lee y descarta la versión del mod con el comentario «The version of the mod is checked with the header», comprobación que no existe en ningún sitio. Consecuencias (ADR-0012 D12): un mod con estado ausente da «Damaged» en vez de «mod ausente»; un mod de otra versión mayor carga sin aviso; un mod nuevo sin estado entra en silencio. Los tests escriben `Mods = []` en una cabecera cuyo guardado tiene `mod:counter` (`SessionContinuityTests.cs:156`), así que nada lo detectaría. La revisión propia de 011 lo dejó en deuda con disparador «pantalla de cargar»; el comentario falso convierte la deuda en defecto. Propuesta: comparar en `SessionLoad` antes de `Build` (resultado propio, p. ej. `LoadStatus.ModsDiffer`) o, como mínimo ya, quitar el comentario y anotar TD.

**I-2. Los valores de tiempo que «manda el guardado» salen de `data/`, y el hash no lo ve.** `GameSession.cs:133` toma `WorldTimeParameters` de `data/`; `Header.WorldStepSeconds` y `SubstepsPerNaturalDay` no se leen en ningún sitio, y el calendario (`DaysPerSeason`, `StartSecondOfDay`) no se guarda: `loop.clock` solo escribe el contador y `DetMath.Version` (`SimulationWorld.cs:99-103`). ADR-0012 D3 dice que estos valores mandan sobre `data/` y que el calendario es estado. Si `data/` cambia, la partida carga con estado `Loaded` (el hash coincide porque el contador es el mismo) pero con otra fecha, otro `StepHours` (los pasos agotados de `DeprivationDeath` pasan a valer otras horas) y otra validación de R (`DeferredDayState.cs:28-30`). Propuesta: `OfTheSave` aplica el paso del mundo de la cabecera, y el calendario entra en la sección del tiempo, o bien se rechaza la carga si difiere hasta que exista. La revisión propia de 011 (punto 2) lo dejó para el vertical slice; el calendario no estaba anotado.

## Menores

**M-1. Una carga fallida puede tocar la partida en curso.** `SessionLoad.cs:31-33` construye la sesión, y su `ModHost` llama a `IMod.Initialize` (`ModHost.cs:85-98`), con las instancias que dé el anfitrión. `IMod` dice «Called once per game», pero ni `SessionLoad` ni la doc de su parámetro `request` exigen instancias nuevas. Si el anfitrión (013) reusa las de la partida en juego y la carga sale «Damaged», esos mods quedan reiniciados y atados a un mundo que se tira (ADR-0012 D13: «la partida en curso no se toca»). Propuesta: documentarlo en `SessionLoad.Load` y en `LoadedMod`, o que la petición dé fábricas de mod.

**M-2. Fallos de montaje al cargar salen como excepción, no como `LoadResult`.** Si `request(header)` o `GameSession.Build` lanzan (mod que falla al iniciarse, `ModStartException`; tabla que falta), la excepción atraviesa `WorldLoader.Load` (`WorldLoader.cs:319`). Propuesta: estado propio o documentar que lanza.

**M-3. La cabecera no se contrasta con el terreno recibido.** Ni `MapSideCells`/`ChunkSideCells` (D3: «un lado de trozo distinto se rechaza») ni `ValleyHash`/`GeneratorVersion` (D6) se comparan con `request.Terrain`. Un valle de otro tamaño acaba en «Damaged» desde `TerrainGrid`, con un motivo que no es el real. Ya anotado para 022 en la revisión propia (punto 3); se añade el lado del mapa y del trozo.

**M-4. `ModFailures` se pierde al cargar.** Decisión propia de 011 («no se guardan»), pero ADR-0029 D6 dice «nunca se descartan». No afecta al hash. Propuesta: anotarlo como desviación en la historia o guardarlo fuera del hash.

## Ya conocido, no se repite
- Versiones por trozo de `TerrainChangeRecorder` (CA-MON011-6, rejilla 012).
- Códecs de recursos con ordinales (TD-430).
- `needs.shelter` puede dar plaza a quien muere de privación (024, punto 1).

## Anterior a estas historias
- **P-1.** `FormatVersionCheck.cs:37-49` rechaza toda sección con `StateVersion` distinta, también una más antigua que el sistema sabe leer (`ThrowIfUnreadable(..., oldestReadable)`), en contra de ADR-0012 D10. Lo cubre la nota «sin compatibilidad hasta el vertical slice», pero deja muerto el código de migración de cada `ImportState`. Anotar como TD con disparador vertical slice.
- **P-2.** `DeferredDayState.ImportState` no comprueba que `DueStep` sea posterior al paso cargado: un archivo con un diferido vencido carga y ese cierre no se ejecuta nunca.
