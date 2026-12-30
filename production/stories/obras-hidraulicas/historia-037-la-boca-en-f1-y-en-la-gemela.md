# Historia 037: La boca de la acequia: solera desde la orilla, nivel y caída (gemela)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1159-boca
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1141: la usa también el extremo abierto; r1137: creada)

## Contexto
**Origen**: decisión del usuario (2026-12-29): el hondo se mide desde el terreno por el que corre la acequia, y solo entra agua si la del origen supera el fondo de la acequia en la toma. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §2 y §3.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 (boca), F1, casos límite 1 y 20 a 22.
**Pruebas**: CA-49, CA-51 y CA-54.
**Requisitos**: TR-ohid-001, TR-agua-015.
**ADR**: ADR-0020 (aprobado), D1, D2 y nota del 2026-12-29; ADR-0008 (aprobado), D4 y nota de la misma fecha.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- `DitchBed.Resolve` recibe una cota por cara, la menor de sus dos celdas (`GroundOf`), y la usa para las dos cosas: medir el hondo y dar la solera «bajo la cota de la cara» que guarda la fila. En una boca son cotas distintas.
- `DitchCells.Update` toma como fondo la solera más baja, aunque quede por encima de la celda. `DitchLevel.Surface` calcula entonces una capacidad negativa. Ejemplo: celda a 9,00 con 0,5 m de agua y su única cara (0,5 m de ancho) a 9,70: da la superficie a **9,675** en vez de 9,50.
- `ChannelFlux.AlongFlow` usa toda la diferencia de nivel como pendiente: al caer a una zanja, el agua corre de más.

## Criterios de aceptación
Terreno a 10,00 m y hueco a 9,00, caras de 2 m, 0,5 m de ancho.
- [ ] **F1**: `DitchBed.Resolve` recibe por cara el terreno que cuenta y la referencia de la fila. Con boca al principio, hondo 0,3 y pendiente 0, la solera de todas las caras es 9,70; la primera fila vale −7.000 unidades (bajo 9,00) y las demás 3.000. Test antes (aserción que falla: hoy la primera sale a 8,70).
- [ ] Hondos 0,50, 0,51 y 0,60: 9,50, 9,49 y 9,40. Boca al final, tras 20 caras con hondo 0,3: 9,70; con pendiente 0,003, 9,586 (19 bajadas de 6 mm).
- [ ] La tierra excavada y el tope de 1,5 m se miden desde el terreno que cuenta. En llano con pendiente 0,003 y hondo 1 m se aceptan 84 caras y se rechaza la de índice 84; con pendiente 0 se aceptan 1.000 caras.
- [ ] Sin bocas, el resultado es idéntico al de hoy (los tests de `DitchBedTests` no cambian sus valores). La forma de llamada actual se conserva para `BuildDitchHandler`, que la cambia en la 040.
- [ ] **Nivel**: el fondo de una celda nunca queda por encima de la celda. El ejemplo de arriba da 9,50 exacto (aserción que falla: 9,675).
- [ ] **Entra o no entra** (gemela, zanja mantenida a 0,5 m): con hondo 0,30 y 0,50, 0 unidades en la acequia tras 1 h; con 0,51, alguna; con 0,60, plana, 100 m y salida libre, en régimen, el caudal de `ChannelNarrowBackwater` (034) con 10 cm en la boca, ± 10 % (unos 3,8 L/s). Medir aquí el llenado en seco con el retardo del resumen (OH12; revisión r1146: con un río de 5 cm también ocurre y desborda). Con pasos de 60 s, 18 de las 30 llanas rebosan al llenarse en seco (hasta 9 m³), y el Courant pasa de 1 (hasta 2,87) en la cabecera los 10 primeros segundos en 44 casos (obras 034). Con el roce de las paredes (036), además, 1,004 en un solo paso a los 14 s en 0,2 × 0,2 a 0,003, 45° y 80 % (r1155).
- [ ] **Caída**: en una cara con la solera por encima de una de sus celdas, el nivel de esa celda no cuenta por debajo de la solera. Con 10 cm de agua y 0,5 m de caída, el caudal por metro queda entre 0,09 y 0,15 m²/s (hoy, unos 0,32; el crítico es 0,10). Lo de aguas arriba no cambia al bajar el agua de la zanja de 0,3 a 0,1 m.
- [ ] **Remanso**: si la zanja sube por encima de la solera, el agua entra en la acequia por ese extremo; en régimen, la superficie nunca sube más de 5 mm de una celda a la siguiente en el sentido del agua, tampoco en la boca.
- [ ] Fondo, caída y remanso salen **solo de las cotas** de la cara, sin preguntar si es una boca: la [046](historia-046-la-acequia-desagua-en-terreno-mas-bajo.md) los usa en el extremo que da a terreno más bajo. Test: los tres casos anteriores con una cara de solera negativa sin marca dan lo mismo.
- [ ] Balance exacto a la unidad, 0 celdas negativas, mismo hash con 1 y 16 hilos.

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/HydraulicWorks/DitchBed.cs
- src/Simulation/Water/DitchCells.cs
- src/Simulation/Water/ChannelFlux.cs
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchBedTests.cs`, `Water/DitchCellsTests.cs`, `Water/DitchLevelTests.cs` y los de `ChannelFlux`.

## Fuera de alcance
- La GPU ([038](historia-038-la-boca-en-la-gpu.md)), qué celda queda ocupada ([044](historia-044-la-marca-de-boca-en-la-rejilla.md)), el comando ([040](historia-040-construir-acequia-con-tamano-y-toma.md)).
- El extremo sin boca junto a terreno más bajo ([046](historia-046-la-acequia-desagua-en-terreno-mas-bajo.md)): aquí sigue cerrado.
- Entre esta y la 038, la GPU sigue rechazando una solera negativa: el juego no puede crearla hasta la 040.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
Nada: ninguna partida tiene bocas todavía.

## Dependencias
- Depende de: 036.
- Desbloquea: 038, 040 y 046.
- En serie con: 033 y 046 (`DitchCells.cs`).

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (con la sobrecarga nueva de `DitchBed.Resolve` todavía como la de hoy: una sola cota por cara, la menor): `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~DitchBedTests|FullyQualifiedName~DitchCellsTests|FullyQualifiedName~ChannelFluxTests|FullyQualifiedName~ChannelMouthTests"`
- `DitchBedTests.Resolve_MouthAtTheStart_PutsTheBedBelowTheLand(3000)`: Expected 97000, Actual 87000 (la solera sale a 8,70).
- `DitchBedTests.Resolve_MouthAtTheStart_MeasuresTheDepthFromTheLand`: Expected [-7000, 3000, …], Actual [3000, 13000, …].
- `DitchCellsTests.Floor_IsNeverAboveTheCell`: Expected 360000, Actual 388000 (fondo a 9,70 en una celda a 9,00).
- `ChannelFluxTests.AFall_DoesNotPullWithTheWholeDrop(±1)`: rango 0,09 a 0,15 m²/s, Actual 0,337.
- `ChannelMouthTests.ABedAtOrAboveTheSource_TakesNothing(3000)`: Expected 0, Actual 281942 unidades.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
