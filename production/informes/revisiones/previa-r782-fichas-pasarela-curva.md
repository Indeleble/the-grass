# Revisión previa: r782, fichas de la pasarela y del modo curva

Alcance: `main...sesion/r782-fichas-pasarela-curva` (`98a8f9e7`, 27 fichas, sin código). Solo lectura, sin `dotnet` ni `validar-docs.ps1` (la rama no está sacada en este worktree).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 0

## Contrastado contra el código, sin defecto
- Repartibles: 029c-1 (3 archivos, sección a versión 2), 029d-1 (5; `types.schema.json` no admite hoy `footbridge`), 041 (5; el desfase marca/tramo de `PlanMarkBuilder.cs:68-73` es real), 041c (2) y 029g (3; los 9 códigos coinciden con `FootbridgePlan.cs:29-62`).
- Pasarela y modo curva no se salen del MVP ni contradicen lo aprobado (M y X están libres en `controls.jsonc`). Que el modo curva entre lo confirma el usuario (`plan-mvp-2026-12-24.md:142`, recomendado sí).

## Hallazgos
1. **Medio.** `historia-111-trazar-una-pasarela-en-el-valle.md:21`: depende solo de la 110, pero la 110 dice que sin reglas de pasarela el trazo no se ensambla, y en la partida no las hay (`RoadPlan.cs:71`, `Footbridge => null`) hasta montaje 031a.
   - Escenario: se reparte la 111 tras la 110; los tests con dobles pasan y la captura del plano sobre el cauce es imposible.
   - Arreglo: añadir montaje 031a a sus dependencias.
2. **Medio.** `historia-010d-1-...:23` deja el montaje de `RoadSurfaceCells` «a la vegetación», pero `vegetacion/historia-029-...:29` solo le pasa `IRoadDecks` «si caminos 010d ya está hecha», y 031a no lo recoge. Se pierde la mitad de CA-H010d-R4 («la raíz se lo da»).
   - Escenario: la 029 se hace antes que la 010d-1; nadie vuelve a montar `IRoadDecks` y bajo el tablero no crece hierba.
   - Arreglo: un criterio con test para la que vaya última (029 o 010d-1/031a) y cambiar «010d» por «010d-1» en las fichas 026 y 029 de vegetación.
3. **Menor.** `historia-031a-...:10` no conserva el criterio de la 029d «cambiar cada valor de `data/` cambia el campo de `RoadFootbridgeRules` (un caso por campo)»; CA-MON031-1 solo prueba el acopio.
   - Escenario: la raíz monta la separación de pilares en lugar de la altura libre y ningún test falla.
   - Arreglo: devolver ese criterio a 031a.
4. **Menor.** `historia-110-...:20`: el recuento de 5 no incluye `PlanHistory.cs`. `PointPlaced` (`PlanHistory.cs:16-20`) no lleva la clase del trazo y «deshacer» la tiene que conservar.
   - Escenario: pasarela y camino, deshacer todo y rehacer: el camino puede volver como pasarela si la clase queda en `PlanContent`.
   - Arreglo: pedir ese caso como test y contar `PlanHistory.cs` (serían 6: partir), o anotar cómo se hace sin tocarlo.

## Para la principal (índices, no cuentan como hallazgo)
La tabla de `production/epics/pasarelas.md:22-28` sigue con 029c, 029d y 010d sin partir: al integrar, actualizar las épicas y pasar `comprobar-epicas.ps1`.
