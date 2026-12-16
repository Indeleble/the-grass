# Historia 022: Regla de la esquina en el recorrido de acequias

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica (refactor si se confirma la recomendada)
> **Estimación**: S
> **Rama**: sesion/r56-geometria
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/agua/obras-hidraulicas` (aprobada), acequias de trazado libre
**Requisitos**: TR-trazado-009
**ADR**: ADR-0016 (aprobado), D5 («cuando el segmento pasa por una esquina, se entra por la celda cuyo centro queda más cerca **del segmento** y, en empate, por la de menor índice»); ADR-0020 (aprobado), D2 y paso 3 del recorrido
**Resumen del ADR**: la regla se mide contra el segmento.
**Versión del ADR**: ADR-0016 2026-12-02 · ADR-0020 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: hallazgo 5 (baja) de la [revisión de código del 2026-12-12](../../informes/revisiones/codigo-hidrologia-001-geometria-caminos-2026-12-12.md)
**Comprobado en el código (2026-12-12)**: `ChannelWalker.NearerCentre` (`ChannelWalker.cs:99-108`) compara la distancia de los dos centros al segmento y, en empate, el menor índice. Un segmento que pasa exactamente por una esquina deja los dos centros candidatos simétricos respecto de ella, así que la distancia siempre empata y decide siempre el menor índice; los tests de «centro más cercano» pasan aunque la comparación no exista.

## Criterios de aceptación
- [x] CA-GEO022-1: test que fija el resultado en esquinas exactas con varias pendientes (incluidas 1:1, 1:2 y 3:7, en los cuatro cuadrantes): siempre la celda de menor índice. Debe pasar antes y después del cambio.
- [x] CA-GEO022-2: la comparación de distancias que nunca decide se retira; el comportamiento no cambia (todos los tests de `ChannelFacesTests` en verde, hash de las caras igual).
- [x] CA-GEO022-3: el comentario del método explica por qué basta el índice (simetría respecto de la esquina) y cita ADR-0016 D5.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: ADR-0016 D5 mide contra el segmento, así que no es un defecto; se simplifica el código y se propone a la principal una nota posterior en ADR-0016 D5 (admin) que diga que, medida contra el segmento, la regla se reduce al menor índice. Si el usuario quería medir contra el arco o el vértice anterior, esta historia se reescribe]`.
- Es un refactor: commit del test de caracterización primero y luego el cambio.

## Fuera de alcance
- El comando de obras hidráulicas.

## Archivos
- src/Simulation/Geometry/ChannelWalker.cs
- tests/Simulation.Tests/Geometry/ChannelFacesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica / refactor · **Exigido**: test de caracterización antes del cambio y en verde después.
**Fallo inicial** (lo rellena /dev-story): N/A en refactor (el test pasa antes); se muestra el verde antes y después.
Verde antes del cambio (`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ChannelFacesTests`): 22 pasan, 0 fallan. El valor del hash de `KeepTheirFaces` se tomó de la primera ejecución con el código sin cambiar.
**Verde final** (lo rellena /dev-story):
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes`: sin cambios.
- `ChannelFacesTests` tras el cambio: 22 pasan, 0 fallan (mismo hash).
- `dotnet test TheGrass.sln`: Presentation 1119/1119; Simulation 7085 pasan, 1 omitido y 1 falla (`KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget`, presupuesto de tiempo; el hook lanzó otra ejecución a la vez). Repetida sola su clase, pasa.
- CA-GEO022-1: `ResolveChannel_ThroughACornerAtAnySlope_GoesByTheCellOfLowerIndex`; CA-GEO022-2: `ResolveChannel_StrokesBetweenLatticePoints_KeepTheirFaces` y el resto de `ChannelFacesTests`; CA-GEO022-3: comentario de `ChannelWalker.CornerCell`.

## Desviaciones
- Geometría 014 (dependencia) está `Implementada`, no `Hecha`. No se ejecutó `/story-readiness`.
- Sin `/soak-test` (sin línea base hasta montaje 017).
- Manifiesto actualizado de 2026-12-08b a 2026-12-12b; las reglas nuevas no afectan a la historia.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: `ChannelWalker.cs`, `ChannelFacesTests.cs`
Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: geometria-compartida 014 (Implementada; conviene cerrarla antes con /story-done).
- Desbloquea: —
- En paralelo con: 018, 019, 020, 021, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
