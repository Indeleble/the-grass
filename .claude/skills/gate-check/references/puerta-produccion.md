# Puerta: Arquitectura → Producción

Solo la carga `/gate-check` para esta puerta. Es el paso 6 de §15a: solo después de esta puerta el producer crea épicas e historias.

## Artefactos exigidos
- [ ] `docs/20-arquitectura/requisitos-tecnicos.md`, con cada TR enlazado a su origen.
- [ ] `docs/20-arquitectura/vision-general.md`, con ensamblados, capas, dueños, flujo de datos y fronteras.
- [ ] ADRs de la **Base y el Núcleo** con `estado: aprobado`; las historias no se pueden desbloquear sin ellos. Entre ellos, los que el paquete marca como previos a programar, si los requisitos los piden: ECS, formato de datos, modelo de guardado y librería de ruido determinista.
- [ ] Spikes de los que dependen esos ADRs, terminados y con su conclusión (`investigacion/` o `docs/30-investigacion/`).
- [ ] Un informe `docs/20-arquitectura/revision-arquitectura-*.md` en modo `full` (vale `cobertura` o `rtm` solo para la comprobación de cobertura), posterior al último ADR aprobado.
- [ ] `docs/20-arquitectura/manifiesto-de-control.md`, generado después del último ADR aprobado.
- [ ] **Esqueleto técnico (Fase B):** la solución .NET compila (`dotnet build` sin warnings), `tests/Simulation.Tests` se ejecuta (`dotnet test`) con al menos un test real, y existe `tools/SimCli` y acepta `--seed` y `--days`. Además: `.editorconfig`, analizadores, `TreatWarningsAsErrors` y `Nullable`, como dice §15c.

## Calidad
- [ ] El veredicto de la revisión de arquitectura es PASS o CONCERNS (sin huecos en la Base ni en el Núcleo). FAIL bloquea; NOT ASSESSED o un informe de un modo que no cubre la comprobación la dejan NOT ASSESSED.
- [ ] Cero huecos de requisitos en la Base y el Núcleo, y ninguna cobertura que dependa solo de ADRs en borrador.
- [ ] **Ciclos de dependencias entre ADRs:** lista las aristas de las tablas `## Dependencias entre ADRs`. Un ciclo es FAIL. Los ADRs sin tabla o con `DESCONOCIDO` se señalan como CONCERNS: un grafo acíclico solo es fiable si las dependencias están completas.
- [ ] Premisas respetadas: ningún ADR mete Godot en Simulation o en ModApi, ni pone valores de diseño fuera de `data/`, ni escribe estado sin comandos.
- [ ] Las APIs de Godot que usan los ADRs están verificadas (Context7) o marcadas como riesgo con un plan.
- [ ] `vision-general.md` no tiene preguntas abiertas en la Base ni en el Núcleo.
- La prueba piloto del flujo TDD (§15b) **no se exige en esta puerta:** la primera historia de la Base se trata como piloto (decisión del usuario, 2026-11-19). Recuérdalo en el siguiente paso; si el flujo falla en esa historia, se ajustan las skills antes de seguir.
- [ ] Hooks del proyecto de §4 (build y format en PostToolUse, sin Godot en Simulation, tests en Stop) instalados y probados: VERIFICACIÓN MANUAL hasta que existan.
