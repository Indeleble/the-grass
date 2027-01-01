# Historia 045b: Las teselas del campo nuevo pueden ir a la tarjeta

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Origen**: partición de la [045](historia-045-el-terreno-talla-acequias-estrechas.md) (2027-01-01)
> **Especificación**: `agua/obras-hidraulicas` (aprobada), «Requisitos visuales y sonoros» · **ADR**: ADR-0017 (aprobado), D5 y nota del 2027-01-01
> **Ensamblados**: Presentation, Game · **APIs de Godot**: `Texture2DArray`
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
El campo nuevo (`DitchAxisField`, 043) da cuatro enteros de 16 bits por muestra y nadie lo sube. Aquí se prepara la subida; el juego sigue dibujando con el antiguo.

## Criterios de aceptación
- [ ] La bomba de teselas sube también las del campo nuevo, con su tope por fotograma y su reintento de las que no caben, sin duplicar su lógica. Test antes.
- [ ] Una tesela nueva ocupa en la tarjeta 8 bytes por muestra, como la antigua.
- [ ] El origen de los datos de la acequia da el ajuste del campo nuevo (`DitchAxisSettings`) con la fracción 0,3 y los 0,15 m de `data/`.
- [ ] El dibujo del juego no cambia.

## Archivos (4 de producción)
- src/Presentation/View/DugFieldUploadPump.cs
- src/Presentation/View/DitchAxisField.cs
- src/Game/Terrain/DitchAxisTileTextures.cs (nuevo)
- src/Game/Terrain/TerrainBuildSource.cs

## Fuera de alcance
- El sombreador (045c y 045d).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Dependencias
- Depende de: 043 y 045a (hechas). Desbloquea: 045d.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
