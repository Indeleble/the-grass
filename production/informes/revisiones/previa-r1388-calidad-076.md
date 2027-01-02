# Revisión previa: r1388-calidad-076 (calidad 076)

> Revisión de la principal, 2027-01-02: solo cambian tests y la ficha, ninguna línea de producción.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: a259130d1e2d0a8cd076fff8a8b50a8e20bdfce9

## Qué se ha mirado
- El diff de tests: 14 casos que fallan sin el cambio y 9 contraejemplos. No se afloja ninguna aserción.
- Excepción nueva en `Accepted`: la clave interpolada `tools.reason.{code}`; cada código tiene su test de texto.
- Límite anotado en la ficha: `keys.Add(new("…"))` y la asignación posterior no se siguen. Ningún criterio lo pide; si se da un caso, se abre historia.
