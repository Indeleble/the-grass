# Historia 029: Textos de las causas de muerte

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/ciclo-de-vida-029-textos-de-las-causas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), «Requisitos de interfaz» (causa de muerte)
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-67 (la parte de los textos de la causa)
**Origen**: `production/informes/cambios-de-diseno/propuesta-2026-12-08-muerte-solo-causas-explicitas.md` (N3)
**Requisitos**: TR-idioma-002
**ADR**: ADR-0027 — Traducción (estado: aprobado), D2, D3, D9
**Resumen del ADR**: todo texto visible se pide por clave; los PO viven en `data/locale/<lang>/`, `en` es el original y debe estar completo; los motivos usan `reasons.<system>.<reason>`.
**Versión del ADR**: 2026-12-08
**Ensamblado**: ninguno (datos)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: una clave por causa, en `en` y en `es`; PO sin `msgctxt` ni `msgid_plural`.
- Prohibido: el texto en el código o en los datos de simulación; «con carencia» o cualquier añadido a «Causas naturales»; previsiones.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [ ] GIVEN las cuatro causas del juego base WHEN se buscan sus textos THEN existen en `en` y `es` con estos valores: `natural_causes` «Natural causes» / «Causas naturales»; `water_deprivation` «Thirst» / «Sed»; `food_deprivation` «Hunger» / «Hambre»; `heat_deprivation` «Cold» / «Frío».
- [ ] GIVEN los PO WHEN corre la validación de idiomas THEN no hay claves que falten, repetidas ni mal formadas.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: la clave es reasons.lifecycle.<causa> (ADR-0027 D2, «avisos y motivos»), en un archivo nuevo lifecycle.po en cada idioma]`
- La 023 publica la causa como clave y parámetros: se usa la misma forma de clave que ella publique; si ya fijó otra, manda la de la 023 y se anota.

## Fuera de alcance
- El aviso `settler_died` (022) y la ficha del difunto (Presentación). Causas de mods (011): el texto lo trae el mod.

## Archivos
- data/locale/en/lifecycle.po
- data/locale/es/lifecycle.po
- tests/Presentation.Tests/Text/LocaleCoverageTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que compruebe las claves en `en` y `es`, escrito antes que los datos y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 028, 023
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
