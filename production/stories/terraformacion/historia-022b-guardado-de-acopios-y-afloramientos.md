# Historia 022b: Guardado de acopios y afloramientos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r231-terraformacion-022b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 5, 7 y 16
**Pruebas**: criterios de abajo
**Requisitos**: TR-terra-002, TR-terra-009 (resuelto como «se recalcula»: la referencia no se guarda)
**ADR**: ADR-0012 (aprobado); ADR-0006 (aprobado); ADR-0029 — raíz de composición (aprobado)
**Resumen del ADR**: cada dueño guarda sus secciones; cargar y seguir da el mismo hash.
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: `Stockpiles` es `IHashableState` y no `ISavableState`. `LiveOutcrops` (`Outcrops.cs`) no es ninguna de las dos cosas y nadie lo construye en `src/`.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: nombres de sección en inglés.
- Prohibido: guardar lo derivable.

## Criterios de aceptación
- [x] CA-T022b-1: `Stockpiles` implementa `ISavableState`. GIVEN un acopio del jugador sin preparar, uno preparado y mojado y uno automático WHEN se exporta e importa THEN celdas, sitio, preparado, mojado y automático son iguales y el hash es el mismo. — `Stockpiles_come_back_as_they_were_with_the_same_hash`
- [x] CA-T022b-2: tras cargar, el siguiente acopio creado recibe el mismo identificador que sin guardar. — `The_next_stockpile_gets_the_id_it_would_have_got`
- [x] CA-T022b-3: `LiveOutcrops` implementa `ISavableState` con su `SystemId` propio. GIVEN un afloramiento cortado en parte y otro agotado WHEN se exporta e importa sobre una instancia hecha de la misma generación THEN el volumen vivo de cada uno es el mismo y el agotado sigue agotado. — `Outcrops_have_their_own_section`, `Outcrops_come_back_with_their_live_volume_and_the_spent_one_stays_spent`
- [x] CA-T022b-4: la referencia de roca **no** se guarda: la sección no contiene ni celdas ni bases, y tras cargar `BaseOf` devuelve lo de la generación. — `The_section_of_outcrops_has_ids_and_volumes_and_neither_cells_nor_bases`, `After_a_load_the_base_is_the_one_of_generation`
- [x] CA-T022b-5: una sección que nombra un afloramiento que la generación no tiene se rechaza con `InvalidDataException`. — `A_section_naming_an_outcrop_generation_has_not_is_rejected_and_changes_nothing`
- [x] CA-T022b-6: el hash de `Stockpiles` no cambia respecto a `main`; el de `LiveOutcrops` se escribe en orden estable (el de generación), sin iterar diccionarios. — `The_hash_of_stockpiles_has_not_changed`, `Outcrops_are_hashed_in_the_order_of_generation`

## Hash montado
No lo cambia por sí sola (nada de esto está en la raíz). Entra en el hash montado con [montaje 020b](../montaje/historia-020b-terraformacion-montada.md). El soak solo se compara.

## Notas de implementación
- El registro en la raíz, y construir `LiveOutcrops` con los datos de la generación, son de montaje 020b.

## Fuera de alcance
- Encargos, tramos y muros (022a). Migraciones. Conectar `LiveOutcrops.Cut` a los desmontes.

## Archivos (3 de producción)
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/Outcrops.cs
- src/Simulation/World/Terraforming/StockpilesSaving.cs (nuevo)
- tests/Simulation.Tests/World/Terraforming/StockpilesSavingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit de ida y vuelta, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StockpilesSavingTests"`, con firmas que compilan y no hacen nada: 18 fallan por aserción, 1 pasa (`The_hash_of_stockpiles_has_not_changed`, la guarda de CA-T022b-6: su valor se tomó de `WriteState` antes del cambio). Entre ellas:
- `The_next_stockpile_gets_the_id_it_would_have_got`: `Assert.Equal() Failure: Values differ / Expected: StockpileId { Value = 4 } / Actual: StockpileId { Value = 1 }`
- `Outcrops_have_their_own_section`: `Expected: "world.terraforming.outcrops" / Actual: "unnamed"`
- `Outcrops_are_hashed_in_the_order_of_generation`: `Assert.Equal() Failure: Collections differ / Expected: [2, 0, 0, 0, 9, ···] / Actual: []`
- `The_copy_for_a_background_save_of_stockpiles_writes_the_bytes_of_the_export`: `Assert.NotEmpty() Failure: Collection was empty`
- `A_section_naming_an_outcrop_generation_has_not_is_rejected_and_changes_nothing` y `A_truncated_section_of_stockpiles_is_rejected_wherever_it_is_cut_and_changes_nothing`: `Assert.Throws() Failure: No exception was thrown / Expected: typeof(System.IO.InvalidDataException)`

**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9710 pasan, 0 fallan (8233 de simulación, 1477 de presentación).
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Terraforming"`: 12 pasan, 0 fallan.
- `StockpilesSavingTests`: 19 de 19. `dotnet build TheGrass.sln` sin warnings, `dotnet format --verify-no-changes` limpio en los archivos tocados, `tools/comprobar-premisas.ps1` sin hallazgos.
- El hash de `Stockpiles` no cambia (`The_hash_of_stockpiles_has_not_changed`) y nada de esto está montado; la línea base no se ha tocado. Sin soak propio: se compara con montaje 020b.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada — la sección world.terraforming.outcrops lista todos los afloramientos de la generación, en su orden, con ID de texto, si sigue vivo y su volumen; al cargar se rechaza si falta, sobra o cambia de sitio alguno]` (`Outcrops.cs`). La alternativa, guardar solo los cortados, ocupa menos y acepta una generación con afloramientos de más.
- El hash de `LiveOutcrops` son los mismos bytes que su sección.
- La sección de acopios no nombra contenido (celdas, sitio y tres booleanos), así que no lleva lista de IDs de texto: lo que guarda cada acopio es de recursos.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Stockpiles.cs, StockpilesSaving.cs, Outcrops.cs, StockpilesSavingTests.cs
1. `Stockpiles` tiene dos codificaciones de las mismas columnas (`WriteState` para el hash y `StockpilesSaving.Write` para el guardado), como en la 022a — Consecuencia: una columna nueva añadida solo a una se perdería al cargar o quedaría fuera del hash — Propuesta: deuda (disparador: la próxima columna nueva de `Stockpiles`; unificar sin cambiar los bytes).
2. `LiveOutcrops` rechaza una sección cuyos IDs no coincidan en número y orden con los de la generación con que se construyó — Consecuencia: si montaje 020b lo construye vacío o con otra generación que la de la partida guardada, ninguna partida con afloramientos carga — Propuesta: deuda (disparador: montaje 020b; construirlo con la generación de la partida antes de importar y probar guardar y cargar montado).

## Dependencias
- Depende de: ninguna sin hacer. Puede ir en paralelo con la [022a](historia-022a-guardado-de-encargos-tramos-y-muros.md): no comparten archivos.
- Desbloquea: [montaje 020b](../montaje/historia-020b-terraformacion-montada.md), 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: la seccion de afloramientos del guardado es todo o nada.
