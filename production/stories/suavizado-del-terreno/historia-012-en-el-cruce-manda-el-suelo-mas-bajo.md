# Historia 012: En el cruce de zanjas manda el suelo más bajo

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Origen**: ficha 011, «Pendiente» (2026-12-29): `DugFieldTile.Offer` une dos formas por el borde más cercano, no por la que deja el suelo más bajo; 28 y 24 muestras hasta 0,76 m demasiado altas. **Antes de la 007.**

## Criterios de aceptación
- [ ] Donde dos formas se solapan o se tocan, el campo da la que deja el suelo más bajo, contando talud y pie. Test antes, en los dos órdenes.
- [ ] `bottoms` y `bottoms-reversed` sin escalón: la escena da sus casillas rellenadas en `Filled`. Captura revisada por el usuario.
- [ ] Las zanjas sueltas y los cruces con el mismo fondo quedan igual.

## Archivos (hasta 5)
`DugFieldTile`, `DugShape`, `DugField`, `DugTrialShapes`

## Dependencias
006 y 011.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
