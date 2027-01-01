---
titulo: Impacto — el agua bebida no vuelve
sistema: colonos/necesidades
estado: borrador
fecha: 2026-12-24
relacionados:
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
---

# Impacto: el agua bebida no vuelve

**Decisión del usuario (2026-12-24):** «que el agua que se beba un colono desaparezca del origen y por ahora simplemente desaparezca. Ya veremos si en algún momento queremos simular la orina de los colonos.»

**Cambiado** (aprobados, con su permiso solo para esto):
- `colonos/necesidades`: regla 13, paso diario, tablas de interacción y dependencias, preguntas 7 y 25 (marcadas como sustituidas); `pruebas.md`: CA-29 y CA-101.
- `agua/hidrologia`: Resumen (salidas), reglas 12 y 17, Interacción, casos límite y Dependencias.
- Sin cambios: ADR, glosario y registro TR (ninguno dice que lo bebido vuelva). El aporte sigue existiendo para riego y acarreo.

**Saldo de agua:** no hace falta código. `WaterLedger` suma lo servido al saldo «retirada y no devuelta» del sistema que extrae, que se guarda y entra en el hash. El agua bebida queda ahí para siempre: es una salida contabilizada, y CA-02a ya resta las extracciones. Ese saldo solo crece; no hay hoy un rótulo «consumida».

**Aviso:** hoy ese saldo no recibe nada en la partida. No hay adaptador de `IWaterSource`, y `SessionWater` crea el saldo sin ningún sistema.

**Código y fichas:** necesidades 019 (quita la vuelta, aplica lo servido; cambia hash y guardado) y 020 (niveles de los fundadores). Sin ficha todavía: el adaptador real con hidrología, TD-321 y la retirada de los puertos sin uso.
