# Historia 053: Reservar tierra sin buscar por textos ni métodos largos

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H8 y Q-H9)
> **Estado**: Bloqueada (022)
> **Capa**: Funcionalidad
> **Tipo**: Lógica (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `EarthReservations` (386 líneas) tiene `KeptCandidates` (`:180`), de 64 líneas, y `CandidateOf` (`:309`), que crea un diccionario por lote y busca `"substrate"`, `"soil"` y `"with"`; `simulation.md` pide resolver los textos al cargar. Además recibe `IStorageSites` entera (14 miembros) y usa tres.
**Qué hace**: `EarthCandidates` reúne la búsqueda de candidatos; `ExcavatedMaterials` resuelve al cargar qué variante es cada sustrato con o sin suelo; `IStorageSites` hereda de un `IStorageReader` de solo consulta.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0003, ADR-0006 y ADR-0015 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H053-1: `IStorageReader` tiene `Exists`, `FreeAt`, `ReservableAt` y `ReservableLotsOf`; no es un permiso de escritura (`IOwnerWriteAccess`). `EarthCandidates` solo recibe ese.
- [ ] CA-H053-2: elegir candidatos no compara textos ni crea un diccionario por lote. Un test, escrito antes, comprueba la tabla resuelta al cargar: cada variante da su sustrato y si lleva suelo.
- [ ] CA-H053-3: ningún método de los dos archivos pasa de 30 líneas y `EarthReservations` baja de 300; sus entradas de `size-baseline.txt` se borran.
- [ ] CA-H053-4: se reserva lo mismo, en el mismo orden y con las mismas unidades: batería rápida y lentas de `World` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Simulation/`):
- Resources/StorageSites.cs
- World/Terraforming/EarthReservations.cs
- World/Terraforming/EarthCandidates.cs (nuevo)
- World/Terraforming/ExcavatedMaterials.cs

## Fuera de alcance
Cambiar a los demás usuarios de `IStorageSites`: casi todos escriben.

## Dependencias
Depende de: 022 (misma carpeta, en serie).

## Evidencias
**Exigido**: test de la tabla, los existentes en verde y el hash.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
