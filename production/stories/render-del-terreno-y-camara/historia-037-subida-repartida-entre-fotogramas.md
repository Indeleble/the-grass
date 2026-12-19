# Historia 037: Subida repartida entre fotogramas (índice de 037-1 y 037-2)

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Partida (2026-12-19, sesión r309): 7 archivos de producción distintos contados contra `main` en `ee4e98e9`, más de 5 → [037-1](historia-037-1-planificador-sin-recorrer-todos-los-sucios.md) (4) y [037-2](historia-037-2-mipmaps-de-color-repartidos.md) (4). Las fichas se llaman `037-1`/`037-2` y no `037a`/`037b` porque los reclamos de la sesión cubren `historia-037-*` (como `028b-1`/`028b-2`).
> **Capa**: Presentación
> **Tipo**: Lógica (037-1) e Integración (037-2)
> **Estimación**: M (S + M)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
Decisión del usuario (2026-12-18): **«repartir el recorrido de los trozos sucios entre fotogramas, conservando el orden»**. Cierra dos criterios abiertos de la épica:
- **CA-H031-4** ([031](historia-031-subida-con-miles-de-trozos-sucios.md)): con 4096 trozos sucios de altura en una región, `UploadFrame` da en reposo p50 1,14–1,30 ms (cumple), p99 3,67–4,60 ms y primer fotograma 4,2–5,8 ms frente a 2 ms (`production/informes/rendimiento/rendimiento-subida-031-reposo-2026-12-18.md`). El p99 de 128 fotogramas es el primero.
- **CA-H028b-6** ([028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md)): con altura, color y mipmaps, p99 ≈ 7,0 ms (Debug, máquina cargada); con color sin mipmaps 2,1–4,8 ms; solo altura 2,55 ms.

## Qué cuesta, leído en el código (2026-12-19)
- **Planificador** (`src/Presentation/View/UploadScheduler.cs`): cada `NextBatch` recorre, por cada región elegida, todas sus celdas **tres veces** (`BestRegion` → `TryRankOf` en cada región, otra vez en la segunda vuelta de `BestRegion`, y `SelectBestDirtyChunks`), y calcula **un rango por trozo sucio** (4096 con la región llena) para quedarse con 32. Es lineal desde la 031, pero se repite en cada fotograma: los 4096 rangos del primero, 4064 del segundo… Con la cámara viva (032) el foco cambia cada fotograma, así que no se puede guardar un orden de un fotograma para el siguiente sin perder el orden exacto.
- **Bomba** (`src/Presentation/View/TerrainUploadPump.cs`): sube altura y color de cada trozo juntos y hace un `CommitUploads` por fotograma.
- **Adaptador** (`src/Game/Terrain/Terrain3DView.cs`): `CommitUploads` llama a `update_maps` de altura y, si hubo color, a `update_maps` de color con `generate_mipmaps = true` (`UpdateColourMap`, línea 48, puesto por la 028b-2). Terrain3D regenera **todos** los mips de la imagen de color de cada región editada (1024² RGBA8, ≈ 5,6 MB con mips) **en cada fotograma** de la obra: con 4096 trozos, 128 regeneraciones de la misma región. Es el ≈ 2,5 ms que separa «color sin mips» de «color con mips».
- **SP-8** (ADR-0017 D3): `update_maps` cuesta ≈ 0,36 ms (p99 0,57) y 32 trozos en una región 0,63 ms (p99 0,99): el resto de lo medido hoy es el planificador, el color y sus mips.

## Las tres opciones que apuntó la 028b-2, razonadas
1. **Regiones más pequeñas (256 o 512).** Abarata todo lo que va por región (subida y mips, ×¼ con 512). **Cambia ADR-0017 D2** (`region_size` 1024, aprobado) y su riesgo de memoria y de número de regiones (64 a 8 km con 512). **No se elige**: queda como alternativa para el usuario si la 037-2 no llega (ver su regla de parada).
2. **Mipmaps solo del rectángulo tocado.** Terrain3D 1.1.0 solo ofrece `update_maps(tipo, todas, generate_mipmaps)`, que regenera la cadena entera de cada región editada, y la `Image` de Godot no tiene mipmaps parciales. Hacerlos a mano obligaría a reescribir la imagen entera con `SetData` (≈ 5,6 MB copiados y reservados por fotograma, contra «0 B por fotograma»). **Descartada.**
3. **Tope de regiones de color por fotograma.** No ayuda en el caso medido: los 4096 sucios están en **una** región, así que cada fotograma ya toca una sola. Lo que cuesta es regenerar los mips de esa región **en cada fotograma**. **Se adopta solo como tope de los fotogramas de mipmaps** (037-2).

**Recomendada, y aplicada** `[PREGUNTA: aplicada la recomendada: repartir entre fotogramas el trabajo caro, sin tocar ADR-0017, en dos partes]`:
- **037-1, el recorrido:** el planificador deja de calcular un rango por cada trozo sucio de la región: cuenta los sucios por región y busca los mejores **por anillos desde el foco**, parando cuando ya no puede aparecer uno mejor. El orden sale **idéntico** al de hoy con un foco distinto en cada fotograma, y cada fotograma examina del orden de los trozos que sube, no los 4096. El literal «conservar el orden parcial entre fotogramas» se descarta porque la cámara viva de la 032 lo invalida cada fotograma.
- **037-2, los mipmaps:** cada fotograma es **de trozos** (altura y nivel 0 del color, sin mips) **o de mipmaps** (una región, la que más tiempo lleva pendiente). Los mips de una región se regeneran una vez cada `colour_mipmap_interval_frames` y no en cada fotograma, con los dos topes en `data/game/terrain_view/`. Se conserva el orden de los trozos y nada queda pendiente sin límite.

## Gobierno
**ADR**: ADR-0017 (aprobado) D2, D3 y criterios 1, 2 y 3b, versión 2026-12-07 (nota posterior 2026-12-16); ADR-0007 (aprobado) decisión 11 (datos de presentación fuera del contenido y de su hash), versión 2026-11-30.
**Hash**: no toca la simulación: `b8dd4e089ab7259d` (día 1 12:00, semilla 1) sin cambio; sin soak.

## Cierre de los criterios abiertos
- CA-H031-4 se cierra con CA-H037-1-6 (medida de solo altura).
- CA-H028b-6 se cierra con CA-H037-2-6 (medida con altura, color y mipmaps).
- Cada historia hija, al pasar, marca el criterio en la ficha de origen.

## Dependencias
- 037-1: tras la [031](historia-031-subida-con-miles-de-trozos-sucios.md) (Implementada) y la [032](historia-032-foco-de-la-subida-con-la-camara.md) (Hecha).
- 037-2: tras la 037-1 y la [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) (Implementada); en serie con la [036](historia-036-refactor-de-terrain3dview-y-uploadlayout-compartido.md) (`Terrain3DView.cs`).
- Las dos, en serie con la [035](historia-035-sonda-sin-asignaciones-propias.md) (`ValleyFrameProbe.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
