# Plantilla de historia

Ruta: `production/stories/<epica>/historia-NNN-<slug>.md`. La numeración es por épica y nunca se reutiliza un número.
Los campos de la cabecera y los títulos de sección son fijos, porque `/story-readiness`, `/dev-story`, `/story-done`, `/next-step`, `/qa-plan` y `/revisar-codigo` los buscan por nombre.

```markdown
# Historia NNN: <título>

> **Épica**: <slug> (`production/epics/<slug>.md`)
> **Estado**: Lista | Bloqueada — <motivo> | En curso | Hecha
> **Capa**: Base | Núcleo | Funcionalidad | Presentación
> **Tipo**: Lógica | Integración | Visual | UI | Datos
> **Estimación**: S | M | L
> **Rama**: historia/<epica>-NNN-<slug>
> **Versión del manifiesto**: <AAAA-MM-DD o "sin manifiesto">
> **Última actualización**: <AAAA-MM-DD; la pone /dev-story al empezar>

## Contexto
**Especificación**: `docs/10-sistemas/<sistema>/<subsistema>/especificacion.md` (estado: aprobado), sección <…>
**Pruebas**: `docs/10-sistemas/<sistema>/<subsistema>/pruebas.md`, casos CA-…
**Requisitos**: TR-<sistema>-NNN (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-NNNN — <título> (estado: aprobado) | N/A — <motivo>
**Resumen del ADR**: <1-2 frases>
**Versión del ADR**: <`## Última verificación` del ADR, si no `## Fecha de la decisión`>
**Ensamblado**: Simulation | ModApi | Game | tools
**APIs de Godot**: <las del ADR, verificadas o "sin verificar"> | Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: …
- Prohibido: …
- Límite: …

## Criterios de aceptación
*De `pruebas.md` y de la especificación, acotados a esta historia:*
- [ ] CA-01: GIVEN … WHEN … THEN …
- [ ] Tipo de valor o parseo (si lo hay): excepción (tipo) de cada error, formatos admitidos y rechazados, y valor de `default`
- [ ] Determinismo: misma semilla, mismo resultado (si toca la simulación)
- [ ] Rendimiento: <presupuesto> | sin impacto esperado — <motivo>

## Notas de implementación
*Sacadas de las `### Pautas de implementación` del ADR, sin cambiarles el sentido:*
…
Todo valor nuevo va a `data/` (`<archivo>` → `<clave_con_unidad>`).

## Fuera de alcance
- Historia NNN+1: <lo que hace esa>

## Archivos
*Previstos por /create-stories. /dev-story los sustituye por los archivos que realmente cambió; /story-done compara el alcance con esta lista. Si son más de 6: se para y se consulta (CLAUDE.md).*
- src/…
- tests/Simulation.Tests/…

## Casos de prueba
*Lógica e Integración: un caso GIVEN/WHEN/THEN por criterio, con valores de frontera. Visual y UI: preparación, qué mirar y condición de paso. Si no los ha escrito el qa-tester: "N/A — implementar contra los criterios de aceptación".*

## Evidencias
**Tipo**: <tipo> · **Exigido**:
- Lógica: test xUnit en `tests/Simulation.Tests/<Sistema>/`, escrito antes que la implementación y en verde.
- Integración: lo mismo, más `/soak-test` si cambia la simulación.
- Visual o UI: captura con godot-mcp-runtime en `production/informes/evidencias/<epica>-NNN/` y revisión del usuario anotada.
- Datos: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): <comando, test y salida que demuestra que falla por la razón esperada>
**Verde final** (lo rellena /dev-story): <comando y resumen>

## Dependencias
- Depende de: <rutas de historias que deben estar Hechas> | Ninguna
- Desbloquea: <rutas> | Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
```
