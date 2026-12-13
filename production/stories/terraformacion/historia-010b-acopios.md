# Historia 010b: Acopios

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (no cabe en 6 archivos; ver «Comprobación de preparación»)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-010b-acopios
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Origen**: partición de la historia 010 (D51, `production/informes/decisiones-2026-12-12.md`).
**Condición previa**: reclamar `src/Simulation/World/Terraforming/`, `src/Simulation/Resources/` y sus carpetas de tests.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-24i, CA-24l, CA-29a, CA-29b, CA-29c, CA-29d, CA-29f, CA-69a, CA-69b, CA-69c, CA-93b, CA-93f, CA-93g, CA-94g
**Requisitos**: TR-terra-002
**ADR**: ADR-0005 y ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), ocupación; ADR-0015 (estado: aprobado), índices espaciales; ADR-0003 (estado: aprobado); ADR-0029 (estado: aprobado), raíz de composición
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos; ocupa celdas.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: dejar o sacar de un acopio con agua.
- Límite: `stockpile_capacity_m3`.
**Comprobado en el código (2026-12-13)**: `TerraformingDefinition` da `StockpileCapacity` y `StockpilePreparation`; `earth` pide `organic_matter_pct` y `ph`; existen `SiteKind.Storage`, `resources.set_storage_availability` y `Indexing/NearestSearch`. Ningún código de producción crea ni retira un sitio de almacenamiento: `ResourceSites.Create` y `Retire` son internos y de recursos, así que hace falta una puerta pública en `Resources` (`StorageSites.cs`). `ITerrainEditor` solo puede llegar a manejadores de comandos (`TerrainEditorArchitectureTests`).

## Criterios de aceptación
- [ ] CA-29a: sin acopio se crea uno automático en el punto libre más cercano fuera de huellas, edificios, caminos y agua.
- [ ] CA-29b, CA-29c: reparto por cercanía; empate por identificador; lo que no cabe, al siguiente.
- [ ] CA-29d: el automático vacío y sin reservas desaparece; el del jugador se queda.
- [ ] CA-24i, CA-24l: celda libre y no colocar sobre un almacenamiento.
- [ ] Un acopio con contenido no se puede recorrer: marca su celda en la ocupación de la rejilla.
- [ ] CA-29f: la tierra de la excavación de una acequia (doble de obras hidráulicas) nace como acopio junto al tramo.
- [ ] CA-69a, CA-69b y CA-69c: preparar un acopio cuesta `horas_preparar_acopio` (el automático las suma al tramo que lo crea); vaciarlo lleva su contenido al siguiente por cercanía; retirarlo solo si está vacío y sin reservas.
- [ ] CA-93b, CA-93f y CA-93g: un acopio con agua (70 mm entra, 50 mm sale, con el fixture de CA-19) no prepara, no recibe ni entrega; el excedente va al siguiente sin agua.
- [ ] CA-94g: un acopio dentro de la huella de un encargo sin terminar no recibe excedente.

## Notas de implementación
- El agua se pregunta por una interfaz inyectada; la real llega con la historia 017.
- **La celda libre más cercana** se pide por `INearestFreeCell`, con un doble en los tests sobre `Indexing/NearestSearch`. No espera a `recursos-y-materiales/historia-013`.
- **Valores de suelo de la tierra** (`organic_matter_pct`, `ph`): el sistema de suelo no existe; llegan por otra interfaz inyectada, con doble. Las tres interfaces van en `StockpilePorts.cs`.
- La celda se cierra y se abre con la edición de ocupación de la 010a. `[PREGUNTA: aplicada la recomendada]` En esta historia todo cambio de contenido de un acopio pasa por comandos de terraformación, que ponen al día la ocupación; cuando el transporte mueva contenido, su historia usa los mismos comandos.
- `StockpileCommands.cs` declara los comandos (IDs propuestos al glosario) y su `Register`; los códecs van en `StockpileCodecs.cs`. El registro real sigue ADR-0029.
- El estado expone las celdas que deben estar cerradas, para que la 022 las reconstruya al cargar.

## Fuera de alcance
- Reservas (011); transporte; vaciado por obra de plantas y montones (024).

## Archivos
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- src/Simulation/World/Terraforming/StockpileCodecs.cs
- src/Simulation/World/Terraforming/StockpilePorts.cs
- src/Simulation/Resources/StorageSites.cs (crear y retirar un sitio de almacenamiento desde su dueño)
- tests/Simulation.Tests/World/Terraforming/StockpileTests.cs

6 archivos de 6, sin contar el de test. Si no cabe (la tierra que sale de `ApplySegmentHandler` o las horas que se suman al tramo piden tocarlo), se para y se consulta.

## Comprobación de preparación (2026-12-13, sesión r97-tierra)
**NEEDS WORK**: se cumple la condición de parada de «Archivos».
- **Tierra que sale del tramo:** `ApplySegmentHandler.Apply` descarta los volúmenes que devuelve `editor.Apply`. Sin tocarlo, ningún excedente real llega a un acopio (CA-29a, b, c, CA-93g, CA-94g).
- **Horas al tramo:** `Segments` solo fija `Work` al crear el tramo (`Segments.Add`). Sumar la preparación del automático (CA-69a) pide tocar `Segments` y `WorkOrders`. Además, el excedente se conoce al terminar el tramo, cuando su trabajo ya está hecho: hay que decidir si las horas se prevén al confirmar o empezar.
- Con esos tres archivos serían 9.

**Propuesta (sin aplicar; decide el usuario):**
- **010b-1**, acopios del jugador, en los 6 archivos actuales: colocar, preparar, vaciar, retirar, agua y ocupación (CA-24i, CA-24l, CA-29d, CA-69a del jugador, CA-69b, CA-69c, CA-93b, CA-93f y el criterio de paso).
- **010b-2**, excedente de las obras: reparto y acopio automático (CA-29a, b, c, f, CA-93g, CA-94g, CA-69a del automático), con `ApplySegmentHandler`, `Segments` y `WorkOrders`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-010a-ocupacion-en-la-rejilla.md (pendiente), production/stories/terraformacion/historia-006-encargos-como-estado.md (implementada), production/stories/terraformacion/historia-009-balance-de-tierra.md (implementada) y production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md (implementada)
- Desbloquea: historias 011, 013, 024 y 026 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
