# Historia 005: Muestreo de arcos por mitades sucesivas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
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
- [ ] CA-GEO005-1: GIVEN una recta THEN son sus dos extremos.
- [ ] CA-GEO005-2: GIVEN arcos de radios 10 m a 500 m THEN número de cuerdas potencia de 2, flecha ≤ 10 mm y los extremos exactos.
- [ ] CA-GEO005-3: invertir el arco (extremos y signo) da los mismos vértices en orden inverso.
- [ ] CA-GEO005-4: puntos a paso de longitud acumulada sobre la polilínea; paso ≤ 0 lanza `ArgumentOutOfRangeException`.
- [ ] Determinismo: vectores dorados de varios arcos.
- [ ] Rendimiento: escribe en un búfer del llamante.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md
- Desbloquea: historias 008, 009, 010

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
