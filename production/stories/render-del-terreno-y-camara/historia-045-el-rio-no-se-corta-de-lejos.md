# Historia 045: El río no se ve cortado de lejos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Origen**: visto también por el usuario jugando (2026-12-28, capturas manchasagua_1 y 2: de lejos el río sale en manchas); previa r1087 (H3): en un tramo recto el río parece cortado de lejos y de cerca está entero; pasa igual dibujando desde 5 cm.
> **Especificación**: `docs/10-sistemas/mundo/hidrologia/especificacion.md` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] Confirmar la causa antes de tocar nada: misma cámara y semilla con el terreno lejano a detalle completo (sospecha: la malla simplificada tapa el cauce). Capturas en la ficha.
- [ ] Con la causa confirmada, el río se ve continuo desde la cámara más alejada, sin subir el coste del terreno por encima de su presupuesto. Test antes si hay lógica.
- [ ] Captura revisada por el usuario.

## Archivos (hasta 3)
Se fijan al confirmar la causa.

## Dependencias
059 integrada.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura y revisión del usuario.
