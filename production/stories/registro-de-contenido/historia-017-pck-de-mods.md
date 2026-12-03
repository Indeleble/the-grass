# Historia 017: Validación y montaje de los `.pck` de mods

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista — vertical slice (ADR-0021 D12)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/registro-de-contenido-017-pck-de-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), reglas 15 a 18
**Pruebas**: `docs/10-sistemas/partida/opciones-y-mods/pruebas.md`; ADR-0021 «Criterios de validación» 8
**Requisitos**: TR-mods-001
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D2, D5, D10, D13
**Resumen del ADR**: `Game` lee la tabla de archivos del `.pck`, rechaza rutas ajenas, scripts y librerías, y monta con `replace_files = false` bajo `res://mods/<id>/` en el orden efectivo.
**Versión del ADR**: ADR-0021 2026-12-03
**Ensamblado**: Game
**APIs de Godot**: `ProjectSettings.LoadResourcePack` (como midió SP-10); lectura de la tabla del `.pck` sin montarlo, sin verificar
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar antes de montar; `replace_files = false`.
- Prohibido: instanciar escenas de un mod; montar un `.pck` con rutas ajenas o scripts.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] CA-RC017-1: GIVEN un `.pck` con rutas bajo `res://mods/<id>/` y solo los tres archivos extra de `--export-pack` THEN se monta con `replace_files = false`.
- [ ] CA-RC017-2: GIVEN un `.pck` con una ruta ajena, con `.gd`, `.gdc`, `.cs`, `.gdextension` o librerías nativas, cifrado o de formato no reconocido THEN el mod queda Con error con la ruta que falla y no se monta.
- [ ] CA-RC017-3: GIVEN un `.pck` montado THEN los ajustes del proyecto y la caché de UID del juego no cambian; si cambian, se para y se consulta (ADR-0021 «Riesgos»).
- [ ] CA-RC017-4: GIVEN un `.pck` cambiado de un ID ya montado en el proceso THEN se informa de que vale al reiniciar.
- [ ] Rendimiento: dentro de los 500 ms por mod (se mide y se anota).

## Notas de implementación
- La confirmación del gestor dice el riesgo del recurso con script incrustado (D10): el texto es de la interfaz.
- La ruta crítica del exportado (D13.4) incluye el `.pck` con ruta ajena y con script.

## Fuera de alcance
- Gestor, confirmación y diagnósticos (interfaz). Tipos de recurso que consume el render (ADR de render).

## Archivos
- src/Game/Mods/PckValidator.cs
- src/Game/Mods/PckMounter.cs
- tests/smoke/rutas-criticas.md

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: ruta crítica en el juego exportado, revisada por el usuario; test xUnit de la parte que no use Godot, antes que la implementación. `[decisión del usuario, 2026-12-03: confirmada la recomendada: la validación en Game se verifica por la ruta crítica]`
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-014-manifiesto-orden-y-huella-de-mods.md; historia-013-carga-en-godot-y-exportado.md
- Condición previa: permiso del usuario para la carpeta nueva `src/Game/Mods/`.
- Desbloquea: gestor de mods (interfaz)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
