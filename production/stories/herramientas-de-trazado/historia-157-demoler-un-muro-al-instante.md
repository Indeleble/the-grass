# Historia 157: Demoler un muro al instante desde el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: decisión del usuario, 2026-12-28; sale de la parte «demoler» de la herramientas 005 (CA-92).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [ ] Con la herramienta de borrar, señalar un muro construido lo marca, y confirmar envía `terraforming.demolish_wall` del muro entero. Test antes.
- [ ] En la partida, el muro desaparece sin colonos, en el paso siguiente, con el terreno como estaba: el agua retenida baja. Si hoy la orden queda esperando obreros, se hace instantánea como las demás obras del MVP.
- [ ] No crea piedra ni madera (el muro no consumió material; terraformación 042).
- [ ] Un muro sin terminar se cancela o se rechaza con su motivo, en inglés y español.
- [ ] La malla del muro desaparece.
- [ ] Guardar, cargar y continuar da el mismo hash.
- [ ] Demoler por trozos, subir, bajar y recortar quedan fuera (herramientas 005, terraformación 030-033).

## Archivos
Se cuentan contra el código antes de empezar; si pasan de 5, se parte.

## Dependencias
Terraformación 012b (hecha) y herramientas 088d4b. Comparte la herramienta de borrar con caminos 040.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
