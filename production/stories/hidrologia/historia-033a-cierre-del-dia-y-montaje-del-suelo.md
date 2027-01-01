# Historia 033a: El suelo, montado en la partida

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a 033d, 033e, 035, vegetación 034 y generación 037 (4 archivos de producción contados contra `4366270e`, sesión r781). `GameSession.cs` está reclamado por r323
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-033a-cierre-y-montaje-del-suelo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [033](historia-033-cierre-del-dia-de-la-humedad-hash-y-guardado.md). El 2026-12-25 el cierre pasa a la [033c](historia-033c-cierre-del-dia-del-acuifero.md) y la entrada del paso a la [033d](historia-033d-el-suelo-en-la-entrada-del-paso.md); aquí queda el montaje, y las fichas que dicen «lo monta la 033a» siguen valiendo.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 15 y 16, F3, F5
**Pruebas**: `pruebas.md` (en borrador), CA-44 · **Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D6, D9; ADR-0029 (aprobado), D1, D3, D4 · **Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] `SessionWater.Mount` monta capas (sustratos y `top_layer_thickness_m`), caras cerradas (033e; muros terminados y paredes de roca de la partida), tramos del acuífero con la línea de generación 037, planificador, ET0 (vegetación 034) y la pieza de la 033d. SimCli y `Game` usan esa raíz.
- [ ] Sobre la raíz real, un día con la gemela y semilla fija cambia el agua del suelo de alguna celda y ejecuta el cierre.
- [ ] Humedad de partida (regla 16): tras el asentamiento, las celdas con lámina empiezan llenas, las que tienen una celda con lámina a ≤ `radio_orilla_m` empiezan a capacidad de campo y el resto a `initial_soil_moisture_pct`. `[PREGUNTA: aplicada la recomendada; hoy el asentamiento no simula el suelo y sin esto todo arranca a 0 %]`
- [ ] Con el solver de GPU (`RunsSoilMoisture` falso) no se monta suelo ni cierre y la partida da el mismo hash que antes. `[PREGUNTA: aplicada la recomendada: sin humedad en GPU hasta la 039e]`
- [ ] Con menos de dos puntos de línea de cauce (mundos de prueba) no se monta el suelo. `[PREGUNTA: aplicada la recomendada]`
- [ ] Levantar un muro, demolerlo o terminar un corte cambia las caras cerradas en el paso siguiente, también un muro de subida 0 (cableado real, sin dobles).
- [ ] La partida con suelo registra `hydrology.daily` (fase 3, `DayClose`; 033d) y la lista de procesos de agua de `SessionWaterTests` lo recoge.
- [ ] Retirada de la regla provisional de la hierba (vegetación F1, 2026-12-25: humedad por cercanía al agua, [vegetación 040](../vegetacion/historia-040-humedad-por-cercania-al-agua.md)). Con el suelo montado, la hierba sigue leyendo solo la cercanía hasta que haya foto de H: un test comprueba que no lee 0 % ni mezcla las dos. Al cerrar esta historia, la retirada tiene su sitio en la cadena: 034b → [vegetación 021](../vegetacion/historia-021-la-partida-lee-la-humedad.md) → 039e → [vegetación 041](../vegetacion/historia-041-la-hierba-deja-la-cercania.md) → [041b](../vegetacion/historia-041b-retirar-los-datos-de-la-cercania.md), y se revisan sus fichas. `[PREGUNTA: aplicada la recomendada: no se retira en esta historia, porque aún no hay foto de H y el juego con ventana no tiene suelo hasta la 039e; quitarla aquí dejaría el juego sin hierba]`
- [ ] Soak corto dos veces con el mismo hash; línea base renovada con OK del usuario.

## Notas de implementación
- Los muros se piden con una función que `GameSession` ata a `Terraforming.Orders` y `RockFaces.Standing`: la terraformación se monta después del agua.
- Entre esta historia y la 033b el suelo no está en el hash ni en el guardado: el soak es sin guardar y cargar.
- `WaterState.Soil` es `init`: la humedad de partida necesita una copia del estado con su suelo.

## Fuera de alcance
- Hash y guardado (033b). Foto (034a a 034d). GPU (039d, 039a a 039e).

## Archivos
- src/Simulation/Session/SessionWater.cs
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionWaterSettlement.cs
- src/Simulation/Water/WaterState.cs
- Test: tests/Simulation.Tests/Session/SessionSoilTests.cs (nuevo; también la lectura de la hierba), tests/Simulation.Tests/Session/SessionWaterTests.cs

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 033d, 033e, 035; [vegetación 034](../vegetacion/historia-034-evaporacion-por-estacion.md) (ET0); [generación 037](../generacion-del-mapa/historia-037-linea-central-del-cauce.md); montaje 018.
- Desbloquea: 033b, 037, 039e, 055; vegetación 041 (con la 021 y la 039e).
- Conflictos: `SessionWater.cs` con 046b, 034a y vegetación 034 y 021; `GameSession.cs` con r323, 034d y vegetación 029.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
