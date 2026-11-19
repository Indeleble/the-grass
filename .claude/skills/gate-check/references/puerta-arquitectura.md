# Puerta: Diseño → Arquitectura

Solo la carga `/gate-check` para esta puerta. Es la entrada de §15a: "la descripción aprobada y las especificaciones de los sistemas núcleo en `estado: aprobado`".

## Artefactos exigidos
- [ ] `docs/10-sistemas/mapa-de-sistemas.md` con los subsistemas del MVP, sus capas y dependencias.
- [ ] Cada subsistema MVP tiene `especificacion.md` con `estado: aprobado` y `pruebas.md`.
- [ ] Cada especificación MVP tiene una entrada en su `revisiones.md` con veredicto APPROVED de `/design-review`, y su huella coincide con el archivo actual (`git hash-object`). Si la especificación cambió después de la revisión, la revisión no vale.
- [ ] Un informe `docs/10-sistemas/revision-cruzada-*.md` en modo `full`, posterior a la última especificación aprobada.

## Calidad
- [ ] El veredicto de la revisión cruzada no es FAIL. Un NOT ASSESSED o un informe parcial (de un solo modo) no cumple: esta comprobación queda NOT ASSESSED.
- [ ] Los bloqueos de la revisión cruzada están resueltos o aceptados por el usuario de forma explícita.
- [ ] Las dependencias entre especificaciones son bidireccionales.
- [ ] Ninguna especificación MVP tiene `[PREGUNTA]` abiertas que afecten a reglas, fórmulas o criterios, salvo las que el usuario haya aplazado de forma explícita y anotada.
- [ ] No hay referencias rotas ni parámetros con dos dueños (según la revisión cruzada).
- [ ] Las especificaciones dejan anotado lo técnico en "Pendiente de arquitectura", en lugar de decidir la implementación.
