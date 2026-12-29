# Historia 034: Medir el agua en acequias de 0,2 a 1 m (gemela)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración (medida; sin código de producción)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: creada)

## Contexto
**Origen**: el usuario quiere acequias de 0,2 a 1 m de ancho y de hondo (2026-12-29). Por debajo de 0,5 m no hay ninguna medida. Se mide con el código real antes de cambiar nada más; los criterios se fijan aquí, antes de medir. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §4 y «Aplicación y correcciones».
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2, 3 y 9.
**Pruebas**: CA-55 y CA-57.
**Requisitos**: TR-agua-012, TR-agua-015.
**ADR**: ADR-0020 (aprobado), D1, D4 y nota del 2026-12-29; ADR-0001 (aprobado), D4 y D7.
**Ensamblados**: tests de Simulation · **APIs de Godot**: las del arnés, solo en la última medida

### Qué hay hoy (leído en el código)
- `ChannelTestSolver` y `ChannelFidelityTests` montan una acequia con cualquier ancho y hondo; las referencias son las de S-7c (0,5 m).
- `ChannelFlux` y `SurfaceFlux.Inertial` no cuentan las paredes: la altura saldrá baja. Es el fallo que arregla la 036.
- Con pendiente 0, lo que mueve el agua es la inclinación de su superficie. En una de 0,2 m, un escalón de nivel son 0,25 mm (0,35 mm a 45°).

## Montaje
Secciones 0,2 × 0,2, 0,2 × 1, 0,5 × 0,3, 0,5 × 0,5 y 1 × 1 m; pendientes 0, 0,001, 0,003 y 0,02; a 0° y 45°; 200 m, seca al empezar, aporte en la cabecera y salida libre al final. Caudales del 5, 25 y 80 % de la sección llena. Con pendiente, la sección llena es la de Manning con paredes; **con pendiente 0, el mayor caudal que cabe en 200 m**: 3,1, 45, 23, 56 y 493 L/s `[cálculo]`. Subpasos, los del planificador de la 010.
Duración: 2 h con pendiente. Con pendiente 0, hasta que el caudal a 150 m cambie menos del 1 % en 30 min, con tope de 12 h (la de 0,2 × 0,2 al 5 % tarda 2–3 h solo en llenarse).

## Criterios de aceptación
- [ ] (revisión de la 010) Acequia cerrada de 60 caras de 1,41 m, 1 m de ancho, 1,2 m de hondo y 1 m de agua: Courant ≤ 1 en 120 pasos y 0 unidades fuera de la zanja. Anotar también el caso de un aporte grande de golpe en la cabecera (llegó a Courant 3,9 sin el factor).
Cada criterio es un test con sus casos; el informe da la medida de todos, cumplan o no.
- [ ] **Temblor en llano, lo primero** (es el caso por defecto): en los 300 últimos pasos, la superficie a 50, 100 y 150 m se mueve ≤ 2 mm o ≤ 5 % de la altura, lo mayor.
- [ ] Caudal de régimen a 50, 100 y 150 m: el aporte ± 5 %. Un caso de pendiente 0 que llegue al tope de 12 h sin régimen es un fallo, no un caso omitido.
- [ ] Altura de régimen: a 50, 100 y 150 m, con todas las pendientes, ± 10 % de la curva de remanso con fondo y paredes, calculada desde la salida; `Skip` hasta la 036, anotando cuánto falla. El cálculo de la curva tiene su propio test: pendiente 0, 0,5 m y 0,03 m³/s: 0,29 ± 0,01 m con 100 m y 0,24 ± 0,01 con 50.
  `[PREGUNTA: aplicada la recomendada: curva de remanso. CA-57 pide Manning con pendiente 0,003, que en 200 m no se cumple aunque el modelo sea exacto (1 × 1 al 80 %: −21 % a 150 m); falta el sí del usuario para corregirla]`
- [ ] Llegada a 150 m (primer paso en que el caudal a 150 m alcanza la mitad del aporte): ± 15 % frente a la misma prueba con 8 veces más subpasos.
- [ ] Balance de masa exacto a la unidad, 0 celdas negativas y mismo hash con 1 y 16 hilos (un caso por sección).
- [ ] Courant ≤ 1 en todas las caras con el N de la 010.
- [ ] Pendiente 0,02 con 0,2 m: se anota si el tope de un cuarto del agua de la celda frena el caudal (dato; si el caudal baja más del 5 %, falla el segundo criterio).
- [ ] **GPU, en el valle** (tras la 012a; si no está, queda pendiente en esta ficha): con 200 m de acequia de 1 × 1 llena, el agua cuesta ≤ 4 ms por fotograma (`gpu_budget_ms_per_frame`).

## Si un criterio no se cumple
No se ajusta la tolerancia. Si 0,2 m falla en temblor o llegada, la sesión para: se propone subir el mínimo a 0,3 m y **decide el usuario**.

## Archivos
Producción: 0 (≤ 5).
Tests: `tests/Simulation.Tests/Water/DitchSizeTests.cs` (nuevo, `Slow`) y `tests/Simulation.Tests/Water/BackwaterCurve.cs` (nuevo, la curva de referencia).

## Fuera de alcance
- El roce de las paredes ([036](historia-036-roce-de-las-paredes.md)), la boca ([037](historia-037-la-boca-en-f1-y-en-la-gemela.md)), las uniones ([032](historia-032-uniones-de-acequias-con-agua.md)).

## Deuda
- Los `Skip` se quitan en la 036, que lo tiene como criterio.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 010.
- Desbloquea: 036.

## Evidencias
**Tipo**: Integración · **Exigido**: tabla de medidas y tests en verde. Sin implementación: se rompe el código a propósito (caudal de canal a la mitad; escalón de nivel de 5 mm) y se anota qué aserción cae. Las roturas no se dejan en ningún commit.
**Fallo inicial** (lo rellena /dev-story, con las aserciones de las roturas):
**Verde final** (lo rellena /dev-story, con la tabla):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
