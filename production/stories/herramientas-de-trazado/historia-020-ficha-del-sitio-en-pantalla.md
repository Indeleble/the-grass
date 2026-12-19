# Historia 020: La ficha del sitio en pantalla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 019 y a render 018 y 019)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-020
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: D114 (ficha de consulta).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16; `interfaz/camara-y-controles` (aprobada), Requisitos de interfaz («Ficha de lo seleccionado: un sitio fijo en pantalla»; 1280×720)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `Control`, `Label`, `MeshInstance3D` (resalte de la celda)

## Criterios de aceptación
- [ ] CA-H020-1: sin herramienta, el clic de «consultar un sitio» resalta la celda con un contorno (no solo color) y abre la ficha en su sitio fijo.
- [ ] CA-H020-2: la ficha muestra las secciones del modelo (019) con sus textos de `data/locale/en` y `data/locale/es`.
- [ ] CA-H020-3: «volver» o un clic en el cielo la cierra; abrir una herramienta también.
- [ ] CA-H020-4: captura a 1280×720 revisada por el usuario.
- [ ] CA-H020-5 (de la revisión de la 019, 2026-12-19): la frase de la cota del suelo tiene su clave en `data/locale/en` y `data/locale/es` (argumento `height`, metros con 2 decimales) y la vista la pasa a `GroundSection` por constructor; `NoLiteralsInCodeTests` en verde.
- [ ] CA-H020-6 (ídem): `SiteInspection.Selected` cierra la ficha aunque una herramienta se abra y se cierre sin lecturas entre medias (evento `Changed` en `ToolSelector` o lectura cada fotograma desde la vista). Cuenta como archivo de producción adicional: recuenta antes de pasarla a `Lista`.

## Archivos
Producción: 5.
- src/Game/Tools/SiteSheet.tscn (nuevo)
- src/Game/Tools/SiteSheet.cs (nuevo, con el contorno de la celda)
- src/Game/Valley/ValleyView.cs (de render 019: se cuelga en la misma capa «Ui» que 017a)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)

`[PREGUNTA: aplicada la recomendada: se cuelga desde ValleyView.cs, como el selector de 017a, y el contorno de la celda va dentro de SiteSheet.cs para no pasar de 5 archivos]`

## Fuera de alcance
Secciones que necesitan una consulta de la simulación (021).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 019 y 017a (crea `tools.po` y la capa «Ui»); render 018 y 019. En serie con 017a, 017b, 018a-2, 018b-2 y 021b-2 por los textos, y con 017a, 018a-1, 018b-1 y render 023 por `ValleyView.cs` (permiso P-S concedido, D128).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
