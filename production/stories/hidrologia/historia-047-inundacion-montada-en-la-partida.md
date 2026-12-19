# Historia 047: La inundación junto al cauce, montada en la partida

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada (la generación no entrega todavía la línea central del cauce con su orilla; falta contar archivos contra `main` antes de pasarla a `Lista`)
> **Capa**: Núcleo · **Tipo**: Integración · **Estimación**: M
> **Origen**: pendiente de la 026 (`FloodStates` y `BankElevation` existen y están revisados, pero ninguna celda llega a Inundado en la partida: no se montan). Registrado en la revisión previa `previa-r321-hidrologia-026.md`.
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada), regla 14 · **ADR**: ADR-0022 D5, ADR-0029 D3/D4 (orden dorado), ADR-0001

## Criterios de aceptación (provisionales)
- [ ] CA-H047-1: la generación entrega la línea central del cauce con su orilla (`ChannelBankPoint`) y la partida la guarda en su estado estático.
- [ ] CA-H047-2: `WaterProcesses` crea `FloodStates` con la línea central y se lo pasa a `CellWaterStates.Evaluate`; con una crecida que supere la orilla más el margen, las celdas conectadas al cauce pasan a Inundado, y vuelven a Mojado al bajar del margen menos la histéresis.
- [ ] CA-H047-3: las listas de entradas y salidas de Inundado salen en orden de índice y las consume el publicador de avisos (ADR-0022 D5) sin recorrer el mapa.
- [ ] CA-H047-4: guardar, cargar y continuar da el mismo hash con celdas inundadas; la lista dorada de orden (ADR-0029 D3, D4) se actualiza solo si la ficha lo prevé.
- [ ] CA-H047-5: el hash de la partida cambia en cuanto una crecida inunda algo; se anota el nuevo y se renueva la línea base del soak con OK del usuario.
- [ ] CA-H047-6: el cálculo de la orilla en el paso diario cumple el tope de coste medido (la 026 ya lo acota por zonas).

## Archivos
Por contar contra `main` (generación + `WaterProcesses` + sesión + tests). Si salen más de 5 de producción, se parte: primero la entrega de la línea central (generación), después el montaje.

## Dependencias
- Depende de: 026 (Implementada, integrada), 025 (hecha).
- `[PREGUNTA: aplicada la recomendada: partir en dos si la cuenta pasa de 5 archivos]`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia: línea base nueva con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
