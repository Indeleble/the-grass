# Historia 028: El muro sujeta los dos lados y solo lo descalza cortar bajo su base

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (cambia código implementado: 012-2, 012b-2, 012b-3)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D94 (sustituye a D65 en el apoyo) y D95 (sustituye a D88: no hay lado alto fijo ni elegido). Sustituye a la versión anterior de esta historia («el muro libre sujeta por el lado que se rellene»).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9 (altura de cada segmento, el lado más alto, el apoyo, rellenar contra ellos, demoler) y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-48 (reescrito), CA-94a, CA-94b (reescrito), CA-128
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Situación del código (comprobada el 2026-12-14)
`HighSide` (una `StepDirection`) hace dos cosas: da la orientación de la cara (la longitud de cada segmento, `StepGeometry.LengthMm`) y dice qué lado sujeta. Lo segundo desaparece:
- `StandingWalls.IsUndermined` (`WallSupport.cs`) rechaza un corte en el lado alto por debajo de la **coronación** (rama `holds`, D65).
- `StandingWalls.Stops`, `CutBankFrom`, `IsBuried`, `Spread` y `HasRoomBeyond` solo miran hacia `HighSide`.
- `WallPlan.Of` (`Walls.cs`) mide el desnivel solo hacia `HighSide`: una línea enviada con el sentido contrario no tiene secciones.
- `WallDemolition.GrowBatter` e `IsBehind` cortan el talud hacia `wall.HighSide`, el fijado al dibujar.

## Criterios de aceptación
- [ ] CA-48: cortar junto a un muro hasta su base es construible por cualquier lado; por debajo de la base, `wall_without_support` (casos e y f cambian de expectativa).
- [ ] CA-94a: con los dos lados a la coronación, la demolición no lleva talud.
- [ ] CA-94b: la demolición corta el lado más alto, deducido del terreno al validar, sea cual sea el sentido con que se dibujó el muro.
- [ ] CA-128: los dos sentidos de la orientación dan los mismos segmentos, coste y hash.
- [ ] Un relleno contra cualquiera de las dos caras no lleva talud hasta la coronación, y lo que pase de ella lleva el talud de F5 por ese lado.

## Notas de implementación
- Primero un commit de refactor: `StandingWall.HighSide` pasa a `Facing` (orientación de la cara, sin sentido). El resto de los `HighSide` (`WallLine`, `PlannedWall`, `Wall`) los renombra la 027.
- `IsUndermined`: solo la base (se quita la rama de la coronación). En una pila, la base que cuenta es la del muro de abajo: lo hace la 035.
- `Stops`, `CutBankFrom`, `IsBuried`, `TryBank`: simétricos, a los dos lados de la cara («al otro lado» = producto con la normal distinto de 0, con cualquier signo).
- `WallPlan.Of`: la sección llega hasta el más alto de los dos lados (`max` de los dos vecinos menos la base); `ReachesOffTheMap` pide los dos vecinos en el mapa.
- `WallDemolition`: el lado que se corta es, en cada sección, el de terreno más alto; el talud parte de la cota del más bajo (o de la celda del muro, si es más alta); iguales, sin talud. No se guarda nada nuevo: el hash solo cambia si cambia el resultado.
- Tests que cambian de expectativa: los de `WallSupportTests` de D65 (CA-48 e/f) y los de `WallTests` que dibujan un muro con el sentido hacia el lado bajo esperando ninguna sección.

## Fuera de alcance
- Muro libre (027), pila (035).

## Archivos
- src/Simulation/World/Terraforming/WallSupport.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/WallDemolition.cs
- tests/Simulation.Tests/World/Terraforming/WallSupportTests.cs
- tests/Simulation.Tests/World/Terraforming/WallDemolitionTests.cs
- tests/Simulation.Tests/World/Terraforming/WallTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer (012-2, 012b-2 y 012b-3 implementadas).
- Desbloquea: 027
- No va a la vez que la 027, 030-2, 032-1, 033, 035 ni 036 (`Walls.cs`, `WallDemolition.cs`, `WallSupport.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
