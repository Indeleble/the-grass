# Historia 001: Datos y validación de las necesidades

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha (2026-12-09)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/necesidades-001-datos-y-validacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-09

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 1, 5, 14 y 15 y «Parámetros»
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-01, CA-26, CA-28, CA-62 y CA-98
**Requisitos**: TR-nec-004, TR-datos-001, TR-idioma-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0026 — Identificadores en inglés (estado: aprobado)
**Resumen del ADR**: los datos viven en `data/` en JSONC con esquema, IDs de texto estables y validación al arrancar (con el orden de validación cruzada con las franjas de tiempo); el código define comportamientos, no valores.
**Versión del ADR**: vigentes al 2026-12-09 (la fecha de cada uno se lee al revisar)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo valor de balance en `data/` con esquema junto al archivo; IDs de texto convertidos a enteros al cargar; claves e identificadores en inglés.
- Prohibido: valores de diseño en el código; lógica en los datos.
- Límite: la validación corre solo al arrancar.

## Criterios de aceptación
- [ ] CA-01 (parcial: cuatro necesidades, refugio y ocho franjas cumplidos; `lena` con 6.000 puntos/m³ y `comida` con `alimento` pasan a la épica de recursos, TD-279): GIVEN los `data/` propuestos WHEN se cargan THEN hay cuatro necesidades con nivel y la condición refugio con IDs estables, el horario tiene las ocho franjas, `lena` lleva la etiqueta `combustible` con 6.000 puntos/m³ y `comida` la etiqueta `alimento`.
- [ ] CA-26 (parcial: todo cumplido salvo el `combustible` sin `calor_pts_por_unidad`, que depende del catálogo de recursos, TD-279): GIVEN un horario con 23 h cubiertas, solapes, sin `dormir`, límites no múltiplos de `paso_mundo_s`, `dormir` de 4 h o de 5 h 49 min, `umbral_urgente` ≤ `umbral_carencia`, `duracion_servicio_h` mal alineada o un `combustible` sin `calor_pts_por_unidad` WHEN se validan THEN cada uno se rechaza con un mensaje que nombra la franja o el parámetro; `dormir` de 5 h 50 min o de 7 h se acepta.
- [x] CA-28: GIVEN el horario propuesto y las franjas de `partida/tiempo` WHEN se validan juntos THEN los límites de `dormir` y `trabajo` coinciden; si se mueve el fin de `trabajo_tarde` a 16:00 sin mover la franja de tiempo, se rechaza.
- [ ] CA-62 (no cumplido aquí: depende del catálogo de recursos, que no existe en `data/`; TD-279): GIVEN el catálogo del MVP WHEN se cargan `comida` y `ceniza` THEN `comida` es kg con masa 1 y etiqueta `alimento`, `ceniza` es m³ con masa 600 kg/m³ y etiqueta `enmienda`, y ningún tipo de almacenamiento admite `ceniza`.
- [x] CA-98: GIVEN una jornada de 10 h y otra de 10,1 h con `jornada_max_h` = 10 WHEN se validan THEN la primera se acepta y la segunda se rechaza con un mensaje que nombra el parámetro; la de 8 h valida.
- [x] Tipo de valor o parseo: cada error de datos lanza el error de validación del registro de contenido con el ID de la franja o del parámetro; ningún valor tiene un `default` silencioso.
- [x] Determinismo: sin azar; la carga es idéntica en todas las ejecuciones.
- [x] Rendimiento: sin impacto esperado — solo corre al arrancar.

## Notas de implementación
- Sigue las pautas de ADR-0007: esquema junto al archivo, validación cruzada en el orden del TR-nec-004 (primero tiempo, después necesidades) y conversión de IDs de texto a enteros.
- `jornada_max_h` tiene un solo dueño (TR-datos-005; N-A3): trabajo y necesidades lo leen, no lo copian; un test comprueba que no hay claves duplicadas.
- Nombres de clave y de ID en inglés británico (ADR-0026): `water`, `food`, `rest`, `warmth`, `shelter`, `fuel`, `food_item`…; los nombres exactos los fija la historia contra el glosario.
- Carpetas nuevas: `data/settlers/needs/`, `src/Simulation/Settlers/Needs/` y `tests/Simulation.Tests/Settlers/Needs/` requieren el permiso del usuario antes de crearlas.
Todo valor nuevo va a `data/` (`data/settlers/needs/needs.jsonc`, `schedule.jsonc` → claves con unidad en el nombre).

