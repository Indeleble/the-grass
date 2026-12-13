# Historia 010b-1: Acopios que coloca el jugador

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos: ver «Condición previa»)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r101-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Origen**: partición de la historia 010b (D52, `production/informes/decisiones-2026-12-12.md`).
**Condición previa**: reclamar `src/Simulation/World/Terraforming/`, `src/Simulation/Resources/` y sus carpetas de tests.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-24l, CA-29d (la parte del acopio del jugador), CA-69a (la parte del jugador), CA-69b, CA-69c, CA-93b, CA-93f
**Requisitos**: TR-terra-002
**ADR**: ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), ocupación; ADR-0003 (estado: aprobado); ADR-0029 (estado: aprobado), raíz de composición
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos; ocupa celdas.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: dejar o sacar de un acopio con agua.
- Límite: `stockpile_capacity_m3`.
**Comprobado en el código (2026-12-13)**: 010a está en `main` (`TerrainEdit.CloseToWalking` y `OpenToWalking`); `TerraformingDefinition` da `StockpileCapacity`, `StockpilePreparation` y `UnderwaterHysteresisM`; la lámina visible es `HydrologyParameters.VisibleMinDepthM`; existen `SiteKind.Storage`, `resources.set_storage_availability`, `WorkOrders.TryGetUnfinishedAt` e `Indexing/NearestSearch`. `ResourceSites.Create`, `Deposit`, `TryWithdraw` y `Retire` son internos, así que hace falta una puerta pública en `Resources` (`StorageSites.cs`). `ITerrainEditor` solo puede llegar a manejadores de comandos (`TerrainEditorArchitectureTests`).

## Comprobación de preparación (2026-12-13, sesión r99-historias, contra `main` d225e1dc)
**READY**: criterios comprobables; especificación y ADR aprobados; dependencias implementadas; 6 archivos; las dos decisiones propias van marcadas con la recomendada. No existe aún nada de acopios en `src/`. `pruebas.md` sigue en borrador, como en el resto de la épica.

## Criterios de aceptación
- [ ] CA-24l: colocar un acopio sobre un almacenamiento se rechaza con su motivo; sobre un camino o un montón se admite. Tampoco se coloca sobre un edificio, bajo el tablero de una pasarela ni en la huella de un encargo sin terminar (regla 5).
- [ ] CA-69a (jugador): preparar un acopio cuesta `stockpile_preparation_h` de trabajo; hasta entonces no recibe nada.
- [ ] CA-69b: al vaciarlo, su contenido libre va a los demás acopios por cercanía (empate por identificador), con un doble de transporte; lo que no cabe se queda.
- [ ] CA-69c: se retira solo si está vacío y sin reservas.
- [ ] CA-29d (jugador): vacío y sin reservas, el acopio del jugador se queda.
- [ ] CA-93b: un acopio con agua se admite, pero no se prepara, no recibe ni entrega; lo que guarda sigue en las existencias.
- [ ] CA-93f: entra «con agua» con 70 mm, no con 69, sigue con 50 y sale con 49 (lámina visible 50 mm, histéresis 20 mm).
- [ ] Un acopio corta el paso mientras guarde algo y deja de cortarlo al vaciarse.

## Notas de implementación
- El agua se pregunta por una interfaz inyectada (doble en los tests). La evaluación de «con agua» es un método de `Stockpiles`: **el proceso de la fase 2 que lo llama va con la historia 017** `[PREGUNTA: aplicada la recomendada]`.
- Dónde hay edificios, almacenamientos y pasarelas lo dice otra interfaz inyectada, con doble.
- La celda se cierra y se abre con la edición de ocupación de la 010a. `[PREGUNTA: aplicada la recomendada]` En esta historia todo cambio de contenido de un acopio pasa por comandos de terraformación, que ponen al día la ocupación; cuando el transporte mueva contenido, su historia usa los mismos comandos.
- `StockpileCommands.cs` declara los comandos (colocar, preparar, recibir, vaciar y retirar; IDs propuestos al glosario) y su `Register`; los códecs van en `StockpileCodecs.cs`. El registro real sigue ADR-0029.
- El estado expone las celdas que deben estar cerradas, para que la 022 las reconstruya al cargar.

## Fuera de alcance
- Sobrante de las obras, acopio automático, CA-24i y valores de suelo de la tierra excavada (010b-2). Reservas (011). Transporte real. Absorber montones (024).

## Archivos
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- src/Simulation/World/Terraforming/StockpileCodecs.cs
- src/Simulation/World/Terraforming/StockpilePorts.cs
- src/Simulation/Resources/StorageSites.cs (crear, retirar y mover el contenido de un sitio de almacenamiento desde su dueño)
- tests/Simulation.Tests/World/Terraforming/StockpileTests.cs

6 archivos de 6, sin contar el de test. Si no cabe, se para y se consulta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StockpileTests"`, con solo firmas: fallan todos los casos (`Place_*`, `Placed_*`, `Prepare_*`, `Receive_*`, `Empty_*`, `Retire_*`, `Wet_*`, `Walking_*`, `State_*`, `Register_*`, `Codecs_*`) con `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-010a-ocupacion-en-la-rejilla.md (implementada), production/stories/terraformacion/historia-006-encargos-como-estado.md (implementada) y production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md (implementada)
- Desbloquea: historia 010b-2 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
