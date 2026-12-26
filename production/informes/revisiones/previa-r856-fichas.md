# Revisión previa de `sesion/r856-fichas` (r858, 2026-12-26; repaso tras `5890b68d`)

Solo lectura, sin `dotnet`. `git diff main...sesion/r856-fichas`, contra el código de `42b37fe0`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Hallazgo abierto
3. **Menor** · `hallazgos-abiertos.md`, fila P63-1: sigue «Abierto (menor, sin disparador…)» y «sin ficha todavía», pero la ficha 106 (`Lista`, tocada por esta rama) cita P63-1 y lo cierra.
   Escenario: `/repartir` lee el registro antes de proponer trabajo y puede escribir una segunda ficha, o al cerrar la 106 la fila queda abierta.
   Arreglo (una línea): columna de cierre «herramientas 106», estado «Abierto (Lista)».

## Hallazgos anteriores: cerrados
- 1 (medio): la 038 deja escritas las dos formas `factor * Sin / Cos` fuera y su expresión las excluye; la de `Content` pasa a la 038b. En `src/` hay cinco copias sueltas en `Simulation` y una en `Content`, como dicen las fichas.
- 2 (menor): la 106 cita en «Paga» la parte de TD-368 que cubre y lo que queda abierto.

## Fichas (archivos y criterios)
Caben en 5 archivos y sus criterios son comprobables:
- comandos 021 (1), rejilla 014 (2 o 3), generación 038 (4) y 038b (2; `Content` ya referencia `Simulation`).
- herramientas 075 (4), 083 (4 como máximo), 085 (3), 106 (4; hoy no hay `global using` en `src/Game`), 117 (2).
- Las filas nuevas de las tres épicas coinciden con las fichas.

## Muestra de hallazgos cerrados: todos con prueba en el repositorio
| Cierre | Comprobado |
|---|---|
| r295 6, 7, 8 y 10 | render 032, 033 y 034 `Hecha` |
| r322 7 | `RoadNetworkPublisher.cs:42-46` |
| Conversión a `PlanSummary` | `RoadToolFeed.cs:187` |
| Lista de subherramientas | `ToolPanel.cs:193`, `ToolSelector.cs:75` |
| r730 (recoger antes de declarar; talud en la región) | `RoadToolFeed.cs:104-112`; `RoadPlanController.cs:81` |
| r357 m1; P72-1; r363 7 | TD-466, 468, 477, 480, 496, 519 y 530 `Cerrada` |
| r436 m1 | `docs/40-decisiones/adr-0027-traduccion.md:128` |
| H5, H6 y H7 | las cuatro épicas existen |
