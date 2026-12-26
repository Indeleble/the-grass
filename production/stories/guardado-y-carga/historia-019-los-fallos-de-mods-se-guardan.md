# Historia 019: Los fallos de mods se guardan con la partida

> **Épica**: guardado-y-carga · **Estado**: Bloqueada (cambia el formato del guardado, el hash y la línea base: OK del usuario) · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: tanda B35 de `triaje-deuda-y-errores-2026-12-24.md` y previa de `r844-veg-030`. **Paga**: TD-445
> **ADR**: ADR-0029 D6 («nunca se descartan»), ADR-0012, ADR-0021 D12 (aprobados)
> **Hash**: cambia (sección nueva).

## Comprobado en el código (2026-12-26)
`GameSession.ModFailures` sale de una lista en memoria (`ModFailureLog`) que no está en ninguna sección: tras cargar, empieza vacía.

## Criterios de aceptación
- [ ] CA-H019g-1: una partida con fallos de mods, guardada y cargada, da la misma lista `ModFailures`, en el mismo orden. Hoy la da vacía.
- [ ] CA-H019g-2: N pasos seguidos y N/2 + guardar + cargar + N/2 dan el mismo hash, con un mod que falla en ambas mitades.
- [ ] CA-H019g-3: un guardado sin la sección se trata como diga la regla de versiones vigente (ADR-0012 D10).

## Preguntas abiertas
- `[PREGUNTA]` ¿Se añade ya la sección, o se espera a los avisos (ADR-0022), que tendrán su propio estado y harían sobrar esta lista? Recomendada: esperar a la primera historia de avisos si llega antes que un mod de código real.

## Archivos (por recontar al desbloquear)
`Session/GameSession.cs` y el estado guardable nuevo de los fallos.

## Dependencias
Guardado 018. La primera historia de avisos (`mod_failure`) puede absorber estos criterios.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
