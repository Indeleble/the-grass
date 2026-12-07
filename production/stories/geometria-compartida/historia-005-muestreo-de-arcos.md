# Historia 005: Muestreo de arcos por mitades sucesivas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-geometria-005
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0016 (validación 3: vectores dorados)
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D3
**Resumen del ADR**: 2ⁿ cuerdas iguales hasta que la flecha de cada una sea ≤ 10 mm (técnico), n decidido en enteros, vértices en milímetros; el perfil longitudinal se toma sobre esa polilínea por longitud acumulada.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo `Sqrt`; `GeoRound`.
- Prohibido: trascendentes; el muestreo como estado.
- Límite: flecha de cuerda ≤ 10 mm (constante técnica con comentario).

## Criterios de aceptación
- [x] CA-GEO005-1: GIVEN una recta THEN son sus dos extremos. (`ALine_IsItsTwoEnds`)
- [x] CA-GEO005-2: GIVEN arcos de radios 10 m a 500 m THEN número de cuerdas potencia de 2, flecha ≤ 10 mm y los extremos exactos. (`AnArc_HasTheFewestPowerOfTwoChordsWithinTolerance`, `TheChordCount_ChangesAtTheTolerance`)
- [x] CA-GEO005-3: invertir el arco (extremos y signo) da los mismos vértices en orden inverso. (`TheReversedArc_GivesTheSameVerticesBackwards`)
- [x] CA-GEO005-4: puntos a paso de longitud acumulada sobre la polilínea; paso ≤ 0 lanza `ArgumentOutOfRangeException`. (`PointsAtSpacing_*`, `ASpacingNotPositive_Throws`)
- [x] Determinismo: vectores dorados de varios arcos. (`GoldenVector_*`, calculados aparte con trigonometría)
- [x] Rendimiento: escribe en un búfer del llamante. (`Sampling_DoesNotAllocate`)

## Notas de implementación
- `ArcSampling` de ADR-0016 «Interfaces». El paso (`separacion_nodos_min_m` / 4) llega del llamante.

## Fuera de alcance
- Rasante sobre el terreno: caminos y terraformación.

## Archivos
- src/Simulation/Geometry/ArcSampling.cs
- tests/Simulation.Tests/Geometry/ArcSamplingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas, `dotnet test TheGrass.sln --filter "FullyQualifiedName~ArcSamplingTests"`:
```
TheChordCount_ChangesAtTheTolerance(sagittaMm: 40, chords: 4): System.NotImplementedException
PointsAtSpacing_AreRoundedFromTheExactPosition: System.NotImplementedException
ABufferTooSmallForTheVertices_Throws: Actual typeof(System.NotImplementedException)
Con error: 38, Superado: 0, Total: 38
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Simulation 3084 y Presentation 442 pasan, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK.
Segundo ciclo (hallado en la revisión): `PointsAtSpacing_DoNotRepeatAnEndThatIsRepeatedInThePolyline` falló con el final emitido dos veces (test `5a8a95eb`) y pasa con el arreglo.

## Desviaciones
- Se implementó con la historia 003 (trazos) sin hacer. El muestreo no usa sus tipos: solo necesita inicio, fin y flecha (`Mm2` e `int`), que es la forma del arco que fija ADR-0016 D3. Decidido (2026-12-07).
- /soak-test aplazado: no existe SimCli. Decidido (2026-12-07).
- La ruta de tests de la historia (`Geometria/`) se corrige a `Geometry/`.

## Decisiones propias
- Decidido (2026-12-07): la flecha positiva va a la izquierda, con este +X y sur +Z (ADR-0008 D4): yendo hacia el este, el arco se abomba hacia −Z. La 003 y la 004 deben usar lo mismo.
- Decidido (2026-12-07): los puntos a paso incluyen el primer vértice y el último (el último tramo puede ser más corto); un paso que redondea sobre el final no lo repite.
- Decidido (2026-12-07): la flecha ≤ 10 mm se mide sobre el arco exacto; el redondeo de los vértices puede añadir hasta 0,71 mm.
- Decidido (2026-12-07): una flecha mayor que media cuerda lanza `ArgumentOutOfRangeException`; búfer pequeño o menos de dos vértices, `ArgumentException`.
- API: `ChordCount`, `WriteVertices`, `CountPointsAtSpacing` y `WritePointsAtSpacing` (las dos de recuento sirven para dimensionar el búfer).
- El número de cuerdas se decide con versenos en coma fija de 60 bits (`Int128`), sin raíces.
- Los vértices se calculan siempre desde el extremo menor en (x, z), para que CA-GEO005-3 sea exacto.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ArcSampling.cs`, `ArcSamplingTests.cs`
1. La regla «|flecha| ≤ media cuerda» vive en `ArcSampling.ChordCount` y la 003 (CA-GEO003-2) la necesitará — Consecuencia: dos copias de la regla que pueden divergir — Propuesta: deuda (disparador: historia 003, un solo predicado)
2. `WalkAtSpacing` pasa de las ~30 líneas y usa el búfer vacío como modo «solo contar» — Consecuencia: ninguna hoy; cuesta algo más leerlo — Propuesta: descartar
3. `WritePointsAtSpacing` recorre la polilínea dos veces (contar y escribir) — Consecuencia: doble coste en el perfil de caminos, sin medir — Propuesta: deuda (disparador: medida del fantasma, ≤ 2 ms)

Decidido (2026-12-07): 1 → TD-151; 3 → TD-152; 2 → descartada.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md
- Desbloquea: historias 008, 009, 010

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: soak aplazado (no existe SimCli); implementada con la 003 sin hacer · **Evidencias**: `tests/Simulation.Tests/Geometry/ArcSamplingTests.cs`; tras traer `main`, build sin warnings, 3084 tests de Simulation y 442 de Presentation en verde y formato sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las de «Decisiones propias» (sentido de la flecha, puntos a paso, medida de los 10 mm y excepciones) · se quedan, 2026-12-07
