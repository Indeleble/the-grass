# Revisión previa de r786 (ficha terraformación 051) — 2026-12-25

Diff `main...sesion/r786-ficha-piedra` (`04348299`, `c2b93486`): ficha 051 nueva y «Seguimiento» en la 042. Solo lectura, sin `dotnet`; el filtro de premisas no aplica (no hay código).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Pasada anterior (`66826465`)
Su único hallazgo, menor (origen lleno que no es el acopio más cercano), queda **cerrado** con `c2b93486`: CA-H051-3 lo exige con el caso de tres acopios. H1 es nuevo; aquella pasada no vio la contradicción.

## H1 (medio): CA-H051-9 deja la madera fuera de los acopios, contra documentos aprobados
`production/stories/terraformacion/historia-051-piedra-demolida-al-acopio-mas-cercano.md`, CA-H051-9 y «Fuera de alcance» («Adónde va la madera»).

- La ficha dice que la madera de un muro demolido «no entra en ningún acopio (no la admiten): se libera donde está».
- Terraformación, regla 9 («Demoler», Material): «El recuperado (F3, `A_demolido`) va al acopio con sitio más cercano a la sección», sin distinguir material; los muros son de madera o de piedra.
- Recursos, regla 4 (línea 78): el acopio admite «la madera de los muros y no la de las plantas». Regla 7d (línea 90): el material de un muro demolido es recuperado.
- La exclusión de la regla 5 de terraformación es de la madera de las **plantas** retiradas; `logistica/almacenamiento` (su regla 13) no es el dueño de la madera de un muro demolido.
- Escenario: se demuele un muro de madera cuya reserva salió de las existencias de la colonia. Según la regla 9 la madera acaba en el acopio más cercano; con la ficha, el test fijaría que se queda en las existencias, el mismo defecto que la 051 arregla para la piedra.
- Arreglo propuesto: que la madera siga la misma regla que la piedra (CA-H051-9 pasa a exigirlo, y se ajustan título, «Fuera de alcance» y los tests afectados); los 2 archivos de producción bastan. Si hay duda por la lista de la regla 5 («muros cancelados»), marcarla `[PREGUNTA]` con esa recomendada, sin afirmar que el acopio no la admite.

## Comprobado sin hallazgos
- El defecto existe: `ApplySegmentHandler.cs:216-235` libera la reserva y no mueve la piedra.
- Archivos: 2 de producción, correcto; `StockpileSurplus` ya tiene orden, acopio automático y ocupación, y `IStorageSites` ya tiene `Move` y `Retire`.
- Los dos tests antiguos citados fijan el comportamiento viejo (`WallDemolitionTests.cs:290-304`, `405-417`).
- CA-H051-1 a 8: comprobables y coherentes con las reglas 5 y 9, CA-94a, CA-94g y CA-05b. Los dos `[PREGUNTA]` con recomendada no cuentan.
