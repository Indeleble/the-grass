# Historia 031: Subida del terreno con miles de trozos sucios

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-031-subida-con-miles-de-trozos-sucios
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
La medida de la [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) (`production/informes/rendimiento/rendimiento-valle-019c-2026-12-18.md`) con una región de 4096 trozos sucios da `TerrainUploader.UploadFrame` p50 ≈ 8 ms y ≈ 100 ms el primer fotograma, frente al límite de 2 ms (p99). Es el punto B de la revisión r207 de la 017. La hipótesis, aún por confirmar con la medida: `UploadScheduler.SortByRank` ordena por inserción (O(n²)) todos los trozos sucios de la región cada fotograma aunque solo se suban 32. Una obra grande (miles de trozos de una misma región) es el caso real de terraformar y de los caminos.

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: criterio de validación 2 de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3
**Resumen del ADR**: cada fotograma se suben como mucho 2 regiones y 32 trozos, con ≤ 2 ms de CPU en p99.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation (`src/Presentation/View/UploadScheduler.cs`, sin Godot)
**APIs de Godot**: ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma; el mismo orden de subida que hoy (determinista, por rango y luego por índice); los dos topes.
- Prohibido: reglas en `Game`; rebajar el límite de 2 ms.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] CA-H031-1: en `Presentation.Tests`, un test mide el planificador solo (sin Godot) con una región de 4096 trozos sucios y los topes reales; escrito antes del arreglo, anota su tiempo y asignaciones y falla si el fotograma cuesta más de lo fijado en el criterio 3. `[PREGUNTA: aplicada la recomendada: cota de pasos y no de milisegundos, para que no dependa de la máquina]`
- [ ] CA-H031-2: el orden y el contenido de lo que se sube son idénticos a los de hoy (mismos trozos, mismo orden) en los tests existentes del planificador y en uno nuevo con 4096 sucios.
- [ ] CA-H031-3: 0 B por fotograma en régimen estable, y el trabajo del planificador por fotograma es proporcional a los trozos que se suben más una pasada por los sucios (no cuadrático). `[PREGUNTA: aplicada la recomendada: selección de los 32 de menor rango sin ordenar todo, o conservar el orden parcial entre fotogramas; elige la menor]`
- [ ] CA-H031-4: remedida en el valle con la sonda `--valley-probe` de la 019c y una región de 4096 sucios: p50 y p99 de `UploadFrame` ≤ 2 ms y primer fotograma anotado; informe en `production/informes/rendimiento/`. Si no cumple, el límite no se toca: se informa con la cifra y una propuesta.

## Notas de implementación
- Medir primero cuánto del tiempo es la ordenación y cuánto la subida a Terrain3D; si es la subida, parar y decirlo.
- Aprovechar para exponer `UploadLayout` desde `TerrainUploader` y quitar la copia de la sonda (sugerencia 1 de la revisión de la 019c) solo si no pasa de 2 archivos de producción en total.

## Fuera de alcance
- Asignación por fotograma de `CameraNode`/`Projection` (historia aparte si la 019c lo confirma), agua, GPU mínima.

## Archivos
- src/Presentation/View/UploadScheduler.cs
- (opcional) src/Game/Terrain/TerrainUploader.cs y src/Game/Valley/ValleyFrameProbe.cs solo para la sugerencia de `UploadLayout`

1 archivo de producción (hasta 3 con la sugerencia). Test, que no cuenta: `tests/Presentation.Tests/View/UploadSchedulerTests.cs`.
**Hash**: no toca simulación; sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y medición en `production/informes/rendimiento/`.
**Fallo inicial**: commit `8ad4db14`. `NextBatch_ARegionOf4096DirtyChunks_RanksEachChunkAFewTimesAtMost` falla con la aserción «2038131 rank evaluations for 4096 dirty chunks» (cota 2 × 4096); la firma `RankEvaluations` ya compilaba. Los otros 23 tests, en verde.
**Verde final**: commit `c340c938`. `UploadSchedulerTests` 24/24; `dotnet test TheGrass.sln --filter "Category!=Slow"` en verde (8562 en Simulation.Tests y el resto); `tools/comprobar-premisas.ps1` sin hallazgos. Medida en `production/informes/rendimiento/rendimiento-subida-031-2026-12-18.md`: ordenación confirmada como causa; en el valle (con carga) p50 0,7–0,8 ms, p99 2,9–3,6 ms, primer fotograma 3,8–4,0 ms (antes 8,7 / 99 / 101).

**Remedida en reposo (CA-H031-4, sigue abierto)**: `production/informes/rendimiento/rendimiento-subida-031-reposo-2026-12-18.md`. Tres pasadas sin carga: p50 1,14–1,30 ms (cumple), p99 3,67–4,60 ms y primer fotograma 4,2–5,8 ms (no cumplen 2 ms). Propuestas en el informe (repartir el recorrido de los sucios entre fotogramas, recomendada, o aceptar un primer fotograma como único pico); decide el usuario. Límite sin tocar.

## Revisión de código
Una pasada (sesión sin ventana, tras el filtro sin modelo). Veredicto: **aprobado**.
- `UploadScheduler` sigue sin Godot ni datos de diseño; orden determinista por (visible, distancia, índice), con el índice como desempate total, así que el top-k es idéntico a los primeros k de la ordenación completa.
- Sin reservas por fotograma: `_keptRanks` se crea en el constructor; test de 0 B con la región llena.
- Menor: `RankEvaluations` es un contador público solo de diagnóstico (coste insignificante); se podría pasar a `internal` con `InternalsVisibleTo`. Menor: `NextBatch` aún recorre las celdas de la región tres veces por región escogida (`BestRegion`, `TryRankOf`, selección); es lineal y queda para la remedida en reposo.
- No se hizo la sugerencia de `UploadLayout` (fuera del mínimo).

## Desviaciones
- **CA-H031-4 se cierra con la historia [037](historia-037-subida-repartida-entre-fotogramas.md)** (decisión del usuario, 2026-12-18: «repartir el recorrido de los trozos sucios entre fotogramas, conservando el orden»). En concreto lo cierra la [037-1](historia-037-1-planificador-sin-recorrer-todos-los-sucios.md) con su CA-H037-1-6 (sonda `--valley-probe-relief-only`, máquina libre, p99 ≤ 2 ms con el primer fotograma). Al pasar, la 037-1 marca aquí CA-H031-4. Esta ficha sigue `Implementada` hasta entonces; el límite de 2 ms no cambia.

## Dependencias
- Depende de: [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) (su medida), [017](historia-017-subida-por-fotograma.md)
- Desbloquea: nada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
