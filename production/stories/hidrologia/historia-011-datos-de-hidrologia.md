# Historia 011: Datos de hidrología y validación

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r57-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** para crear `data/water/hydrology/` (y `src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), sección Parámetros
**Pruebas**: `pruebas.md` (en borrador), CA-24, CA-33
**Requisitos**: TR-agua-010
**ADR**: ADR-0007 — Datos y esquema (aprobado); ADR-0013 (aprobado), D2, D5
**Resumen del ADR**: JSONC con JSON Schema, validado al arrancar y convertido a estructuras tipadas.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Content, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: unidad en el nombre; `x-flow` en las tasas y duraciones.
- Prohibido: parámetros de `mundo/clima` duplicados aquí; hidráulica por sustrato (historia 017).
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] `hydrology.jsonc` carga los parámetros de la tabla de la especificación (menos los de sustrato, vegetación y clima), con su valor y su rango; fuera de rango se rechaza nombrando el parámetro y en el límite se acepta (CA-24).
- [ ] Incluye los de ADR-0013: `moisture_substeps_per_natural_day` (4) y `moisture_lead_steps` (20).
- [ ] Restricciones: `factor_anio_seco` < 1 < `factor_anio_humedo`; algún caudal > 0; `dias_estables` < `dias_max`; `histeresis_inundacion` < `margen_inundacion`; `dias_pico_crecida` ≤ `dias_por_estacion` − 1 (CA-33).
- [ ] Los nombres en inglés se listan en el informe para el glosario.

## Notas de implementación
- Las restricciones que necesitan `tormentas_por_estacion` o la pendiente mínima del cauce quedan anotadas como pendientes: sus datos son de clima (sin implementar) y de generación. `[PREGUNTA: aplicada la recomendada]`
- Añadir un parámetro suelto sigue el mecanismo de `WaterCoreBinding`.
- La tabla se registra en la lista única `src/Content/BaseGameContent.cs` (ADR-0029 D1; la crea montaje 004), que usan SimCli y `Game`. `WorldTimeDataTests` tiene además su propia lista de enlaces: se añade allí.
- Decisión D7 (2026-12-12): los datos con reloj «por día de juego, sin `factor_calendario`» (`dias_estables_asentamiento`, `dias_max_asentamiento`, los dos umbrales de asentamiento) llevan una marca propia. La nota de ADR-0007 y la marca del cargador aún no existen: comprobarlo al empezar y, si siguen sin existir, parar y consultar. `[PREGUNTA: aplicada la recomendada: no inventar la marca en esta historia]`

## Fuera de alcance
- El uso de los valores (012 en adelante).

## Archivos
- data/water/hydrology/hydrology.jsonc
- data/water/hydrology/hydrology.schema.json
- src/Content/HydrologyBinding.cs
- src/Content/HydrologyValidator.cs
- src/Simulation/Water/HydrologyParameters.cs
- src/Content/BaseGameContent.cs
- tests/Simulation.Tests/Content/HydrologyParametersTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HydrologyParametersTests|FullyQualifiedName~WorldTimeDataTests.Binding_Names"`, solo con las firmas:
```
System.NotImplementedException : The method or operation is not implemented.   (HydrologyBinding.Parameters)
System.IO.DirectoryNotFoundException : ... data\water\hydrology\hydrology.schema.json   (7 tests del esquema)
Con error: 144, Superado: 1 (Binding_Names_AreTheEnglishOnes, solo constantes), Total: 145
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/montaje/historia-004-lista-unica-del-juego-base.md
- Desbloquea: historias 009, 010, 012, 017, 022, 023, 025 y 027 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
