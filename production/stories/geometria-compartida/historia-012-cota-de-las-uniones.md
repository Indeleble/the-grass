# Historia 012: Cota de la plataforma y rampas de las ramas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-geometria
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 1 (U1)
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, CA-42 y matriz de uniones (ladera); criterios de ADR-0016 (validación 2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4 «Cota»
**Resumen del ADR**: la plataforma es un plano inclinado, horizontal de lado y en rampa en el sentido de la ladera, definido por tres enteros; la rasante llega en `union_rampa_m`; `double` y redondeo a 0,1 mm.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: alturas `int32` en 0,1 mm; `GeoRound`.
- Prohibido: trascendentes.
- Límite: —

## Criterios de aceptación
- [ ] CA-GEO012-1: GIVEN una ladera THEN la plataforma es horizontal de lado y en rampa en el sentido de la ladera; en llano, horizontal.
- [ ] CA-GEO012-2: los vértices compartidos tienen una sola altura; cada rama llega a la plataforma en `union_rampa_m` sin salto.
- [ ] CA-42 (parte de dominio): GIVEN una unión con un camino existente THEN manda su cota y se informa `manda_camino_existente`.
- [ ] CA-GEO012-4: `union_rampa_m` ≤ 0 lanza `ArgumentOutOfRangeException`.
- [ ] Determinismo: alturas iguales en dos construcciones.
- [ ] Rendimiento: sin presupuesto propio.

## Notas de implementación
- Las alturas del terreno llegan como entrada: no se lee la rejilla.

## Fuera de alcance
- Rasante y cortes: caminos y terraformación.

## Archivos
- src/Simulation/Geometry/JunctionElevation.cs
- src/Simulation/Geometry/JunctionBuilder.cs
- tests/Simulation.Tests/Geometria/JunctionElevationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas, `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~JunctionElevationTests"` (2026-12-10):
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Geometry.JunctionElevation.Of(...) JunctionElevation.cs
Con error! - Con error: 76, Superado: 0, Omitido: 0, Total: 76
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-010-union-de-un-nodo.md
- Desbloquea: evaluador de caminos

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
