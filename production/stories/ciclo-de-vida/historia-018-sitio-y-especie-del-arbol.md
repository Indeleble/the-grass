# Historia 018: Sitio y especie del árbol del difunto

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Bloqueada — las épicas de vegetación y zonas (sin crear); ADR-0015 aprobado (2026-12-07) ya no bloquea
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/ciclo-de-vida-018-sitio-y-especie-del-arbol
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 19 y 20, F7, casos 6, 24 y 26
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-38, CA-39, CA-40, CA-73, CA-74
**Requisitos**: TR-ciclo-004 (sin ADR aprobado), TR-ciclo-008 (sin ADR aprobado), TR-ciclo-001
**ADR**: ADR-0015 — índices espaciales y a escala (estado: aprobado); ADR-0005 (estado: aprobado)
**Resumen del ADR**: ADR-0015 D1 decide el índice de candidatas y el punto de plantado dentro de la celda; ADR-0005 da la elección ponderada exacta.
**Versión del ADR**: ADR-0005 2026-11-30 · ADR-0015 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: candidatas = celdas libres para plantar de todas las zonas Bosque de difuntos juntas, excluidas las de `plantar` ya emitidos y a menos de `distancia_min_m` de ellos; sitio = mayor `v_celda`, empate la celda de menor índice; especie por sorteo ponderado por `v` entre las `v ≥ v_min_funeraria` en orden de id de especie (clave `funeral_species`), o la de mayor `v` si ninguna llega.
- Prohibido: elegir fuera de la zona o por distancia al hogar; rechazar o avisar de una zona de baja viabilidad; texto de previsión.
- Límite: índices y asignación ≤ 0,5 ms p99 por paso, compartidos (ADR-0015 D9, provisional).

## Criterios de aceptación
- [ ] CA-38 y CA-74: GIVEN celdas libres de v 0,9 en las celdas 12 y 7 de una zona y una celda de v 0,95 fuera de toda zona THEN se elige la 7; con dos zonas A (mejor v 0,7, con sitio) y B (0,9, llena) se planta en A y con B con celda libre de v 0,9, en B aunque A esté más cerca; empate por menor índice.
- [ ] CA-39 y CA-40: GIVEN chopo v 0,9 y taray v 0,6 con id del chopo menor THEN con la tirada 0,59 se elige el chopo (60 %), con 0,601 y con 0,99, el taray; con solo v 0,3 y 0,4 (por debajo de `v_min_funeraria`) se planta el taray.
- [ ] CA-73: GIVEN una zona cuyas celdas libres tienen todas v por debajo del mínimo THEN se planta la mejor especie en la mejor celda, sin aviso ni rechazo de la zona.
- [ ] Determinismo y coste: misma semilla, mismo resultado; el coste por muerte usa el contador de celdas libres por zona y no recorre el mapa (ADR-0015 D1).

## Notas de implementación
- Viabilidad y celda libre las da vegetación (F3 y reglas 17 y 18); las celdas de las zonas, `produccion/zonas`. Ambas por puertos de lectura.
- El árbol se planta en el centro de la celda y `distancia_min_m` se comprueba con una consulta de radio al índice espacial (ADR-0015 D1, TR-ciclo-008).

## Fuera de alcance
- Historia 019: emitir `plantar` y reservar celdas. Historia 020: pendientes.

## Archivos
- src/Simulation/Settlers/Lifecycle/FuneralSiteChooser.cs
- src/Simulation/Settlers/Lifecycle/IPlantingSurface.cs
- tests/Simulation.Tests/Settlers/Lifecycle/FuneralSiteChooserTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 005, 009; ADR-0015 aprobado; épicas de vegetación y de zonas (Núcleo, sin crear)
- Desbloquea: 019, 020, 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