## Fuera de alcance
- Historia 002 a 005: el comportamiento que usa estos datos.

## Archivos
- data/settlers/needs/needs.jsonc, schedule.jsonc y su esquema (esquema junto al archivo)
- src/Simulation/Settlers/Needs/NeedsDefinition.cs
- src/Simulation/Settlers/Needs/NeedsDefinitionValidator.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsDefinitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): commit `fe00ca91`: 25 tests en rojo; el validador era un esqueleto (`NotImplementedException`) y no existían `data/settlers/needs/*` (`DirectoryNotFoundException`).
**Verde final** (lo rellena /dev-story): commit `18881d26`: los 25 tests de `Settlers.Needs` en verde. Commit `e893712a` (infraestructura de tests, aparte): `LoadBaseGame` registra `NeedsDataBindings.Needs` y `Schedule`. Commit `9326f4d0` (aparte, autorizado por la principal): `WorldTimeDataTests.Binding_Names_AreTheEnglishOnes` añade `NeedsDataBindings.Needs, NeedsDataBindings.Schedule` a su `ContentLoader`. Resultado final: `dotnet test TheGrass.sln` 4052 superados, 0 fallos; `dotnet format --verify-no-changes` limpio. Sin fallos restantes.
**Deuda sugerida a la principal**: el validador de necesidades ronda las 400 líneas; refactor pendiente (no hecho aquí).

**Revisión de código** (`/revisar-codigo`, autorrevisión de la misma sesión que implementó, sin contexto limpio): veredicto **APROBADO CON SUGERENCIAS** (APPROVED WITH SUGGESTIONS). Sin referencias a Godot, sin valores de diseño en el código (las constantes de reloj son universales y están comentadas), sin azar ni `DateTime`, errores de datos con archivo y clave. Sugerencias: (1) `NeedsDefinitionValidator.cs` ronda las 400 líneas, sobre el umbral orientativo de 300 de la clase; se aceptó para respetar el límite de 6 archivos y conviene dividirlo (binding / reglas) en un refactor aparte; (2) `Level(...)` devuelve `default` para condiciones, y `default(Ratio)` es 0/1 (deuda ya anotada); (3) la revisión fue de una sola sesión y de lectura selectiva del validador, no independiente.

**Decidido (2026-12-09)** por el usuario:
- Binding y reglas en un solo archivo (`src/Content/NeedsDefinitionValidator.cs`), como `LifecycleBinding.cs`, para quedar en 6 archivos.
- Las franjas de `partida/tiempo` llegan por parámetro (`Schedule(timeBandLimitsSeconds)`); los tests usan los límites propuestos (06:00, 07:30, 12:00, 13:30, 17:00, 22:00).
- Etiquetas en inglés: `food_item` (alimento) y `fuel` (combustible).
- `wear_per_h` del calor = 0 (su desgaste depende del frío del día: historia 004).

**Fuera de esta historia, para la épica de recursos** (catálogo de `comida`, `lena` y `ceniza` aún no existe en `data/`): de CA-01, que `lena` lleve `combustible` con 6.000 puntos/m³ y `comida` `alimento`; de CA-26, el `combustible` sin `calor_pts_por_unidad`; y CA-62 entero (`comida` y `ceniza`, y que ningún almacenamiento admita `ceniza`).

## Dependencias
- Depende de: épicas registro-de-contenido, azar-determinista, numeros-exactos (hechas o en curso) y `recursos-y-materiales` (el catálogo de `comida`, `lena` y `ceniza`)
- Desbloquea: 002, 003, 004, 005

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli; desviación aceptada por el usuario el 2026-12-09.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica: sin cambios visibles.)
- [x] /revisar-codigo aprobado. (Con sugerencias; autorrevisión.)
