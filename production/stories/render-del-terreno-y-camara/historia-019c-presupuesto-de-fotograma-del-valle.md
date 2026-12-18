# Historia 019c: Presupuesto de fotograma del valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Implementada (sesión sesion/r279-render-019c, 2026-12-18; pendiente de CA-H019c-6, revisión del usuario). Antes: Lista (019b-3 Implementada e integrada el 2026-12-18; medir también el doble cálculo de `Projection` por fotograma que anotó su revisión). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: criterios comprobables, enlaces aprobados, 5 archivos de producción recontados (`ValleyView.cs` ya existe por la 019a; `ValleyFrameProbe.cs` nuevo). Permisos: P-S concedido (D128); P-V (`data/game/terrain_view/`) ya en uso por la 015b Hecha, sin concesión explícita nueva en D127–D130 `[PREGUNTA: aplicada la recomendada: P-V vigente]`. Sin hash montado (datos de presentación fuera del hash; sin soak). Pide medición y captura/informe de rendimiento revisado por el usuario (CA-H019c-6)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-019c-presupuesto-de-fotograma-del-valle
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
Parte 3 de 3 de la [019](historia-019-escena-del-valle.md): con el valle y la cámara en pantalla, se mide si el terreno cabe en el fotograma y los topes quedan escritos en datos.

**Condición previa**: permiso P-S para `src/Game/Valley/`, **concedido por el usuario el 2026-12-17 (D128)**; es el mismo de la 019a.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Pruebas**: criterio de validación 2 de ADR-0017
**Requisitos**: TR-render-001, TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D3 y D11; ADR-0007 (estado: aprobado), punto 11; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: subidas con tope por fotograma; topes de presentación en datos, fuera del hash.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game y Content (y `data/`)
**APIs de Godot**: `Time`, `DisplayServer` (sincronía vertical)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema e IDs en inglés; la unidad en el nombre del valor.
- Prohibido: parámetros de presentación en el código; reservar memoria por fotograma.
- Límite: 60 fps en el equipo de referencia; subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] CA-H019c-1 (TerrainViewDataTests: BaseData_TerrainView_HasTheFrameBudget, Load_FrameBudgetThatIs*): `data/game/terrain_view/` gana `frame_rate_median_min_hz` = 60 y `frame_time_p99_max_ms` = 25; un valor ≤ 0 o ausente hace fallar la carga nombrándolo, y no cambia el hash de `data/`. Test con los datos reales, antes que la implementación. `[PREGUNTA: aplicada la recomendada: mediana ≥ 60 fps (manifiesto) y p99 del fotograma entero ≤ 25 ms, es decir ningún percentil 99 por debajo de 40 fps; el p99 no está fijado en ningún documento aprobado]`
- [x] CA-H019c-2 (sonda ValleyFrameProbe, ejecutada tres veces): una sonda que solo se activa con un argumento de línea de órdenes mide el fotograma entero durante un recorrido fijo y repetible de la cámara (punto de inicio → `distancia_max_m` → ras de suelo, 600 fotogramas tras el calentamiento) e imprime p50, p99 y fps de mediana frente a los dos topes. Sin el argumento, no existe.
- [x] CA-H019c-3 (594 Hz de mediana; informe): **fps**. Valle generado, 1080p, sin sincronía vertical, partida en pausa, sin agua dibujada, máquina en reposo, tres pasadas: la mediana es ≥ `frame_rate_median_min_hz`.
- [x] CA-H019c-4 (p99 3,0 ms; informe): **p99**. En las mismas pasadas, la mediana de los tres p99 del fotograma entero es ≤ `frame_time_p99_max_ms`.
- [x] CA-H019c-5 (medido: NO cumple los 2 ms, p50 ≈ 8 ms; historia de arreglo por abrir; informe): con una obra grande de prueba que ensucia miles de trozos de una misma región, se anotan p50 y p99 de `TerrainUploader.UploadFrame` en la escena del valle frente a los 2 ms (punto B de la revisión r207 de la 017: ordenación por fotograma de los trozos sucios). Si los supera, se abre historia de arreglo; no se arregla aquí.
- [ ] CA-H019c-6 (informe escrito; pendiente de la revisión del usuario): informe con equipo, compilación y cifras de cada pasada en `production/informes/rendimiento/`, revisado por el usuario.

## Notas de implementación
- Los campos nuevos son obligatorios en el esquema: la regla de `data/` pide migración en un cambio de esquema, y se anota en el informe de la historia.
- Si la 022 o la 023a han ampliado antes `terrain_view`, se parte de su versión de esquema.

