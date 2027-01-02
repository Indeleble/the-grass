# Historia 036: El agua de la acequia roza también con las paredes (gemela y GPU)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Hecha (2027-01-02)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1151-paredes
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1151: implementada y arreglada tras la revisión r1155)

## Contexto
**Origen**: respuesta 4 del usuario (2026-12-29): se cuenta el roce de las paredes antes de seguir. Hoy una acequia llena de 0,2 × 0,2 m lleva el doble de lo real y una de 0,2 × 1, cinco veces más. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §4.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 9.
**Pruebas**: CA-55 y CA-57.
**Requisitos**: TR-agua-015.
**ADR**: ADR-0020 (aprobado), D9 y nota del 2026-12-29; ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: Simulation y WaterGpu · **APIs de Godot**: GLSL de cálculo

### Qué hay hoy (leído en el código)
- `ChannelFlux.AlongFlow` llama a `SurfaceFlux.Inertial`, cuyo rozamiento usa la altura del agua como radio hidráulico (`|q| / (altura² · ∛altura)`). Vale para un río, no para un surco.
- `inertial()` de `water_step.glsl` hace la misma cuenta; `move_channelled_face` la usa para el canal.

## Regla
En la cara con canal, el rozamiento se multiplica por `((ancho + 2 × pared) / ancho)^(4/3)`, donde `pared` es la altura del agua hasta el terreno como mucho: `min(altura, hondo)`, nunca menos de 0. La lámina sobre el terreno no cambia. Sale de poner el radio `ancho × altura / (ancho + 2 × pared)` en Manning.

## Criterios de aceptación
- [x] Test antes de `ChannelFlux`, con altura constante, régimen y pendiente 0,003 (aserción que falla: 0,2 × 0,2 lleva unos 21 L/s y se esperan 10,3 ± 2 %). Casos, también ± 2 %: 0,5 × 0,3 → 62,2 L/s; 1 × 0,3 → 154; 1 × 1 → 752; 0,2 × 1 → 63,3. — `ChannelFluxTests.TheSteadyFlowOfAChannel_IsSlowedByItsWallsToo`.
- [x] El criterio de altura de la 034 pasa sin `Skip`: curva de remanso ± 10 %, con pendientes por debajo de 0,02. El tramo de 0,02 lo frena el tope de un cuarto y es de la [050](historia-050-el-tope-frena-la-acequia-en-pendiente.md) (revisión r1146). Los demás de la 034 siguen en verde. — `ChannelNarrowTests.TheLevel_IsThatOfTheBackwaterCurve`: los 90 casos por debajo de 0,02 cumplen; quedan 20 en la lista, todos a 0,02. **Un caso nuevo de Courant**, ver «Decisiones propias».
- [x] La 0,2 × 0,2 llana a 45° y 5 % deja de temblar (2,7 mm, límite 2) y asienta el caudal (−10 %) (obras 034; sin medir que las paredes basten). — Ahora 0,9 mm y −0,7 %. `TheSheet_DoesNotTremble`, `TheDischarge_IsTheInflow`.
- [x] Una cara sin canal da **exactamente** lo mismo que hoy: los tests del agua sin acequias no cambian ningún valor. — Sin tocar ningún test sin acequias; hash del día 1 12:00 igual (`53c88b320adbd892`).
- [x] El factor se calcula igual en la gemela y en la GPU, con la tolerancia de paridad de `channel-water-straight0`, en una de 0,2 × 0,2 y otra de 1 × 1. — Arnés `channel-water-narrow` y `channel-water-wide`.
- [x] `ChannelFidelityTests`: las referencias de S-7c (llegada 11 min a 225 m, 28,7 m³) se midieron sin paredes. Se sustituyen por las nuevas, medidas con 8 veces más subpasos, y la ficha anota las dos. Las tolerancias no se tocan. — Ver «Referencias».
- [ ] Coste: el paso de la gemela y de la GPU con 200 acequias no sube más del 2 % `[PREGUNTA: aplicada la recomendada]`. Con la máquina ocupada, queda pendiente en reposo. — **Pendiente en reposo** (el usuario estaba jugando y otra sesión compilaba).
- [x] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 4 (≤ 5): la raíz del factor sale de la tabla, sin `pow` en la gemela.
- src/Simulation/Water/ChannelFlux.cs
- src/Simulation/Water/SurfaceFlux.cs
- src/WaterGpu/water_step.glsl
- src/Simulation/Water/DepthCubeRoots.cs (solo comentario)
Tests: `tests/Simulation.Tests/Water/ChannelFluxTests.cs` (o el que cubra hoy `ChannelFlux`), `ChannelFidelityTests.cs`, `ChannelNarrowTests.cs`; `tests/WaterGpu.Harness/`.

## Fuera de alcance
- La salida libre en la boca ([037](historia-037-la-boca-en-f1-y-en-la-gemela.md)). Otra rugosidad para la acequia: usa la del terreno, como hoy.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba.

## Qué cambia en el hash, la huella y el soak
Solo con acequias. Sin ellas, el mismo hash.

## Dependencias
- Depende de: 034.
- Desbloquea: 037 y 032.
- En serie con: 010, 012a y 038 (`water_step.glsl`, tests de fidelidad).

## Evidencias
**Tipo**: Lógica · **Exigido**: tests y arnés en verde; el test antes que la implementación; revisión de sombreadores.

