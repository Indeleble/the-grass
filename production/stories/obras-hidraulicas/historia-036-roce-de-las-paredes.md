# Historia 036: El agua de la acequia roza también con las paredes (gemela y GPU)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Bloqueada (034)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: creada)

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
En la cara con canal, el rozamiento se multiplica por `((ancho + 2 × altura) / ancho)^(4/3)`. La lámina sobre el terreno no cambia. Sale de poner el radio `ancho × altura / (ancho + 2 × altura)` en Manning.

## Criterios de aceptación
- [ ] Test antes de `ChannelFlux`, con altura constante, régimen y pendiente 0,003 (aserción que falla: 0,2 × 0,2 lleva unos 21 L/s y se esperan 10,3 ± 2 %). Casos, también ± 2 %: 0,5 × 0,3 → 62,2 L/s; 1 × 0,3 → 154; 1 × 1 → 752; 0,2 × 1 → 63,3.
- [ ] El criterio de altura de la 034 pasa sin `Skip`: curva de remanso ± 10 %, con pendientes por debajo de 0,02. El tramo de 0,02 lo frena el tope de un cuarto y es de la [050](historia-050-el-tope-frena-la-acequia-en-pendiente.md) (revisión r1146). Los demás de la 034 siguen en verde.
- [ ] La 0,2 × 0,2 llana a 45° y 5 % deja de temblar (2,7 mm, límite 2) y asienta el caudal (−10 %) (obras 034; sin medir que las paredes basten).
- [ ] Una cara sin canal da **exactamente** lo mismo que hoy: los tests del agua sin acequias no cambian ningún valor.
- [ ] El factor se calcula igual en la gemela y en la GPU, con la tolerancia de paridad de `channel-water-straight0`, en una de 0,2 × 0,2 y otra de 1 × 1.
- [ ] `ChannelFidelityTests`: las referencias de S-7c (llegada 11 min a 225 m, 28,7 m³) se midieron sin paredes. Se sustituyen por las nuevas, medidas con 8 veces más subpasos, y la ficha anota las dos. Las tolerancias no se tocan.
- [ ] Coste: el paso de la gemela y de la GPU con 200 acequias no sube más del 2 % `[PREGUNTA: aplicada la recomendada]`. Con la máquina ocupada, queda pendiente en reposo.
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 3 (≤ 5), o 4 si la raíz del factor sale de la tabla.
- src/Simulation/Water/ChannelFlux.cs
- src/Simulation/Water/SurfaceFlux.cs
- src/WaterGpu/water_step.glsl
- src/Simulation/Water/DepthCubeRoots.cs (solo si hace falta)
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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
