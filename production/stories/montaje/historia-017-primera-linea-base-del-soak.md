# Historia 017: Primera línea base del soak

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16; implementada el 2026-12-12; línea base renovada el 2026-12-16 con el agua montada y el OK del usuario, informe `production/informes/soak/soak-s1-d30-2026-12-16.md`: determinismo OK, PASS WITH CONCERNS por no medir coste ni memoria)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin)
> **Sesión**: normal (ejecuta SimCli, no lo edita)
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal; `.claude/rules/tests.md` y `/soak-test`
**Requisitos**: TR-tiempo-006, TR-guardado-002
**ADR**: ADR-0029 (aprobado), «Permite: … el primer soak con sistemas reales»; ADR-0002 (aprobado), hash
**Resumen del ADR**: con la raíz, SimCli ejecuta el mismo mundo que el juego y el soak empieza a significar algo.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: ninguno (datos de referencia y documentación)
**APIs de Godot**: Ninguna
**Resuelve**: plan de corrección, fase 3 punto 4; cierra la desviación «soak aplazado» de las historias anteriores
**Comprobado en el código (2026-12-12)**: no hay línea base; `/soak-test` deja abierta su ubicación (propuesta `tests/Simulation.Tests/soak/linea-base-s<semilla>-d<dias>.json`).

## Criterios de aceptación
- [x] CA-MON017-1: `/soak-test --seed 1 --days 30 linea-base` ejecutado dos veces da el mismo hash en cada punto de control (sin ruptura de determinismo). — salida idéntica en A y B.
- [x] CA-MON017-2: la línea base guarda semilla, días, hash de `data/`, mods, sistemas ausentes, hash por día, coste por tick y memoria; se crea con OK explícito del usuario. — `baseline-s1-d30.json`, OK D29.
- [x] CA-MON017-3: `/soak-test comparar` justo después da PASS. — 60 de 60 puntos iguales.
- [x] CA-MON017-4: el informe en `production/informes/soak/` (fecha ISO) anota los sistemas ausentes y que el mundo no tiene colonos (D7), para que la línea base no se tome por una partida jugada.
- [x] CA-MON017-5: ninguna violación de conservación (016) ni fallo de mod en los 30 días.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: semilla 1, 30 días y la ubicación propuesta por /soak-test]`
- D21 (2026-12-12): **autorizada** la carpeta `tests/Simulation.Tests/soak/`.
- D18 (2026-12-12): la línea base **se renueva siempre con el visto bueno del usuario**, también al crearla. Ninguna historia la sustituye sola; `/soak-test` lo tiene que decir (lo cambia la principal).
- Sin colonos (fundadores esperan a D7), el soak mide el bucle, el terreno y el estado de la partida; cuando haya fundadores, la línea base se renueva con OK.
- Revisión r36: cada historia que monta un sistema nuevo en la raíz (018, 019, 020, 012) cambia el hash a propósito. Su «sin regresiones» no puede ser «mismo hash»: se comprueba que la lista de sistemas ausentes de la cabecera cambió como se esperaba, que dos ejecuciones dan el mismo hash nuevo y se renueva la línea base con OK del usuario. Ver la decisión D-4 del informe de revisión.
- Revisión r36: la línea base guarda «sistemas ausentes» y «mods»; `/soak-test` es de `.claude/` (de la principal). Si su formato no tiene esos campos, se para y se pide a la principal, no se edita la skill.

## Fuera de alcance
- Perfil de rendimiento (/perf-profile).

## Archivos
- tests/Simulation.Tests/soak/baseline-s1-d30.json (nuevo)
- production/informes/soak/soak-s1-d30-2026-12-12.md (nuevo)

## Evidencias
**Tipo**: Integración · **Exigido**: dos ejecuciones con el mismo hash y comparación en PASS.

**Verde final**: `dotnet build TheGrass.sln` sin warnings; `dotnet run --project tools/SimCli -- --seed 1 --days 30 --per-system` dos veces con la misma salida (hash final `81c178b84d84a522`); comparación con la línea base en PASS. Informe: `production/informes/soak/soak-s1-d30-2026-12-12.md`.

**Desviaciones**: nombre `baseline-…` (el de `/soak-test`, en inglés) en vez de `linea-base-…`; hecha sobre `main` en sesión admin; batería `dotnet test` no ejecutada (sin código y con baterías de otras sesiones en marcha); memoria y coste por punto medidos desde fuera porque SimCli no los da.

## Dependencias
- Depende de: 010b, 011 (y con ellas 007, 008a, 008b, 016).
- Desbloquea: el soak obligatorio de toda historia que cambie la simulación.
- En paralelo con: —

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (N/A: sin código.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado. (N/A: sin código.)
