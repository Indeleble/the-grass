# Historia 027: Tests de cruce: compuertas, muros y acequias

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 a AR4
> **Estado**: Bloqueada (023, 026 y 043)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1245: decisiones del usuario; r1243: creada)

## Contexto
**Origen**: cada pieza se prueba sola; los fallos salen al juntarlas.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 6 y 13; casos 5, 8, 19 y 25.
**Pruebas**: CA-12, CA-35, CA-48, CA-66 y CA-73, combinados.
**Requisitos**: TR-ohid-001, TR-ohid-003, TR-agua-019.
**ADR**: ADR-0020, ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- La práctica 5 de épica pide una historia de cruce por módulo con estado compartido.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Levantar un muro sobre una acequia con compuerta: abierta o cerrada, conserva su posición. A media, `[PREGUNTA: aplicada la recomendada: se rechaza el muro hasta que el jugador la abra o la cierre]`.
- [ ] Demoler el muro de un embalse con su conducto cerrado: el agua sale por donde estaba el muro y el balance es exacto.
- [ ] Compuerta de borde hacia una celda donde después se levanta un muro: no sale agua; al demolerlo, vuelve a salir.
- [ ] Quitar la compuerta cerrada de un conducto: el embalse se vacía por él, el muro y la acequia siguen, y el balance es exacto.
- [ ] Guardar y cargar en mitad de cada caso da el mismo hash que no parar.
- [ ] Soak corto con una partida que lleve los tres elementos.

## Archivos
Producción: 0 (≤ 5).
Tests: `tests/Simulation.Tests/Session/DitchCrossingTests.cs`.

## Fuera de alcance
- La pared: su cruce con esquinas está en la [030](historia-030-el-agua-sobre-la-pared.md).

## Preguntas abiertas
- Si un caso falla, su arreglo es otra historia; esta no toca producción.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
No cambia nada; añade casos.

## Dependencias
- **Depende de**: 023, 026 y 043.
- **Desbloquea**: —.
- **En serie con**: —.

## Evidencias
- **Tipo**: Integración · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
