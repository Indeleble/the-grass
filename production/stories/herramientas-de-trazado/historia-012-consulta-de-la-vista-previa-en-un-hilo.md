# Historia 012: La consulta de la vista previa en un hilo de trabajo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Sesión**: Opus (hilos)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-15

## Contexto
**Origen**: D114 (plano que confirmar: vista previa).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 4 (revalidación), regla 11 («Camino fantasma»: una consulta en vuelo, «calculando», error) y Requisitos visuales («respuesta»)
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7: hilo de trabajo de `Presentation` sobre una captura inmutable de lo publicado, una en vuelo y una pendiente, coalescencia por versiones, entrega en una casilla que se recoge en el fotograma, error como estado, `IPreviewExecutor` en línea y con hilo; D8: el evaluador es el del dueño (`IPlanEvaluator<TPlan>`).
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: existen `IPlanEvaluator<TPlan>`, `IWorldReaders`, `PlanEvaluation` y `PlanFingerprint` en `src/Simulation/Preview/`; no existen `WorldCapture`, `PreviewRequest`, `PreviewResult` ni `IPreviewExecutor`. La prueba de arquitectura no deja a `Presentation` nombrar `TheGrass.Simulation.Preview`.

## Criterios de aceptación
- [x] CA-H012-1: genérica sobre el plano: recibe (id de plano, versión, plano, lectores de la captura) y devuelve (id, versión, paso de la captura, `PlanEvaluation`, huella, correcto o error).
- [x] CA-H012-2: como mucho una consulta corre y una espera; una petición nueva sustituye a la que espera; al terminar la que corre se lanza la que espera.
- [x] CA-H012-3: el resultado de otro plano o de una versión superada no se da como actual; se ofrece solo como «último recibido, calculando» (por versiones, sin reloj).
- [x] CA-H012-4: una excepción del evaluador vuelve como estado de error: la validez es desconocida y «se puede confirmar» es falso hasta una consulta correcta.
- [x] CA-H012-5: con el ejecutor en línea, el mismo resultado que con el de hilo para la misma secuencia de peticiones (sin carreras); el de hilo nunca llama a nada del hilo principal: el resultado se recoge al llamar a `Collect()` en el fotograma.
- [x] CA-H012-6: `Presentation` puede nombrar `TheGrass.Simulation.Preview` (ADR-0016 D7 y D8); se añade a lo permitido de `ArchitectureTests` con su porqué.

## Archivos
- src/Presentation/Tools/PreviewQuery.cs (nuevo)
- src/Presentation/Tools/PreviewResult.cs (nuevo)
- src/Presentation/Tools/IPreviewExecutor.cs (nuevo; con la versión en línea)
- src/Presentation/Tools/ThreadPreviewExecutor.cs (nuevo)
- tests/Presentation.Tests/Tools/PreviewQueryTests.cs (nuevo)
- tests/Simulation.Tests/ArchitectureTests.cs

## Fuera de alcance
La captura del mundo (015); la cancelación cooperativa entre tramos y el cálculo incremental por tramo (ADR-0016 D9, con la herramienta de terreno); medir el objetivo de 100 ms (con el plano real, tras 015).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: d5bfaf9e, no compilaba (CS0246: faltaban `PreviewQuery`, `PreviewCapture`, `IPreviewExecutor`, `PreviewResult`). **Verde final**: 8e670e9b, Presentation.Tests 1411 y ArchitectureTests 38 en verde, build sin warnings y `dotnet format` limpio.

## Revisión de código
Fecha: 2026-12-16 (r206; actualiza la de r203) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `PreviewQuery.cs`, `PreviewQueryTests.cs`
Una pasada sobre lo cambiado, tras premisas (sin hallazgos), batería rápida (Presentation 1453, Simulation 8119, en verde) y `dotnet format --verify-no-changes`. TDD: test d87bcc66 antes que 2db32b8d (fallo inicial: en línea, `ArgumentException` por `Request`; con hilo, 10 s en «calculando»).
1. Una excepción del evaluador con `Message` vacío no volvía como estado de error (CA-H012-4). — Consecuencia: la vista previa se quedaba en «calculando» para siempre con el ejecutor de hilo. — Propuesta: arreglado en 2db32b8d (se usa el nombre del tipo).
2. Pedir otra vez el mismo plano y versión con una captura nueva (revalidación, regla 4) deja `Current` y `CanConfirm` en la respuesta de la captura anterior mientras corre la nueva (`PreviewQuery.cs:22`). — Consecuencia: si el flujo de confirmar se fía de `CanConfirm`, puede enviar con una validación vieja. — Propuesta: deuda (disparador: la historia que conecte confirmar, 015 o 016).

## Dependencias
- Depende de: nada en código (se prueba con un evaluador de prueba).
- Desbloquea: 015, 016 y, de los muros, 004.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED, 2026-12-15, sin cambios obligatorios ni sugerencias).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 y a herramientas 017 y 018 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
