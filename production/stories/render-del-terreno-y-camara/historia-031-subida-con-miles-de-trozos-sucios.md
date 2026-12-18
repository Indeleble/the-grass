# Historia 031: Subida del terreno con miles de trozos sucios

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (abierta el 2026-12-18 por el CA-H019c-5 de la 019c; archivos contados contra `main`: 1 de producción)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-031-subida-con-miles-de-trozos-sucios
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
La medida de la [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) (`production/informes/rendimiento/rendimiento-valle-019c-2026-12-18.md`) con una región de 4096 trozos sucios da `TerrainUploader.UploadFrame` p50 ≈ 8 ms y ≈ 100 ms el primer fotograma, frente al límite de 2 ms (p99). Es el punto B de la revisión r207 de la 017. La hipótesis, aún por confirmar con la medida: `UploadScheduler.SortByRank` ordena por inserción (O(n²)) todos los trozos sucios de la región cada fotograma aunque solo se suban 32. Una obra grande (miles de trozos de una misma región) es el caso real de terraformar y de los caminos.

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: criterio de validación 2 de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3
**Resumen del ADR**: cada fotograma se suben como mucho 2 regiones y 32 trozos, con ≤ 2 ms de CPU en p99.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation (`src/Presentation/View/UploadScheduler.cs`, sin Godot)
**APIs de Godot**: ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma; el mismo orden de subida que hoy (determinista, por rango y luego por índice); los dos topes.
- Prohibido: reglas en `Game`; rebajar el límite de 2 ms.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] CA-H031-1: en `Presentation.Tests`, un test mide el planificador solo (sin Godot) con una región de 4096 trozos sucios y los topes reales; escrito antes del arreglo, anota su tiempo y asignaciones y falla si el fotograma cuesta más de lo fijado en el criterio 3. `[PREGUNTA: aplicada la recomendada: cota de pasos y no de milisegundos, para que no dependa de la máquina]`
- [ ] CA-H031-2: el orden y el contenido de lo que se sube son idénticos a los de hoy (mismos trozos, mismo orden) en los tests existentes del planificador y en uno nuevo con 4096 sucios.
- [ ] CA-H031-3: 0 B por fotograma en régimen estable, y el trabajo del planificador por fotograma es proporcional a los trozos que se suben más una pasada por los sucios (no cuadrático). `[PREGUNTA: aplicada la recomendada: selección de los 32 de menor rango sin ordenar todo, o conservar el orden parcial entre fotogramas; elige la menor]`
- [ ] CA-H031-4: remedida en el valle con la sonda `--valley-probe` de la 019c y una región de 4096 sucios: p50 y p99 de `UploadFrame` ≤ 2 ms y primer fotograma anotado; informe en `production/informes/rendimiento/`. Si no cumple, el límite no se toca: se informa con la cifra y una propuesta.

## Notas de implementación
- Medir primero cuánto del tiempo es la ordenación y cuánto la subida a Terrain3D; si es la subida, parar y decirlo.
- Aprovechar para exponer `UploadLayout` desde `TerrainUploader` y quitar la copia de la sonda (sugerencia 1 de la revisión de la 019c) solo si no pasa de 2 archivos de producción en total.

## Fuera de alcance
- Asignación por fotograma de `CameraNode`/`Projection` (historia aparte si la 019c lo confirma), agua, GPU mínima.

## Archivos
- src/Presentation/View/UploadScheduler.cs
- (opcional) src/Game/Terrain/TerrainUploader.cs y src/Game/Valley/ValleyFrameProbe.cs solo para la sugerencia de `UploadLayout`

1 archivo de producción (hasta 3 con la sugerencia). Test, que no cuenta: `tests/Presentation.Tests/View/UploadSchedulerTests.cs`.
**Hash**: no toca simulación; sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y medición en `production/informes/rendimiento/`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) (su medida), [017](historia-017-subida-por-fotograma.md)
- Desbloquea: nada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
