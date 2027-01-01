# Historia 051: El color del cielo y la luz ambiente salen de los datos

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A5)
> **Estado**: Bloqueada (017 y 054)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: el color del cielo y el color y la fuerza de la luz ambiente están escritos en `Valley.tscn:13-16`. Cambiar el aspecto pide tocar la escena y un mod de datos no llega.
**Qué hace**: los tres valores pasan a `data/game/terrain_view/`, con los mismos números.
**Especificación**: N/A (mismo aspecto) · **ADR**: ADR-0007 y ADR-0019 (aprobados) · **Ensamblado**: Content y Game · **APIs de Godot**: `Environment`

`[PREGUNTA: aplicada la recomendada]` Las constantes de la hierba de `terrain_surface.gdshader:610-632` se quedan en el sombreador: su comentario explica que son parte de cómo se dibuja, como las del camino; lo que se ajusta ya viene de datos.

## Criterios de aceptación
- [ ] CA-H051-1: un test, escrito antes, comprueba que los datos del juego dan los tres valores y que uno fuera de rango o un color mal escrito se rechaza al arrancar con su ruta.
- [ ] CA-H051-2: los datos tienen su migración: un mod de la versión anterior recibe los valores de hoy.
- [ ] CA-H051-3: la escena no lleva esos números; los pone el código al montar el terreno.
- [ ] CA-H051-4: dos capturas del mismo sitio, antes y después, iguales.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs
- src/Game/Valley/ValleyGround.cs
- src/Game/Valley/Valley.tscn

## Fuera de alcance
Cielo que cambie con la hora.

## Dependencias
Depende de: 017 (crea `ValleyGround`) y 054 (ordena `TerrainViewBinding`).

## Evidencias
**Exigido**: test de los datos y las dos capturas.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia; CA-H051-4.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
