# Revisión previa: r786-ficha-piedra (ficha terraformacion 051)

Fecha: 2026-12-25 · `main...sesion/r786-ficha-piedra` (`04348299`) · solo lectura, sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Comprobado
- No cumplía: `Free` (`ApplySegmentHandler.cs:225-235`) → `CommittedEarth.Return` solo quita la reserva; la piedra no se mueve. Contradice la regla 9 («Demoler», Material) y CA-94a.
- Archivos: 2 de producción, bastan (`IStorageSites.Move`/`Retire`, `ReceiversNear` y `KeepOccupancy` ya existen; `StockpileSurplus` ya recibe `Stockpiles`).
- Criterios: orden, empate, agua, huella, sin preparar, acopio automático y retirada del automático concuerdan con las reglas 5 y 9 y con el código. Los dos tests antiguos citados existen y esperan lo dicho.
- Sin contradicción con documentos aprobados. La nota de la 042 es correcta. Los dos `[PREGUNTA]` no cuentan.

## Hallazgos
1. **Menor** · `historia-051-…md:17-18` (CA-H051-2 y 3): falta el caso del origen **lleno** que no es el más cercano. A (el más cercano, 1 m³ libre), origen B (el segundo, lleno) y C: el resto debe quedarse en B, que ya lo contiene. El reparto actual (`StockpileSurplus.cs:197-208`, `room = capacidad - contenido`) daría 0 sitio a B y mandaría el resto a C o a un automático nuevo. CA-H051-2 solo cubre «también si está lleno» cuando el origen es el primero, y ningún test de la ficha detectaría el error.
   - Arreglo: añadir a CA-H051-3 «el origen cuenta como sitio para lo que ya contiene, esté donde esté en el orden», con ese caso de tres acopios.
