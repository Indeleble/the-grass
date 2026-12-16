# Historia 028: El muro sujeta los dos lados y solo lo descalza cortar bajo su base

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-48: cortar junto a un muro hasta su base es construible por cualquier lado; por debajo de la base, `wall_without_support` (casos e y f cambian de expectativa).
- [x] CA-94a: con los dos lados a la coronación, la demolición no lleva talud.
- [x] CA-94b: la demolición corta el lado más alto, deducido del terreno al validar, sea cual sea el sentido con que se dibujó el muro.
- [x] CA-128: los dos sentidos de la orientación dan los mismos segmentos, coste y hash.
- [x] Un relleno contra cualquiera de las dos caras no lleva talud hasta la coronación, y lo que pase de ella lleva el talud de F5 por ese lado.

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
**Fallo inicial**: 11 en rojo en `World.Terraforming` (CA-48 e, CA-94b con la cara hacia el lado bajo, CA-128, relleno por la cara oeste); en la revisión, `Evaluate_AFillOnOneSideWithHigherGroundOnTheOther_StillBanks` en rojo.
**Verde final**: 2026-12-14, `World.Terraforming` completo (427) y la batería rápida (1303 + 7595) en verde; `dotnet format --verify-no-changes` limpio. Sin soak.

## Dependencias
- Depende de: ninguna sin hacer (012-2, 012b-2 y 012b-3 implementadas).
- Desbloquea: 027
- No va a la vez que la 027, 030-2, 032-1, 033, 035 ni 036 (`Walls.cs`, `WallDemolition.cs`, `WallSupport.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WallSupport.cs, Walls.cs, WallDemolition.cs y sus tests
1. La tierra natural sobre la coronación en un lado dejaba sin talud el relleno del otro (D97) — arreglado.
2. Con D94 el talud de una demolición parcial en llano no descalza lo que queda, así que ya se acepta; la regla 9 (D81) y CA-108 aún hablan de rechazarla «con desnivel» — Consecuencia: la 033 puede esperar un rechazo que no ocurre — Propuesta: [PREGUNTA: aplicada la recomendada, D94 literal: solo se rechaza si el talud baja de la base de lo que queda]; revisarlo antes de la 033.

Decisión de implementación: el estado guarda la orientación de la cara sin sentido (la primera de las dos opuestas), para que CA-128 dé el mismo hash. La 027 debe conservarlo al renombrar `HighSide`.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
