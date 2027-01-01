# Historia 110b: La altura por defecto de la pasarela sale de `data/` y el plano conoce el suelo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Origen**: partida de la 110 al implementarla (práctica 1 de épica): el valor en `data/` y su cableado son 4 archivos que la ficha no contaba.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9; `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [x] La altura por defecto de los extremos de una pasarela es 0,5 m y está en `data/game/tools/drawing.jsonc`, con esquema de 0 a 3 m (3 m es la menor `altura_pilar_max_m` permitida). Test antes.
- [x] Un plano al que se le da el suelo en metros pone cada extremo a esa altura en sus unidades. Test antes.
- [ ] En el valle, un trazo empezado con la subherramienta Pasarela es de pasarela, con ese valor y el suelo del relieve dibujado. **Cableado hecho, sin ver en el juego:** la subherramienta aún no coloca puntos; se comprueba en la captura de la 111.

## Archivos (5)
`data/game/tools/drawing.jsonc`, `drawing.schema.json`, `src/Content/DrawingToolBinding.cs`, `src/Presentation/Tools/PlanStroke.cs`, `src/Game/Valley/ValleyTools.cs`.

## Dependencias
110. La 111 la necesita para su captura.

## Evidencias
**Exigido**: test xUnit antes que la implementación. El cableado de `ValleyTools` es composición, sin test: se ve en la captura de la 111.
**Fallo inicial**: con las firmas vacías:
```
FootbridgeStrokeTests.AGroundAndAHeightInMetres_...          Expected: [15000, 25000] Actual: [0, 0]
DrawingToolDataTests.Load_ValueAtTheEndOfItsRange_Loads(...)  falla: el esquema no admite default_footbridge_end_height_m
```
**Verde final** (2026-12-28): `FootbridgeStrokeTests` 14 de 14; `Drawing*`, `WallMaterialData` y `*ViewData` 235 de 235; la batería y las lentas, las de la 110.

## Revisión de código
La de la [110](historia-110-el-plano-admite-trazos-de-pasarela.md), que cubre las dos. El cableado de `ValleyTools` no tiene test: se ve en la captura de la 111, hoy sin efecto porque la subherramienta Pasarela aún no coloca puntos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 111)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
