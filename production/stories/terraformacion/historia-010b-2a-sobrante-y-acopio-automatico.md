# Historia 010b-2a: Sobrante de las obras y acopio automático

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r103-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Origen**: partición de la historia 010b-2 (D54, `production/informes/decisiones-2026-12-12.md`), que venía de la 010b (D52).
**Condición previa**: reclamar `src/Simulation/World/Terraforming/`, `src/Simulation/Resources/` y sus carpetas de tests.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 5 y 11
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-24i, CA-29a, CA-29b, CA-29c, CA-29d, CA-29f, CA-93g (la parte del corte), CA-94g
**Requisitos**: TR-terra-002
**ADR**: ADR-0006, ADR-0008 y ADR-0015 (estado: aprobado); ADR-0003 (estado: aprobado); ADR-0029 (estado: aprobado)
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos; la celda libre más cercana se busca en un índice espacial.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: perder tierra o piedra; dejarla en un acopio con agua.
- Límite: `stockpile_capacity_m3`.
**Comprobado en el código (2026-12-13)**: `ApplySegmentHandler.Apply` descarta los volúmenes que devuelve `editor.Apply`. Ningún código de producción construye aún `ApplySegmentHandler` (solo los tests): su parámetro nuevo no toca la raíz. La tierra pide los atributos `substrate`, `soil`, `organic_matter_pct` y `ph` (`data/resources/resources.jsonc`).

## Criterios de aceptación
- [ ] CA-29a: sin acopio se crea uno automático en el punto libre más cercano al centro del tramo, fuera de la huella de todo encargo sin terminar (también el propio), de edificios, de caminos y del agua.
- [ ] CA-24i: una celda con lámina de 49 mm es libre y una de 50 mm no; una con un montón con agua nunca lo es.
- [ ] CA-29b, CA-29c: reparto por cercanía; empate por identificador; lo que no cabe, al siguiente o a un automático nuevo.
- [ ] CA-93g (corte) y CA-94g: el excedente salta los acopios con agua y los que están en la huella de un encargo sin terminar.
- [ ] CA-29f: la tierra de la excavación de una acequia (doble de obras hidráulicas) nace como acopio junto al tramo.
- [ ] CA-29d: el automático vacío y sin reservas desaparece; con una reserva pendiente, no; el del jugador se queda.
- [ ] Al aplicar un tramo de corte, lo excavado queda en acopios, por sustrato y con suelo o sin él: la cantidad que entra es exactamente la que sale del terreno; la roca entra como piedra.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` Hasta la 011 los rellenos no retiran tierra de los acopios, así que **todo** lo cortado pasa por un acopio (lo comprometido también espera en él, regla 4).
- `[PREGUNTA: aplicada la recomendada]` El automático nace preparado: su preparación va en las horas del tramo que lo crea (las suma la 010b-2b).
- El reparto se hace antes de dar el encargo por terminado, para que su propia huella siga excluida.
- La celda libre se pide por `INearestFreeCell(origen, condición)`, con un doble en los tests sobre `Indexing/NearestSearch`; huella de encargos y lámina de agua son condiciones de producción. No espera a `recursos-y-materiales/historia-013`.
- Los valores de suelo de la tierra (`organic_matter_pct`, `ph`) llegan por otra interfaz inyectada, con doble: el sistema de suelo no existe.
- Lo excavado es una entrada de recursos y queda anotada en la auditoría (`IResourceAudit`).
- Las interfaces nuevas se declaran en `StockpileSurplus.cs`.

## Fuera de alcance
- Previsión de horas (010b-2b). Reservas y tierra comprometida (011). La parte de CA-93g sobre un encargo cancelado con tierra en camino (015). Afloramientos (013). Vaciar un acopio pisado (026).

## Archivos
- src/Simulation/World/Terraforming/StockpileSurplus.cs (nuevo: reparto y automático)
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/Resources/StorageSites.cs
- tests/Simulation.Tests/World/Terraforming/StockpileSurplusTests.cs

6 archivos de 6, sin contar el de test. Si no cabe, se para y se consulta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-010b-1-acopios-del-jugador.md (implementada), production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md (implementada) y production/stories/terraformacion/historia-009-balance-de-tierra.md (implementada)
- Desbloquea: historia 010b-2b y las historias 011, 013, 024 y 026 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
