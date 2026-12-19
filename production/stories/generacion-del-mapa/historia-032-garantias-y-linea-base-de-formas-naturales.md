# Historia 032: Garantías sobre 100 semillas y línea base del soak con formas naturales

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Bloqueada (hasta que estén hechas la 030 y la 031 y el usuario autorice renovar la línea base)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: la de la sesión principal (el soak solo corre sin otras sesiones compilando, `sesiones.md`, «Soak más rápido»)
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-19

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado, 2026-12-12, versión propagada)
**Pruebas**: `pruebas.md` de generación, garantías CA-03 a CA-12 sobre las 100 semillas (barrido) y CA-H030-*/CA-H031-*
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 (aprobado, 2026-12-01) D8 (versión y dorados), D11; ADR-0005
**Ensamblado**: Simulation (solo tests), SimCli
**APIs de Godot**: Ninguna (la captura usa godot-mcp-runtime)

## Alcance
Sin código de producción. Cierra la cadena 033 → 030 → 031: barrido completo, línea base nueva del soak y captura comparada.

## Criterios de aceptación
- [ ] CA-H032-1: el barrido de 100 semillas (`HundredSeeds_*`, `Explicit`, con datos base y con las pendientes extremas) no da ningún fallo de CA-03 a CA-12 ni de CA-H030-1..5 y CA-H031-1..4. Los que fallen se anotan con semilla y criterio y paran la historia (nada se relaja).
- [ ] CA-H032-2: el barrido con `wadi_max_wander_m` y `meander_radius_variation` en el máximo de su rango tampoco da fallos.
- [ ] CA-H032-3: `[PREGUNTA]` con el OK del usuario, se renueva `tests/Simulation.Tests/soak/baseline-s1-d30.json` (30 días, A y B a la vez, mismo resultado) y se crea `baseline-s1-d10.json` con sus diez primeros días; el punto del día 1 12:00 nuevo sustituye a `f0111ffd7b28c296` en `sesiones.md` (lo escribe la principal).
- [ ] CA-H032-4: el soak corto de 10 días (`--seed 1 --days 10`) coincide con la línea base nueva en dos ejecuciones, y queda registrado en `production/informes/baterias/`.
- [ ] CA-H032-5: captura cenital de la semilla `development` (y de `valle-1`) junto a la de antes; el usuario acepta las formas.

## Archivos de producción: 0
- Tests y datos de prueba: `tests/Simulation.Tests/soak/baseline-s1-d30.json`, `tests/Simulation.Tests/soak/baseline-s1-d10.json` (nuevo), `ValleySeeds.cs` si una semilla nueva pasa a caso fijo.
- Capturas: `production/informes/capturas/`.

## Fallo inicial esperado
El soak corto contra la línea base vieja diverge en el punto del día 1 12:00 (`Assert.Equal("f0111ffd7b28c296", hash)` falla con el hash de la versión 7). Es el fallo que justifica renovarla.

## Hash y soak
El hash del valle ya cambió en 030 y 031; aquí se fija la línea base nueva. Renovar la de 30 días es decisión del usuario.

## Dependencias
- Depende de: historias 030 y 031; OK del usuario para la línea base
- Desbloquea: cierre de la cadena; revisión independiente del módulo de generación (práctica 3)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (CA-H032-4).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (CA-H032-5).
