# Historia 030: El verdor de cada celda se publica

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r844-veg-030
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Datos que necesita la vista»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (dato: verde y agostada)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0010](../../../docs/40-decisiones/adr-0010-publicacion-a-la-vista.md) — publicación a la vista (estado: aprobado)
**Resumen del ADR**: 0010: las plantas y las rejillas se publican por trozo sucio con su versión; no se interpolan.
**Versión del ADR**: 0010 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [x] Por celda se publican dos datos: el verde (h) y la hierba seca, cada uno en un byte (0 a 255) redondeado a un número fijo de escalones: la vista no necesita saber cuántos son. — `Published_IsAByteOfAFixedNumberOfSteps`, `Published_IsTheValueOfEachCellInItsPlaceOfTheChunk`
- [x] Los trozos cuya hierba, verde o seca, cambia de escalón se publican al cerrar el día, con su versión; los demás no. — `ADayClose_SendsOnlyTheChunksThatChangedOfStep`, `TheDryGrass_AloneAlsoSendsItsChunk`, `AStepThatClosesNoDay_SendsNothingOfTheGrowth`
- [x] Los trozos que una obra vacía (029) se publican en ese mismo paso, sin esperar al cierre del día. — `AStepWithAWork_SendsTheChunksItEmptiedAtOnce`, `TheChangesOfAnEarlierStep_AreNotLookedAtAgain`, `TheGame_SendsTheGrassWhenItIsHandedOverAndAsItsDaysClose`
- [x] Al empezar o cargar se publica todo una vez. — `AFullSnapshot_HasEveryChunkAndWhatItSentIsNotSentAgain`, `AFullSnapshot_KeepsTheStepOfTheLastChangeOfEachChunk`, `AFullSnapshot_OfGrassNeverSent_GivesItTheStepItIsTakenAt`, `ALoadedGame_SendsItsGrassOnceWithTheStepOfTheSave`, `TheGame_SendsTheGrassWhenItIsHandedOverAndAsItsDaysClose`
- [x] El número de escalones es una constante técnica comentada del publicador `[PREGUNTA: aplicada la recomendada]`, y se anota cuántos trozos salen al día en un año (spike, H4). — `AYearOfSeasons_SendsChunksOnlyOnTheDaysTheirGrassChangesOfStep`; cifras en Evidencias
- [x] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba. — medido aparte, ver Evidencias

## Notas de implementación
- Los escalones no van en datos de presentación: la simulación no los lee (quedan fuera del contenido y de su hash, ADR-0007 decisión 11). Es la precisión con que se envía el dato, no balance ni aspecto; el aspecto está en la 030b.
- `GameSession` registra el publicador (`publishers.Register`), como el de los caminos.
- El `LayerId` se elige sin chocar con los de `TerrainViewLayers`.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousPublisher.cs (nuevo)
- src/Simulation/Vegetation/VegetationViewLayers.cs (nuevo)
- src/Simulation/Session/SessionVegetation.cs
- src/Simulation/Session/GameSession.cs
- src/Simulation/Vegetation/HerbaceousLayer.cs (lectura por filas, por el coste)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousPublisherTests.cs (nuevo)
- Test: tests/Simulation.Tests/Session/SessionLoadTimeTests.cs (TD-446)

Recuento sobre el código actual (2026-12-26, con la 029 en `main`): 5 de producción. No hay que tocar `SessionLoad`: la carga ya publica todo al entregar la partida.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (2026-12-26): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HerbaceousPublisherTests|FullyQualifiedName~GivesTheStepOfTheSave" -m:1` → 19 fallan de 19, solo con firmas:

```
HerbaceousPublisherTests.ADayClose_SendsOnlyTheChunksThatChangedOfStep
  System.NotImplementedException : The method or operation is not implemented.
SessionLoadTimeTests.Load_WithAnotherWorldStepInData_GivesTheStepOfTheSave
  System.NotImplementedException : The method or operation is not implemented.
Con error: 19, Superado: 0, Total: 19
```

