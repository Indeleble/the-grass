# Historia 015: Barro e infiltración del camino

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/caminos-015-barro-e-infiltracion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 8 y 10
**Pruebas**: `pruebas.md` (en borrador), CA-34, CA-43, CA-44, CA-96 (la parte del barro)
**Requisitos**: TR-cam-009
**ADR**: ADR-0014 (aprobado), D3 (cambios diarios)
**Resumen del ADR**: el barro lo aplica `roads.daily` en el cierre.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: días de juego sin escalar.
- Prohibido: leer el solver.
- Límite: proporcional a las celdas de camino.

## Criterios de aceptación
- [ ] CA-34: con 2,01 mm de exceso se embarra, con 2,00 no; seco tras 2 días; un día que supera reinicia.
- [ ] CA-43 y CA-44: el factor de infiltración por celda es el del camino construido, si no el del sendero, si no 1; pasarela y obra no aportan.
- [ ] El decaimiento del uso (`use_decay_per_day`) y el secado del barro (`mud_drying_days_world`) cuentan días de juego: ninguno se escala por `factor_calendario`, aunque el primero vaya marcado `natural` en `data/`.
- [ ] CA-96 (barro): el barro del cierre del día d lee la humedad del suelo del día d (la foto de ADR-0013), no la del día d − 1. La parte del reintento del rescate queda con la 020 fuera de la épica (CA-53c y 53d).

## Notas de implementación
- El exceso del día llega por un puerto (hidrología): doble en el test. La foto de humedad publicada aún no tiene historia en hidrología (hallazgo de la revisión del 2026-12-12); el doble la sustituye hasta entonces.

## Fuera de alcance
- La infiltración (hidrología 018).

## Archivos
- src/Simulation/Roads/MudState.cs
- src/Simulation/Roads/RoadInfiltration.cs
- src/Simulation/Roads/DailyRoadsProcess.cs
- tests/Simulation.Tests/Roads/MudAndInfiltrationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-014-uso-y-senderos.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
