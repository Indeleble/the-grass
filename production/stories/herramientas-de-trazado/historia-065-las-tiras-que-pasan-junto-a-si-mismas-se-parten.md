# Historia 065: Las tiras que pasan junto a sí mismas se parten

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la cadena 066 → 067: comparte `RoadPlanPieces.cs` con la 067)
> **Capa**: Simulación (corte de piezas) + Presentación (triangulación)
> **Tipo**: Lógica + Visual
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: captura `caminosmal4` (usuario, 2026-12-20): un triángulo de quiebros agudos sale solo con contornos, sin relleno. Diagnóstico: `production/informes/diagnosticos/diagnostico-triangulo-sin-relleno-2026-12-20.md` (sesión r492, solo lectura; causa probable, no ejecutada). `StripRing` (`src/Simulation/Roads/RoadPlanPieces.cs`, ~:382-416) calcula los dos lados de cada cinta sin comprobar que el contorno no se cruce; una cinta solo se parte en quiebros y nodos, así que un trazo que vuelve a pasar a menos de su ancho de sí mismo sin cortarse da un contorno no simple. `EarCutter.Cut` (`PlanPieceMesh.cs` ~:369-386) se atasca y devuelve los triángulos que salieron, sin error: no salta «The plan could not be cut into pieces» (`RoadToolNode.cs:99`). Rompe CA-H038-3 (ningún contorno se cruza consigo mismo, con tests solo de desvíos 30/45/90/135°) y CA-H040-2 (área de triángulos = área del polígono).
**Qué hace**: parte la cinta donde su anillo deja de ser simple (en escuadra, como un quiebro sin plataforma); el evaluador rechaza el plano con una razón nueva («el camino se solapa consigo mismo», `NotBuildable`); y un corte incompleto de la triangulación se informa en vez de callarse.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4. **Decisión aplicada** `[PREGUNTA: aplicada la recomendada]`: partir la pieza (se dibuja todo; el solape doble se acepta porque el plano ya es inconstruible) frente a fusionar el solape como una unión de la tira consigo misma (diseño nuevo de ADR-0016 D4: otra épica si el usuario lo pide).

## Criterios de aceptación
- [ ] CA-H065-1: para el trazo en U `(0,0)→(20000,0)→(20000,3000)→(0,3000)` mm (sección de 4000 de ancho) y la variante `(0,0)→(8000,-12000)→(16000,-4000)→(1500,-1000)`, cada contorno de `RoadPlanPieces.Of` es simple (reutilizar `AssertNoEdgesMeet` de la 038). Si el eje no sale exactamente así tras el redondeo, separar las patas 3500 mm. Test en `RoadPlanPiecesTests`.
- [ ] CA-H065-2: con un anillo en forma de pajarita, `PlanMeshCache.Of` nunca devuelve en silencio menos área que la del contorno: o la cubre o informa del fallo, y `PlanMarkModel` lo pasa a `PiecesFailure` para que avise `RoadToolNode` (una vez por versión).
- [ ] CA-H065-3: el plano de la U lo rechaza el evaluador con la razón nueva (clave en `data/locale/{en,es}/tools.po`). El evaluador lo detecta porque `RoadPlanPieces` marca la pieza que ha tenido que partir por solape de su anillo (dato nuevo en la pieza, que lee `RoadPlanLimits`); la ficha de la sesión concreta el nombre y el test cubre las dos entradas de CA-H065-1.
- [ ] CA-H065-4: caso del «ojo» (diagnóstico B): una diagonal que cruza dos veces un lazo a 25-35° da toda unión de 3 o más ramas con plataforma, o el evaluador da la razón de ángulo. Si falla, se anota como hallazgo en la ficha y no se arregla aquí. Ver también CA-H067-3 (unión compuesta sin piezas): lo que ya cubre la 067 no se arregla aquí.
- [ ] CA-H065-5: hash del día 1 sin cambios (`b8dd4e089ab7259d`).
- [ ] CA-H065-6 (captura, la revisa el usuario o el escenario automático de la 064): el triángulo de `caminosmal4.png` con relleno.

## Archivos
Producción (4, a recontar contra `main`): `src/Simulation/Roads/RoadPlanPieces.cs`, `src/Simulation/Roads/RoadPlanLimits.cs`, `src/Presentation/Tools/PlanPieceMesh.cs`, `src/Presentation/Tools/PlanMarkModel.cs`; datos: `data/locale/en/tools.po` y `data/locale/es/tools.po`.

## Fuera de alcance
Fusionar el solape como unión (otra épica); el imán y los cruces con lo construido (042-046).

## Dependencias
- Depende de: 058 integrada (hecho; mismos `RoadPlanLimits.cs` y `PlanMarkModel.cs`); 066 integrada (si no, tomaría la α por «se solapa consigo mismo» en vez de hacer nodo); y 067 integrada (comparten `RoadPlanPieces.cs`: la 067 va antes, y las piezas con anillo que dibuja también pasan por el corte de esta).
- Orden: **066 → 067** (una sesión) y después **065** (otra sesión, sobre `main` con las dos integradas).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1 12:00).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
