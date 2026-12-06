# Historia 001: Datos de ciclo de vida (tablas y parámetros)

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-datos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), «Parámetros (van a data/)», F1 a F7
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-01 (la parte que no son los nombres)
**Requisitos**: TR-datos-001, TR-idioma-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0026 — Identificadores en inglés (estado: aprobado)
**Resumen del ADR**: el contenido y sus parámetros viven en `data/` con esquema validado e IDs estables; las claves son inglés británico con unidad al final.
**Versión del ADR**: ADR-0007 2026-11-30 · ADR-0026 2026-12-05
**Ensamblado**: Simulation (datos en `data/`)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: claves y valores en inglés con el glosario (`female_probability`, `orientation_weights`, `female_fertility_by_age`, `male_fertility_by_age`; los términos que falten se añaden al glosario en esta historia); `schema_version` 1; unidad al final del nombre.
- Prohibido: valores de balance en el código; nombres en español; el nombre de la tabla cambia el hash de datos, así que se fija ahora.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [ ] CA-01 (tablas): GIVEN `data/settlers/lifecycle/` WHEN se carga THEN hay cinco etapas (infancia, adolescencia, adultez, madurez, vejez) con `capacidad_laboral` 0; 0,7; 1; 1; 1 (con las claves en inglés); `riesgo_por_edad` y `fertilidad_por_edad` con los puntos de F2 y F5; `prob_mujer` 0,5; `pesos_orientacion` 90 / 5 / 5; `fertilidad_hombre_por_edad` 16 → 0; 18 → 1; 50 → 1; 65 → 0; y al menos una especie funeraria.
- [ ] Todos los parámetros de la tabla «Valores» de la especificación existen con su valor propuesto y su rango en el esquema (edades, tasas, factores de salud y carencia, parejas, concepción, gestación, posparto, `v_min_funeraria`); solo los de este sistema.
- [ ] Un valor fuera del rango del esquema se rechaza al validar contra él (una prueba por un parámetro de cada tipo: real, lista de pares, pesos).
- [ ] Determinismo: el hash de `data/` es estable entre dos cargas.
- [ ] Rendimiento: sin impacto esperado — solo datos.

## Notas de implementación
- Los rangos seguros salen de la tabla «Valores» y de «Parámetros» de la especificación; lo que no esté se marca `[PREGUNTA]`.
- El inicio de la madurez y de la vejez **no** se declara aquí: son `edad_inicio_declive_anios` y `edad_declive_fuerte_anios` de atributos (único dueño del número; CA-06).
- `especies_funerarias` es una lista de IDs de especie de vegetación, «por confirmar»; si vegetación aún no tiene el catálogo en `data/`, se escribe chopo y taray como IDs de texto y se anota la dependencia en la 018.
- Las listas de nombres no van aquí: las escribe la 002.
Todo valor nuevo va a `data/` (`data/settlers/lifecycle/lifecycle.jsonc` → claves del glosario).

## Fuera de alcance
- Historia 002: las tres listas de nombres.
- Historia 003: el tipado en C# y las validaciones cruzadas (p. ej. `edad_pareja_min_anios` ≥ `edad_fin_adolescencia_anios`).

## Archivos
- data/settlers/lifecycle/lifecycle.jsonc
- data/settlers/lifecycle/lifecycle.schema.json
- docs/20-arquitectura/glosario-de-identificadores.md (términos nuevos que falten)
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~LifecycleDataTests"`: los tests de `LifecycleDataTests` fallan, los de datos porque `data/settlers/lifecycle/lifecycle.jsonc` no existe y los de carga con `System.NotImplementedException : The method or operation is not implemented.` (el binding mínimo solo tiene la firma).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: `production/stories/registro-de-contenido/` (esquema y validación de `data/`, ADR-0007); permiso del usuario para la carpeta `data/settlers/lifecycle/`
- Desbloquea: 003, 006, 008, 012 a 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
