# Historia 014: Carpeta y manifiesto de mods, orden de carga y huella

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista — vertical slice (ADR-0021 D12: en el MVP no hay cargador)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/registro-de-contenido-014-manifiesto-orden-y-huella-de-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), reglas 14 a 20, F1 y F2
**Pruebas**: `docs/10-sistemas/partida/opciones-y-mods/pruebas.md`; criterios de ADR-0021 D4, D5 y D9
**Requisitos**: TR-datos-006 (su parte de mods)
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D2, D4, D5, D6, D9; ADR-0007 (estado: aprobado)
**Resumen del ADR**: el cargador sin Godot (`TheGrass.Content.Mods`) descubre `<id>/mod.jsonc`, valida el manifiesto, aplica F1 y F2 con un orden efectivo fijo y calcula la huella SHA-256 de los archivos que el juego carga.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0007 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: manifiesto validado con esquema; el orden de carga gobierna solo datos y `.pck`.
- Prohibido: referenciar Godot desde el cargador; resolver por el orden del sistema de archivos.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] CA-RC014-1: GIVEN una carpeta de mods y una lista ordenada pasadas por parámetro THEN se descubre cada `<id>/mod.jsonc`; un manifiesto inválido, sin `id`, `nombre`, `version` o `modapi_min`, o con `id` distinto del nombre de la carpeta, deja el mod Con error con archivo y clave; el tipo (datos, recursos, código) se deduce de lo que trae.
- [ ] CA-RC014-2 (F1): GIVEN `modapi_min` y `modapi_max_excl` (por defecto `modapi_min.mayor + 1`) y la versión de `ModApi` del juego THEN el mod fuera de rango queda Incompatible.
- [ ] CA-RC014-3 (F2): GIVEN una lista con un mod antes que su dependencia THEN se mueve justo detrás de la última de ellas; un ciclo de `requiere` deja sus mods Incompatibles y fuera de la lista; una dependencia ausente, desactivada o por debajo de `version_min` deja al mod Incompatible, y también a los que dependen de él.
- [ ] CA-RC014-4 (huella): GIVEN los archivos que el juego carga de un mod THEN la huella es SHA-256 sobre `(ruta relativa, longitud, SHA-256 de los bytes)` en orden ordinal de ruta; cambiar un comentario la cambia y un archivo que no se carga, no.
- [ ] CA-RC014-5: GIVEN el orden efectivo THEN las capas de datos entran en el `ContentLoader` en ese orden (gana el último).
- [ ] Determinismo: el resultado depende solo de la lista, de los manifiestos y de los bytes.
- [ ] Rendimiento: manifiesto y huella dentro de los 500 ms por mod (se mide y se anota).

## Notas de implementación
- [PREGUNTA] ¿Podrán los mods cambiar archivos de parámetros sueltos? Hoy no pueden (historia 023); el usuario lo deja para más adelante (2026-12-05).
- De la 021 (2026-12-05): nada impide un mod con origen `base` ni dos con el mismo origen, y sus errores y entradas no se distinguirían; los archivos de los mods tampoco se migran todavía. El cargador recibe las capas ya leídas y ordenadas.
- La caché de huellas de `user://` es de `Game` (historia 017 o la del gestor): aquí la huella se calcula.
- Cultivos, procesos, ocio, capas y panel de un mod son solo datos sobre capas (ADR-0021 D7): no piden mecanismo propio aquí.

## Fuera de alcance
- Inspección y carga de ensamblados (015), `anadir_a` y `quitar_de` (016), `.pck` (017), gestor (interfaz).
- Esquemas de capas y panel (TR-capas-004, TR-panel-003): épicas de esos sistemas.

## Archivos
- src/Content/Mods/ModManifest.cs
- src/Content/Mods/mod.schema.json
- src/Content/Mods/ModDiscovery.cs
- src/Content/Mods/LoadOrder.cs
- src/Content/Mods/ModFingerprint.cs
- tests/Simulation.Tests/Mods/ModDiscoveryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModDiscoveryTests"` → 37 con error, todos `System.NotImplementedException`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-009-validacion-de-capas.md; historia-011-cargador-de-contenido.md; historia-021-capas-de-mods-en-el-cargador.md; production/stories/numeros-exactos/historia-011-tipos-numericos-en-modapi.md (`ModApiInfo.Version`)
- Condición previa: permiso del usuario para la carpeta nueva `src/Content/Mods/`.
- Desbloquea: historias 015 y 017 de esta épica; production/stories/guardado-y-carga/historia-014-mods-y-datos-al-cargar.md (huella real)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
