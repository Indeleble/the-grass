# Historia 094: Sin herramienta abierta no se ve el plano de caminos sin confirmar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r747-errores-herramientas
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r741, de la previa r740)

## Contexto
**Origen**: previa r740 de la 088c (`production/informes/revisiones/previa-r734-terreno-088c.md`, M1, «Fuera de esta rama»). La zanja ya lo cumple (088c); el plano de caminos se queda dibujado al salir de la herramienta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 7: «Sin ninguna herramienta abierta no se ve ningún plano sin confirmar; el selector sigue marcando las herramientas que tienen uno pendiente»; requisitos visuales, «Plano sin confirmar».
**Pruebas**: CA-03e (la parte de ocultar; el plano tenue es de la 095 y la 096).
**Requisitos**: TR-trazado-008 (lógica de presentación probada sin Godot), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D7; ADR-0029 (aprobado), raíz de composición.
**Ensamblados**: Presentation y Game · **APIs de Godot**: ninguna nueva

### Qué hay hoy (leído en el código, `61e283c5`)
- `PlanMarkModel` (`src/Presentation/Tools/PlanMarkModel.cs:79`) no mira el selector: `Marks` y `Pieces` dan el plano siempre, y `RoadToolNode._Process` (`RoadToolNode.cs:117-146`) dibuja lo que den.
- El imán y el fantasma ya se apagan fuera de Caminos/Trazar (`RoadMagnetCursor.cs:158`, `:217`, `:227`).
- El selector ya marca la herramienta con plano pendiente (`ToolSelectorBar.cs:82`).
- `ValleyView.RoadToolSetupOf` ya recibe el selector donde construye el modelo (`ValleyView.cs:294-301`).

## Criterios de aceptación
- [ ] CA-H094-1: con un plano de caminos con contenido y ninguna herramienta abierta, `Marks` y `Pieces` del modelo están vacíos y `Ghost` es null. Test antes que el cambio (firma que compile primero; aserción que falla: `Marks` no está vacío).
- [ ] CA-H094-2: al volver a abrir Caminos se dan las mismas marcas y piezas que antes de salir, sin cambiar el plano ni su versión.
- [ ] CA-H094-3: con la herramienta de terreno activa las marcas de caminos se siguen dando como hoy (la atenuación es de la 095). Ida y vuelta entre las tres situaciones (Caminos, Terreno, ninguna) sin cambiar el plano: cada cambio se ve en la lectura siguiente del modelo.
- [ ] CA-H094-4: mientras nada cambia, `Marks` y `Pieces` devuelven la misma referencia (no se redibuja por fotograma), con y sin herramienta abierta.
- [ ] CA-H094-5: los tests existentes de `PlanMarkModel` siguen en verde sin cambiarlos.
- [ ] Captura (la revisa el usuario): con un plano de caminos sin confirmar, salir con Esc: no queda plano, texto ni fantasma sobre el terreno y el selector marca Caminos como pendiente.

## Archivos
Producción: 2 (≤ 5).
- src/Presentation/Tools/PlanMarkModel.cs (recibe el `ToolSelector`, opcional: sin él se comporta como hoy. El constructor pasa a 4 parámetros)
- src/Game/Valley/ValleyView.cs (le pasa el selector)
Tests: `tests/Presentation.Tests/Tools/PlanMarkModelTests.cs` o un archivo nuevo al lado.
- `PlanMarkModel.cs` tiene ya 323 líneas (umbral orientativo: 300) y esta historia le añade código. Tope: 350; si lo pasaría, se extrae antes la clase anidada `PieceCutter` a `PieceCutter.cs` en un commit `refactor(...)` (cuenta como un archivo más: 3 en total).

## Fuera de alcance
El plano tenue y «pendiente» (095, 096). La marca «en cola», que se ve con o sin herramienta (018b-2b-3): este cambio no la toca. El diálogo de guardar o salir.

## Dependencias
Ninguna. En serie con 095 (`PlanMarkModel.cs`) y con 097, 018b-2b-3 y cualquier historia que toque `ValleyView.cs`. Las comprobaciones visuales automáticas (`RoadScenarioRunner`) abren Caminos antes de leer las marcas (`RoadScenarioRunner.cs:122`): no las afecta.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar (`ValleyView.cs`: TD-534).

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkModelToolTests" -m:1`, con el selector recibido pero sin usar:
```
GoingFromToolToTool_ShowsTheSameAgain_WithoutChangingThePlan [FAIL]  Assert.Empty() Failure: Collection was not empty
WithNoTool_ThereAreNoMarksNoPiecesAndNoGhost [FAIL]  Assert.Empty() Failure: Collection was not empty
Con error: 2, Superado: 2, Total: 4
```
**Verde final**: `dotnet build` sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` (junto con la 095): Presentation 2403 y Simulation 9314 pasan (1 omitido), 0 fallan. `tests/Presentation.Tests` entero: 2416 pasan.

**Cobertura**: CA-H094-1 a 4: `PlanMarkModelToolTests`; CA-H094-5: tests de `PlanMarkModel` sin cambios. La 095 cambia en `PlanMarkModelToolTests` lo que la 094 fijaba con Terreno (las marcas pasan a ser las de un plano pendiente).

**Captura pendiente (usuario; sesión sin MCP de Godot)**: con un plano de caminos sin confirmar, salir con Esc: no queda plano, texto ni fantasma y el selector marca Caminos como pendiente.

`PieceCutter` se sacó a su archivo en un `refactor` (3 archivos de producción).

**Deuda**: TD-534 (`ValleyView.cs`) ya tiene destino (render 041); no se toca el faldón.

## Revisión de código
Fecha: 2026-12-24 · Veredicto: APPROVED · Archivos: PlanMarkModel.cs, PieceCutter.cs, ValleyView.cs
Sin cambios obligatorios ni sugerencias. Test antes que implementación; premisas sin hallazgos. Autorrevisión: falta la revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
