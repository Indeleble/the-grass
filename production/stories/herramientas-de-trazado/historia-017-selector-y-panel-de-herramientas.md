# Historia 017: Selector de herramientas y panel del plano en pantalla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (pide permiso P-G; espera a 010 y a render 018 y 019)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (herramienta activa, en pantalla).
**Permiso P-G**: carpeta nueva `src/Game/Tools/` para los nodos de las herramientas. D113 aprobó solo `src/Presentation/Tools/`. `[PREGUNTA: aplicada la recomendada: carpeta propia en Game, como Input/ y Valley/ de render 018 y 019; pedir permiso antes de empezar]`
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 (control desactivado con su motivo), 4 (botón de confirmar siempre activo, «3 problemas», «2 avisos»), 5 (resumen del plano), 7 (marca de plano pendiente en el selector) y Requisitos de interfaz; `interfaz/idioma-y-textos` (aprobada)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado): `Game` solo dibuja el modelo de `Presentation`; ADR-0027 (aprobado): textos en `data/locale/<lang>/`.
**Ensamblado**: Game · **APIs de Godot**: `Control`, `Button`, `Label`, escena `.tscn`

## Criterios de aceptación
- [ ] CA-H017-1: el selector muestra caminos y terreno; pulsar uno activa la herramienta (010) y lo marca; la que tiene plano pendiente lleva su marca con icono y texto, no solo color.
- [ ] CA-H017-2: el panel de la herramienta muestra sus subherramientas, «confirmar» (siempre activo, con «N problemas» y «N avisos»), «descartar», «deshacer» y «rehacer»; un control con la condición sin cumplir se ve desactivado y dice por qué.
- [ ] CA-H017-3: el resumen muestra el coste (trabajo y cada material con lo que necesita y lo que hay) y «calculando» mientras llega la consulta; sin plano, vacío.
- [ ] CA-H017-4: todos los textos salen de `data/locale/en` y `data/locale/es`; ningún texto en el código.
- [ ] CA-H017-5: con un diálogo abierto (descartar), nada de debajo actúa (contexto exclusivo, `interfaz/camara-y-controles`, regla 15).
- [ ] CA-H017-6: captura a 1280×720 revisada por el usuario.

`[PREGUNTA: aplicada la recomendada: las teclas de las herramientas entran en data/game/controls/ con render 006a; hasta entonces el panel funciona con botones]`

## Archivos
- src/Game/Tools/ToolPanel.tscn (nuevo)
- src/Game/Tools/ToolPanel.cs (nuevo)
- src/Game/Tools/ToolSelectorBar.cs (nuevo)
- data/locale/en/tools.po (nuevo, como `lifecycle.po`)
- data/locale/es/tools.po (nuevo)

## Fuera de alcance
Dibujar el plano en el mundo y trazar con el ratón (018); opciones de Trazar (modo, ancho, imán).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md); la lógica que muestra ya está probada en 010, 011 y 012.

## Dependencias
- Depende de: 010; render 018 (entrada) y 019 (escena del valle). Para el resumen, 012.
- Desbloquea: 018.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
