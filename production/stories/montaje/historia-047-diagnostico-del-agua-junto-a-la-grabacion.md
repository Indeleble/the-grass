# Historia 047: Diagnóstico del agua junto a la grabación

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Lista · **Capa**: Base · **Tipo**: Integración · **Estimación**: M
> **Rama**: sesion/r1068-grabacion · **Origen**: petición del usuario, 2026-12-28 (ayudas de depuración del MVP), parte 2 de 2
> **Especificación**: [agua/hidrologia](../../../docs/10-sistemas/agua/hidrologia/especificacion.md), reglas 2, 12 y 13 (aprobada)
> **ADR**: ADR-0001 D5 y D13, ADR-0002 D3, ADR-0029 D2 (aprobados) · **Requisito**: TR-agua-007
> **Hash**: no cambia: lee lo que el agua ya publica y no pide nada nuevo al solver.

## Contexto
Cubre solo el agua de superficie, que es la única que el juego calcula hoy (nadie manda todavía trabajo de suelo al solver). El saldo completo con suelo y acuífero es hidrologia-036, que podrá sustituir a este cálculo.

La lámina de todo el mapa solo se publica al cerrar el día (y mientras haya montones en agua); pedir más láminas entraría en el estado y cambiaría el hash. Por eso el agua aislada se busca en cada lámina publicada, al menos una vez por día de juego, y el saldo cada `water_report_interval_steps`.

## Criterios de aceptación
- [ ] CA-H047M-1: cada `water_report_interval_steps` pasos se escribe una línea con día, paso, agua total, lo que entró por el río, lo aportado (lluvia y depósitos), lo que salió por el borde, lo retirado y el descuadre desde la línea anterior.
- [ ] CA-H047M-2: con río, lluvia, depósitos, retiradas y salida, el descuadre es 0; si aparece o desaparece agua, es exactamente esa cantidad con su signo y la línea siguiente lo avisa.
- [ ] CA-H047M-3: el agua visible (`visible_min_depth_m`) que no llega por celdas con agua visible a una entrada o salida del río se cuenta: masas, celdas, volumen y dónde está la mayor. Dos celdas que solo se tocan en diagonal no están unidas.
- [ ] CA-H047M-4: si hay agua aislada se escribe un aviso; si no, se dice que no hay.
- [ ] CA-H047M-5: con el diagnóstico activo el hash de la partida no cambia.
- [ ] CA-H047M-6: el archivo se llama como la grabación, está a su lado, se lee con el juego en marcha y se borra con ella.
- [ ] CA-H047M-7: la búsqueda del agua aislada no se hace en el hilo de la simulación ni en el principal; su coste en el mapa de 4 km queda medido.

## Archivos (6)
`src/Simulation/Water/WaterDiagnostics.cs` (nuevo), `src/Simulation/Water/IsolatedWater.cs` (nuevo), `src/Simulation/Water/WaterProcesses.cs`, `src/Simulation/Session/GameSession.cs`, `src/Content/Saves/WaterDiagnosticsLog.cs` (nuevo), `src/Game/HostedGame.cs`.

## Fuera de alcance
Avisos al jugador en pantalla. Agua del suelo y del acuífero (hidrologia-036).

## Dependencias
046.

## Evidencias
**Fallo inicial**:
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
