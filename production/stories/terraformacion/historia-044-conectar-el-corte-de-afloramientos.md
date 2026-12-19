# Historia 044: Conectar `LiveOutcrops.Cut` para que el volumen vivo del afloramiento baje

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S
> **Origen**: medio de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`, «Ya registrado, pero sin historia»): nadie llama a `LiveOutcrops.Cut` (`Outcrops.cs:53`), así que el volumen vivo no baja nunca en una partida; se guarda y se hashea siempre el inicial. Deuda de la ficha de montaje 020b (punto 3), fuera del alcance de la 039.
> **Especificación**: `mundo/terraformacion` (aprobada), regla 7 (afloramientos), CA-68 de la 013 · **ADR**: ADR-0001, ADR-0029 (hash)

## Criterios de aceptación
- [ ] CA-H044-1: al aplicar un tramo que corta roca de un afloramiento, `ApplySegmentHandler` llama a `LiveOutcrops.Cut` pasando solo el intervalo de roca (como pide la revisión de la 013), y el volumen vivo baja exactamente lo cortado.
- [ ] CA-H044-2: guardar y cargar tras cortar conserva el volumen vivo; el hash cambia solo cuando se corta roca.
- [ ] CA-H044-3: cortar fuera de un afloramiento o solo suelo no llama a `Cut` ni cambia el volumen.

## Archivos
Producción: 2 (`ApplySegmentHandler.cs`, `src/Simulation/Session/SessionTerraforming.cs` si hace falta pasar `LiveOutcrops`); tests no cuentan. Recontar contra `main`.

## Dependencias
Depende de: 013, 020b (hechas). Cambia el hash cuando se corta roca: anotar el nuevo valor si el soak lo toca.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
