# Historia 010: Bucle de asentamiento y convergencia

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r67-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 16
**Pruebas**: `pruebas.md` (en borrador), CA-21a, CA-21b, CA-21c, CA-21f
**Requisitos**: TR-agua-010
**ADR**: ADR-0001 — Método del agua (aprobado), D12
**Resumen del ADR**: después del no explícito, unos días del solver; su número, en datos y dentro de los 60 s.
**Versión del ADR**: 2026-11-29
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: días de juego sin escalar.
- Prohibido: depender del reloj real para decidir cuántos días.
- Límite: el máximo de días es un dato.

## Criterios de aceptación
- [ ] CA-21a: termina al cumplirse `dias_estables_asentamiento` días seguidos con variación del volumen < máx(`umbral_asentamiento_frac_dia` × volumen, `umbral_asentamiento_min_m3`).
- [ ] CA-21b y CA-21f: con un doble que no converge termina a `dias_max_asentamiento` días de juego, con factor 1 y 6,0875; un día que no cumple pone el contador a 0.
- [ ] CA-21c: sin agua termina por el mínimo absoluto.
- [ ] Informa de cuántos días corrió y de si convergió.

## Notas de implementación
- El bucle recibe una interfaz «simula un día y dame el volumen»; la implementa la gemela y, en los tests, un doble. Los parámetros llegan en un registro (sus datos, historia 011).
- Los días que de verdad caben en los 60 s se fijan midiendo con ventana (`[PREGUNTA]` de ADR-0009): el tope de datos por defecto es el de la especificación.

## Fuera de alcance
- 009: el arranque no explícito. Nivel de crecida (028).

## Archivos
- src/Simulation/Water/WaterSettlingRun.cs
- src/Simulation/Water/IWaterSettlingDay.cs
- tests/Simulation.Tests/Water/WaterSettlingRunTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test TheGrass.sln --filter "FullyQualifiedName~WaterSettlingRunTests"
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Water.WaterSettlingRun.Run(IWaterSettlingDay day, HydrologySettlementParameters parameters)
Con error! - Con error: 14, Superado: 0, Omitido: 0, Total: 14
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-011-datos-de-hidrologia.md (la implementación real del día usa la historia 008)
- Desbloquea: production/stories/generacion-del-mapa/historia-021-asentamiento-del-agua.md (con la 009); historia 028 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
