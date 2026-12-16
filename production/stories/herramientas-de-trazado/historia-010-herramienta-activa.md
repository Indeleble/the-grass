# Historia 010: Herramienta activa, subherramienta y opciones recordadas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (herramienta activa).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 (acciones con contexto y condición), 2b (volver, pasos 3 y 4), 7 (cambiar de herramienta y salir), 9 (opciones recordadas) y 10 y 17 (subherramientas); `interfaz/camara-y-controles` (aprobada), reglas 15 a 19 (contextos y niveles)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado): estado de la herramienta en `Presentation`, sin Godot.
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

Reutiliza el resolutor de acciones (`src/Presentation/Input/ActionResolver.cs`): la herramienta activa decide qué contextos de nivel 3 y 4 están activos.

## Criterios de aceptación
- [x] CA-H010-1: sin herramienta, elegir caminos la activa con su subherramienta por defecto (Trazar); elegir terreno, con la suya; el perfil de entrada activo pasa a ser el de la herramienta y su subherramienta.
- [x] CA-H010-2: cambiar de herramienta o salir conserva el plano de cada una; el selector dice qué herramientas tienen un plano pendiente (regla 7).
- [x] CA-H010-3: cada herramienta recuerda su subherramienta y sus opciones mientras dura la partida; el imán y «respetar caminos» vuelven a activarse al abrir la herramienta tras salir, pero no al pasar a la otra y volver (regla 9).
- [x] CA-H010-4: cambiar de subherramienta suelta la selección, cancela el gesto armado y termina el trazo en curso como «terminar trazo» (Estados y transiciones, párrafo final): la herramienta lo pide a su plano por una interfaz, sin conocer su forma.
- [x] CA-H010-5: «volver» con Esc sin nada que hacer sale de la herramienta (regla 2b, paso 4); el clic derecho nunca sale.
- [x] CA-H010-6: una acción de subherramienta que no existe en la herramienta activa no actúa y su entrada pasa al nivel inferior (regla 2).

## Archivos
- src/Presentation/Tools/ToolSelector.cs (nuevo)
- src/Presentation/Tools/ToolKind.cs (nuevo)
- src/Presentation/Tools/ToolOptions.cs (nuevo)
- tests/Presentation.Tests/Tools/ToolSelectorTests.cs (nuevo)

## Fuera de alcance
Las herramientas de la extensión (acequias, zonas, edificios); el selector en pantalla (017); las teclas en `data/` (render 006a).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `ceddd6ec`, no compila (CS0234/CS0246: no existen `TheGrass.Presentation.Tools`, `ToolSelector`, `IToolPlanSlot`) · **Verde final**: `427e03bd`, rápidas en verde (Presentation 1323, Simulation 7753), `dotnet format` sin cambios

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ToolSelector.cs, ToolKind.cs, ToolOptions.cs, ToolSelectorTests.cs
1. Los perfiles de entrada aún no están en `data/`: el selector fija los ids `no_tool`, `roads_*` y `terrain_*` y exige que existan. — Consecuencia: si los datos usan otros ids, el selector no se construye. — Propuesta: deuda (disparador: historia que escriba los datos de entrada o 017).

## Dependencias
- Depende de: nada en código.
- Desbloquea: 011, 017, 019 y, de los muros, 002.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 y a herramientas 017 y 018 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
