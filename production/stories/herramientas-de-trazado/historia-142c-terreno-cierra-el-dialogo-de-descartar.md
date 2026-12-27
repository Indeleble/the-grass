# Historia 142c: En Terreno, el diálogo de descartar se cierra si vuelve un plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: CA-H142-8 cierra este hueco en Caminos; el de Terreno queda igual
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 7 y 8 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Cambia la simulación**: no.

Escenario: en pausa se confirma una zanja que será rechazada y se empieza otra; se reanuda y se pulsa Descartar. La rechazada vuelve al plano con el diálogo abierto, y aceptar vacía también lo que ha vuelto, por lo que no se había preguntado.

## Criterios de aceptación
- [x] CA-H142c-1: con el diálogo de descartar abierto en Terreno, si cambia el plano (vuelve una zanja rechazada), el diálogo se cierra sin descartar nada. — jugado, capturas `01` y `02`
- [x] CA-H142c-2: una respuesta de la vista previa, con el plano igual, no lo cierra. — jugado, captura `03`

## Archivos (1)
`src/Game/Tools/TerrainToolNode.cs`: en `Frame`, si `Plan.Version` ha cambiado con Terreno abierto, `Panel.CloseDiscard()` (ya existe).

## Fuera de alcance
Caminos (142).

## Dependencias
117 y 142.

## Rendimiento
Sin impacto esperado: una comparación por fotograma.

## Evidencias
Cableado de presentación: se comprueba jugando el escenario de arriba.

**Fallo inicial**: sin test automático (presentación pura; `Game` no tiene proyecto de tests). El fallo no se reprodujo jugando antes del cambio; el hueco está leído en el código (`TerrainToolNode.Frame` no cerraba el diálogo).

**Jugado** (2026-12-27, semilla 1, MCP, capturas en `production/informes/evidencias/herramientas-de-trazado-142c/`; **pendientes de revisión del usuario**):
- CA-H142c-1: en pausa, dos zanjas confirmadas sobre la misma línea y una tercera sin confirmar; diálogo abierto (`01`). Con el diálogo abierto Espacio no reanuda, así que se cerró, se reanudó y se pulsó «Descartar» enseguida: el diálogo se abrió con «En cola: 2» y se cerró solo al volver la rechazada. El plano conserva los dos trazos (`02`).
- CA-H142c-2: «Descartar» con «Calculando…»; llega la respuesta (limo de 537.5 a 640.3 m³) y el diálogo sigue abierto (`03`).
- No jugado: que el diálogo de Caminos siga abierto cuando vuelve una zanja (lo cubre la condición `open`).

**Verde final** (`5c4f43fa5`): `dotnet build -m:1` sin warnings; `dotnet format --verify-no-changes` sobre el archivo tocado, limpio; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2962 pasan, Simulation 10703 pasan y 1 omitido, 0 fallan. Sin lentas (no hay de la carpeta tocada), sin soak ni hash (no cambia la simulación ni `data/`).

## Revisión de código
Autorrevisión, 2026-12-27 (la independiente previa a la integración queda pendiente).
- Misma regla que `RoadToolSession.DropStaleDiscard`: la versión del plano se apunta siempre y el diálogo solo se cierra si manda Terreno.
- Solo presentación; una comparación de enteros por fotograma; va después de `Feed.Frame`, que es donde vuelve el plano rechazado.
- `comprobar-deuda.ps1`: sin deuda en el archivo tocado.
- `TerrainToolNode.cs` pasa de unas 325 a unas 345 líneas (umbral orientativo de 300): cableado del nodo; partirlo sale del alcance de un archivo.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
