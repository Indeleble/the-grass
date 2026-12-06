# Historia 004: Ficha del colono, tabla y hash

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-004
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 1 y 2, estados «Colono (vital)»
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-17 (estado), CA-83 (identidad estable), CA-64
**Requisitos**: TR-ciclo-003
**ADR**: ADR-0006 — Entidades (estado: aprobado); ADR-0002 D11 (estado: aprobado)
**Resumen del ADR**: tablas propias con columna `Id` estrictamente creciente y contador exportable; el id no se reutiliza; todo sistema con estado implementa `IHashableState` con test de doble ejecución.
**Versión del ADR**: ADR-0006 2026-12-01 · ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tabla propia con ids `long` (también en las interfaces entre sistemas); bajas marcadas y compactadas en orden; `IHashableState` en la primera historia; el colono Fallecido **no** se da de baja (la ficha se conserva siempre).
- Prohibido: `Dictionary` o `GetHashCode` en caminos que afecten al resultado; reutilizar un id; referenciar Godot, `DateTime` o `Random` globales (CA-64).
- Límite: cientos de vivos y miles de fallecidos tras siglos (casos límite 21); memoria lineal.

## Criterios de aceptación
- [ ] CA-83 (identidad): GIVEN colonos creados en orden WHEN uno muere THEN conserva su id, que no cambia ni se reutiliza para otro, y el siguiente colono recibe el siguiente entero libre; dos colonos con el mismo nombre se distinguen por el id.
- [ ] CA-17 (estado): GIVEN un Fallecido WHEN se consulta THEN su ficha conserva nombre, sexo, orientación, `contador_nacimiento`, padres, pareja (congelada), fecha, edad y causa de muerte; no cuenta como Vivo; sus padres e hijos (derivados de los padres de los demás) siguen consultables.
- [ ] Hash: GIVEN dos ejecuciones con las mismas entradas WHEN se calcula el hash de este sistema THEN coincide; cambiar sexo, orientación o nombre de una ficha cambia el hash (entran en él).
- [ ] CA-64: el test de arquitectura existente cubre el código nuevo: sin Godot, `DateTime` ni `Random` globales.

## Notas de implementación
- La ficha: id, sexo, orientación, nombre, `contador_nacimiento` (en días naturales, con el tipo de ADR-0004; puede ser negativo), madre, padre, pareja, estado vital, fecha, edad y causa de muerte, y sitio funerario (su relleno es de 019/021). Los hijos no se guardan.
- Las columnas de sexo y orientación son enteros (listas cerradas); el nombre, un índice en la lista de `data/` más la cadena si ADR-0006 lo exige; lo decide /dev-story con el ADR.
- Sin archivado de fallecidos en esta versión (caso 21): se anota si el soak (026) lo pide.
- Procesos y orden: este sistema no tiene proceso por paso; el paso diario se registra en las historias 010, 013, 015 y 016 en el orden de TR-ciclo-005.

## Fuera de alcance
- Historias 005 y 006: sortear los tres campos y calcular la edad. Historia 009: la muerte. Historia 024: guardar.

## Archivos
- src/Simulation/Settlers/Lifecycle/SettlerTable.cs
- src/Simulation/Settlers/Lifecycle/SettlerRecord.cs
- src/Simulation/Settlers/Lifecycle/LifecycleState.cs
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SettlerTableTests"` — los 13 tests de `SettlerTableTests` fallan (CA-83, CA-17, hash) con `System.NotImplementedException : The method or operation is not implemented.` en `SettlerTable.Add` (firmas sin comportamiento). `Con error! - Con error: 13, Superado: 0, Total: 13`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003; `production/stories/entidades/` (001 a 004), `production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md`
- Desbloquea: 005 a 026

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
