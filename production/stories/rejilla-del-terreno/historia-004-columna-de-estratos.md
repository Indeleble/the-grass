# Historia 004: Columna de estratos

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-rejilla-2
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D3 y D9
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-010 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado)
**Resumen del ADR**: base densa inmutable más una pila dispersa de rellenos; el techo del material original se deriva de la superficie y la pila.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: capas dispersas como tablas de clave natural ordenadas.
- Prohibido: `Dictionary` o `GetHashCode` en caminos que afecten al resultado; modificar la base de la columna.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] GIVEN una celda con referencia 100 000 u, techo del fondo 97 000 u y superficie 98 000 u sin pila WHEN se lee la columna THEN la capa restante es 1000 u y el techo del fondo 97 000 u.
- [ ] GIVEN esa celda con superficie 103 000 u y un estrato X de 5000 u en la pila WHEN se lee THEN de arriba abajo hay X 5000, capa 1000 y fondo: rellenar no resucita lo excavado.
- [ ] GIVEN estratos iniciales de afloramiento (roca apoyada en su base) WHEN se lee THEN aparecen en la pila de sus celdas y la capa bajo ellos es 0 si el techo del fondo es igual a la referencia.
- [ ] GIVEN las mismas filas dadas de alta en otro orden WHEN se recorren THEN salen en el mismo orden (celda, de abajo arriba).
- [ ] Rendimiento: sin impacto esperado — búsqueda binaria por celda y 16 por trozo.

## Notas de implementación
- `T = superficie − Σ espesores de la pila`; capa restante `= max(0, min(T, referencia F3) − techo del fondo)`; techo actual del fondo `= min(T, techo del fondo)`. Todo en enteros.
- `StrataColumnView` es un `readonly ref struct`, de arriba abajo.
- El alta inserta en su sitio y la baja compacta en orden. Usar las tablas de `src/Simulation/Entities` si encajan.
- `mo_pct` y `ph` de los estratos enterrados los añade `mundo/suelo`; aquí la fila solo lleva la marca de suelo.
- La rejilla no conserva la lista de IDs de sustrato (TD-328, disparador: historia 010). Si la columna necesita dar IDs de texto, se guarda aquí y se cierra la deuda.

## Fuera de alcance
- Historia 005: excavar y rellenar.

## Archivos
- src/Simulation/World/Terrain/FillStratumRow.cs
- src/Simulation/World/Terrain/FillStrata.cs
- src/Simulation/World/Terrain/StrataColumnView.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/StrataColumnTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StrataColumnTests"` con esqueletos: `Con error: 25, Superado: 0, Total: 25`.
- `Column_*`, `FillStrata_*`, `ChangingTheSourceRows_*`: `System.NotImplementedException` en `TerrainGrid.Column` y `TerrainGrid.FillStrata`.
- `FillFromTop_OutsideThePile_IsRefused` y `FillStrata_BeyondTheMap_AreRefused`: `Assert.Throws() Failure: Exception type was not an exact match` (llega `NotImplementedException`).
- `FillRowThatDoesNotFitTheTerrain_IsRefused` (4 casos): `Assert.Throws() Failure: No exception was thrown`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 003
- Desbloquea: historias 005, 010 y 011

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
