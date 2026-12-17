# Historia 022b: Guardado de acopios y afloramientos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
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
- [ ] CA-T022b-1: `Stockpiles` implementa `ISavableState`. GIVEN un acopio del jugador sin preparar, uno preparado y mojado y uno automático WHEN se exporta e importa THEN celdas, sitio, preparado, mojado y automático son iguales y el hash es el mismo.
- [ ] CA-T022b-2: tras cargar, el siguiente acopio creado recibe el mismo identificador que sin guardar.
- [ ] CA-T022b-3: `LiveOutcrops` implementa `ISavableState` con su `SystemId` propio. GIVEN un afloramiento cortado en parte y otro agotado WHEN se exporta e importa sobre una instancia hecha de la misma generación THEN el volumen vivo de cada uno es el mismo y el agotado sigue agotado.
- [ ] CA-T022b-4: la referencia de roca **no** se guarda: la sección no contiene ni celdas ni bases, y tras cargar `BaseOf` devuelve lo de la generación.
- [ ] CA-T022b-5: una sección que nombra un afloramiento que la generación no tiene se rechaza con `InvalidDataException`.
- [ ] CA-T022b-6: el hash de `Stockpiles` no cambia respecto a `main`; el de `LiveOutcrops` se escribe en orden estable (el de generación), sin iterar diccionarios.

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

## Dependencias
- Depende de: ninguna sin hacer. Puede ir en paralelo con la [022a](historia-022a-guardado-de-encargos-tramos-y-muros.md): no comparten archivos.
- Desbloquea: [montaje 020b](../montaje/historia-020b-terraformacion-montada.md), 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
