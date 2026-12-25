# Revisión previa: sesion/r769-fichas-mvp (c067ffe1, solo texto)

Sesión r771, solo lectura, sin `dotnet` ni subagentes. Filtro sin modelo: `validar-docs.ps1` 0 errores; `comprobar-epicas.ps1` 1 desfase (ver «Para la principal»).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 0

## Hallazgos
1. **Medio.** `historia-075-…md:4` pasa a `Lista` sin la pasada de `qa-tester`, que la regla exige **antes** de `Lista` en historias de núcleo (`sesiones.md`, «Revisión independiente», 2) y que la propia ficha pide (`## Casos de prueba`). `historia-054-…md:3` (Capa Núcleo) pasa de `Bloqueada` a `Lista` con un criterio nuevo (CA-H054-4) también sin ella. Escenario: se reparten con criterios que nadie ha comprobado. Arreglo: pasar `qa-tester`, o dejarlas en un estado que no sea `Lista` hasta entonces.
2. **Menor.** `deuda-tecnica.md`, TD-488 y TD-489: Prioridad `Media`; la convención (`sesiones.md`, «Deuda», 3; ver TD-487) es `Lista (historia 054 de hidrología)`. TD-489 sigue diciendo que el fallo es que `Load` no deshace las cotas y lista `CpuWaterSolver.cs`, pero la 054 dice que eso es correcto, que la gemela no cambia y que el defecto es la GPU: reescribir descripción y quitar el archivo (si no, `comprobar-deuda` avisa donde no toca).
3. **Menor.** TD-467 dice «Lista tras la 079b y la 079»; la ficha 075 añade la **074** (comparten `SectionResolver.cs` y `RoadPlanTopology.cs`). Igualar.
4. **Menor.** Texto: en 075, P1 y P3 quedan con minúscula tras el «?» y leídas como pregunta sin verbo de respuesta («Aplicado: …»); en 097 la cabecera «Última actualización» sigue en 2026-12-24 (r741) tras el recuento de r769.

## Comprobado contra el código (b835dc46)
- **Recuentos, todos correctos:** 068 = 1 (`RoadPlanPieces.cs:255-297`; `RoadPlanEvaluator.cs` reclamado por r691); 074 = 4 (`SectionEnds.cs:151-189`); 075 = 3 (`FindReused` en `RoadPlanTopology.cs:254`; a recontar tras 079b y 079, como dice); 096 = 3 (`TrenchSight.cs:65`, `TerrainPlanController.cs:85`, `TerrainToolNode.cs:236`; `Redraw` admite `pending`); 097 = 4 (338 y 311 líneas; bloque `ValleyView.cs:220-309`); 104 = 1 (`WorkOrderFingerprint.cs:29`; `OrderFingerprint` cubre trabajo, huella, volúmenes y muros; ningún test de terreno espera `Differs` solo por coste); 105 = 4 (`HostedGame.cs:39`; tres tests construyen `RoadToolWorld`); 046b = 3; 054 = 1 (`GpuWaterSolver.cs:158-159`: las cotas van tras las fuentes, sin `try`).
- **TD-492 resuelta:** `RiverlessWaterSolver` (`SessionWater.cs:120`) y `DryRiverSolver` (`SessionFixture.cs:99`) usan `WithoutRiver()`, que es `this with { RiverInflows = [] }` (`WaterStepInput.cs:206`). Descartar montaje 038 es correcto.
- **Destinos comprobables:** TD-488 → CA-H054-1 a 3; TD-489 → CA-H054-4; TD-467 → CA-H075-1 a 6. Quedan apuntadas porque esperan historias sin ejecutar (052; 079b, 079 y 074).
- 056: la decisión «mediana» concuerda con CA-H056-5, ya marcado con las medianas.

## Para la principal (índices, no es de la rama)
`epics/herramientas-de-trazado.md`: la fila 075 no dice `Lista` (actualizar con el estado que quede tras el hallazgo 1).
