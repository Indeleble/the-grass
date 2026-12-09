# Historia 017: Presentación — colonos, leña y panel

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: historia/necesidades-017-presentacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), «Requisitos visuales y sonoros» y «Requisitos de interfaz»
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-48, CA-49 y CA-84
**Requisitos**: TR-idioma-002
**ADR**: ADR-0010 — Publicación inmutable a la vista (estado: aprobado); ADR-0027 — Textos por clave (estado: aprobado)
**Resumen del ADR**: la presentación lee el estado publicado por cada dueño sin escribirlo; los textos salen de claves de idioma.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Game
**APIs de Godot**: sin verificar (la UI y los iconos de colono se verifican con Context7 al empezar)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: leer solo estado publicado; textos por clave; ninguna información depende solo del color.
- Prohibido: mostrar un tiempo hasta agotarse (regla 20); ningún estado crítico solo en un panel.
- Límite: iconos solo para colonos con necesidad en carencia.

## Criterios de aceptación
- [ ] CA-48: GIVEN el valle con agua, almacenamientos, viviendas y caminos y semilla fija WHEN se mira un día a 1x con capturas a las 07:00, 12:30, 20:30, 23:00 y 03:00 THEN los colonos salen de casa, beben en la orilla, comen donde está la comida y vuelven al anochecer; el icono de carencia con texto se ve de noche; la pila de leña baja con el frío y la ceniza se ve junto a ella.
- [ ] CA-49: GIVEN el panel del colono y el resumen de la colonia WHEN se consultan THEN muestran niveles (número y barra), estado en texto, hogar o «Al raso», la mínima de hoy y el consumo de ayer, ningún tiempo hasta agotarse, y nada depende solo del color.
- [ ] CA-84: GIVEN la partida con casetas WHEN se mira la cámara a mediodía THEN los trabajadores entran en su edificio de trabajadores y salen de él.
- [ ] Evidencia: capturas con godot-mcp-runtime y revisión del usuario anotada.

## Notas de implementación
- 📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de empezar (panel del colono y resumen de la colonia).
Todo valor nuevo va a `data/` (sin valores nuevos); textos en `data/locale/`.

## Fuera de alcance
- Historia 013: los avisos en la simulación.

## Archivos
- src/Game/Settlers/NeedsView.cs
- src/Game/Settlers/NeedsPanel.cs
- src/Game/Settlers/NeedIcons.cs
- tests/Presentation.Tests/Settlers/NeedsViewTests.cs

## Casos de prueba
**Preparación**: partida con la semilla fija; capturas a las horas de CA-48 con `godot-mcp-runtime`. **Qué mirar**: lo indicado en cada criterio. **Condición de paso**: revisión del usuario.

## Evidencias
**Tipo**: UI · **Exigido**: captura con godot-mcp-runtime en `production/informes/evidencias/necesidades-017/` y revisión del usuario anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 012, 013; interfaz de colonos y avisos (épicas sin crear)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
