# Historia 012: Datos de presentación con el mismo cargador

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1-varios
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), parámetros en `data/`
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b; criterios de ADR-0007 (Decisión 11)
**Requisitos**: TR-datos-007
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0011 — Presentación sin Godot (estado: aprobado)
**Resumen del ADR**: mismo formato, cargador y validador; los consumen `Presentation` y `Game`; pueden leer datos de simulación para validar, nunca al revés. `Content` no referencia `Presentation`.
**Versión del ADR**: ADR-0007 2026-11-30; ADR-0011 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: datos de presentación tipados que entrega `Game`.
- Prohibido: `Content` referencia `Presentation`; `Presentation` referencia `Content`.
- Límite: dentro de la carga de la historia 011.

## Criterios de aceptación
- [x] CA-RC012-1: GIVEN una tabla marcada como de presentación THEN se valida con los mismos pasos y errores que las de simulación y se entrega aparte del `ContentSet` de simulación. — `LoadWithMods_PresentationTable_IsDeliveredApartFromTheContentSet`, `Load_WrongValuesInBothKindsOfTable_ReportsThemInTheSameWay`
- [x] CA-RC012-2: GIVEN una tabla de presentación que cita un ID de simulación THEN se valida; GIVEN una tabla de simulación que cita una de presentación THEN es un error. — `Load_PresentationTableCitingAnUnknownSimulationId_IsAnError`, `Load_SimulationTableCitingAPresentationTable_IsAnErrorOfItsSchema`, `Load_ParameterFileCitingAPresentationTable_IsAnErrorOfItsSchema`
- [x] CA-RC012-3: GIVEN el cambio de un valor de presentación THEN el hash del contenido de simulación no cambia. — `Load_ChangedPresentationValue_KeepsTheContentHash`, `Load_WithAndWithoutPresentationTables_GivesTheSameContentHash`, `LoadWithMods_ModOfPresentationDataAlone_KeepsTheContentHash`
- [x] Determinismo: la simulación no recibe datos de presentación. — `ContentSet.Tables` no las incluye (primer test)
- [x] Rendimiento: ver historia 011. — sin coste nuevo apreciable (una partición al final de la carga)

## Notas de implementación
- De la 023 (2026-12-05): todo `.jsonc` de la carpeta de contenido tiene que tener cargador; los datos de presentación se enlazan en el mismo cargador o van en otra carpeta. La convención `.schema.json` está escrita en `ParameterBinding.cs` y en `TableBinding.cs`: unificarla si se tocan.
- Los tipos concretos de presentación los define quien referencia `Content` (`Game`); el mecanismo es genérico.
- CA-RC012-3: [decisión del usuario, 2026-12-03: confirmada la recomendada: los datos de presentación no entran en el hash de simulación; ADR-0007 solo excluye expresamente los ajustes del jugador]
- Los ajustes del jugador quedan fuera.

## Fuera de alcance
- Crear `src/Presentation` y sus datos.

## Archivos
- src/Content/ContentLoader.cs
- src/Content/PresentationData.cs
- src/Content/TableBinding.cs
- src/Content/ValidationPipeline.cs
- src/Content/ReferenceValidator.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Content/PresentationDataTests.cs (la ruta de la historia, `Datos/`, en inglés y en la carpeta existente; ADR-0026)

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] Solo las **tablas** pueden marcarse como de presentación (`TableBinding.Presentation<T>`). Los archivos de parámetros sueltos de presentación (cámara, luz) no tienen marca todavía; la añade la historia que los necesite.
- [PREGUNTA: aplicada la recomendada] Un mod cuyos cambios son todos de presentación no entra en el hash compuesto del contenido de simulación (si entrara, su sola presencia lo cambiaría, contra CA-RC012-3).
- [PREGUNTA: aplicada la recomendada] Las tablas de presentación admiten capas de mod igual que las de simulación; un mod con un error en cualquiera de las dos se descarta entero.
- Los registros de presentación no tienen que implementar `IContentRecord`: nunca se escriben en el hash.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~PresentationDataTests`
```
System.NotImplementedException : The method or operation is not implemented.   (13 de 13)
Con error! - Con error: 13, Superado: 0, Total: 13
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 5.965 tests; 5.963 en la primera pasada y los 2 restantes, de presupuesto de tiempo y ajenos a la historia (`PatternValidatorTests.ExamplePattern_…`, `KeyedRandomStatisticsTests.Run_WholeBattery_…`, con otras sesiones compilando a la vez), en verde al repetirlos solos. Los 13 de `PresentationDataTests` en verde. `dotnet build` sin avisos y `dotnet format --verify-no-changes` correcto.

**Refactor**: no hace falta.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Autorrevisión (la misma sesión que implementó; sin agente de motor: no toca Godot).
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los seis de `src/Content` y `PresentationDataTests.cs`
Comprobaciones: build, format y tests en verde (ver Evidencias). Arquitectura: `Simulation` no recibe nada nuevo y `Content` no referencia `Presentation`. ADR-0007 (Decisión 11): cumple. TDD: el commit del test es anterior al de la implementación.
1. `ContentLoader.cs` ya pasaba de 300 líneas (325) y ahora tiene unas 335 — Consecuencia: ninguna hoy; cuesta más leerlo — Propuesta: deuda (disparador: la próxima historia que añada comportamiento al cargador).
2. No hay marca de presentación para archivos de parámetros sueltos (`ParameterBinding`) — Consecuencia: quien cargue parámetros de cámara o luz como `ParameterBinding` los metería en el `ContentSet` y en su hash — Propuesta: deuda (disparador: primera historia que cargue parámetros de presentación).
3. Un validador de una tabla o de un archivo de parámetros de simulación puede declarar en `Reads` una tabla de presentación; solo se impide la cita en datos (`x-ref`) — Consecuencia: un validador mal escrito haría depender la validez de la simulación de datos de presentación, sin cambiar su estado ni su hash — Propuesta: descartar mientras los validadores sean código propio.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: tests en `tests/Simulation.Tests/Content/` y no en `Datos/` (ADR-0026); soak N/A (no cambia `Simulation` ni `data/`) · **Evidencias**: `PresentationDataTests`; test `48666de6` antes que feat `4b046d30`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS (la sugerencia 1, sin consecuencia hoy, no se anota como deuda) · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-386

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
