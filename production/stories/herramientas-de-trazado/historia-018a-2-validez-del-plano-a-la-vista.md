# Historia 018a-2: La validez del plano, a la vista

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 018a-1)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018a-2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 2 de 2 de la [018a](historia-018a-dibujar-el-plano-de-un-camino.md) (D114).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 (validez a la vista, nunca solo por color); `interfaz/idioma-y-textos` (aprobada)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0017 2026-12-07; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `MeshInstance3D`, `Label3D`

## Criterios de aceptación
- [ ] CA-H018a-3: dado un `PreviewResult`, cada parte muestra su clase con trama o icono y su motivo en texto (no solo color); sin resultado actual, el plano muestra «calculando» (`tools.status.calculating`, de 017b); con error, `tools.status.query_failed`.
- [ ] CA-H018a-4: cada código de motivo que puede devolver `RoadPlanEvaluator` tiene su clave `tools.reason.<código>` en `data/locale/en/tools.po` y `data/locale/es/tools.po`.
- [ ] CA-H018a-5: captura revisada por el usuario: un plano con una parte construible y otra con problema, el mismo plano «calculando» y el mismo con la consulta fallida.

## Cómo se inyecta el dato de prueba
- `RoadToolNode` expone `ShowResult(PreviewResult?)`; es la misma entrada que usará 018b-1 con la consulta real (`null` es «calculando»).
- Para las capturas, `PreviewSamples.cs` (solo `#if DEBUG`) construye en C# tres resultados fijos con `PreviewResult.Success` y `PreviewResult.Failure` sobre el plano que haya trazado, y `RoadToolNode` expone, también solo en Debug, `ShowSample(string name)` con `mixed`, `calculating` y `failed`. La captura lo llama con `run_script` de godot-mcp-runtime pasando el nombre: GDScript no puede construir un `PreviewResult`.
- `ValleyView.cs` no se toca: el nodo ya está enganchado desde 018a-1.

`[PREGUNTA: aplicada la recomendada: muestras compiladas solo en Debug e invocadas por nombre, en vez de un argumento de línea de órdenes o de un nodo de pruebas en la escena]`

## Archivos
Producción: 5.
- src/Game/Tools/RoadToolNode.cs (de 018a-1)
- src/Game/Tools/PlanDrawing.cs (de 018a-1: clases, tramas y motivos)
- src/Game/Tools/PreviewSamples.cs (nuevo, solo Debug)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)

## Fuera de alcance
Consulta real (018b-1), confirmar y «en cola» (018b-2).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Bloqueo (sesión r324, 2026-12-19)
Estado real: **sigue `Lista`, no `Implementada`**. Implementado y confirmado: textos en/es (commits `test` y `feat` de los `.po`) y el dibujo del plano con trama, color y texto por parte (commit `feat` de `PlanDrawing`, `RoadToolNode`, `PreviewSamples`). Compila sin warnings y `dotnet format` limpio. Dos tests rápidos fallan por la arquitectura:
1. `ArchitectureTests.Game_NamesNoWorkingStateOfTheSimulation`: `src/Game/Tools` nombra `TheGrass.Simulation.Geometry` (`Mm2`), `.Preview` (`PreviewResult`, `PlanPartClass`, `PlanPart`) y `.Roads` (`RoadPlanReasons`, solo `PreviewSamples`). Esos espacios solo los nombra `Presentation` («Game asks Presentation»).
2. `NoLiteralsInCodeTests.Ca23_...`: la clave `"tools.reason." + reason.Code` es una concatenación; la única marca admitida es `// text-literal-ok: debug`.
Salida recomendada (necesita archivos de `Presentation` fuera de lo reclamado y excede los 5 archivos de producción): un tipo en `src/Presentation/Tools` (por ejemplo `PlanMarkModel`) que reciba el `PreviewResult`, y devuelva por parte su clase propia y sus `TextKey` ya resueltas desde una tabla código→clave, más sus tests xUnit. `Game` solo dibujaría ese modelo. `PreviewSamples` sigue la misma vía.
Captura (CA-H018a-5): no intentada, porque el código aún no está aprobado. Qué debe mirar el usuario: plano «mixed» (azul liso / rojo con aspas / ámbar con rayas), «calculating» (gris con puntos) y «failed», todos con el texto encima.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 018a-1; 012 (hecha). Textos en serie con 017b, 018b-2, 020 y 021b-2.
- Desbloquea: 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
