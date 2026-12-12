# Historia 003: Restricciones entre parámetros del terreno

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r2-datos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), F4
**Pruebas**: `pruebas.md` de generación, CA-20 (parte geométrica)
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D14 (aprobado); ADR-0007 (aprobado)
**Resumen del ADR**: lo que los datos no permiten se rechaza al arrancar, nunca al generar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validación al arrancar con error que nombra restricción y parámetros.
- Prohibido: reintentos o errores al generar.
- Límite: sin impacto.

## Criterios de aceptación
- [x] CA-20 para V1–V10, V12–V14, V17–V20 y V25–V27: con igualdad se acepta (salvo V6 y V20) y por el mínimo representable se rechaza con la restricción y los valores. — `MapGenerationRulesTests` (`Load_AtTheBoundary_*`, `Load_OneStepPastTheBoundary_*`, V6, V20 y V8 en sus tests)
- [x] Los valores propuestos cumplen todas. — `BaseData_ProposedValues_MeetEveryRestriction`, `DataFolder_LoadedWithItsBindings_HasNoErrors`

## Notas de implementación
- V1 a V20 usan los derivados `ancho_escarpe`, `escarpe_lecho`, `w_inicio` y `w_inicio_max` de F4.
- [PREGUNTA: aplicada la recomendada] V6, V7, V12, V19 y V26 usan parámetros de terraformación y caminos que aún no están en `data/`: se añaden aquí solo esos, en el archivo de su dueño, con el valor de su especificación.
- **Decidido (2026-12-10, usuario):** el ángulo de talud máximo (`angulo_talud_max_grados`) es un campo de cada sustrato en `data/world/substrates/substrates.jsonc`, no una tabla en `data/world/terraforming/`: grava 35, arena 30, limo 25, arcilla 40, roca 90 (tabla de parámetros de terraformación). Rango de esa tabla: en tierra, más que `pendiente_natural_max_grados` (V6) y hasta 89; 90 solo en roca. El nombre en inglés, según ADR-0026.
- V11 está retirada; V22 es de clima.
- V19 retirada (2026-12-12, D5; historia 026): ya no se comprueba en `MapGenerationRules.cs`. Los criterios y notas de arriba que la citan quedan sin ella.

## Notas heredadas de las historias 001 y 002
Son avisos para `/dev-story`; no añaden criterios de aceptación.
- Algunos tests de «valor en el límite» de la 002 (`Load_ParameterAtItsLimits_IsAccepted`) cambian un solo parámetro y fallarán al conectar las restricciones: p. ej. `channel_width_m` = 1 incumple V14.
- Falta comprobar mínimo ≤ máximo de la longitud de onda y de omega (`tec_*`). F4 y los criterios de esta historia no lo piden.
- Falta comprobar que la pendiente objetivo del escarpe (`tec_target_scarp_slope_deg`) quede entre `min_scarp_slope_deg` y `max_natural_slope_deg`. F4 y los criterios de esta historia no lo piden.
- La 002 dejó para la 003 que `max_nopal_patch_plants_world` no sea menor que el mínimo de nopales. Esa relación es parte de V23, que «Fuera de alcance» asigna a la historia 004: confirmar en cuál va antes de implementar.
- La lista de «Archivos» pasa de 6 (son 8 sin contar los tests, y puede hacer falta además el binding de caminos): según `CLAUDE.md`, hay que consultarlo con el usuario antes de implementar.

## Fuera de alcance
- Historia 004: V15, V16, V21, V23, V24 y V28 (plantas).

## Archivos
- src/Content/MapGenerationRules.cs
- src/Content/MapGenerationBinding.cs
- data/world/substrates/substrates.jsonc
- data/world/substrates/substrates.schema.json
- src/Content/SubstrateBinding.cs
- src/Simulation/MapGeneration/Substrate.cs
- data/logistics/roads/limits.jsonc
- data/logistics/roads/limits.schema.json
- tests/Simulation.Tests/Content/MapGenerationRulesTests.cs
- tests/Simulation.Tests/Content/SubstrateDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test --filter "MapGenerationRulesTests|SubstrateDataTests|DataFolderTests"` → 110 con error, 7 superados: `FileNotFoundException … data\logistics\roads\limits.schema.json`, `substrates.marl.max_batter_angle_deg key not allowed`, `NotImplementedException`.
**Verde final**: `dotnet test TheGrass.sln` → 5748 + 641 superados, 0 con error; build sin warnings; `dotnet format --verify-no-changes` limpio. (En una pasada anterior falló una vez `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` por presupuesto de tiempo con la máquina cargada; solo y en la pasada final, verde.)

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` La comprobación `nopalera_plantas_max` ≥ `nopalera_plantas_min` va con V23, en la historia 004.
- `[PREGUNTA: aplicada la recomendada]` V26 acepta la igualdad (amplitud exactamente 0), como pide el criterio, aunque el ADR-0009 dice «amplitud > 0».
- `[PREGUNTA: aplicada la recomendada]` Las comparaciones se hacen a 4 decimales, para que una cota derivada se pueda cumplir justo.
- `[PREGUNTA: aplicada la recomendada]` `limits.jsonc` lleva un bloque `dirt_road` hasta que los tipos de camino sean contenido.
- `[PREGUNTA: aplicada la recomendada]` El campo nuevo del sustrato no sube `schema_version` ni lleva migración: no hay datos publicados.
- «90 solo en roca; hasta 89 en tierra» se comprueba con las restricciones (error `V6`), porque el esquema no lo expresa.
- Las restricciones van unidas al binding de la generación: cargarlo exige también `substrates` y `road_limits`.

## Desviaciones
- `RoadLimitParameters` y `RoadLimitsBinding` viven en `src/Content/MapGenerationRules.cs` para no pasar de los 8 archivos autorizados.
- Rama `sesion/r2-datos` (sesión en paralelo). Soak: no cambia pasos de la simulación.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: MapGenerationRules.cs, MapGenerationBinding.cs, SubstrateBinding.cs, Substrate.cs, datos de caminos y sustratos
1. `RoadLimitsBinding` y su registro comparten archivo con las restricciones — Consecuencia: quien haga caminos no los encontrará por nombre — Propuesta: deuda (disparador: primera historia de caminos que lea `limits.jsonc`).
2. `MapGenerator.Create` sigue recibiendo `bankFlatWidthM` a mano; ya existe `RoadLimitParameters.MinNodeSpacingM` — Consecuencia: el generador podría usar un valor distinto del validado — Propuesta: deuda (disparador: historia que componga el generador con el contenido cargado).
3. Falta la comprobación de caminos `pendiente_max_grados` ≤ `pendiente_max_transitable_grados` (no es de F4) — Consecuencia: un dato incoherente de caminos pasaría — Propuesta: deuda (disparador: historia de datos de caminos).
4. `MapGenerationRules.cs` ronda las 300 líneas — Consecuencia: ninguna aún — Propuesta: descartar.

## Dependencias
- Depende de: historias 001 y 002
- Desbloquea: historia 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
- Nota: si los archivos de esquema de los dos datos nuevos hacen pasar de 6 archivos, parar y consultar.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 2 de 2 · **Desviaciones**: soak aplazado (no existe SimCli); 8 archivos sin contar tests, permitidos por el usuario (2026-12-11) · **Evidencias**: `MapGenerationRulesTests`, `SubstrateDataTests`, `DataFolderTests`; test `66606718` antes que feat `5a0abae3`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-392, TD-393 (las sugerencias 1 y 4 no se anotan: sin consecuencia)

## Decisiones fuera del diseño
- Las de «Decisiones propias» marcadas `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
