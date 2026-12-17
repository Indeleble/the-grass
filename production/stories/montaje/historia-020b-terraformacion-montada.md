# Historia 020b: La terraformación montada en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada (espera a 020a y a terraformación 022a y 022b)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-020b
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobado), reglas 4, 7 y 16
**Requisitos**: TR-terra-002, TR-terra-009, TR-terra-010
**ADR**: ADR-0029 (aprobado), D1, D3, D4 y D7; ADR-0002, ADR-0003, ADR-0012 (aprobados)
**Resumen del ADR**: la raíz registra comandos, códecs, procesos y estados de cada sistema; falla al montar si falta un códec o un estado del hash no se puede guardar.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: los comandos, códecs y handlers de terraformación existen; `ValidationModeExecutor` y `UnderwaterProcess` son los dos procesos. Nada de ello se construye en `src/Simulation/Session/`. Comandos, códecs y emisores se montan en `SessionCommands.cs`; handlers y estados, en `SessionStates.cs`. `TerraformingParameters` ya sale de `BaseGameContent.Load`.

## Criterios de aceptación
- [ ] CA-MON020b-1: `GameSession.Build` registra con su handler y su códec los comandos de encargos, tramos, cancelación, reservas y tierra comprometida, demolición de muros y acopios; quitar un códec hace fallar `Build` nombrando el comando. **La extracción de celda no entra** (necesita `IExtractionDelivery` y un camino no la usa): se registra con minería.
- [ ] CA-MON020b-2: la etapa de la fase 1 (`terraforming.validation_executor`) y el proceso de Bajo agua de la fase 2 (después del agua) están en la lista dorada con su fase y sus aristas. Un tramo terminado en el paso k cambia la altura en la fase 1 del paso k + 1, y el cambio entra en las versiones por trozo de ese mismo paso (antes de `terrain.changes`).
- [ ] CA-MON020b-3: un `terraforming.confirm` con un desmonte, en un mundo montado por la raíz y sin acopios previos, termina `Finished`, con la superficie en su cota y lo excavado en un acopio automático (adaptadores de 020a, sin dobles).
- [ ] CA-MON020b-4: encargos, tramos, muros (022a), acopios y volumen vivo de los afloramientos (022b) entran en el hash y en el guardado; con un encargo a medias, guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON020b-5: la raíz pasa a terraformación los afloramientos y el mapa estático del agua de la 013a; en un mundo creado y en uno cargado son los mismos, sin guardar la referencia de roca.
- [ ] CA-MON020b-6: `SessionTerraforming` recibe el `IRoadFootprintReader` de `GameSession` por una referencia diferida, que aquí vale `AbsentRoadFootprints`; un test la sustituye por un lector de prueba sin tocar `SessionTerraforming`, que es lo que hará 019a.

## Hash montado
**Lo cambia a propósito** (entran secciones y procesos nuevos): dos ejecuciones con el mismo hash nuevo y **renovar la línea base con OK del usuario** (017, D18).

## Notas de implementación
- **Aviso de terraformación 022b (2026-12-17):** hay que construir `LiveOutcrops` con la generación de la partida antes de importar; si se construye vacío o con otra, una partida con afloramientos no carga. La sección de afloramientos lista todos los de la generación y se rechaza si falta, sobra o cambia de orden alguno (decisión propia de la 022b por confirmar en su cierre).
- **Aviso de montaje 020a (2026-12-17):** `PublishedStockpileWater` lee la lámina publicada, que solo se pide al cerrar el día; montado tal cual, `terraforming.underwater` vería una inundación hasta un día tarde: esta historia decide cada cuánto pedirla (`[PREGUNTA]`). Medir con SimCli `GridNearestFreeCell`, que recorre toda la rejilla por cada acopio automático nuevo. `AbsentSystems` gana `logistics`, `roads` y `soil`: la línea base pide renovarse (OK del usuario).
- **Aviso de terraformación 022a (2026-12-17):** hay que construir `new WorkOrders(WorkOrderSaveContent)`; con `new WorkOrders()` el primer guardado lanza `InvalidOperationException`. Además, `WriteState` hashea enteros de carga: si un mod añade un recurso y desplaza los números, una partida válida se rechazaría al cargar como dañada. Arreglarlo cambia el hash, así que va como historia aparte con OK del usuario por el soak; hay que decidirlo antes de montar la sección (o aquí, o en terraformación 023).
- La raíz solo conecta: si falta un códec, un `Register` o una declaración de proceso en terraformación, se para y se consulta, no se escribe aquí.
- `[PREGUNTA: aplicada la recomendada — el material con el que ValidationModeExecutor rellena es el primer sustrato de la tabla que no es roca, sin suelo, tomado del contenido; la alternativa es una clave nueva en data/world/terraforming/]`.
- Si hace falta tocar `SessionProcesses.cs` además de los cuatro listados, cabe (5.º archivo). Con más, se para y se consulta.

## Fuera de alcance
- Adaptadores (020a). Montar caminos (019a). Extracción de celda. Herramienta de terreno, vista previa y render. Plantas y montones en la huella (024, bloqueada).

## Archivos (4 de producción)
- src/Simulation/Session/SessionTerraforming.cs (nuevo)
- src/Simulation/Session/SessionCommands.cs
- src/Simulation/Session/SessionStates.cs
- src/Simulation/Session/GameSession.cs
- tests/Simulation.Tests/Session/SessionTerraformingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [020a](historia-020a-adaptadores-de-terraformacion.md), [terraformación 022a](../terraformacion/historia-022a-guardado-de-encargos-tramos-y-muros.md) y [terraformación 022b](../terraformacion/historia-022b-guardado-de-acopios-y-afloramientos.md). Hechas: 004, 010a y 018.
- **Aviso (2026-12-17):** depende también de [terraformación 040](../terraformacion/historia-040-hash-de-encargos-con-ids-estables.md) (hash por ID de texto), que va antes de montar la sección para no renovar la línea base dos veces.
- Desbloquea: [019a](historia-019a-red-y-comandos-de-caminos-en-la-raiz.md), [terraformación 023](../terraformacion/historia-023-determinismo-y-soak.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
