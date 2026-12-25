# Historia 031: El verde llega al terreno por partes

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 030 y la 030b
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-031-cola-del-tinte-verde
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado)
**Resumen del ADR**: 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21).
**Versión del ADR**: 0017 = 2026-12-07 (nota 2026-12-16)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] La réplica de la vista (`ValleyTerrainFeed.NewMirror`) incluye las dos capas de la 030, verde y seca; un test comprueba que sus identificadores son los que publica la simulación.
- [ ] El verde y la hierba seca viajan juntos en cada trozo.
- [ ] El verdor tiene su propia cuota y tope por fotograma, aparte de relieve y sustrato (R21): los de `terrain_view.jsonc` (030b), con el valor medido aquí.
- [ ] Un día que cambia todo el mapa se reparte en varios fotogramas, primero lo cercano, sin dejar trozos atrás al llegar el día siguiente.
- [ ] Excavar sigue llegando a pantalla igual de rápido mientras se sube verdor.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- ADR-0017 pide medir y fijar aquí las cifras de la cuota y la cuantización. Cuenta previa del ADR: 15.625 trozos a 32 por fotograma son unos 8 s.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Presentation/View/GreeneryFeed.cs (nuevo)
- src/Presentation/View/IGreeneryTarget.cs (nuevo)
- src/Presentation/View/ValleyTerrainFeed.cs
- data/game/terrain_view/terrain_view.jsonc (solo las cifras de cuota y tope)
- Test: tests/Presentation.Tests/View/GreeneryFeedTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 030, 030b.
- Desbloquea: 032.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