**Fallo inicial** (`dotnet test tests/Simulation.Tests -c Release --filter FullyQualifiedName~ChannelFluxTests`, commit `1739df91a`): los 5 casos de `TheSteadyFlowOfAChannel_IsSlowedByItsWallsToo` con `Assert.InRange() Failure`: 0,2 × 0,2 → 21,41 L/s (10,3); 0,5 × 0,3 → 105,2 (62,2); 1 × 0,3 → 210,4 (154); 1 × 1 → 1.565 (752); 0,2 × 1 → 313 (63,3).
En la GPU, con la gemela ya cambiada y el sombreador no: `channel-water-narrow: FAIL - one step leaves 3 units apart in a cell and a channel flow 9,40E-004 m²/s apart`; lo mismo `wide` y `straight0`.

**Verde final** (2026-12-30): `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio; rápidas de `TheGrass.sln`, 0 fallos (Presentation 3.749, Simulation 11.702 y 1 omitido); lentas de `Water` en Release (`ChannelNarrowTests`: 53 pasan, 5 omitidos); arnés, 14 casos `channel-water-*` en PASS; SimCli `--seed 1 --days 1`, `53c88b320adbd892` a las 12:00.

### Referencias de `ChannelFidelityTests` (0,5 × 0,3 m, a 225 m)
| | Llegada | Almacenado |
|---|---|---|
| S-7c, sin paredes (antes) | 11 min | 28,7 m³ |
| Con paredes, `straight0` con 32 subpasos (8 ×) | 13 min | 34,9 m³ |

La de 1 m, solo anotada: 10 min y 55,8 m³ antes; 12 min y 62,5 m³ ahora.

### Qué cambia en las listas de la 034
- **Temblor**: la lista queda vacía y se quita (también el de 1 × 1 a 0,003, que iba para la 050).
- **Caudal**: sale el de 0,2 × 0,2 llana; quedan 6, a 0,02.
- **Altura**: salen los 67 de por debajo de 0,02 y 2 de 0,2 × 1 a 0,02; quedan 20.
- **Llegada**: de 28 a 18, todos a 0,02.
- **Courant**: entra 0,2 × 0,2 a 0,003, 45°, 80 %.

### Decisiones propias
- **Un caso nuevo por encima de Courant 1** `[PREGUNTA: aplicada la recomendada]`: 0,2 × 0,2 a 0,003, 45°, 80 % da **1,004** (antes 0,99) en la cara de la cabecera, mientras se llena, con los 2 subpasos que salen de la altura del paso anterior. Con paredes el agua va más lenta y la cabecera tarda más en llenarse, así que cae fuera de los 10 primeros segundos. Se anota como los otros fallos de Courant (destino: 037, con la boca real), con lista propia `LaterCourant`; la tolerancia no se toca. La alternativa era cambiar el planificador, fuera de esta historia.
- Las raíces del factor salen de `DepthCubeRoots` como cociente (ancho y perímetro mojado son unidades enteras de altura); la GPU saca la raíz del cociente.
- Arnés: la de 0,2 × 0,2 lleva 4 L/s y corre 1 h; la de 1 × 1, 300 L/s y 20 min.

- **Acequia inundada** (hallazgo 1 de r1155) `[PREGUNTA: aplicada la recomendada: la pared cuenta solo hasta el terreno, nunca menos de 0]`. Con la «altura» literal del ADR-0020, excavar una acequia bajo 1 m de agua quitaba hasta un 14 % del caudal. Texto propuesto para la nota del 2026-12-29 del ADR-0020 (aprobado; no se ha tocado): «radio hidráulico `ancho × altura / (ancho + 2 × pared)`, con `pared = min(altura, hondo de la cara)`, nunca menos de 0».
- El caso inundado del arnés lleva 0,3 m de agua, no 1 m: con 1 m, el mismo campo **sin** acequia ya deja 3 unidades de diferencia por redondeo de la lámina (límite, 2). La tolerancia no se toca.

### Arreglos tras la revisión r1155
**Fallo inicial** (test en un commit anterior, Release): los 4 casos de `TheWallsOfAFloodedChannel_EndAtTheGround` con `Assert.InRange() Failure`, bajo 1 m de agua: 0,5 × 0,3 → 359 L/s (716 ± 2 %); 0,2 × 0,2 → 76,7 (204); 0,2 × 1 → 131 (201); fondo 0,1 m sobre el terreno → 237 (656). Arnés `channel-water-flooded` con el sombreador sin arreglar: `one step leaves 9 units apart in a cell and a channel flow 4,71E-003 m²/s apart`.

**Verde final**: (2026-12-30, código en `25ac39934`): tests `Water.Channel*` en Release, lentos incluidos: 171 pasan y 5 omitidos (los fallos conocidos siguen siendo los mismos); otras 21 lentas de `Water`, en verde; rápidas de `TheGrass.sln`: Presentation 3.749, Simulation 11.706 y 1 omitido, 0 fallos; `dotnet format` limpio. Arnés: los 16 casos `channel-water-*` en PASS; `flooded`, 1 unidad y 1,5e-7 m²/s en un paso. SimCli con río, semilla 1, día 1: `53c88b320adbd892` (12:00) y `0c6d60f624eafa2c` (24:00), sin cambios.

### Deuda
`comprobar-deuda.ps1`: ninguna EXACTA. CARPETA TD-434, TD-452, TD-485 y TD-490: su disparador no se cumple (ni molino, ni lluvia en el resumen, ni reparto del paso de GPU).

## Revisión de código
- `godot-shaders-specialist` (2026-12-30, solo lectura, sobre `da27ab3db`): **APROBADA**; un menor (comentario atrasado de `DepthCubeRoots`), arreglado.
- Revisión independiente (r1155, `previa-r1151-paredes.md`, sobre `44199117c`): CON DEFECTOS, 2 hallazgos (medio: paredes por encima del terreno; menor: dos comentarios largos). Los dos arreglados; falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tarea interna, no visible
