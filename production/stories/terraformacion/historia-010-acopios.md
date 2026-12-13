# Historia 010: Acopios

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada — no cabe tal como está escrita: necesita cambios en `World/Terrain` y más de 6 archivos (ver «Comprobación contra main»)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-010-acopios
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-24i, CA-24l, CA-29a, CA-29b, CA-29c, CA-29d, CA-29f, CA-69a, CA-69b, CA-69c, CA-93b, CA-93f, CA-93g, CA-94g
**Requisitos**: TR-terra-002
**ADR**: ADR-0005 y ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), ocupación; ADR-0015 (estado: aprobado), índices espaciales; ADR-0029 (estado: aprobado), raíz de composición
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos; ocupa celdas.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: dejar o sacar de un acopio con agua.
- Límite: `stockpile_capacity_m3`.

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
- **La celda libre más cercana** se pide por una interfaz inyectada (`INearestFreeCell`), con un doble en los tests sobre `Indexing/NearestSearch` (ya existe). Así esta historia no espera a `recursos-y-materiales/historia-013`, que está **Bloqueada**; cuando se desbloquee, la implementación real la sustituye sin cambiar la historia.
- `StockpileCommands.cs` declara los comandos de colocar, vaciar y retirar (IDs propuestos al glosario) y su `Register`; los códecs van en `StockpileCodecs.cs`. El registro real sigue ADR-0029.

## Fuera de alcance
- Reservas (011); transporte; vaciado por obra de plantas y montones (024).

## Archivos
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- src/Simulation/World/Terraforming/StockpileCodecs.cs
- src/Simulation/World/Terraforming/INearestFreeCell.cs
- tests/Simulation.Tests/World/Terraforming/StockpileTests.cs

## Comprobación contra main (2026-12-13, sesión r92-tierra)
No se ha empezado. Lo que falta:
1. **Ocupación.** La rejilla no tiene forma de marcar una celda como no recorrible por una entidad: `CellOccupancy` solo tiene `NoSowing`, `NoBuilding` y `ChannelCell`, y `TerrainEdit` no tiene ninguna edición de ocupación. `TerrainGrid` es el único que la escribe (ADR-0008 D8), así que el criterio «un acopio con contenido no se puede recorrer» necesita `CellOccupancy.cs`, `TerrainEdit.cs`, `TerrainEditor.cs` y `TerrainGrid.cs`, que no están en esta historia.
2. **Tamaño.** Con esos 4 y los 5 de la lista son 9 archivos, sin contar los de test (máximo 6).
3. **Tierra como recurso.** El lote de `earth` lleva sumas de `organic_matter_pct` y `ph`, y el sistema de suelo aún no existe: esos valores tienen que llegar por una interfaz inyectada (con doble en los tests).

**Propuesta** `[PREGUNTA]`: partir en dos. 010a: edición de ocupación por entidad en la rejilla (los 4 archivos de `World/Terrain`). 010b: el resto de esta historia, sobre 010a, con la interfaz de los valores de suelo en `INearestFreeCell.cs` o junto a `StockpilePlacement.cs`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-006-encargos-como-estado.md y production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md (la celda libre más cercana, inyectada; `recursos-y-materiales/historia-013` ya no bloquea)
- Desbloquea: historias 011, 013, 024 y 026 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
