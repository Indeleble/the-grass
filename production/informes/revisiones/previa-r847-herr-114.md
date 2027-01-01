# Revisión previa de r847-herr-114 (herramientas 114 y 121 a 130)

> **Fecha**: 2026-12-26 (repaso final) · **Revisor**: r849-previa-r847 (solo lectura) · **Revisado hasta**: `729e3dad`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Lo que importa**: el único menor de la sexta ronda está cerrado y la rama queda sin hallazgos abiertos.

## Repaso final: `bfea22f3..729e3dad`
- **m1** (dos comentarios sobre los nodos compartidos): cerrado. `RoadWorkOrders.cs:16-17` y `RoadSectionsAgain.cs:226-227` ya cuentan también los nodos bajo las plataformas.
- El diff es un solo commit que cambia solo esos dos comentarios.

## Cómo se ha revisado
- En este repaso, solo el diff de arriba. El resto de la rama está revisado hasta `bfea22f3` en la sexta ronda.
- Sin `dotnet`: de build, formato y pruebas valen las evidencias de la ficha 126 (12.586 rápidas y 25 lentas de `Roads` y `World.Terraforming`), anteriores a este commit de comentarios.

## Quinta ronda: los 3, cerrados
- **m1** (motivo falso al mover): la vista previa evalúa primero cada parte; solo si todas se pueden construir ensaya el movimiento y usa el motivo que devuelve `RejectionToReplace`. `CanReplace` pasa a derivarse de él, con el mismo resultado que antes en sus demás usos. Test en rojo antes (`8c4fc2c6`: esperaba 5 y daba 4).
- **m2** (comentarios): corregidos; los dos que faltaban son el m1 de la sexta.
- **m3** (plano repetido): `PlannedRoad` lleva el plano; `BuiltBy` ya no lo rehace. En un commit `refactor` aparte.

## Deuda que queda apuntada (no se puede solucionar ahora)
- Cruzar, mover, quitar o unirse con la obra empezada: 118 (CA-H118-1 a 10), que espera a terraformación 014b-4.
- La tierra que mueve entera otro encargo (TD-508): 120.
- `comprobar-deuda.ps1` (cuarta y quinta ronda), EXACTAS con historia: TD-214, TD-242 y TD-247 (geometría 028, 032 y 029), TD-467, TD-481 y TD-497 (herramientas 075, 076 y 090) y TD-502 (caminos 010d). TD-465 y TD-495 esperan un disparador que no se ha cumplido.
- TD-246 ya no cuenta: está **Cerrada** en el registro de `main` (`deuda-tecnica.md:252`).

## Pendiente que no es de la rama
- Soak corto de la tanda (la principal): cambia la simulación.
- `[PREGUNTA]` para el usuario, con la recomendada aplicada: CA-H114-5 (cortar la obra nueva de un tramo En reemplazo), 126 (motivo «solape» si un movimiento uniría o cortaría otro camino) y 129 (las partes conservan sus cotas pasados los 8 m de rampa).
