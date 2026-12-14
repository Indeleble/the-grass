# Historia 024a: Pasarela: tablero y pilares en el plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-024a-tablero-y-pilares
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14 (partida de la 024, D110)

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9 (pasarela suelta, el tablero no corta el terreno, altura y posición de los pilares) y F5 (hueco real)
**Pruebas**: `pruebas.md` (en borrador), CA-36c, CA-61, CA-61b, CA-61c, CA-62g, CA-62i
**Requisitos**: TR-cam-005
**ADR**: ADR-0016 — Geometría compartida (aprobado), D10 (pilares); ADR-0004 (aprobado)
**Resumen del ADR**: pilares y tablero con la geometría compartida, en milímetros enteros.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cotas en 0,1 mm; desempate por menor índice de celda.
- Prohibido: validar con el agua del momento.
- Límite: proporcional al largo de la pasarela.

## Criterios de aceptación
- [ ] CA-61 y CA-61b: el tablero no corta el terreno en todo su largo y su ancho (a 0,00 m sobre la loma, no; a 0,25 m y 0,50 m, sí; sin holgura mínima).
- [ ] CA-61c: `A_pilares` es el hueco real bajo el tablero, no la altura elegida por el largo.
- [ ] CA-62g y CA-62i: pilares a 0, 3, 6 y 9 m con 9,00 m; cinco a 2,2525 m con 9,01 m; centrados en el ancho; un pilar en el borde entre dos celdas ocupa la de menor índice.
- [ ] CA-36c: un camino trazado hasta el extremo de una pasarela suelta se une al extremo y toma la cota del tablero en ese nodo.

## Notas de implementación
- La validación del plano (pendiente, alturas, uniones sobre el tablero) es de la 017; aquí, su geometría.
- Revisión de la 017, sugerencia 1: la altura de los pilares se comprueba hoy en todo el largo; al fijar las posiciones, solo donde hay pilar.
- La terraformación del acceso de CA-36c la pide la 010 (puerto de terraformación 014a); aquí solo la unión y la cota.

## Fuera de alcance
- Sobre y bajo caminos, edificios y acopios (024b); el paso (024c); el estado Cortado (018) y el desmantelamiento con obra.

## Archivos
- src/Simulation/Roads/FootbridgeGeometry.cs
- src/Simulation/Roads/FootbridgePiers.cs
- src/Simulation/Roads/FootbridgePlan.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/FootbridgeGeometryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-013-transitabilidad-del-paso.md; historia-017-pasarela-validacion.md (implementadas)
- Desbloquea: historias 024b, 024c, 018 y 010d de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
