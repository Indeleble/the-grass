# Historia 054: Los datos de la vista, por temas y por nombre

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H9)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica (refactor puro)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `TerrainView` (24 campos) y `DrawingToolParameters` (28) se construyen por posición: cambiar dos enteros de sitio compila. `Migrations` (`TerrainViewBinding.cs:158`) tiene 57 líneas que crecen con cada versión y repite el mismo bucle seis veces.
**Qué hace**: los dos registros pasan a propiedades `required init`, que se rellenan por nombre. Las migraciones pasan a su archivo, como lista de versión y cambio.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0007 (aprobado) · **Ensamblado**: Content · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H054-1: ninguno de los dos registros tiene constructor posicional; olvidar un campo no compila.
- [ ] CA-H054-2: los nombres de las propiedades no cambian: quien las lee no se toca. Si algún sitio de `src/` los construye, entra en la cuenta.
- [ ] CA-H054-3: añadir una versión a las migraciones es añadir una entrada a la lista; no hay métodos de más de 30 líneas.
- [ ] CA-H054-4: un archivo de cada versión, de la 1 a la 8, da lo mismo que en `main`: los tests de migración pasan sin tocar aserciones. Si falta el de alguna versión, se escribe antes.
- [ ] CA-H054-5: batería rápida y lentas de `Content` en verde; commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Content/`):
- TerrainViewBinding.cs
- TerrainViewMigrations.cs (nuevo)
- DrawingToolBinding.cs

## Fuera de alcance
Cambiar valores o esquemas; los otros 14 registros de más de 10 campos.

## Dependencias
Ninguna. En serie con obras 017i y las que añadan datos a la vista.

## Evidencias
**Exigido**: los tests existentes en verde antes y después.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo, salvo CA-H054-4.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
