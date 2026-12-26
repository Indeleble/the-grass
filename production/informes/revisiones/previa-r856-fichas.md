# Revisión previa de `sesion/r856-fichas` (r858, 2026-12-26)

Solo lectura, sin `dotnet`. Una pasada sobre `git diff main...sesion/r856-fichas`, contra el código de `42b37fe0`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## Hallazgos
1. **Medio** · `production/stories/generacion-del-mapa/historia-038-una-sola-tangente-en-grados.md`, CA-H038-1.
   La división `DetMath.Sin(radians) / DetMath.Cos(radians)` no está solo en las cinco copias citadas: también en `src/Simulation/MapGeneration/Drainage.cs:21` y `RockMarking.cs:36`, con un factor delante.
   Escenario: el test de fuentes que pide el criterio encuentra siete (no cinco) y, con los 4 archivos de la ficha, sigue en rojo con tres. Cambiar esas dos a `factor * Batter.Tangent(...)` altera el orden de las operaciones, contra CA-H038-2 y 3, y serían 6 archivos.
   Arreglo: decir en la ficha que esas dos formas `factor * Sin / Cos` quedan fuera y cómo las distingue el test.
2. **Menor** · `historia-106-hilo-de-vista-previa-con-dueno.md`, cabecera: dice «Paga: sin TD (hallazgo)», pero CA-H106-4 es de TD-368 (`Abierta`, «Espera» en `deuda-tecnica.md`).
   Escenario: al cerrar la 106 nadie cierra ni reescribe TD-368. Arreglo: citarla en «Paga» (y decir si queda cerrada).

## Fichas comprobadas (archivos y criterios)
- comandos 021 (1 archivo; `CanonicalWriter.Reset` ya existe), rejilla 014 (2 o 3): caben y son comprobables.
- 075 (4), 083 (4; `Skip` en `CurveNodeCrossTests.Network.cs:188`), 085 (3; el botón Confirmar no se desactiva), 106 (4), 117 (2; la marca y los datos de `TerrainToolSetup` sirven tal cual): caben y sus criterios son comprobables, salvo lo de arriba.
- 038: cabe tal como está escrita solo si se corrige el hallazgo 1.
- Las filas nuevas de las tres épicas coinciden con el estado de las fichas.

## Muestra de hallazgos cerrados: todos con prueba
| Cierre | Comprobado |
|---|---|
| r295 6, 7, 8 y 10 | render 032, 033 y 034 `Hecha` |
| r295 1, 2 y 13; r363 6 y 10 | CA-H028b-8, 9, CA-H036-1, R1 y R2 marcados |
| r322 7 | `RoadNetworkPublisher.cs:42` |
| r322 16 | `RegionMirror.cs:97-125` |
| Conversión a `PlanSummary`; subherramientas | `RoadToolFeed.cs:187`; `ToolPanel.cs:193` |
| r730 (región antes de confirmar) | `RoadToolFeed.cs:106-112`; `RoadPlanController.cs:81` |
| r739 1 | `TerrainPlanController.cs:392-397` |
| r357 m1; r363 7; P72-1 | TD-466, 468, 477, 480, 496, 519 y 530 `Cerrada` |
| r436 m1; H9; H5-H7 | ADR-0027:128; `INFORME.md:47-49`; las cuatro épicas existen |