## Fuera de alcance
- Escalera de degradación (ADR-0019), presupuesto en la GPU mínima, GPU del faldón (020), agua (026). Optimizar lo que no cumpla.

## Archivos
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs
- src/Game/Valley/ValleyFrameProbe.cs (nuevo)
- src/Game/Valley/ValleyView.cs (de 019a)

5 archivos de producción. Test, que no cuenta: `tests/Simulation.Tests/Content/TerrainViewDataTests.cs`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación para CA-H019c-1; medición en `production/informes/rendimiento/`.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainViewDataTests"` (con firmas: `TerrainView` gana `FrameRateMedianMinHz` y `FrameTimeP99MaxMs`, aún sin leer) — 12 fallan, 3 pasan.
- `BaseData_TerrainView_HasTheFrameBudget` (CA-H019c-1): `Assert.Equal() Failure — Expected: 60, Actual: 0`.
- `Load_FrameBudgetThatIsNotPositive_IsRejectedNamingIt` y `Load_FrameBudgetThatIsMissing_IsRejectedNamingIt`: el esquema aún no conoce los campos (`key not allowed (All values fail against the false schema)`), así que no hay error que nombre el valor ≤ 0 o ausente.
- Los demás fallos (`Load_CapThatIsNotPositive…`, `Assert.Single() Failure: The collection contained 3 items`) son efecto de que el escritor de los tests ya emite los campos nuevos.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"` — Simulation.Tests 8562 pasan, Presentation.Tests 1615 pasan, 0 fallan; lentas `Category=Slow&FullyQualifiedName~Content` — 371 pasan; `TerrainViewDataTests` 15 pasan; build sin warnings, `dotnet format --verify-no-changes` OK, `tools/comprobar-premisas.ps1` sin hallazgos. Medición: `production/informes/rendimiento/rendimiento-valle-019c-2026-12-18.md`.

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md) (y por ella, de la 027 y de la remedición del p99 de la 017, que es criterio previo de la 019a y no se hace aquí).
- Comparte `terrain_view.jsonc`, su esquema y `TerrainViewBinding.cs` con 022 y 023a, y `ValleyView.cs` con 020, 023b, 023c, 026 y 028b-2: en serie.
- Desbloquea: Ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Decisiones propias
- Campos nuevos obligatorios en el esquema sin subir `schema_version` ni migración, como 022 y 032–035 (`terrain_view.schema.json`). `[PREGUNTA: aplicada la recomendada]`
- La sonda no es un nodo: la dirige `ValleyView._Process` (una sola vez por fotograma, tras el terreno construido) y se crea solo con `--valley-probe` (`ValleyFrameProbe.cs`).
- Frame time con `Stopwatch` y no con el `delta` del motor (suavizado a la tasa de refresco). El recorrido se mueve con eventos de rueda por `Input.ParseInputEvent`, sin tocar `CameraNode` (6.º archivo).
- Medición en ensamblados optimizados dentro de la carpeta `Debug` del binario del editor (equivalente a Release sin exportar); queda dicho en el informe.
- CA-H019c-5 usa una `TerrainUploadPump` propia de la sonda con el mismo foco y el `Terrain3DView` real; duplica el cálculo del `UploadLayout` de `TerrainUploader` (privado).

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ValleyFrameProbe.cs`, `ValleyView.cs`, `TerrainViewBinding.cs`
1. `ValleyView.ProbeSetupOf` rehace el `UploadLayout` que `TerrainUploader.UploadLayoutOf` calcula en privado — Consecuencia: si cambia el cálculo del layout, la sonda de CA-H019c-5 mediría otra cosa sin avisar — Propuesta: deuda (disparador: la historia de arreglo de `UploadFrame`, que tocará `TerrainUploader`; ahí exponerlo).
2. CA-H019c-5 no separa ordenación de subida dentro de `UploadFrame` (primer fotograma ≈ 100 ms, resto ≈ 8 ms; 2 ms de tope) — Consecuencia: la historia de arreglo no sabe dónde atacar sin otra medida — Propuesta: abrir historia de arreglo que mida esa separación primero.
3. El hilo principal asigna 183–240 B por fotograma moviendo la cámara — Consecuencia: contra la regla de no reservar memoria por fotograma, aunque pequeño — Propuesta: medir con la sonda tras localizar el origen (no es `Terrain3DView`; sospecha de `CameraNode`/`Projection`).
