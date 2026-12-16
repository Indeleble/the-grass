# Historia 014: Carpeta y manifiesto de mods, orden de carga y huella

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/registro-de-contenido-014-manifiesto-orden-y-huella-de-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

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
- [x] CA-RC014-1: GIVEN una carpeta de mods y una lista ordenada pasadas por parámetro THEN se descubre cada `<id>/mod.jsonc`; un manifiesto inválido, sin `id`, `nombre`, `version` o `modapi_min`, o con `id` distinto del nombre de la carpeta, deja el mod Con error con archivo y clave; el tipo (datos, recursos, código) se deduce de lo que trae.
- [x] CA-RC014-2 (F1): GIVEN `modapi_min` y `modapi_max_excl` (por defecto `modapi_min.mayor + 1`) y la versión de `ModApi` del juego THEN el mod fuera de rango queda Incompatible.
- [x] CA-RC014-3 (F2): GIVEN una lista con un mod antes que su dependencia THEN se mueve justo detrás de la última de ellas; un ciclo de `requiere` deja sus mods Incompatibles y fuera de la lista; una dependencia ausente, desactivada o por debajo de `version_min` deja al mod Incompatible, y también a los que dependen de él.
- [x] CA-RC014-4 (huella): GIVEN los archivos que el juego carga de un mod THEN la huella es SHA-256 sobre `(ruta relativa, longitud, SHA-256 de los bytes)` en orden ordinal de ruta; cambiar un comentario la cambia y un archivo que no se carga, no.
- [x] CA-RC014-5: GIVEN el orden efectivo THEN las capas de datos entran en el `ContentLoader` en ese orden (gana el último).
- [x] Determinismo: el resultado depende solo de la lista, de los manifiestos y de los bytes.
- [x] Rendimiento: manifiesto y huella dentro de los 500 ms por mod. Medido solo con mods de prueba mínimos: los 39 casos suman 641 ms, arranque del esquema incluido. Sin medir con un mod grande.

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
**Verde final** (lo rellena /dev-story): mismo filtro → 39 de 39; `dotnet build TheGrass.sln` sin avisos; `dotnet format --verify-no-changes` limpio.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-009-validacion-de-capas.md; historia-011-cargador-de-contenido.md; historia-021-capas-de-mods-en-el-cargador.md; production/stories/numeros-exactos/historia-011-tipos-numericos-en-modapi.md (`ModApiInfo.Version`)
- Condición previa: permiso del usuario para la carpeta nueva `src/Content/Mods/`.
- Desbloquea: historias 015 y 017 de esta épica; production/stories/guardado-y-carga/historia-014-mods-y-datos-al-cargar.md (huella real)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión (autorrevisión, /revisar-codigo, 2026-12-11)
**Veredicto**: APROBADO CON SUGERENCIAS.
- Arquitectura y determinismo: el cargador está en `Content`, sin Godot; el orden sale de la lista y de los manifiestos, y las rutas de la huella se ordenan de forma ordinal.
- Excepción de tamaño: `ModManifest` tiene 6 parámetros posicionales; es un registro de datos.
- Sugerencia (deuda): un archivo de un mod que no se puede leer (bloqueado, sin permiso) lanza `IOException` en vez de dejar el mod Con error. Disparador: historia 015 (cargador en el juego).
- Archivos: 6 sin contar tests (los 5 de la historia y `src/Content/Content.csproj`, que embebe el esquema).

### Decisiones aplicadas
- [PREGUNTA: aplicada la recomendada] `mod.jsonc` lleva `$schema` y `schema_version` obligatorios, como `data/`.
- [PREGUNTA: aplicada la recomendada] El id `base` se rechaza.
- [PREGUNTA: aplicada la recomendada] Las dependencias privadas del ensamblado son todos los `.dll` de la carpeta del mod; entran en la huella.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ModFingerprint.cs, ModDiscoveryTests.cs

Segunda pasada, sobre el arreglo (sesión r208), con `comprobar-premisas.ps1` sin hallazgos. Sustituye el CHANGES REQUIRED de la revisión retroactiva del mismo día.

1. Un archivo que el juego carga podía quedar fuera de la huella por mayúsculas en Windows (`"pck": "Extra.pck"` con `extra.pck`, ensamblado declarado `Code.bin` con `code.bin`, `Alpha.pck` por defecto, `.DLL`, carpeta `Data/`). — Consecuencia: se cambiaba el paquete, los datos o el código de un mod y la huella no cambiaba. — Arreglado en ce440e8a (test antes, 505e7b30: 5 casos en rojo, `Assert.NotEqual() Failure: Collections are equal`; después 44 de 44). `ModFingerprint` casa los nombres con `OrdinalIgnoreCase` en todos los sistemas; el orden y la ruta que se hashea siguen siendo los de disco, así que no cambia la huella de los casos que ya funcionaban. En un sistema que distingue mayúsculas solo puede incluir archivos de más. `ModDiscovery` no se toca.
2. Sigue en pie la sugerencia del 2026-12-11: `ModDiscovery.cs:51` y `ModFingerprint.cs:28` dejan salir `IOException` o `UnauthorizedAccessException`. — Consecuencia: un solo archivo de mod bloqueado o sin permiso aborta el descubrimiento de todos los mods en vez de dejar ese Con error. — Propuesta: deuda (disparador: historia 015, cargador en el juego).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: defecto de la revision arreglado por r208 con su test antes; decisiones aceptadas en bloque por el usuario el 2026-12-16
