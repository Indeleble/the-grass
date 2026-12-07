# Historia 013: Celda libre más cercana y plantas retiradas por una obra

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Bloqueada — rejilla del terreno y agua (épicas de Núcleo sin crear); ADR-0015 aprobado (2026-12-07) ya no bloquea
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/recursos-y-materiales-013-celda-libre-mas-cercana
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 9
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-18c, CA-18f, CA-18g, CA-21b, CA-21d
**Requisitos**: TR-recur-001
**ADR**: ADR-0003 (aprobado); ADR-0008 (aprobado); ADR-0015 (aprobado)
**Resumen del ADR**: la ocupación y la altura salen de la rejilla; el índice espacial a escala es de ADR-0015.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: empate por menor identificador.
- Prohibido: radio máximo de búsqueda.
- Límite: índices y asignación ≤ 0,5 ms p99 por paso, compartidos (ADR-0015 D9, provisional).

## Criterios de aceptación
- [ ] CA-18c: se salta huella de obra, camino, edificio, acopio, encargo sin terminar y agua visible (lámina ≥ `profundidad_visible_min_m`); la más cercana en línea recta, empate por menor id.
- [ ] CA-18f y CA-18g: la planta retirada nace en tránsito hacia la celda libre o el almacenamiento con hueco, el más cercano (empate: almacenamiento).
- [ ] CA-21b y CA-21d: nunca sobre un montón con agua ni sobre un almacenamiento.
- [ ] CA-REC013-4: sin ninguna celda libre en el mapa, el montón se queda en su origen.
- [ ] Determinismo: mismo resultado con y sin índice.
- [ ] Rendimiento: búsqueda por anillos sin recorrer todo el mapa cuando hay una celda libre cercana (ADR-0015 D1); se anota su coste.

## Notas de implementación
- La regla 9 mide en línea recta: no espera a ADR-0014.

## Fuera de alcance
- Hueco de almacenamientos: logística.

## Archivos
- src/Simulation/Resources/FreeCellSearch.cs
- src/Simulation/Resources/LoosePiles.cs
- tests/Simulation.Tests/Recursos/FreeCellSearchTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: épicas de rejilla y agua; ADR-0015; production/stories/recursos-y-materiales/historia-012-montones-como-sitios.md
- Desbloquea: terraformación y recolección

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
