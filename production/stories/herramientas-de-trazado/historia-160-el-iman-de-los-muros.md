# Historia 160: Los muros enganchan (imán)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: usuario, 2026-12-28: «quiero que los muros puedan hacer snap».
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), imán · **ADR**: ADR-0016 (aprobado)

## Criterios de aceptación
- [ ] Al trazar un muro, el cursor engancha a los extremos y al cuerpo de los muros construidos y de los del plano, con el mismo radio, anillo y anuncio que el imán de caminos. Test antes.
- [ ] Alt lo desactiva, como en caminos.
- [ ] Dos muros unidos por el imán quedan sin hueco: el agua no pasa por la junta.
- [ ] Captura (la revisa el usuario).

`[PREGUNTA: aplicada la recomendada]` Engancha solo a muros, no a caminos ni a zanjas.

## Archivos
Se cuentan contra el código antes de empezar; si pasan de 5, se parte.

## Dependencias
088d4 (muros publicados); herramientas 045 (imán en el valle).

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
