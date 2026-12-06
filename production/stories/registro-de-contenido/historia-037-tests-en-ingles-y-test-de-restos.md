# Historia 037: Tests en inglés y test de restos en español (ADR-0026 M-6)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado); la historia no cambia comportamiento
**Pruebas**: criterios de ADR-0026 (2 y 3)
**Requisitos**: TR-idioma-001
**ADR**: ADR-0026 (estado: aprobado); ADR-0002 (estado: aprobado, lista dorada de procesos)
**Resumen del ADR**: M-6 solo toca tests: carpetas y espacios de nombres, datos y sistemas de pega, lista dorada de procesos, fichero dorado de `ModApi`, el test de restos en español y la regla del segmento `Game`.
**Versión del ADR**: 2026-12-06
**Ensamblado**: tests (Simulation.Tests, Presentation.Tests)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tests y sus literales en inglés; ningún segmento de espacio de nombres `Game` distinto de `TheGrass.Game`.
- Prohibido: caracteres no ASCII ni restos conocidos en claves, rutas y literales de `src/`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC037-1: carpetas y espacios de nombres `Arquitectura`, `Datos`, `Geometria`, `Recursos` pasan a `Architecture`, `Content`, `Geometry`, `Resources`; `ReferenciasProhibidasTests` → `ForbiddenReferencesTests`; `modapi-superficie.txt` → `modapi-surface.txt`. — build y tests en verde
- [ ] CA-RC037-2: datos y sistemas de pega (`prueba.*`, `recursos`, `lena`…) y comandos de pega en inglés, según la tabla del ADR. — tests de contenido y de comandos
- [ ] CA-RC037-3: la lista dorada de `ProcessScheduleTests` usa los 31 IDs ingleses y su orden cambia donde decide el desempate ordinal (revisado en el diff). — `ProcessScheduleTests`
- [ ] CA-RC037-4: las filas doradas de azar con `prueba.*` se regeneran con referencia independiente. — `KeyedRandom*Tests`
- [ ] CA-RC037-5: un test de arquitectura falla con caracteres no ASCII o restos (`_mundo`, `version_esquema`, `x-clase`, `anadir`…) en claves y rutas de `data/` y literales de `src/`. — `SpanishRemnantsTests` (nuevo)
- [ ] CA-RC037-6: un test falla si aparece un segmento de espacio de nombres `Game` distinto de `TheGrass.Game`. — `GameNamespaceSegmentTests` (nuevo)
- [ ] CA-RC037-7: los mensajes y literales de tests están en inglés.

## Notas de implementación
- Es un commit de refactor (renombrado) más dos tests nuevos; sin archivos de `src/`.
- `tests/README.md` queda fuera de las rutas de la sesión: se propone a la principal.

## Archivos
- 0 archivos de `src/` (unos 45 de tests; no cuentan)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
(se rellenan al implementar)

## Desviaciones
- Soak: no aplica; no cambia `Simulation`.

## Dependencias
- Depende de: 036b
- Desbloquea: —

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
