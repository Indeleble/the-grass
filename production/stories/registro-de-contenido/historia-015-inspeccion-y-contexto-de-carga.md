# Historia 015: Inspección del ensamblado, contexto de carga y `ModApi` 1.0.0

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista — vertical slice (ADR-0021 D12)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/registro-de-contenido-015-inspeccion-y-contexto-de-carga
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), reglas 16 a 18
**Pruebas**: `docs/10-sistemas/partida/opciones-y-mods/pruebas.md`; ADR-0021 «Criterios de validación» 7 y 8
**Requisitos**: TR-mods-001, TR-mods-002
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D3, D6, D11, D13
**Resumen del ADR**: cada mod de código se inspecciona sin ejecutarlo y se carga en un `AssemblyLoadContext` coleccionable `mod:<id>` que devuelve el `ModApi` del anfitrión; con el primer cargador, `ModApi` pasa a `1.0.0`.
**Versión del ADR**: ADR-0021 2026-12-03
**Ensamblado**: Content (y la versión en ModApi)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contexto propio por mod; inspección antes de cargar; referencias a Godot o a otro `TheGrass.*` bloquean.
- Prohibido: `Assembly.LoadFile` o `LoadFrom` para un mod.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] CA-RC015-1: GIVEN un ensamblado que referencia `TheGrass.*` distinto de `ModApi`, `GodotSharp` o `Godot.*`, con destino distinto de `net8.0` o compilado contra un `ModApi` mayor que el del juego THEN queda Incompatible con el motivo, sin ejecutarse.
- [ ] CA-RC015-2: GIVEN un ensamblado que usa `System.Random`, `DateTime`, `Stopwatch`, `Guid.NewGuid`, `Environment.TickCount`, hilos o tareas, `float`, `MathF` o miembros de `System.Math` prohibidos THEN se carga y el detalle del mod lleva el aviso; sus dependencias privadas no se inspeccionan.
- [ ] CA-RC015-3: GIVEN un test que carga una segunda copia de `ModApi`, `Simulation` y `Content` en un contexto no por defecto desde una carpeta que el contexto por defecto no sondea THEN el cargador crea la instancia `IMod` compartiendo el `ModApi` del anfitrión, y la misma prueba con `LoadFile` falla.
- [ ] CA-RC015-4: GIVEN la descarga THEN se sueltan las referencias y se llama a `Unload`; si el contexto sigue vivo tras 10 recogidas, queda anotado en el diagnóstico.
- [ ] CA-RC015-5: GIVEN `ModApiInfo.Version` THEN es `1.0.0` y la lista dorada coincide.
- [ ] Rendimiento: carga dentro de los 500 ms por mod (se mide y se anota).

## Notas de implementación
- Inspección con `System.Reflection.Metadata`. El mod no copia `TheGrass.ModApi.dll`; si está, se ignora.
- `AssemblyDependencyResolver` sin `.deps.json` está sin verificar (ADR-0021): comprobarlo en el primer rojo.
- Ruta crítica en el exportado (D13.4, la batería de SP-10): obligatoria para cerrar la historia; necesita las plantillas de exportación y al usuario.

## Fuera de alcance
- `.pck` (017), gestor y confirmación de código (interfaz).

## Archivos
- src/Content/Mods/ModAssemblyInspector.cs
- src/Content/Mods/ModLoadContext.cs
- src/ModApi/ModApiInfo.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt
- tests/Simulation.Tests/Mods/ModAssemblyInspectorTests.cs
- tests/Simulation.Tests/Mods/ModLoadContextTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde, más la ruta crítica del exportado.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-014-manifiesto-orden-y-huella-de-mods.md; production/stories/bucle-y-hash/historia-024-mods-de-prueba-y-fallo.md; historia-025-presupuesto-de-operaciones.md; production/stories/guardado-y-carga/historia-016-gancho-de-estado-de-mod.md (la `1.0.0` incluye `IModSaveHook`)
- Desbloquea: gestor de mods (interfaz)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
