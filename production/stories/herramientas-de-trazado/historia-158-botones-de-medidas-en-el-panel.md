# Historia 158: Botones en el panel para las medidas de cada herramienta

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Origen**: usuario, 2026-12-28: «que las herramientas tengan sus botones para definir ancho, largo o profundidad (si es que puede ser configurable)».
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 9, 18 y 19 · **ADR**: ADR-0016 (aprobado)

## Criterios de aceptación
- [ ] El panel muestra, para la subherramienta activa, cada medida configurable con su nombre, su valor con unidad y botones − y +: zanja (ancho y profundidad), muro (altura), rellenar (altura o cota).
- [ ] Los botones hacen lo mismo que las teclas actuales, con los mismos pasos y límites de `data/`; en el límite, el botón se apaga. Test antes.
- [ ] Las teclas siguen funcionando y el panel se actualiza con ellas; el botón dice su tecla.
- [ ] Una subherramienta sin medidas no muestra la fila.
- [ ] El largo lo da el trazo: el panel muestra el largo del trazo en curso, sin botones.
- [ ] Textos en inglés y español.
- [ ] Captura (la revisa el usuario).

## Archivos
Se cuentan contra el código antes de empezar; si pasan de 5, se parte.

## Dependencias
Ninguna. Ancho de caminos y pasarelas: historia 159. Alturas de la pasarela: 156.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
