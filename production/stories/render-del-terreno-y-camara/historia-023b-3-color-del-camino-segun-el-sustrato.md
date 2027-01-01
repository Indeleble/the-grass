# Historia 023b-3: Color del camino según el sustrato

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Borrador (aplazada hasta después del MVP; usuario, 2026-12-25: «después del MVP haremos el shader de los caminos»)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: —
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Sale de la investigación CA-H023b2-7 de la [023b-2](historia-023b-2-caminos-en-el-sombreador.md). El camino se pinta con un color fijo (`road_built_colour`, marrón `#785e42` desde el 2026-12-25): sobre el limo (`#7a6a52`) el construido contrasta poco, y el tramo en obras se ve poco sobre roca, grava y limo.

**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D7

## Pregunta
[PREGUNTA: ¿el camino debe adaptarse al sustrato de debajo? Recomendada: mezclar en el relleno una fracción del color del suelo y oscurecer el borde respecto al suelo, con las dos fracciones en `data/game/terrain_view/`. Alternativas: subir solo las opacidades de las obras (sin código) o dejarlo como está.]

## Criterios de aceptación
Se escriben con la respuesta. Si la respuesta es «dejarlo como está», la historia se descarta con ese motivo.

## Dependencias
- Depende de: [023b-2](historia-023b-2-caminos-en-el-sombreador.md).
