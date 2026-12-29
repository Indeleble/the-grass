# Historia 032: Uniones de tres y cuatro acequias, con agua (tests de cruce)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH11 y «Previsto a petición del usuario (2026-12-29)»
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración (tests de cruce; sin código de producción)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1133: creada)

## Contexto
**Origen**: ADR-0020 aplica a una celda con 3 o más caras la fórmula de la cadena, «sin medir con agua», y el spike S-7c lo dejó pendiente (C7). Con la herramienta (016), lo primero que hará el jugador es sacar una acequia de otra. Si la medida falla, ADR-0020 («Riesgos») manda revisar la fórmula antes de ofrecer uniones.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2 y 3; casos límite 14 (dos acequias comparten celda, no cara) y 18.
**Pruebas**: CA-45.
**Requisitos**: TR-agua-015, TR-agua-016.
**ADR**: ADR-0020 (aprobado), D1 (zanja de una celda), D2 («Uniones»), «Riesgos» y «Criterios de validación» 3.
**Ensamblados**: ninguno de producción; tests de Simulation y WaterGpu · **APIs de Godot**: las del arnés

### Qué hay hoy (leído en el código, `0e4c5245a`)
- `DitchCells.Update`: fondo = la solera más baja de las caras; superficie en planta = ½ · Σ ancho × largo.
- Esa suma cuenta varias veces el centro de la celda. Con caras de 2 m:

| Celda | Fórmula | Geometría real | Exceso |
|---|---|---|---|
| T, 0,5 m | 1,5 m² | 1,375 m² | +9 % |
| Cruz, 0,5 m | 2 m² | 1,75 m² | +14 % |
| T, 1 m | 3 m² | 2,5 m² | +20 % |
| Cruz, 1 m | 4 m² | 3 m² | +33 % |

- La cruz de 1 m llega justo a los 4 m² de la celda, y con caras de más de 2 m (`T/n` en un trazo con excursiones) la zanja sería **mayor que su celda**. `DitchLevelTests` solo prueba hasta 40.000 cm².
- Una rama empieza a 0,3 m bajo el terreno (F1), aunque la acequia de la que nace vaya más honda en ese punto.
- Base de los tests: `ChannelTestSolver`, `ChannelFidelityTests` (referencias de S-7c: llegada 11 min a 225 m, 28,7 m³) y, en la GPU, `ChannelWaterMaps` y `Parity`.

## Criterios de aceptación
Soleras de `DitchBed.Resolve` con los tipos de `ditch_types.jsonc`; subpasos fijados a mano con Courant < 1 hasta la 010. El caudal de régimen es la media de los 10 últimos minutos.
- [ ] **CA-45, una unión no estorba**: la acequia recta de 300 m de S-7c (0,5 m, 0,03 m³/s, 2 h) con una rama ciega de 2 caras a los 150 m, hacia el lado alto. Caudal a 75, 150 y 225 m ± 5 %, llegada a 225 m ± 10 % y almacenado ± 10 % frente a las referencias de S-7c (la rama añade menos del 2 %).
- [ ] **Una acequia que nace de otra, reparto simétrico**: 100 m que acaban en una celda de la que salen dos ramas de 100 m, una a cada lado, con el terreno en espejo (pendiente 0,003). Cada rama lleva 0,015 m³/s ± 5 %, las dos se diferencian ≤ 2 % `[PREGUNTA: aplicada la recomendada: la geometría es simétrica; el 2 % deja sitio al orden de las caras y a los enteros]`, y suman 0,03 ± 5 %.
- [ ] **Confluencia**: dos acequias de 100 m con 0,015 m³/s cada una acaban en la cabecera de una tercera. Aguas abajo, 0,03 m³/s ± 5 %, y a 50 m de la unión la misma lámina ± 10 % que en una acequia sola con 0,03.
- [ ] **Cruce de cuatro caras**: dos acequias rectas que comparten celda, una con 0,03 m³/s y la otra seca. El agua sale por los tres brazos con solera por debajo del nivel, y las salidas suman 0,03 ± 5 %. Se anota el reparto (dato, no falla).
- [ ] **Soleras distintas**: terreno llano, principal de 0,5 m y pendiente 0,003, y una rama que nace a 66 m, donde la principal va a 0,498 m de hondo y la rama a 0,3. Con 0,03 m³/s (lámina de unos 0,14 m), la rama recibe **0 unidades**. Al cerrar la salida de la principal, el nivel sube y la rama recibe agua sin que nadie lo ordene.
- [ ] **Desborde en la unión**: con el reparto simétrico y las dos ramas ciegas, no hay agua en ninguna celda sin acequia mientras la unión no rebosa; después sí.
- [ ] **Zanja mayor que su celda**: con la superficie en planta entre 40.001 y 60.000 cm² (cruz de 1 m con caras de hasta 3 m), al añadir agua de una en una la superficie libre nunca baja y pasa por la cota de la celda sin saltos de más de 1 unidad. Además se mide si el trazado puede llegar a ese caso `[PREGUNTA: aplicada la recomendada: si puede, limitar la superficie a la de la celda en DitchCells, que ya comparten la gemela y la GPU, con una nota a ADR-0020 D1 que aprueba el usuario]`.
- [ ] Un reparto y una confluencia con `wide` y 0,06 m³/s, con las mismas tolerancias.
- [ ] En todos los casos: balance de masa **exacto, a la unidad**, 0 celdas negativas y mismo hash con 1 y 16 hilos (en el reparto y en el cruce).
- [ ] **GPU**: `channel-water-union3` (reparto) y `channel-water-union4` (cruce) en el arnés, con las mismas condiciones de paridad que `channel-water-straight0`.

## Si un criterio no se cumple
No se ajusta la tolerancia. El fallo se anota con su medida y se arregla en la misma rama, con su test antes, si cabe en 5 archivos (candidatos: `DitchCells.cs`, `DitchLevel.cs`, `ChannelFlux.cs` y `water_step.glsl`; la gemela y la GPU, a la vez). Un cambio de la fórmula de la zanja necesita antes una nota a ADR-0020 D1 aprobada por el usuario: la sesión para y la propone con las medidas.

## Archivos
Producción: 0 (≤ 5).
Tests: `tests/Simulation.Tests/Water/DitchJunctionTests.cs` (nuevo; `Slow` si pasa de 10 s), `tests/Simulation.Tests/Water/DitchLevelTests.cs`, `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`.

## Fuera de alcance
- Encuentro con una zanja excavada ([031](historia-031-agua-entre-zanja-excavada-y-acequia.md)).
- Enganchar la herramienta a una acequia existente (imán y empalme: fuera de la 014).
- Compuertas en una unión (OH7) y el aspecto de la unión (017).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los archivos de producción que se toquen, si hay arreglo.

## Qué cambia en el hash, la huella y el soak
Nada, salvo que haga falta un arreglo; entonces, solo con uniones.

## Dependencias
- Depende de: 009, 011 y 012 (Implementadas e integradas).
- Desbloquea: 016.
- En serie con: 031 (comparten los dos archivos del arnés). Las dos caben en una cadena: la 031 primero.

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde. Como no hay implementación, se rompe el código a propósito y se anota qué test cae y con qué aserción: (a) la superficie en planta sin el ½; (b) el fondo, la solera más alta; (c) una celda que ignora su tercera cara. Las roturas no se dejan en ningún commit.
**Fallo inicial** (lo rellena /dev-story, con las aserciones de las tres roturas):
**Verde final** (lo rellena /dev-story, con caudales, láminas y repartos medidos):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A sin arreglos)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
