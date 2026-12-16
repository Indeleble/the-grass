# Historia 015: Barro e infiltración del camino

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/caminos-015-barro-e-infiltracion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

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
- [x] CA-34: con 2,01 mm de exceso se embarra, con 2,00 no; seco tras 2 días; un día que supera reinicia.
- [x] CA-43 y CA-44: el factor de infiltración por celda es el del camino construido, si no el del sendero, si no 1; pasarela y obra no aportan.
- [x] El decaimiento del uso (`use_decay_per_day`) y el secado del barro (`mud_drying_days_world`) cuentan días de juego: ninguno se escala por `factor_calendario`, aunque el primero vaya marcado `natural` en `data/`.
- [x] CA-96 (barro): el barro del cierre del día d lee la humedad del suelo del día d (la foto de ADR-0013), no la del día d − 1. La parte del reintento del rescate queda con la 020 fuera de la épica (CA-53c y 53d).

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
**Fallo inicial** (lo rellena /dev-story): CS0246, no existen `MudState`, `MudRule`, `IDayExcess`, `IMudGround`, `RoadInfiltration` ni `IRoadCover`.
**Verde final** (lo rellena /dev-story): rápidas en verde (7409 de simulación, 1303 de presentación); formato limpio. Sin pruebas lentas en `Roads`. Sin soak (decisión del usuario).

## Dependencias
- Depende de: production/stories/caminos/historia-014-uso-y-senderos.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: MudState.cs, RoadInfiltration.cs, DailyRoadsProcess.cs, MudAndInfiltrationTests.cs
1. `data/` no dice qué sustratos se embarran (limo y arcilla) ni qué tipo de camino es de tierra; llegan por `IMudGround` — Consecuencia: quien monte el puerto puede escribirlos en el código — Propuesta: deuda (disparador: montaje de caminos en la partida; van a `data/logistics/roads/`).
2. El cierre cuesta los sitios embarrados más las celdas con exceso de agua, que en una tormenta pueden ser todo el mapa (la especificación embarra limo y arcilla sin camino; el «Límite» de esta historia dice solo celdas de camino) — Consecuencia: el cierre del día puede pasar de 50 ms (ADR-0014, pregunta 25) — Propuesta: medir con SimCli al montar.
3. Sin montar: la partida no registra `roads.daily`, hidrología no publica el exceso del día ni lee `RoadInfiltration`, y `roads.daily` no declara ir después de hidrología — Consecuencia: en el juego no hay barro ni cambia la infiltración — Propuesta: deuda (disparador: montaje de caminos en la partida, tras la hidrología 018).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
