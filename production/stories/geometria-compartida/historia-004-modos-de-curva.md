# Historia 004: Curva tangente, curva de tres puntos y apertura al radio mínimo

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-004
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 2
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (quiebros «ajustada», I6)
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D3
**Resumen del ADR**: curva tangente = un arco definido por la tangente de salida y el punto final; tres puntos = uno o dos arcos tangentes; un arco más cerrado que el mínimo se sustituye por el del radio mínimo y la parte queda «ajustada».
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: derivados con `+ − × ÷` y `Sqrt` y `GeoRound`.
- Prohibido: trascendentes; Bézier.
- Límite: radio ≥ `radio_curva_min_m`.

## Criterios de aceptación
- [ ] CA-GEO004-1: GIVEN tangente de salida y punto final WHEN modo tangente THEN un arco (o recta si es colineal) tangente en el inicio, dentro de 1 mm.
- [ ] CA-GEO004-2: GIVEN inicio, control y final WHEN modo tres puntos THEN uno o dos arcos con tangencia continua.
- [ ] CA-GEO004-3: GIVEN un arco pedido más cerrado que el mínimo THEN sale el del radio mínimo y la parte queda marcada «ajustada»; la comprobación entera de la historia 003 la admite.
- [ ] CA-GEO004-4: puntos coincidentes o un caso sin solución (final detrás sobre la tangente) devuelven «sin solución» como resultado, no excepción (confirmado por el usuario, 2026-12-05).
- [ ] Determinismo: vectores dorados de ambos modos.
- [ ] Rendimiento: sin asignaciones innecesarias en el fotograma.

## Notas de implementación
- La misma función la usan fantasma y evaluador.
- Sentido de la flecha (decidido, 2026-12-07; historia 005, `ArcSampling`): positiva a la izquierda de la marcha, con este +X y sur +Z; yendo al este, el arco se abomba hacia −Z.

## Fuera de alcance
- Historia 006: trazo libre. Trazado libre de acequias: bloqueado (historia 014).

## Archivos
- src/Simulation/Geometry/CurveModes.cs
- src/Simulation/Geometry/ArcFromTangent.cs
- src/Simulation/Geometry/FittedPart.cs
- tests/Simulation.Tests/Geometry/CurveModesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Geometry.CurveModesTests"` con solo las firmas:
```
Con error! - Con error: 37, Superado: 0, Omitido: 0, Total: 37
37 System.NotImplementedException: Tangent.Along (19), CurveModes.ThreePoints (14), Tangent.AtEndOf (4)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md
- Desbloquea: historia 006

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
