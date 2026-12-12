# Historia 005: Alturas objetivo con talud y huella sobre la rejilla

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r72-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 8 y F4
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-02a, CA-02b, CA-31, CA-49, CA-51 (geometría)
**Requisitos**: TR-terra-010, TR-terra-011 (orden fijo de las celdas)
**ADR**: ADR-0008 (estado: aprobado), D3; ADR-0016 (estado: aprobado), D9
**Resumen del ADR**: la columna de cada celda da el sustrato y su ángulo; el cálculo es puro y puede correr fuera del hilo principal.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo lectura por `ITerrainReader`.
- Prohibido: cambiar la rejilla desde el cálculo del plano.
- Límite: acotado por `max_batter_width_m`.

## Criterios de aceptación
- [ ] CA-02a, CA-02b: pendiente entre celdas ≤ 25° y ancho 2,14 m y 4,29 m (± una celda).
- [ ] CA-31, CA-49: una superficie nueva de tierra más empinada que su ángulo no es construible; la ladera natural no tocada no cuenta.
- [ ] La huella es el área más los taludes que quedan fuera; el talud que no aterriza se marca por celda.
- [ ] El talud de relleno usa el menor ángulo de tierra; el de corte, el de cada estrato.

## Fuera de alcance
- Validez contra edificios, caminos y otros encargos (007, 014).

## Archivos
- src/Simulation/World/Terraforming/TargetSurface.cs
- src/Simulation/World/Terraforming/Footprint.cs
- tests/Simulation.Tests/World/Terraforming/TargetSurfaceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TargetSurfaceTests"`: todos los tests nuevos fallan con
`System.NotImplementedException : The method or operation is not implemented.` en `TargetSurface.Of`
(p. ej. `Of_ExcavationOfOneMetreInSilt_BatterHoldsTheAngleAndItsWidth`, `Of_PlaneCutInSilt_IsBuildableUpToItsAngleInAnyDirection`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-003-talud-y-muro-analiticos.md, production/stories/terraformacion/historia-004-tramos-y-orden.md y production/stories/rejilla-del-terreno/historia-004-columna-de-estratos.md
- Desbloquea: historias 007, 020 y 021 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
