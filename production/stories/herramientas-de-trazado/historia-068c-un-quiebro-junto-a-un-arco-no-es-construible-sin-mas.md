# Historia 068c: Un quiebro junto a un arco no se da por construible con las tiras pisándose

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (abierta por la sesión r797 desde la previa r802 de la 068; falta contar archivos y `/story-readiness`)
> **Capa**: Simulación (evaluación del plano)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 11
> **ADR**: ADR-0016 (aprobado), D4 (partición sin solapes)

## Contexto
**Origen**: barrido temporal de la 068 (20 000 trazos de los generadores, con rectas y arcos, anchos de 0,5 a 8 m). Con todos los contornos ya simples, quedan unos 1 030 planos **construibles** en los que dos piezas se pisan. No es de esta rama: con el código de `main` (`63ec7d7e`) salen igual.

**Causa leída**: `RoadPlanLimits.KinkReasonsOf` (`RoadPlanLimits.cs:68`) se salta todo vértice en el que una de las dos primitivas es un arco, así que un arco seguido sin tangencia de una recta o de otro arco no da `junction_angle` ni `min_radius`. 1 030 de los 1 032 casos tienen un vértice así. Los otros 2 tienen una cuerda de 1 mm entre dos puntos.

**Ejemplos (mm; flechas por primitiva)**:
- ancho 1 500: `(102001,99999) → (108000,100000) → (104000,104000)`, flechas `-18, 0`.
- ancho 500: `(120000,130000) → (140000,100000) → (110000,120000)`, flechas `-2033, 0`.
- cuerda de 1 mm, ancho 1 500: `(100000,106000) → (100000,104001) → (100000,104000) → (103999,99997)`, rectas.

`[PREGUNTA]`: ¿puede el jugador dibujar hoy un arco sin tangencia, o solo llega por un mod? Se comprueba antes de poner prioridad.

## Criterios de aceptación
- [ ] CA-H068c-1: los ejemplos dan un plano no construible con el motivo que ya tiene el quiebro entre rectas, o piezas sin solape; nunca construible con dos tiras pisándose.
- [ ] CA-H068c-2: un arco tangente a lo anterior y a lo siguiente (lo que dibujan las herramientas) sigue construible y sus piezas no cambian.

## Dependencias
068 integrada. Los archivos se cuentan al pasar a `Lista`; si entra `RoadPlanEvaluator.cs`, después de `r691-079b`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
