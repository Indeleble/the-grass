# Historia 030: Correcciones de la gemela y decisiones D8 a D10

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r15-fix-agua
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Origen**: `production/informes/revisiones/codigo-hidrologia-002-004-2026-12-12.md` (hallazgos 1 a 4) y `production/informes/decisiones-2026-12-12.md` (D8, D9, D10).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 1 y 6
**Pruebas**: `pruebas.md` (en borrador), CA-01b, CA-08b
**Requisitos**: TR-agua-003, TR-agua-008
**ADR**: ADR-0001 — Método del agua (aprobado), D16; ADR-0004 — Números deterministas (aprobado), D10
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] Ninguna conversión de `double` a entero en `SurfaceFlux` sin función que compruebe el rango (ADR-0004 D10). — por revisión; sin test (ver Desviaciones)
- [x] CA-08b: con dos labios iguales y terreno simétrico, desborde por los dos en espejo exacto; un mapa traspuesto da el resultado traspuesto. — `BasinWithTwoEqualLips_SpillsAsAnExactMirror`, `TransposedMap_GivesTheTransposedWater`
- [x] El test de guardar y cargar compara también el resto de cada cara. — `AssertSameState`
- [x] CA-01b: en llano la lámina queda horizontal con la tolerancia medida a largo plazo, escrita en `pruebas.md`. — `UnevenSheetOnFlatGround_EndsLevel` (± 3 mm; ver Desviaciones)
- [x] `agua-nucleo` §2 recoge el resto por cara como estado guardado y en el hash; las historias 015, 016 y 029 lo anotan. — documentos

## Fuera de alcance
- El hash (historia 015), la sección de guardado (016) y el búfer de GPU (029).
- La estabilidad del núcleo y del planificador.

## Archivos
- src/Simulation/Water/SurfaceFlux.cs
- tests/Simulation.Tests/Water/CpuWaterSolverFlowTests.cs
- docs/10-sistemas/agua/hidrologia/pruebas.md
- docs/20-arquitectura/agua-nucleo.md

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en verde.
**Fallo inicial**: ninguno. No cambia el comportamiento: los tests nuevos pasan sobre el código anterior (19 de 19) y el cambio de `SurfaceFlux` es un refactor, porque el tope del donante impide que la conversión se salga de rango.
**Verde final**: `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln`: 7720 pasan (6601 de Simulation y 1119 de Presentation), 1 omitido, 0 fallan.

**Medida de CA-01b** (desviación máxima de una celda respecto al nivel medio, desde el paso 120; 1 unidad = 0,025 mm):

| Lámina en llano | Pasos | Máximo |
|---|---|---|
| 8 × 8, 0,2–0,5 m (la del test) | 100.000 | 107 unidades (2,7 mm) |
| 8 × 8, 0,02–0,08 m | 50.000 | 73 (1,8 mm) |
| 8 × 8, 1,0–1,6 m | 50.000 | 106 (2,6 mm) |
| 16 × 16, 0,2–0,5 m | 15.000 | 82 (2,1 mm) |
| 32 × 32, 0,2–0,5 m | 3.000 | inestable (ver Revisión de código) |

**Desviaciones**:
- La onda supera los ± 2 mm de D8. Se fija ± 3 mm en `pruebas.md` y en el test. [PREGUNTA: aplicada la medida con margen]
- Sin test que vigile ADR-0004 D10: el escáner de arquitectura no sigue los tipos de la pila y no distingue un `conv.i4` sobre `double`.
- Sin /soak-test: SimCli todavía no usa el agua.

## Dependencias
- Depende de: historia-004-gemela-nucleo-de-superficie.md
- Desbloquea: historia 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS (de lo que cambia esta historia) · Archivos: `SurfaceFlux.cs`, `CpuWaterSolverFlowTests.cs` · Revisión de la propia sesión, no independiente.
1. **Fuera del alcance, sin arreglar; defecto anterior (historias 003 y 004):** en llano, con 32 × 32 celdas o más y los subpasos del planificador (83), la lámina se desestabiliza: partiendo de 0,2–0,5 m, hay celdas que bajan a 0,05 mm y suben a 0,7 m, todavía en el paso 500. Con 64 × 64 también; con 8 × 8 y 16 × 16, no. Con 200 o 600 subpasos fijos es estable, y con 100 mucho más suave. El escenario es abrupto (hasta 0,25 m entre celdas vecinas) y el test usa el resumen del paso anterior, no el de hace 8. — Consecuencia: el agua oscila sin sentido físico en mapas grandes; el balance se conserva — Propuesta: historia de corrección antes de la 005, con revisión en Opus. [PREGUNTA: el usuario decide]
2. Ningún test vigila ADR-0004 D10 en las conversiones de `double` a entero — Consecuencia: otra conversión directa pasaría sin aviso — Propuesta: deuda (disparador: nueva conversión en `Simulation` detectada en revisión).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
