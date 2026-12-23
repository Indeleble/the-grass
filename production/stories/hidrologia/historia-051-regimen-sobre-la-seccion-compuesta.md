# Historia 051: Régimen del asentamiento sobre la sección compuesta (cauce y lecho seco)

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada (espera el caudal de partida) (2026-12-23, sesión r700: 3 archivos de producción contados contra `main` en `c9e4aff2`; ver Archivos). **No pasa a `Lista` ni la reparte `/repartir` hasta que el usuario fije el caudal de partida** (decisión del 2026-12-23: bajar mucho el caudal; cifras pendientes), porque CA-051-6 mide con él. Cuando se fije, la principal la pasa a `Lista`. Si con el caudal nuevo el régimen cabe siempre en el cauce, esta historia no cambia la partida y queda como red de seguridad de la regla 16 para cualquier caudal futuro
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23

## Contexto
Origen: ficha 1 de `production/informes/diagnosticos/diagnostico-agua-2026-12-23.md`. Hoy `WaterSettlingStart.AddRegime` pone la profundidad de régimen de `ChannelSteadyDepth.Metres` **solo sobre las celdas del cauce**, calculada como un rectángulo de ancho fijo. Si el caudal no cabe en el cauce, la franja queda por encima del lecho seco y el solver la derrama durante las primeras horas: el jugador ve cómo la partida «se llena» a la vista, contra la regla 16 (la partida arranca ya asentada). Esta historia es **un primer paso barato y acotado**; no sustituye a la [021c](../generacion-del-mapa/historia-021c-dias-del-solver-en-el-asentamiento.md) (días reales del solver, bloqueada).

**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 14 y 16
**Pruebas**: `docs/10-sistemas/agua/hidrologia/pruebas.md` (borrador): CA-21 (asentamiento)
**Requisitos**: TR-agua-010
**ADR** (aprobados): ADR-0001 D12; ADR-0009 D13
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
Todos sobre un valle pequeño hecho a mano (cauce de 1 celda con lecho seco a ambos lados) y sobre el caudal y el Manning que lee `data/`. **Ningún criterio cita una cifra concreta de caudal, volumen o celdas de la partida real**: las cifras de los tests salen de `data/` o se calculan en el propio test.
- [ ] **CA-051-1 (cabe en el cauce)**: con un caudal igual o menor que el de cauce lleno (calculado en el test con la misma fórmula de Manning), el estado asentado es **idéntico** al de antes del cambio: ninguna celda visible fuera del cauce y la misma profundidad en el cauce (test de no regresión).
- [ ] **CA-051-2 (no cabe)**: con un caudal mayor que el de cauce lleno (por ejemplo el de cauce lleno multiplicado por un factor del propio test), la lámina se reparte con **un solo nivel de agua** sobre el cauce y las celdas de lecho seco conectadas con él que queden por debajo de ese nivel (conectadas = alcanzables desde una celda del cauce por vecindad de 4 pasando solo por celdas con lecho por debajo del nivel, sin pasar del borde del mapa; las depresiones del río que no se alcanzan así mantienen su régimen de hoy `[PREGUNTA: aplicada la recomendada: vecindad de 4, inundación desde el cauce; las depresiones no conectadas no se tocan]`); hay celdas visibles fuera del cauce, y el caudal que lleva esa sección compuesta (Manning) iguala al caudal de entrada dentro de la tolerancia que fije el test y justifique con un comentario.
- [ ] **CA-051-3 (asentado de verdad)**: partiendo de ese estado y corriendo la gemela de CPU el equivalente a un día de juego, con caudal constante y sin pico, el volumen total varía menos del 10 % y el número de celdas visibles menos del 5 %; se prueba con tres caudales: el de `data/`, un décimo de él y cinco veces él, **los tres obligatorios**. El test **queda rojo** si algún caudal supera los umbrales (no se anota en su lugar) y su mensaje dice cuánto varió. Se corre sobre el valle de mano **sin suelo ni acuífero** (infiltración fuera, es de la 021c), para que el rojo no venga de una causa ajena. Los umbrales (10 % de volumen, 5 % de celdas) y los factores (×0,1 y ×5) son tolerancias de test que cubren caudales muy por debajo y por encima del de partida, no valores de diseño `[PREGUNTA: aplicada la recomendada: se mantienen; el test lo justifica con un comentario]`. Un día de solver puede pasar de 10 s: el test lleva `[Trait("Category", "Slow")]`.
- [ ] **CA-051-4 (masa y determinismo)**: el volumen de entrada es el del estado construido; dos construcciones con el mismo valle dan el mismo estado (mismo hash de `water`).
- [ ] **CA-051-5 (datos)**: no aparece ningún número de diseño nuevo en el código; la sección compuesta se deduce de las cotas del lecho, sin dato nuevo `[PREGUNTA: aplicada la recomendada: se sube un nivel h desde el lecho del cauce y se suman las celdas de lecho seco conectadas con él cuyo lecho queda por debajo; se resuelve conveyance(h) = Q por bisección, como hoy. Si el usuario prefiere un dato de ancho de lecho seco, se añade a data/]`.
- [ ] **CA-051-6 (medida con la partida real)**: tras el cambio y con el caudal de partida vigente en ese momento, se anota en la ficha cuántas celdas visibles hay fuera del cauce al terminar el asentamiento y al terminar el día 1 de `development`, como datos de medida (sin umbral).

## Notas de implementación
- `ChannelSteadyDepth.Metres` pasa de «ancho = área / longitud» a la sección compuesta cuando el nivel de régimen sube de la cota del cauce lleno; por debajo, el mismo cálculo de hoy (CA-051-1).
- `WaterSettlingStart.AddRegime` reparte el nivel resultante sobre todas las celdas de la sección, no solo las del cauce; `RaiseToVisible` no cambia.

## Fuera de alcance
- Días reales del solver, suelo y acuífero en el asentamiento: [021c](../generacion-del-mapa/historia-021c-dias-del-solver-en-el-asentamiento.md) sigue bloqueada.
- Fijar o cambiar el caudal de partida, el ancho o el hondo del cauce (ficha 2 del diagnóstico: decisión del usuario, `/propagate-design-change`).
- Evaporación e infiltración en los lechos secos del verano.

## Archivos
- src/Simulation/Water/ChannelSteadyDepth.cs
- src/Simulation/Water/WaterSettlingStart.cs
- src/Simulation/Water/CompoundSection.cs (nuevo: nivel y celdas de la sección compuesta; archivo nuevo en una carpeta que ya existe, sin sistema nuevo)

3 archivos de producción (más los tests en `tests/Simulation.Tests/Water/`, que no cuentan).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story; con aserción, no «no compila»):
**Verde final** (lo rellena /dev-story):

## Hash y soak
Cambia el hash de `water` en la partida nueva **solo si** el régimen no cabe en el cauce con el caudal vigente. Si cambia: soak corto de 10 días y renovación de la línea base con OK del usuario; si no, basta el punto del día 1 12:00 de SimCli (`b8dd4e089ab7259d` hoy).

## Dependencias
- Depende de: ninguna historia. Orden recomendado: tras fijar el caudal de partida (CA-051-6 mide con él).
- Relacionada: 021c (la sustituye en lo que no necesita solver; no la desbloquea ni la cierra).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
