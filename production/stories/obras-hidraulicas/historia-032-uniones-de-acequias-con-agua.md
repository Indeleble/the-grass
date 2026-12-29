# Historia 032: Uniones de tres y cuatro acequias, con agua (tests de cruce)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH11 y «Previsto a petición del usuario (2026-12-29)»
> **Estado**: Bloqueada (036, 037 y 040; revisión de criterios por `qa-tester`)
> **Capa**: Núcleo
> **Tipo**: Integración (tests de cruce; sin código de producción)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: tamaño libre, uniones de tamaños distintos y roce de paredes; r1133: creada)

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
| T, 0,2 m | 0,6 m² | 0,58 m² | +3 % |
| Cruz, 0,2 m | 0,8 m² | 0,76 m² | +5 % |
| T, 0,5 m | 1,5 m² | 1,375 m² | +9 % |
| Cruz, 0,5 m | 2 m² | 1,75 m² | +14 % |
| T, 1 m | 3 m² | 2,5 m² | +20 % |
| Cruz, 1 m | 4 m² | 3 m² | +33 % |

- La cruz de 1 m llega justo a los 4 m² de la celda, y con caras de más de 2 m (`T/n` en un trazo con excursiones) la zanja sería **mayor que su celda**. `DitchLevelTests` solo prueba hasta 40.000 cm².
- El fondo de la celda de unión es uno solo, el más bajo, para toda su superficie. Una rama de 0,2 × 1 m que sale de una de 0,5 × 0,5 guarda ahí 1,2 m³ en vez de unos 0,7: solo retrasa la llegada.
- Una rama empieza a su propio hondo bajo el terreno (F1), aunque la acequia de la que nace vaya más honda en ese punto. No es una boca (caso límite 21).
- Una celda de unión no es un extremo: la 046 no abre sus lados. Las ramas ciegas de estos casos acaban en terreno que no baja de su solera, así que siguen cerradas.
- Base de los tests: `ChannelTestSolver`, `ChannelFidelityTests` (con las referencias que deja la 036; las de S-7c se midieron sin roce de paredes) y, en la GPU, `ChannelWaterMaps` y `Parity`.

## Criterios de aceptación
Soleras de `DitchBed.Resolve`; 0,5 × 0,5 m salvo que se diga otra cosa; subpasos, los del planificador de la 010. El caudal de régimen es la media de los 10 últimos minutos.
- [ ] **CA-45, una unión no estorba**: la acequia recta de 300 m de S-7c (0,5 m, 0,03 m³/s, 2 h) con una rama ciega de 2 caras a los 150 m, hacia el lado alto. Caudal a 75, 150 y 225 m ± 5 %, llegada a 225 m ± 10 % y almacenado ± 10 % frente a la **misma acequia sin la rama**, medida en el mismo test (la rama añade menos del 2 %).
- [ ] **Una acequia que nace de otra, reparto simétrico**: 100 m que acaban en una celda de la que salen dos ramas de 100 m, una a cada lado, con el terreno en espejo (pendiente 0,003). Cada rama lleva 0,015 m³/s ± 5 %, las dos se diferencian ≤ 2 % `[PREGUNTA: aplicada la recomendada: la geometría es simétrica; el 2 % deja sitio al orden de las caras y a los enteros]`, y suman 0,03 ± 5 %. Un segundo caso con todo llano (terreno y pendiente 0, el valor por defecto) y 0,015 m³/s de aporte, con las mismas tolerancias.
- [ ] **Tamaños distintos**: de una de 0,5 × 0,5 con 0,03 m³/s y pendiente 0,003 sale una rama de 0,2 × 1 m, y de otra igual, una de 1 × 0,5. El agua pasa a la rama; las salidas suman el aporte ± 5 %, y la llegada al final de la principal cambia ≤ 10 % frente a una rama de 0,5 × 0,5. Se anota lo que guarda la celda de unión.
- [ ] **Confluencia**: dos acequias de 100 m con 0,015 m³/s cada una acaban en la cabecera de una tercera. Aguas abajo, 0,03 m³/s ± 5 %, y a 50 m de la unión la misma lámina ± 10 % que en una acequia sola con 0,03.
- [ ] **Cruce de cuatro caras**: dos acequias rectas que comparten celda, una con 0,03 m³/s y la otra seca. El agua sale por los tres brazos con solera por debajo del nivel, y las salidas suman 0,03 ± 5 %. Se anota el reparto (dato, no falla).
- [ ] **Soleras distintas**: terreno llano, principal de 0,5 × 0,5 y pendiente 0,003, y una rama de 0,3 de hondo que nace a 66 m, donde la principal va a 0,698 m. Con 0,03 m³/s (altura de unos 0,175 m, con el roce de las paredes), la rama recibe **0 unidades**. Al cerrar la salida de la principal, el nivel sube y la rama recibe agua sin que nadie lo ordene.
- [ ] **Desborde en la unión**: con el reparto simétrico y las dos ramas ciegas, no hay agua en ninguna celda sin acequia mientras la unión no rebosa; después sí.
- [ ] **Zanja mayor que su celda**: con la superficie en planta entre 40.001 y 60.000 cm² (cruz de 1 m con caras de hasta 3 m), al añadir agua de una en una la superficie libre nunca baja y pasa por la cota de la celda sin saltos de más de 1 unidad. Además se mide si el trazado puede llegar a ese caso `[PREGUNTA: aplicada la recomendada: si puede, limitar la superficie a la de la celda en DitchCells, que ya comparten la gemela y la GPU, con una nota a ADR-0020 D1 que aprueba el usuario]`.
- [ ] Un reparto y una confluencia con 1 m de ancho y 0,06 m³/s, y un reparto con 0,2 × 0,3 m y 0,005 m³/s, con las mismas tolerancias.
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
- Depende de: 036 (roce de paredes), 037 (F1 y fondo de la zanja) y 040 (tamaño por orden).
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
