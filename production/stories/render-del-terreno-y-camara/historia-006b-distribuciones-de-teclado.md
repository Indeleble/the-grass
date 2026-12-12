# Historia 006b: Distribuciones de teclado en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (permiso de la 006a)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-006b-distribuciones-de-teclado
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permiso de la carpeta `data/game/controls/` (historia 006a).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 20
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-34c sobre los datos reales
**Requisitos**: TR-camara-003
**ADR**: ADR-0011 (estado: aprobado); ADR-0007 (estado: aprobado), punto 11; ADR-0026; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: datos de presentación validados al arrancar, registrados en la lista única y fuera del hash.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema y IDs estables en inglés.
- Prohibido: tablas de distribución en el código.
- Límite: si la base falla, el juego no arranca.

## Criterios de aceptación
- [ ] Las tablas tecla física → letra de QWERTY, AZERTY y QWERTZ están en datos y cumplen su esquema.
- [ ] CA-34c: la asignación de la 006a pasa `BindingValidator` con las tres distribuciones.
- [ ] La tabla se registra como datos de presentación y no cambia el hash de `data/`.

## Notas de implementación
- Como en la 006a: binding en `BaseGameContent.cs`, `Content` sin referencia a `Presentation`.
- La parte de CA-34c sobre la tecla física 1 en AZERTY ya la cubre el resolutor (historia 004); aquí se comprueba que la asignación real la declara por posición.

## Fuera de alcance
- Detectar la distribución del sistema (historia 018) y la ayuda de controles.

## Archivos
- data/game/controls/keyboard_layouts.jsonc
- data/game/controls/keyboard_layouts.schema.json
- src/Content/KeyboardLayoutBinding.cs
- src/Content/BaseGameContent.cs
- tests/Presentation.Tests/Input/KeyboardLayoutDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-006a-controles-en-datos.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
