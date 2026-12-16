# Épica: Muros editables
> **Capa**: Funcionalidad · **Estado**: Aplazada (después del primer hito visible) · **Historias**: 10 (10 listas; contadas en la tabla el 2026-12-16)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada; muros editables, D82 a D108) · **Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` · **Módulo**: `TheGrass.Simulation.World.Terraforming`
> **Manifiesto de control**: el de terraformación (2026-12-08b) · Creada el 2026-12-16 por decisión del usuario tras el `/scope-check` de terraformación (FAIL: 24 → 67 historias, +179 %): los muros editables salen de la épica de terraformación, que queda congelada.

## Visión general
Editar y apilar muros ya construidos: subir, bajar, recortar, ampliar (también torciendo), apilar un muro sobre otro, esquinas entre encargos distintos y su efecto sobre la pila. Es funcionalidad nueva respecto al plan original y no es necesaria para ver terreno, agua y caminos; por eso se aplaza.

Las historias siguen en `production/stories/terraformacion/` (sus enlaces y su historial no se mueven). Las cuatro de base de los muros (027, 028, 029, 036) están hechas y se quedan en terraformación.

## Decisiones que la gobiernan
- D82 a D108 (muros editables y apilados) en `production/informes/decisiones-2026-12-12.md`; D96 (subir o bajar una misma cantidad) y D107 (ampliar torciendo).
- **Guardado:** la historia 022 de terraformación (guardado) **ya no espera a la 035**. Cuando se hagan estas historias, cada una amplía la sección de guardado de muros y su códec (y sube la versión del códec de `terraforming.confirm` por turno, como hasta ahora).

## Historias
| # | Historia | Tipo | Estado | ADRs | Prioridad |
|---|---|---|---|---|---|
| [030-1](../stories/terraformacion/historia-030-1-pedir-subir-un-muro.md) | Pedir subir un muro (misma cantidad, D96) | Lógica | Lista (tras 027) | 0003, 0006, 0008 | P-F |
| [030-2](../stories/terraformacion/historia-030-2-ejecutar-la-subida.md) | Ejecutar la subida | Lógica | Lista (tras 030-1) | 0003, 0006, 0008 | P-F |
| [031](../stories/terraformacion/historia-031-cancelar-la-edicion-de-un-muro.md) | Cancelar la edición de un muro | Lógica | Lista (tras 029 y 030-2) | 0003, 0004 | P-F |
| [032-1](../stories/terraformacion/historia-032-1-pedir-bajar-un-muro.md) | Pedir bajar un muro | Lógica | Lista (tras 030-1) | 0003, 0008 | P-F |
| [032-2](../stories/terraformacion/historia-032-2-ejecutar-la-bajada.md) | Ejecutar la bajada | Lógica | Lista (tras 031 y 032-1) | 0003, 0008 | P-F |
| [033](../stories/terraformacion/historia-033-recortar-y-ampliar.md) | Recortar y ampliar un muro | Lógica | Lista (tras 031 y 036) | 0003, 0006, 0008 | P-F |
| [034](../stories/terraformacion/historia-034-apilar-muros.md) | Apilar un muro sobre otro | Lógica | Lista (tras 027 y 031) | 0003, 0004, 0006, 0008 | P-F |
| [035](../stories/terraformacion/historia-035-la-pila-bloquea-y-sujeta.md) | La pila bloquea lo de abajo y se apoya en su base | Lógica | Lista (tras 032-2, 033 y 034) | 0003, 0008 | P-F |
| [037](../stories/terraformacion/historia-037-esquinas-entre-encargos.md) | Esquinas entre muros de encargos distintos, en L y en T (D98, D106) | Lógica | Lista (tras 027) | 0003, 0006, 0008 | P-F |
| [038](../stories/terraformacion/historia-038-ampliar-torciendo.md) | Ampliar un muro torciendo (D107) | Lógica | Lista (tras 033) | 0003, 0006, 0008 | P-F |

## Orden
030-1 → 030-2 → 031 → 032-1 → 032-2; 033 tras 031 y 036 (hecha); 034 tras 027 (hecha) y 031; 035 al final; 037 tras 027; 038 tras 033. No van a la vez las que comparten `Walls.cs`, `WallDemolition.cs`, `WorkOrderValidation.cs` o `WallEditing.cs`.

## Reglas de la épica
- No se lanza ninguna hasta cerrar el primer hito visible (terreno, agua y caminos en pantalla) y la épica de terraformación.
- Las herramientas de muros de la interfaz (herramientas-de-trazado 001 a 006) esperan a estas historias además de a la herramienta de terreno.
