# Historia 020: Huecos del comprobador de hash de textos

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/numeros-exactos-020-huecos-del-comprobador-de-hash
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: criterios de arquitectura de ADR-0005
**Requisitos**: TR-determinismo-001
**ADR**: ADR-0005 — Azar por clave (estado: aprobado)
**Resumen del ADR**: la simulación no usa hashes que cambien entre procesos, y un test lo comprueba.
**Versión del ADR**: 2026-11-30
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el test de arquitectura detecta el hash de un texto.
- Prohibido: relajar una detección existente.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] TD-111a: se detecta `T.GetHashCode()` con `string` a través de dos niveles de genéricos y de un genérico de `ModApi`.
- [ ] TD-111b: se detecta el hash de tuplas o records con textos vía `EqualityComparer<…>.Default` e `IEqualityComparer<>`, y `EqualityComparer<T>.Default.GetHashCode(v)` con `T = string`.
- [ ] TD-111c: se detecta el delegado `comparer.GetHashCode` del comparador no genérico.
- [ ] TD-111d: se detecta el texto guardado en un campo `object` (también los de lambdas, iteradores y `async`) al llamar a `GetHashCode()`.

## Notas de implementación
- Origen: revisión de la 018 (2026-12-05). Si algún caso pide un análisis desproporcionado, anotar por qué y dejarlo fuera.
- Si una detección nueva señala código de `src/`, no relajar la regla: parar y contarlo.

## Fuera de alcance
- Detecciones que no sean de hash de textos.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenIlTracking.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenIlReader.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenHashFixtures.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenClockAndRandomTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-018-limpieza-del-comprobador-de-apis.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