**Verde final** (2026-12-26):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2492 de 2492; Simulation 9946, 0 fallan, 1 omitido.
- Lentas de `Vegetation` y `Session` (con la versión final del publicador): 34 pasan, 4 omitidas (presupuestos de tiempo, solo en Release). `SessionVegetationCostTests` en Release: 2 de 2.
- `dotnet build` 0 avisos; `dotnet format --verify-no-changes` sin cambios. La batería de rápidas es anterior a la huella por trozo; lo tocado después se cubre con las lentas y las del publicador y `SessionVegetation` (33 pasan, 1 omitida).

**SimCli** (`--seed 1 --days 1`, Release): 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, los mismos de la 029 y de la montaje 041: el hash no cambia. No se toca ninguna línea base.

**Trozos al día en un año (H4)**, año sintético de 60 días sobre 64 trozos, con el suelo más seco en verano y lejos del río (no es el valle real): 2088 envíos, media 34,8 al día, máximo 64 (todos) en primavera; en invierno la mayoría de días, ninguno.

**Coste** (4 km, 2048 × 2048 celdas, Release, en caliente, sonda no commiteada): cierre sin cambios 1 ms; con todo el valle cambiando, unos 25 ms. Eso no cabía en los 10 ms propios de la publicación (ADR-0010, nota del 2026-12-02; no la cubren los 50 ms de simulación del cierre). Lo arregla en esta rama la [historia 020 de publicación](../publicacion-a-la-vista/historia-020-un-dia-entero-cabe-en-la-publicacion.md), con sus cifras y sus tests.
- Cambios que salen de medirlo: la comparación va en paralelo por filas de trozos y lee las columnas directamente; y de cada trozo se guarda una huella de 64 bits, no una copia, porque dos bytes por celda rompían el tope de 20 MB de la 029 (`Grass_InAGameOfFourKilometres_FitsItsMemory`: 27,3 MB con la copia).

**Deuda:** TD-446 pagada en la rama (`GameSession.WorldStepSeconds`). TD-445 (S, `GameSession.cs`) no se puede pagar aquí: guardar los fallos de mods añade una sección al guardado y al hash, con cambio de formato y de línea base (OK del usuario). TD-437 (M) sigue en «Espera» con su disparador. Ningún disparador de las CARPETA se cumple. Destinos: TD-437, [montaje 043](../montaje/historia-043-motivos-de-rechazo-con-id-de-texto.md); TD-445, [guardado 019](../guardado-y-carga/historia-019-los-fallos-de-mods-se-guardan.md).

**Decisiones propias:**
- `[PREGUNTA: aplicada la recomendada]` 15 escalones (16 niveles, de 17 en 17).
- `[PREGUNTA: aplicada la recomendada]` La hierba seca se envía sobre una cobertura plena: 255 es eso o más.
- `[PREGUNTA: aplicada la recomendada]` Un trozo que cambia manda sus dos capas, con la misma versión.
- `[PREGUNTA: aplicada la recomendada]` Capas 8 (verde) y 9 (seca); el terreno usa 1, 2 y de 16 en adelante.
- `[PREGUNTA: aplicada la recomendada]` Huella por trozo en lugar de copia: una colisión (1 entre 2⁶⁴) solo dejaría el dibujo atrasado.

## Revisión de código
Revisión independiente (r848, 2026-12-26): CON DEFECTOS, H1 a H3. H1 y H2, en la historia 020 de publicación; H3 (versión 0 tras cargar): la hierba toma el paso del guardado, con su test. Falta el repaso del revisor.

Autorrevisión (2026-12-26), tras `comprobar-premisas` (sin hallazgos) y la batería de arriba. Veredicto: APROBADA (falta la independiente antes de integrar).
- El publicador no cambia estado de la partida: sus huellas y versiones son de la vista y no entran en el hash ni en el guardado.
- Con hilos: cada partición es una fila de trozos y solo escribe lo suyo; se escribe en la publicación después, en un hilo y por orden de trozo.
- Depende de que una foto completa se tome sin cambios pendientes de enviar, que es así entre pasos (lo dice el comentario).
- `using` revisados leyendo: se quitó uno del test.

## Dependencias
- Depende de: 029.
- Desbloquea: 031.
- Conflictos: `GameSession.cs` con r323.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
