# Historia 086: Puerto del plano de terreno: el plano y su lector en la captura

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-24)
> **Capa**: Núcleo (puerto entre herramientas y terraformación)
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r696-trazado-086
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: la zanja se traza como un camino; `production/informes/decisiones-2026-12-23-zanja.md`)

## Contexto
**Origen**: plan del MVP (`production/informes/plan-mvp-2026-12-22.md`, §1 y H3). Práctica 6 de épica (puerto primero): la herramienta necesita el evaluador del dueño (terraformación); esta historia deja el tipo del plano y la interfaz de lectura con su doble, sin evaluar nada. Decisión del usuario del 2026-12-23: excavar se dibuja **en modo lineal** (una polilínea con ancho y profundidad, fondo horizontal), y rellenar por área y el muro libre vienen después; el tipo ya los admite para no cambiarlo en cada historia.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 17, 18 (modo lineal y modo área), 19 y 23; `mundo/terraformacion` (aprobada), reglas 1, 9a y 14.
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`: ninguno propio (los del plano son de la 087, la 089a y la 088d); CA-76 solo en su parte de lectura (el encargo publicado se ve en la captura).
**Requisitos**: TR-trazado-010, TR-terra-011 (resto).
**ADR**: ADR-0016 (aprobado), D7, D8 y D9; ADR-0010 (aprobado), forma B de la publicación.
**Resumen del ADR**: el plano de terreno se evalúa en el hilo de la consulta, sobre una captura, con el evaluador del dueño; lo que el evaluador lee está publicado y le llega solo por interfaces de lectura.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `7ce90638`)
- `WorkOrderValidation.Evaluate(area, walls)` (`src/Simulation/World/Terraforming/WorkOrderValidation.cs:84`) es la validación con autoridad del encargo; `ConfirmWorkOrderHandler` la usa sobre el estado.
- La captura ya monta una `WorkOrderValidation` sobre lo publicado, pero solo para los caminos: `CaptureEarthworksReader` (`src/Simulation/Preview/CaptureEarthworksReader.cs`), expuesta como `IWorldReaders.Earthworks` (`IWorldReaders.cs:52`) por `CaptureReaders`. `IWorldReaders.Terrain` (`:49`) da la cota de cada celda de la captura (`CaptureTerrainReader.Surface`).
- `SessionRoads.cs` ya da a la vista `ReadersOf = capture => new CaptureReaders(capture, substrates, parameters)`: la herramienta de terreno usa los mismos lectores.
- No existe ningún tipo de plano de terreno.

## Criterios de aceptación
- [x] CA-H086-1 (el plano): `TerraformingPlan` es un valor inmutable con la acción (`TerraformingAction`: `Excavate`, `Fill`, `FreeWall`), la forma (`TerraformingForm`: `Line` o `Area`), los trazos (`ImmutableArray<ImmutableArray<Mm2>>`: una polilínea por trazo en `Line`, un polígono en `Area`), el ancho en mm (solo `Line`), el nivel en unidades de `Elevation` como `int` (en `Line`, la **profundidad** bajo el terreno del primer punto de cada trazo; en `Area`, la cota objetivo absoluta) y, para el muro libre, el índice de material y la altura (0 en las demás acciones). Cotas y alturas en `int`, como `CrownHeightField` (la prueba de arquitectura no deja nombrar `World.Terrain` desde `Presentation`). Dos planos con los mismos valores son iguales, también con los trazos en arrays distintos (por elementos). Test antes que la implementación (aserción que falla: `Assert.Equal(plan, copy)` con trazos iguales en arrays distintos).
- [x] CA-H086-2 (el lector): `IWorldReaders` ofrece `ITerraformingReader Terraforming`, con `WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls = default)`; unos lectores sin los parámetros de terraformación lo rechazan con `NotSupportedException` y un mensaje, como `Earthworks`.
- [x] CA-H086-3 (misma función, ADR-0016 D8): en una partida de prueba con un encargo confirmado y publicado, para el mismo área y muros, `CaptureReaders(capture, substrates, parameters).Terraforming.Evaluate` da el mismo motivo, huella, tramos (trabajo) y muros que `WorkOrderValidation.Evaluate` sobre el estado. Un área que pisa ese encargo da `OverlapsWorkOrder` en los dos (CA-76, parte de lectura).
- [x] CA-H086-4 (doble): `FakeTerraformingReader` en `tests/Simulation.Tests/Preview/` devuelve una evaluación fijada y registra las llamadas; lo usan la 087 y la 088b.
- [x] La prueba de arquitectura sigue en verde: `ITerraformingReader` solo lee (`ReadOnlyReadersTests`) y ningún evaluador recibe otra cosa que interfaces de lectura.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlan.cs (nuevo: `TerraformingAction`, `TerraformingForm` y `TerraformingPlan`)
- src/Simulation/Preview/IWorldReaders.cs (`ITerraformingReader` y la propiedad por defecto)
- src/Simulation/Preview/CaptureEarthworksReader.cs (implementa también `ITerraformingReader` sobre la misma `WorkOrderValidation`; si el desarrollador prefiere una clase aparte, `CaptureTerraformingReader.cs`, sigue siendo un archivo)
- src/Simulation/Preview/CaptureReaders.cs (expone `Terraforming`)
Tests: `tests/Simulation.Tests/Preview/CaptureTerraformingReaderTests.cs` (nuevo), `tests/Simulation.Tests/Preview/FakeTerraformingReader.cs` (doble), `tests/Simulation.Tests/World/Terraforming/TerraformingPlanTests.cs` (nuevo).

## Fuera de alcance
- Resolver los trazos a celdas y llenar la `PlanEvaluation`: 087 (zanja), 089a (relleno por área) y 088d (muro libre).
- Nivelar, plano inclinado y terraza: sin acción en el tipo hasta que tengan historia `[PREGUNTA: aplicada la recomendada: fuera de H3; añadir un valor al enum no rompe nada]`.
- La huella de confirmación del comando (TD-462): sigue con terraformación 021 (ver «Deuda» de la 087).

## Deuda
- `tools/comprobar-deuda.ps1` sobre estos archivos: ninguna EXACTA. CARPETA en `Preview/`: TD-205, TD-206, TD-229 (de `PlanEvaluation.cs`, que no se toca; sus disparadores no se cumplen aquí).

## Qué cambia en el hash, la huella y el soak
Nada: tipos nuevos y un lector de la captura; ningún proceso ni comando cambia. Hash del día 1 12:00 sin cambio; sin soak.

## Dependencias
- Depende de: nada abierto (`CaptureEarthworksReader` y `WorkOrderValidation` están en `main`).
- Desbloquea: 087, 088b, 089a, 088d.
- En paralelo con: 087a, 088a y 088b0 (otros archivos).

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerraformingPlanTests|FullyQualifiedName~CaptureTerraformingReaderTests" -m:1` → 4 fallan, 3 pasan.
- `TerraformingPlanTests.Equals_TwoPlansWithTheSameValuesInDifferentArrays_AreEqual`: `Assert.Equal() Failure: Values differ` (trazos iguales en arrays distintos; el record compara el array por referencia).
- `CaptureTerraformingReaderTests.Evaluate_AFreeArea_…` y `Evaluate_AnAreaOverAConfirmedOrder_…`: `NotImplementedException` en `CaptureReaders.Terraforming` (firma sin comportamiento).
- `Terraforming_ReadersWithoutTheParameters_RejectItWithAMessage`: esperaba `NotSupportedException`, dio `NotImplementedException`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → 9183 pasan; el único fallo (`ForbiddenNumericApiTests`: `System.HashCode` está prohibido) se corrigió con un hash estable (commit `fix`) y se repitió Architecture + `TerraformingPlanTests`: 497 pasan, 0 fallan. Build sin warnings, `dotnet format --verify-no-changes` limpio. Los 7 tests nuevos y `CaptureReadersTests`/`CaptureEarthworksReaderTests`/`ReadOnlyReadersTests` en verde. Sin soak (sin cambio de estado ni hash). Lentas: no tocadas.
**Decisiones propias**: `CaptureEarthworksReader` implementa también `ITerraformingReader` (opción prevista en la ficha); `TerraformingPlan` lleva `Equals`/`GetHashCode` propios con hash por combinación simple (no `System.HashCode`, prohibido por determinismo); `WallMaterial` y `WallHeight` son parámetros opcionales con 0 por defecto.

## Revisión de código
Revisada por la propia sesión sobre `main...HEAD` tras el filtro sin modelo (premisas y batería rápida en verde). Sin defectos abiertos.
- Arquitectura: sin Godot en `Simulation`; `ITerraformingReader` solo lee (`ReadOnlyReadersTests` en verde); el evaluador es la misma `WorkOrderValidation` que usa el estado (ADR-0016 D8).
- Determinismo: el hash del plano no usa `System.HashCode`; el plano no entra en el hash de partida.
- Datos: ningún valor de diseño nuevo; `HashPrime` es una constante técnica comentada.
- Sugerencia menor (no bloquea): `TerraformingPlan` no valida que `Strokes` coincida con `Form`; es de las historias 087/089a/088d, que resuelven los trazos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de estado ni de hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
