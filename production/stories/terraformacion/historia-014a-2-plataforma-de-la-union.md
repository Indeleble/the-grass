# Historia 014a-2: Plataforma de la unión

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-014a-2-plataforma-de-la-union
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 8 (plataforma de una unión)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-96
**Requisitos**: TR-terra-006
**ADR**: ADR-0016 (estado: aprobado); ADR-0003 (estado: aprobado); ADR-0008 (estado: aprobado)
**Resumen del ADR**: el evaluador es puro; caminos entrega los datos de la unión por el puerto de terraformación.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro.
- Prohibido: referenciar tipos de `TheGrass.Simulation.Roads` desde `World/Terraforming`.
- Límite: proporcional a las celdas de la huella.

## Criterios de aceptación
- [x] CA-96: la plataforma de una unión en ladera de 10° es horizontal de lado y baja 10° en el sentido de la ladera; su corte y su relleno frente al terreno son los del criterio.

## Notas de implementación
- Segunda parte de la antigua 014a (decisión D67). El puerto de la 014a-1 recibe además la plataforma de las uniones; la `pendiente_max_grados` del camino llega por el puerto, no se lee de caminos.
- El criterio incluye el caso no construible: plataforma cuya pendiente en el sentido de la ladera supera la máxima del camino.

## Fuera de alcance
- Nodos compartidos (014a-3). Dibujo de la unión (render).

## Archivos
- src/Simulation/World/Terraforming/JunctionPlatform.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/TargetSurface.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/JunctionPlatformTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): el test (commit anterior al de la implementación) no compilaba: faltaban `JunctionPlatform` y el parámetro de plataformas en el puerto.
**Verde final** (lo rellena /dev-story): rápidas en verde (Presentation 1303, Simulation 7444); Terraforming y Architecture completas, 884; `dotnet format --verify-no-changes` limpio.

## Decisiones de implementación
- El plano llega hecho (`Geometry.PlatformPlane`, el mismo que ya calcula caminos): terraformación toma la cota en el centro de cada celda. No hizo falta tocar `TargetSurface.cs`.
- `[PREGUNTA: aplicada la recomendada]` Una plataforma más empinada que su camino se rechaza con el motivo que ya existe (`SlopeTooSteep`), sin un código nuevo.
- `[PREGUNTA: aplicada la recomendada]` Donde la tira y la plataforma comparten celda manda la plataforma; entre dos plataformas, la primera.
- `ajuste_terreno_max_m` lo sigue comprobando caminos (`IsPlatformApart`), no terraformación.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED · Archivos: `JunctionPlatform.cs`, `RoadWorkOrders.cs`, `WorkOrderValidation.cs`, `JunctionPlatformTests.cs`
Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md
- Desbloquea: production/stories/caminos/historia-010-confirmar-y-construir.md
- Conflictos: comparte `RoadWorkOrders.cs` y `WorkOrderValidation.cs` con 014a-3; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
